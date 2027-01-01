// COLOR-005. This file is linked only into the test executable.
// No writes to user settings. DWM calls target only our hidden test window.
using System;
using System.Diagnostics;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Automation;
using System.Windows.Forms;

static class MemoryProbe {
    [STAThread] static void Main(string[] args) {
        Application.EnableVisualStyles();
        ModeFrame.Probe(args[0],int.Parse(args[1]));
    }
}

sealed partial class ModeFrame {
    [DllImport("user32.dll")] static extern int GetGuiResources(IntPtr h,int flags);
    static void Sample(string step,int count,bool collect) {
        if(collect) {
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();
        }
        using(var p=Process.GetCurrentProcess()){
            Console.WriteLine("{0},{1},{2},{3:F2},{4:F2},{5:F2},{6},{7},{8},{9},{10},{11:F3}",
                step,count,collect,p.WorkingSet64/1048576.0,p.PrivateMemorySize64/1048576.0,
                GC.GetTotalMemory(false)/1048576.0,p.HandleCount,
                GetGuiResources(p.Handle,0),GetGuiResources(p.Handle,1),
                GC.CollectionCount(0),GC.CollectionCount(2),p.TotalProcessorTime.TotalSeconds);
        }
    }
    sealed class Offscreen : Form {
        protected override bool ShowWithoutActivation { get { return true; } }
        protected override CreateParams CreateParams {
            get {var cp=base.CreateParams;cp.ExStyle|=0x08000080;return cp;}
        }
    }
    // Bypass the production constructor, tray icon, persistence and background thread.
    ModeFrame(bool probe) {
        dialog.Dispose();
        dialog=new Offscreen();
        dialog.ShowInTaskbar=false;
        settings=(int[])defaults.Clone();
        icon.Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        BuildSettings();
        dialog.StartPosition=FormStartPosition.Manual;
        dialog.Location=new Point(SystemInformation.VirtualScreen.Right+80,100);
        var handle=dialog.Handle;
        foreach(Control control in dialog.Controls)handle=control.Handle;
    }
    public static void Probe(string step,int count) {
        SetProcessDpiAwarenessContext(new IntPtr(-4));
        Console.WriteLine("step,cycles,collected,wsMiB,privateMiB,managedMiB,handles,gdi,user,gc0,gc2,cpuSeconds");
        Sample("startup",0,false);
        using(var app=new ModeFrame(true))
        using(var menu=new ContextMenuStrip()) {
            var state=new State{Window=app.dialog.Handle,Mode=0,Pid=Process.GetCurrentProcess().Id};
            var root=IntPtr.Zero;
            AutomationElement button=null;
            if(step=="name" || step=="find" || step=="miss"){
                root=Locate();
                if(root==IntPtr.Zero)throw new InvalidOperationException("No visible ChatGPT window");
            }
            var match=new AndCondition(
                new OrCondition(new PropertyCondition(AutomationElement.NameProperty,step=="miss"?"__ModeFrame_NoSuchMode__":"モード切り替え、現在のモード: Codex"),
                                new PropertyCondition(AutomationElement.NameProperty,step=="miss"?"__ModeFrame_NoSuchMode__":"モード切り替え、現在のモード: ChatGPT")),
                new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Button));
            Sample("window",0,false);
            for(int i=1;i<=count;i++){
                switch(step){
                    case "locate":
                        if(Locate()==IntPtr.Zero)throw new InvalidOperationException("No visible ChatGPT window");
                        break;
                    case "name":
                    case "miss":
                    case "find":
                        if(button==null || step=="find")
                            button=AutomationElement.FromHandle(root).FindFirst(TreeScope.Descendants,match);
                        if(step=="miss"){
                            if(button!=null)throw new InvalidOperationException("unexpected match");
                            Thread.Sleep(120);
                            break;
                        }
                        if(button==null || Parse(button.Current.Name)<0)throw new InvalidOperationException("No mode selector");
                        break;
                    case "paint":
                        app.gpt.LastPaint=0;
                        if(step=="paint" || i==1){
                            int color=ColorTranslator.ToWin32(Color.FromArgb(app.settings[0]|unchecked((int)0xff000000)));
                            if(DwmSetWindowAttribute(state.Window,CaptionColor,ref color,4)<0)throw new InvalidOperationException("DWM");
                        }
                        break;
                    case "cached":
                        if(step=="paint" || i==1){
                            int color=ColorTranslator.ToWin32(Color.FromArgb(app.settings[0]|unchecked((int)0xff000000)));
                            if(DwmSetWindowAttribute(state.Window,CaptionColor,ref color,4)<0)throw new InvalidOperationException("DWM");
                        }
                        break;
                    case "settings":
                        app.Theme();
                        app.RefreshControls();
                        break;
                    case "show":
                    case "showperiodic":
                    case "showcollect":
                        app.dialog.Show();
                        app.Theme();
                        app.RefreshControls();
                        app.dialog.Refresh();
                        Application.DoEvents();
                        app.dialog.Hide();
                        Application.DoEvents();
                        if(step=="showcollect")GC.Collect();
                        if(i%5==0)Thread.Sleep(250);
                        break;
                    case "menu":
                        app.Menu(menu);
                        break;
                    default: throw new ArgumentException(step);
                }
                if(i%100==0) {
                    using(var test=Process.GetCurrentProcess()){
                        if(test.PrivateMemorySize64>256L*1048576)
                            throw new InvalidOperationException("Probe memory limit");
                    }
                }
                if(i%100==0)Application.DoEvents();
                if(i==1 || i==10 || i==100 || i%Math.Max(1,count/10)==0 || (step=="showperiodic" && i%1000==0))
                    Sample(step,i,false);
                if(step=="showperiodic" && i%1000==0)
                    Sample(step,i,true);
            }
            Sample(step,count,true);
            app.ResetCaption();
            app.dialog.Dispose();
            app.icon.Dispose();
        }
    }
}
