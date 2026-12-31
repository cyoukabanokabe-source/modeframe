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
[assembly:System.Reflection.AssemblyProduct("ModeFrame")]
[assembly:System.Reflection.AssemblyCopyright("Copyright (c) 2026 ModeFrame contributors")]
[assembly:System.Reflection.AssemblyVersion("0.6.0.0")]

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
    readonly int[] defaults={0x00ae73,0xf27a16,1,1,0};
    int[] settings;
    readonly string[] names={"Codex","ChatGPT"};
    volatile bool paused,done;
    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr window,int attribute,ref int value,int size);
    const int CaptionColor=35;
    IntPtr painted;
    int paintedColor,paintedPid;
    long lastPaint;
    // DWM may lose the caption color without changing the HWND or mode.
    // Attribute 35 cannot be queried on the tested Windows build.
    static readonly long RefreshInterval=Stopwatch.Frequency;
    bool ResetCaption(){
        if(painted==IntPtr.Zero)return true;
        int pid,reset=-1;
        // The previous window may have closed. Don't color a recycled handle.
        if(GetWindowThreadProcessId(painted,out pid)!=0 && pid==paintedPid && Target.Trusted(pid) &&
           DwmSetWindowAttribute(painted,CaptionColor,ref reset,4)<0){Note(Fault.Restore);return false;}
        painted=IntPtr.Zero;
        return true;
    }
    bool PaintCaption(State state){
        if(painted!=state.Window && !ResetCaption())return false;
        int color=ColorTranslator.ToWin32(Color.FromArgb(settings[state.Mode]|unchecked((int)0xff000000)));
        if(painted==state.Window && paintedColor==color &&
           Stopwatch.GetTimestamp()-lastPaint<RefreshInterval)return true;
        int pid;
        if(GetWindowThreadProcessId(state.Window,out pid)==0 || pid!=state.Pid || !Target.Trusted(pid))return false;
        if(DwmSetWindowAttribute(state.Window,CaptionColor,ref color,4)<0){Note(Fault.Paint);return false;}
        painted=state.Window;
        paintedPid=pid;
        paintedColor=color;
        lastPaint=Stopwatch.GetTimestamp();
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
                    var root=AutomationElement.FromHandle(window);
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
    void Render() {
        State state=current;
        if(done || paused || state==null || Stopwatch.GetTimestamp()-state.Time>Stopwatch.Frequency*2 ||
           !VisibleWindow(state.Window)){
            Status(ResetCaption()?(paused?t[3]:t[6]):t[10]);
            return;
        }
        bool natural=settings[2+state.Mode]==0;
        bool ok=natural?ResetCaption():PaintCaption(state);
        Status(ok?names[state.Mode]:t[10]);
    }
    void Status(string mode) {
        string text=t[0]+" • "+mode;
        if(icon.Text!=text)icon.Text=text;
        if(status!=null && status.Text!=mode)status.Text=mode;
    }

    void Save(){
        RefreshControls();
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
        for(int i=0;i<2;i++){
            int key=i;
            var tint=new ToolStripMenuItem(string.Format(t[1],names[i])){Checked=settings[2+i]==1};
            tint.Click+=delegate{settings[2+key]=1-settings[2+key];Save();};
            m.Items.Add(tint);
            var entry=m.Items.Add(names[i]+"   "+ColorLabel(i)+" …",null,delegate{PickColor(key);});
            entry.Enabled=settings[2+i]==1;
        }
        m.Items.Add(t[4],null,delegate{ResetColors();});
        m.Items.Add(new ToolStripSeparator());
        var pause=new ToolStripMenuItem(t[3]){Checked=paused};
        pause.Click+=delegate{paused=!paused;RefreshControls();Render();};
        m.Items.Add(pause);
        m.Items.Add(t[5],null,delegate{ExitThread();});
    }
    // caption.txt: Codex RGB, ChatGPT RGB, tint Codex, tint ChatGPT, start in tray.
    // Preserve legacy colors.txt unchanged, including its retired overlay preferences.
    void LoadOptions(){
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
        if(settings[4]==0)OpenSettings();
        timer.Tick+=delegate{if(reopen.WaitOne(0))OpenSettings();Render();};
        timer.Start();
        new Thread(MonitorMode){IsBackground=true}.Start();
    }
    protected override void ExitThreadCore(){
        done=true;
        ResetCaption();
        if(saveDelay.Enabled)Persist();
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
        bool first;
        using(var mutex=new Mutex(true,@"Local\ModeFrame-26B0131E",out first)){
            if(!first){if(!Environment.GetCommandLineArgs().Contains("--login"))reopen.Set();return;}
            SetProcessDpiAwarenessContext(new IntPtr(-4));
            Application.EnableVisualStyles();
            var app=new ModeFrame();
            try{Application.Run(app);}finally{app.ResetCaption();}
        }
    }
}
