using System;
using System.Drawing;
using System.Runtime.InteropServices;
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
        diagnostics=new DiagnosticLog(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"caption.txt"));
        BuildSettings();
        dialog.ShowInTaskbar=false;
        dialog.StartPosition=FormStartPosition.Manual;
        dialog.Location=new Point(SystemInformation.VirtualScreen.Right+50,0);
        settings[15]=settings[18]=1;
        RefreshControls();
        dialog.Show();
        dialog.Update();
        var h=dialog.Handle;
        foreach(Control c in dialog.Controls)h=c.Handle;
        Status("ChatGPT + Claude Code");
    }
    [DllImport("user32.dll")] static extern IntPtr WindowFromPoint(Point point);
    [DllImport("user32.dll")] static extern IntPtr GetWindow(IntPtr h,int cmd);
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern bool GetLayeredWindowAttributes(IntPtr h,out int key,out byte alpha,out int flags);
    [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr h,int index);
    [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr h,int msg,IntPtr w,IntPtr l);
    static void CheckOverlay(){
        using(var f=new Form{ShowInTaskbar=false,FormBorderStyle=FormBorderStyle.None,
            StartPosition=FormStartPosition.Manual,Bounds=new Rectangle(800,420,350,250)})
        using(var bars=new Overlay()){
            f.Show();
            f.Update();
            var focus=GetForegroundWindow();
            int[] counts={0,1,4,1,1,1,2};
            var rects=new Rectangle[4];
            int hits=0;
            for(int style=1;style<=6;style++){
                f.Left+=5;
                int count=Overlay.Layout(f.Bounds,style,12,rects);
                if(count!=counts[style])throw new Exception("Strip count");
                int trans=style==1?0:style==2?95:20;
                if(!bars.Draw(f.Handle,0x00ae73,style,12,trans))throw new Exception("Draw");
                Application.DoEvents();
                var below=f.Handle;
                for(int i=0;i<count;i++){
                    for(int j=0;j<i;j++)if(rects[i].IntersectsWith(rects[j]))throw new Exception("Overlap");
                    var strip=GetWindow(below,3);
                    var c=Control.FromHandle(strip);
                    int key,flags;byte alpha;
                    if(c==null || c.BackColor.ToArgb()!=(0x00ae73|unchecked((int)0xff000000)) ||
                        !GetLayeredWindowAttributes(strip,out key,out alpha,out flags) || alpha!=(255*(100-trans)+50)/100)
                        throw new Exception("Z-order or opacity "+style);
                    if(!f.Bounds.Contains(c.Bounds))throw new Exception("Bounds");
                    var point=new Point(c.Left+2,c.Top+2);
                    if((GetWindowLong(strip,-20)&0x080800a0)!=0x080800a0 ||
                        SendMessage(strip,0x84,IntPtr.Zero,new IntPtr((point.Y<<16)|point.X)).ToInt32()!=-1)
                        throw new Exception("Click-through style or hit response");
                    var hit=WindowFromPoint(point);
                    if(hit==strip)throw new Exception("Overlay intercepted pointer");
                    if(hit==f.Handle)hits++;
                    below=strip;
                }
                if(GetForegroundWindow()!=focus)throw new Exception("Focus changed");
            }
            bars.Hide();
            if(bars.Visible || (Control.FromHandle(GetWindow(f.Handle,3))!=null && Control.FromHandle(GetWindow(f.Handle,3)).Visible))throw new Exception("Hide");
            Console.WriteLine("Overlay geometry, z-order, opacity, hit response, focus and hide passed. Direct hits on test target: "+hits+"/10");
        }
    }
    internal static int Capture(string lang){
        SetProcessDpiAwarenessContext(new IntPtr(-4));
        using(var m=new ModeFrame(0)){
            int failures=0;
            if(lang=="ja-JP")try{CheckOverlay();}catch(Exception e){Console.WriteLine(e.Message);failures++;}
            if(m.status.AccessibleName!=m.status.Text || !m.dialog.Text.StartsWith("ChatGPT・Codex色分け") || !m.icon.Text.EndsWith("ChatGPT + Claude Code"))failures++;
            foreach(Control c in m.dialog.Controls){
                var size=TextRenderer.MeasureText(c.Text,c.Font);
                int needed=size.Width+(c is CheckBox?m.Px(22):0);
                if(needed>c.Width || size.Height>c.Height || !m.dialog.ClientRectangle.Contains(c.Bounds)){
                    Console.WriteLine("{0}: {1} needs {2} of {3}",lang,c.Text,needed,c.Width);
                    failures++;
                }
            }
            using(var update=m.UpdateWindow()){
                update.StartPosition=FormStartPosition.Manual;
                update.Location=m.dialog.Location;update.Show();update.Update();
                foreach(Control c in update.Controls){
                    var size=TextRenderer.MeasureText(c.Text,c.Font,new Size(c.Width,1000),TextFormatFlags.WordBreak);
                    if(size.Height>c.Height || !update.ClientRectangle.Contains(c.Bounds)){
                        Console.WriteLine("{0}: update control {1}",lang,c.Text);failures++;
                    }
                }
            }
            using(var img=new Bitmap(m.dialog.Width,m.dialog.Height)){
                m.dialog.DrawToBitmap(img,new Rectangle(Point.Empty,img.Size));
                img.Save(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,lang+".png"));
            }
            using(var f=m.HelpForm()){
                var handle=f.Handle;
                foreach(Control c in f.Controls){
                    handle=c.Handle;
                    if(!f.ClientRectangle.Contains(c.Bounds))failures++;
                    if(c is TextBox)continue;
                    var size=c is Label?TextRenderer.MeasureText(c.Text,c.Font,new Size(c.Width,1000),TextFormatFlags.WordBreak)
                        :TextRenderer.MeasureText(c.Text,c.Font);
                    if(size.Width>c.Width || size.Height>c.Height){
                        Console.WriteLine("{0}: {1} needs {2} of {3}",lang,c.Text,size,c.Size);
                        failures++;
                    }
                }
                using(var img=new Bitmap(f.Width,f.Height)){
                    f.DrawToBitmap(img,new Rectangle(Point.Empty,img.Size));
                    img.Save(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"help-"+lang+".png"));
                }
            }
            Console.WriteLine("{0} UI={1}, controls={2}, errors={3}",lang,m.dialog.Text,m.dialog.Controls.Count,failures);
            m.dialog.Dispose();
            m.icon.Dispose();
            return failures;
        }
    }
}
