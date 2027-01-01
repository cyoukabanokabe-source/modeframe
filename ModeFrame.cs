using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Automation;
using System.Windows.Forms;
using Timer = System.Windows.Forms.Timer;
[assembly:System.Runtime.Versioning.TargetFramework(".NETFramework,Version=v4.8")]
[assembly:System.Reflection.AssemblyTitle("ChatGPT・Codex色分け")]
[assembly:System.Reflection.AssemblyProduct("ChatGPT・Codex色分け")]
[assembly:System.Reflection.AssemblyCopyright("Copyright (c) 2026 ModeFrame contributors")]
[assembly:System.Reflection.AssemblyVersion("0.9.0.0")]

sealed partial class ModeFrame : ApplicationContext {
    [DllImport("user32.dll")] static extern bool SetProcessDpiAwarenessContext(IntPtr value);
    [DllImport("user32.dll")] static extern bool IsIconic(IntPtr h);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h,out int pid);
    [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(IntPtr h,int key,out Rectangle value,int size);
    readonly NotifyIcon icon = new NotifyIcon();
    readonly Timer timer = new Timer { Interval=100 };
    readonly string[] t=Labels.Text;
    readonly string path=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"ModeFrame","caption.txt");
    readonly int[] defaults=LocalFiles.Expand(new[]{0x00ae73,0xf27a16,1,1,0});
    int[] settings;
    readonly string[] names={"Codex","ChatGPT"};
    volatile bool paused,done;
    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr window,int attribute,ref int value,int size);
    const int CaptionColor=35;
    const int BorderColor=34;
    readonly string[] pairNames={"Codex","ChatGPT","Claude Code","Claude"};
    sealed class Surface {
        public readonly bool Claude;
        public readonly Overlay Bars=new Overlay();
        public IntPtr CheckedWindow;
        public int CheckedPid;
        public long CheckedAt;
        public IntPtr Window;
        public int Owner,Color;
        public long LastPaint;
        public bool Success;
        public Surface(bool claude){Claude=claude;}
        public bool Set(IntPtr h,int rgb){
            bool title=DwmSetWindowAttribute(h,CaptionColor,ref rgb,4)>=0;
            if(!Claude)return title;
            // Claude draws its own caption. The system border can remain visible.
            bool border=DwmSetWindowAttribute(h,BorderColor,ref rgb,4)>=0;
            return title && border;
        }
    }
    readonly Surface gpt=new Surface(false),claude=new Surface(true);
    static readonly long RefreshInterval=Stopwatch.Frequency;
    bool ResetCaption(Surface surface){
        if(surface.Window==IntPtr.Zero)return true;
        int pid;
        if(GetWindowThreadProcessId(surface.Window,out pid)!=0 && pid==surface.Owner &&
           Target.Trusted(pid,surface.Claude) && !surface.Set(surface.Window,-1)){
            Note(Fault.Restore);return false;
        }
        surface.Window=IntPtr.Zero;
        return true;
    }
    void ResetCaption(){gpt.Bars.Hide();claude.Bars.Hide();ResetCaption(gpt);ResetCaption(claude);}
    bool UpdateSurface(Surface surface,State state){
        int row=state==null?0:state.Mode+(surface.Claude?2:0);
        int c=LocalFiles.ColorSlot(row),s=LocalFiles.StyleSlot(row);
        if(state==null || settings[c+2]==0){
            surface.Bars.Hide();
            return ResetCaption(surface);
        }
        if(settings[s]!=0){
            try{
                int owner;
                if(ResetCaption(surface) && GetWindowThreadProcessId(state.Window,out owner)!=0 && owner==state.Pid){
                    long now=Stopwatch.GetTimestamp();
                    if(surface.CheckedWindow!=state.Window || surface.CheckedPid!=owner || now-surface.CheckedAt>=RefreshInterval){
                        surface.CheckedWindow=Target.Trusted(owner,surface.Claude)?state.Window:IntPtr.Zero;
                        surface.CheckedPid=owner;
                        surface.CheckedAt=now;
                    }
                    if(surface.CheckedWindow==state.Window &&
                        surface.Bars.Draw(state.Window,settings[c],settings[s],settings[s+1],settings[s+2]))return true;
                }
            }catch(Exception){}
            surface.Bars.Hide();
            Note(Fault.Paint);
            return false;
        }
        surface.Bars.Hide();
        if((surface.Window!=state.Window || surface.Owner!=state.Pid) && !ResetCaption(surface))return false;
        int color=ColorTranslator.ToWin32(Color.FromArgb(settings[c]|unchecked((int)0xff000000)));
        if(surface.Window==state.Window && surface.Color==color &&
           Stopwatch.GetTimestamp()-surface.LastPaint<RefreshInterval)return surface.Success;
        int pid;
        if(GetWindowThreadProcessId(state.Window,out pid)==0 || pid!=state.Pid ||
            !Target.Trusted(pid,surface.Claude))return false;
        // Track partial writes too so both attributes are released on exit.
        surface.Window=state.Window;
        surface.Owner=pid;
        surface.Color=color;
        surface.LastPaint=Stopwatch.GetTimestamp();
        surface.Success=surface.Set(state.Window,color);
        if(!surface.Success){Note(Fault.Paint);return false;}
        return true;
    }
    sealed class State {
        public IntPtr Window;
        public int Mode,Pid;
        public long Time=Stopwatch.GetTimestamp();
    }
    volatile State current;
    static bool VisibleWindow(IntPtr h) {
        Rectangle flags;
        return IsWindowVisible(h) && !IsIconic(h) &&
            DwmGetWindowAttribute(h,14,out flags,4)==0 && flags.X==0;
    }
    // Choose the highest visible ChatGPT window, even when another app has focus.
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern IntPtr FindWindowEx(IntPtr parent,IntPtr after,string cls,string title);
    static IntPtr Locate() {
        IntPtr h=IntPtr.Zero;
        for(int i=0;i<40;i++){
            h=FindWindowEx(IntPtr.Zero,h,"Chrome_WidgetWin_1","ChatGPT");
            if(h==IntPtr.Zero)break;
            if(!VisibleWindow(h)) continue;
            int pid;
            GetWindowThreadProcessId(h,out pid);
            if(Target.Trusted(pid))return h;
        }
        return IntPtr.Zero;
    }
    static readonly string[] ModePrefixes={
        "モード切り替え、現在のモード: ","Mode switcher, current mode: ","Switch mode, current mode: ",
        "模式切换器，当前模式：","切换模式，当前模式：","模式切換器，目前模式：","切換模式，目前模式：",
        "모드 전환기, 현재 모드: ","모드 전환, 현재 모드: "};
    static int Parse(string name) {
        foreach(string prefix in ModePrefixes) {
            if(name.Equals(prefix+"Codex",StringComparison.OrdinalIgnoreCase)) return 0;
            if(name.Equals(prefix+"ChatGPT",StringComparison.OrdinalIgnoreCase)) return 1;
        }
        return -1;
    }
    // Concurrent first calls to UIA can fail with E_FAIL on Windows 11.
    static readonly object RootLock=new object();
    static AutomationElement WindowRoot(IntPtr handle){
        lock(RootLock)return AutomationElement.FromHandle(handle);
    }
    void MonitorMode() {
        IntPtr window=IntPtr.Zero;
        AutomationElement button=null;
        int cycle=0, owner=0;
        while(!done) {
            try {
                if(paused){current=null;button=null;cycle=0;continue;}
                if(cycle++%3==0 || window==IntPtr.Zero || !VisibleWindow(window)){
                    var next=Locate();
                    int pid=0;
                    if(next!=IntPtr.Zero)GetWindowThreadProcessId(next,out pid);
                    if(next!=window || owner!=pid){button=null;current=null;window=next;owner=pid;}
                }
                if(window==IntPtr.Zero){current=null;continue;}
                if(button==null) {
                    if(!Target.Trusted(owner)){window=IntPtr.Zero;continue;}
                    var root=WindowRoot(window);
                    var labels=from prefix in ModePrefixes from modeName in names
                        select (Condition)new PropertyCondition(AutomationElement.NameProperty,prefix+modeName);
                    var match=new OrCondition(labels.ToArray());
                    button=root.FindFirst(TreeScope.Descendants,new AndCondition(match,
                        new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Button)));
                }
                int mode=button==null ? -1 : Parse(button.Current.Name);
                if(mode<0){button=null;current=null;}
                else current=new State{Window=window,Mode=mode,Pid=owner};
            } catch(System.Windows.Automation.ElementNotAvailableException){current=null;button=null;window=IntPtr.Zero;}
            catch(Exception){Note(Fault.DetectMode);current=null;button=null;window=IntPtr.Zero;}
            finally {Thread.Sleep(button==null?1050:320);}
        }
    }
    volatile State claudeState;
    static readonly string[] ClaudeGroups={"モード","Mode","模式","모드"};
    static readonly string[] ClaudeChats={"Claude","Chat","チャット","聊天","채팅"};
    static int ClaudeMode(bool chat,bool code){return chat==code?-1:code?0:1;}
    static IntPtr LocateClaude(out int owner){
        owner=0;
        var h=IntPtr.Zero;
        for(int i=0;i<128;i++){
            h=FindWindowEx(IntPtr.Zero,h,"Chrome_WidgetWin_1",null);
            if(h==IntPtr.Zero)break;
            int pid;
            if(VisibleWindow(h) && GetWindowThreadProcessId(h,out pid)!=0 && Target.Trusted(pid,true)){
                owner=pid;
                return h;
            }
        }
        return IntPtr.Zero;
    }
    static AutomationElement FindClaudeGroup(IntPtr h){
        var labels=ClaudeGroups.Select(n=>(Condition)new PropertyCondition(AutomationElement.NameProperty,n));
        return WindowRoot(h).FindFirst(TreeScope.Descendants,
            new AndCondition(new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Group),
                new OrCondition(labels.ToArray())));
    }
    static int ReadClaudeGroup(AutomationElement group){
        if(group==null)return -1;
        bool chat=false,code=false;
        var options=group.FindAll(TreeScope.Children,
            new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.RadioButton));
        foreach(AutomationElement option in options){
            if(!true.Equals(option.GetCurrentPropertyValue(SelectionItemPattern.IsSelectedProperty)))continue;
            string label=option.Current.Name;
            if(ClaudeChats.Contains(label))chat=true;
            else if(label=="Code")code=true;
            else return -1;
        }
        return ClaudeMode(chat,code);
    }
    void MonitorClaude(){
        AutomationElement group=null;
        IntPtr window=IntPtr.Zero;
        int owner=0,cycle=0;
        while(!done){
            try{
                if(paused){claudeState=null;group=null;continue;}
                if(group==null || ++cycle%4==0 || !VisibleWindow(window)){
                    int pid;
                    var next=LocateClaude(out pid);
                    if(window!=next || pid!=owner){
                        group=null;claudeState=null;window=next;owner=pid;
                    }
                    if(window==IntPtr.Zero)continue;
                    if(group==null)group=FindClaudeGroup(window);
                }
                int mode=ReadClaudeGroup(group);
                if(mode<0){claudeState=null;group=null;}
                else claudeState=new State{Window=window,Pid=owner,Mode=mode};
            }catch(ElementNotAvailableException){claudeState=null;group=null;}
            catch(Exception){Note(Fault.DetectMode);claudeState=null;group=null;}
            finally{Thread.Sleep(group==null?1200:400);}
        }
    }
    static bool Fresh(State state){
        return state!=null && Stopwatch.GetTimestamp()-state.Time<=Stopwatch.Frequency*2 && VisibleWindow(state.Window);
    }
    void Render() {
        State a=current,b=claudeState;
        if(done || paused || !Fresh(a))a=null;
        if(done || paused || !Fresh(b))b=null;
        bool ok=UpdateSurface(gpt,a) & UpdateSurface(claude,b);
        int interval=gpt.Bars.Visible || claude.Bars.Visible?32:100;
        if(timer.Interval!=interval)timer.Interval=interval;
        var left=a==null?"":names[a.Mode];
        var right=b==null?"":b.Mode==0?"Claude Code":"Claude";
        Status(!ok?t[10]:paused?t[3]:a==null && b==null?t[6]:
            a==null?right:b==null?left:left+" + "+right);
    }
    string lastStatus;
    void Status(string mode) {
        if(lastStatus==mode && (status==null || status.Text==mode))return;
        lastStatus=mode;
        string text=t[0]+" • "+mode;
        if(icon.Text!=text)icon.Text=text;
        if(status!=null && status.Text!=mode){status.Text=mode;status.AccessibleName=mode;}
    }

    void Save(){RefreshControls();ScheduleSave();}
    void ScheduleSave(){
        Render();
        saveDelay.Stop();
        saveDelay.Start();
    }
    void Persist(){
        saveDelay.Stop();
        try{
            LocalFiles.Store(path,settings);
        }catch(Exception){Note(Fault.SaveSettings);MessageBox.Show(t[8],t[0]);}
        Render();
    }
    void Menu(ContextMenuStrip m){
        var previous=m.Items.Cast<ToolStripItem>().ToArray();
        m.Items.Clear();
        foreach(var item in previous)item.Dispose();
        m.Items.Add(t[9],null,delegate{OpenSettings();});
        m.Items.Add(t[21],null,delegate{ShowHelp();});
        m.Items.Add(new ToolStripSeparator());
        for(int i=0;i<4;i++){
            int key=i,slot=LocalFiles.ColorSlot(i)+2;
            var tint=new ToolStripMenuItem(string.Format(t[1],pairNames[i])){Checked=settings[slot]==1};
            tint.Click+=delegate{settings[slot]=1-settings[slot];Save();};
            m.Items.Add(tint);
            var entry=m.Items.Add(pairNames[i]+"   "+ColorLabel(i)+" …",null,delegate{PickColor(key);});
            entry.Enabled=settings[slot]==1;
        }
        m.Items.Add(t[4],null,delegate{ResetColors();});
        m.Items.Add(new ToolStripSeparator());
        var pause=new ToolStripMenuItem(t[3]){Checked=paused};
        pause.Click+=delegate{paused=!paused;RefreshControls();Render();};
        m.Items.Add(pause);
        m.Items.Add(t[5],null,delegate{ExitThread();});
    }
    void LoadOptions(){
        ReadSavedOptions();
        settings=LocalFiles.Expand(settings);
    }
    void ReadSavedOptions(){
        settings=(int[])defaults.Clone();
        string backup=path+".bak";
        string legacy=Path.Combine(Path.GetDirectoryName(path),"colors.txt");
        if(!File.Exists(path) && !File.Exists(backup) && !File.Exists(legacy))return;
        try{
            if(File.Exists(path)){settings=LocalFiles.ReadOptions(path,false,defaults);return;}
            if(!File.Exists(backup)){settings=LocalFiles.ReadOptions(legacy,true,defaults);return;}
        }catch(Exception){}
        try{settings=LocalFiles.ReadOptions(backup,false,defaults);}
        catch(Exception){Note(Fault.ReadSettings);MessageBox.Show(t[18],t[0]);return;}
        Note(Fault.BackupUsed);MessageBox.Show(t[20],t[0]);
    }
    ModeFrame(){
        diagnostics=new DiagnosticLog(path);
        LoadOptions();
        var menu=new ContextMenuStrip{RenderMode=ToolStripRenderMode.System};
        menu.Opening+=delegate(object sender,System.ComponentModel.CancelEventArgs e){Menu(menu);e.Cancel=false;};
        icon.ContextMenuStrip=menu;
        icon.Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        Status(t[6]);
        icon.Visible=true;
        saveDelay.Tick+=delegate{Persist();};
        icon.MouseClick+=delegate(object sender,MouseEventArgs e){if(e.Button==MouseButtons.Left)OpenSettings();};
        BuildSettings();
        if(settings[4]==0 && !Environment.GetCommandLineArgs().Contains("--resume"))OpenSettings();
        policy=Updates.Preference();
        bool initial=true;
        timer.Tick+=delegate{
            if(reopen.WaitOne(0))OpenSettings();
            if(initial){initial=false;CheckUpdate(false);}
            if(policy==0 && pending!=null && !busy && !paused && !dialog.Visible && !saveDelay.Enabled &&
               !icon.ContextMenuStrip.Visible && !Application.OpenForms.Cast<Form>().Any(f=>f.Modal)){
                restart=true;ExitThread();return;
            }
            Render();
        };
        timer.Start();
        new Thread(MonitorMode){IsBackground=true}.Start();
        new Thread(MonitorClaude){IsBackground=true}.Start();
    }
    protected override void ExitThreadCore(){
        done=true;
        if(request!=null)request.Cancel();
        ResetCaption();
        if(saveDelay.Enabled)Persist();
        gpt.Bars.Dispose();claude.Bars.Dispose();
        saveDelay.Dispose();
        dialog.Dispose();
        timer.Dispose();
        icon.Visible=false;
        icon.ContextMenuStrip.Dispose();
        icon.Dispose();
        base.ExitThreadCore();
    }
    static readonly EventWaitHandle reopen=new EventWaitHandle(false,EventResetMode.AutoReset,@"Local\ModeFrame-Show-26B0131E");
    [STAThread] static void Main(){
        var args=Environment.GetCommandLineArgs().Skip(1).ToArray();
        if(args.Length>0 && args[0]=="--apply"){Environment.ExitCode=Updates.Worker(args);return;}
        if(args.Length==1 && args[0]=="--check-update"){
            try{
                if(Labels.Text.Length<67 || LocalFiles.Expand(new[]{0,0,1,1,0}).Length!=LocalFiles.Size)throw new InvalidDataException();
                using(var f=new Form()){if(f.Handle==IntPtr.Zero)throw new InvalidDataException();}
            }catch(Exception){Environment.ExitCode=2;}
            return;
        }
        bool first;
        using(var mutex=new Mutex(true,Updates.MutexName,out first)){
            if(!first){if(!Environment.GetCommandLineArgs().Contains("--login"))reopen.Set();return;}
            SetProcessDpiAwarenessContext(new IntPtr(-4));
            Application.EnableVisualStyles();
            var app=new ModeFrame();
            try{Application.Run(app);}finally{app.ResetCaption();}
            if(app.done && app.pending!=null){
                try{Updates.Apply(app.pending,app.restart);}
                catch(Exception){Updates.Record(DiagnosticLog.Version,app.t[59]);}
            }
        }
    }
}
