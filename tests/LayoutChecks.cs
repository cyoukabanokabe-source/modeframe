using System;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Threading;
using System.Windows.Forms;

static class LayoutChecks {
    [STAThread] static int Main(string[] args){
        Thread.CurrentThread.CurrentUICulture=CultureInfo.GetCultureInfo(args[0]);
        Application.EnableVisualStyles();
        return ModeFrame.Capture(args[0]);
    }
}
sealed partial class ModeFrame {
    ModeFrame(int layoutTest) {
        settings=(int[])defaults.Clone();
        icon.Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        BuildSettings();
        dialog.ShowInTaskbar=false;
        dialog.StartPosition=FormStartPosition.Manual;
        dialog.Location=new Point(SystemInformation.VirtualScreen.Right+50,0);
        dialog.CreateControl();
        var h=dialog.Handle;
        foreach(Control c in dialog.Controls)h=c.Handle;
        Status("Codex");
    }
    internal static int Capture(string lang){
        SetProcessDpiAwarenessContext(new IntPtr(-4));
        using(var m=new ModeFrame(0)){
            int failures=0;
            foreach(Control c in m.dialog.Controls){
                var size=TextRenderer.MeasureText(c.Text,c.Font);
                int needed=size.Width+(c is CheckBox?m.Px(22):0);
                if(needed>c.Width || size.Height>c.Height || !m.dialog.ClientRectangle.Contains(c.Bounds)){
                    Console.WriteLine("{0}: {1} needs {2} of {3}",lang,c.Text,needed,c.Width);
                    failures++;
                }
            }
            using(var img=new Bitmap(m.dialog.Width,m.dialog.Height)){
                m.dialog.DrawToBitmap(img,new Rectangle(Point.Empty,img.Size));
                img.Save(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,lang+".png"));
            }
            Console.WriteLine("{0} UI={1}, controls={2}, errors={3}",lang,m.dialog.Text,m.dialog.Controls.Count,failures);
            m.dialog.Dispose();
            m.icon.Dispose();
            return failures;
        }
    }
}
