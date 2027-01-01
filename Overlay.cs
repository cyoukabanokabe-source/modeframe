using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

// Small, independent strips keep the middle of the target completely uncovered.
sealed class Overlay : IDisposable {
    [DllImport("user32.dll")] static extern uint GetDpiForWindow(IntPtr window);
    [DllImport("user32.dll")] static extern IntPtr GetWindow(IntPtr window,int direction);
    [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr window,int index);
    [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr window,IntPtr after,int x,int y,int w,int h,int flags);
    [DllImport("user32.dll")] static extern bool SetLayeredWindowAttributes(IntPtr h,int key,byte alpha,int flags);
    [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(IntPtr h,int attr,out Rectangle rect,int size);
    sealed class Strip : Form {
        public int Alpha=-1;
        public Strip(){
            FormBorderStyle=FormBorderStyle.None;
            AutoScaleMode=AutoScaleMode.None;
            ShowInTaskbar=false;
            StartPosition=FormStartPosition.Manual;
        }
        protected override bool ShowWithoutActivation {get{return true;}}
        protected override CreateParams CreateParams {
            get{
                var p=base.CreateParams;
                p.ExStyle|=0x080800a0; // NOACTIVATE, LAYERED, TOOLWINDOW, TRANSPARENT
                return p;
            }
        }
        protected override void WndProc(ref Message m){
            if(m.Msg==0x84){m.Result=new IntPtr(-1);return;}
            base.WndProc(ref m);
        }
    }
    readonly Strip[] strips=new Strip[4];
    readonly Rectangle[] bounds=new Rectangle[4];
    public bool Visible {get;private set;}
    internal static int Layout(Rectangle r,int style,int width,Rectangle[] result){
        int t=Math.Min(width,Math.Min(r.Width,r.Height)/(style==2?2:1));
        if(t<=0)return 0;
        int n=0;
        if(style==1 || style==2 || style==6)result[n++]=new Rectangle(r.Left,r.Top,r.Width,t);
        if(style==2 || style==4)result[n++]=new Rectangle(r.Left,r.Bottom-t,r.Width,t);
        int y=r.Top+((style==2 || style==6)?t:0);
        int height=r.Bottom-y-(style==2?t:0);
        if(height>0 && (style==2 || style==3 || style==6))
            result[n++]=new Rectangle(r.Left,y,t,height);
        if(height>0 && (style==5 || style==2))
            result[n++]=new Rectangle(r.Right-t,y,t,height);
        return n;
    }
    public bool Draw(IntPtr target,int rgb,int style,int width,int transparency){
        Rectangle rect;
        if(DwmGetWindowAttribute(target,9,out rect,16)!=0)return false;
        var r=Rectangle.FromLTRB(rect.X,rect.Y,rect.Width,rect.Height);
        uint dpi=GetDpiForWindow(target);
        if(dpi==0)return false;
        int count=Layout(r,style,Math.Max(1,(int)((width*dpi+48)/96)),bounds);
        if(count==0)return false;
        var color=Color.FromArgb(rgb|unchecked((int)0xff000000));
        byte alpha=(byte)((255*(100-transparency)+50)/100);
        IntPtr below=target;
        for(int i=count;i<4;i++)if(strips[i]!=null && strips[i].Visible)strips[i].Hide();
        for(int i=0;i<count;i++){
            var strip=strips[i] ?? (strips[i]=new Strip());
            if(strip.BackColor!=color)strip.BackColor=color;
            if(strip.Bounds!=bounds[i])strip.Bounds=bounds[i];
            var handle=strip.Handle;
            if(strip.Alpha!=alpha){
                if(!SetLayeredWindowAttributes(handle,0,alpha,2))return false;
                strip.Alpha=alpha;
            }
            if(!strip.Visible)strip.Show();
            // Keep ordinary windows above the target above the tint too.
            var prev=GetWindow(below,3);
            if(prev!=handle){
                if(prev!=IntPtr.Zero && (GetWindowLong(prev,-20)&8)!=0)prev=IntPtr.Zero;
                if(!SetWindowPos(handle,prev,0,0,0,0,0x213))return false;
            }
            below=handle;
        }
        Visible=true;
        return true;
    }
    public void Hide(){
        foreach(var strip in strips)if(strip!=null && strip.Visible)strip.Hide();
        Visible=false;
    }
    public void Dispose(){
        Hide();
        foreach(var strip in strips)if(strip!=null)strip.Dispose();
    }
}
