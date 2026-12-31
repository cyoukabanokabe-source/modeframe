using System;
using System.Drawing;
using System.Windows.Forms;
using Microsoft.Win32;

sealed partial class ModeFrame {
    readonly Form dialog=new Form();
    readonly Timer saveDelay=new Timer{ Interval=400 };
    readonly Button[] colors=new Button[2];
    Label status;
    readonly CheckBox[] tint=new CheckBox[2];
    CheckBox autoStart,startHidden;
    Button pauseButton;
    bool syncing;
    Rectangle normalBounds;
    float scale;
    int Px(int n){return (int)Math.Round(n*scale);}
    T Place<T>(T c,int x,int y,int w,int h,string text) where T:Control{
        c.SetBounds(Px(x),Px(y),Px(w),Px(h));
        c.Text=text;
        c.AccessibleName=text;
        dialog.Controls.Add(c);
        return c;
    }
    Label Caption(string text,int x,int y,int w,bool heading=false){
        var l=Place(new Label{TextAlign=ContentAlignment.MiddleLeft},x,y,w,28,text);
        if(heading)l.Font=new Font(dialog.Font.FontFamily,11,FontStyle.Bold);
        return l;
    }
    Button ActionButton(string text,int x,int y,int width,Action action){
        var b=Place(new Button{FlatStyle=FlatStyle.Flat},x,y,width,36,text);
        b.FlatAppearance.BorderColor=Color.FromArgb(140,150,165);
        b.Click+=delegate{action();};
        return b;
    }
    void Theme(){
        bool dark=false;
        try{dark=Convert.ToInt32(Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize","AppsUseLightTheme",1))==0;}catch(Exception){}
        dialog.BackColor=SystemInformation.HighContrast?SystemColors.Window:dark?Color.FromArgb(28,32,40):Color.FromArgb(246,248,251);
        dialog.ForeColor=SystemInformation.HighContrast?SystemColors.WindowText:dark?Color.WhiteSmoke:Color.FromArgb(25,39,57);
    }
    const string RunKey=@"Software\Microsoft\Windows\CurrentVersion\Run";
    const string RunName="ModeFrame";
    static string LoginCommand {get{return "\""+Application.ExecutablePath+"\" --login";}}
    static bool OurCommand(object command){
        return string.Equals(command as string,LoginCommand,StringComparison.OrdinalIgnoreCase);
    }
    static bool SafeStartup(string exe){
        if(string.IsNullOrEmpty(exe) || exe.IndexOfAny(new[]{'"','\r','\n','%'})>=0 ||
           exe.Length+10>260 || exe.StartsWith(@"\\",StringComparison.Ordinal))return false;
        try{return new System.IO.DriveInfo(System.IO.Path.GetPathRoot(exe)).DriveType==System.IO.DriveType.Fixed;}
        catch(Exception){return false;}
    }
    void ReadStartup(){
        try{
            using(var key=Registry.CurrentUser.OpenSubKey(RunKey)){
                object value=key==null?null:key.GetValue(RunName,null,RegistryValueOptions.DoNotExpandEnvironmentNames);
                autoStart.Checked=OurCommand(value);
                autoStart.Enabled=autoStart.Checked || (value==null && SafeStartup(Application.ExecutablePath));
            }
        }catch(Exception){Note(Fault.ReadStartup);autoStart.Enabled=false;}
        autoStart.Text=autoStart.Enabled?t[11]:t[19];
    }
    void ChangeStartup(){
        if(syncing)return;
        try{
            using(var key=Registry.CurrentUser.CreateSubKey(RunKey)){
                object prior=key.GetValue(RunName,null,RegistryValueOptions.DoNotExpandEnvironmentNames);
                if(prior!=null && !OurCommand(prior))throw new InvalidOperationException();
                if(autoStart.Checked && !SafeStartup(Application.ExecutablePath))throw new InvalidOperationException();
                if(autoStart.Checked)key.SetValue(RunName,LoginCommand,RegistryValueKind.String);
                else if(prior!=null)key.DeleteValue(RunName);
                if(OurCommand(key.GetValue(RunName,null,RegistryValueOptions.DoNotExpandEnvironmentNames))!=autoStart.Checked)throw new InvalidOperationException();
            }
        }catch(Exception){Note(Fault.ChangeStartup);RefreshControls();MessageBox.Show(dialog,t[14],t[0]);}
    }
    string ColorLabel(int key){
        return settings[2+key]==0?t[2]:"#"+settings[key].ToString("X6");
    }
    void PickColor(int key){
        using(var d=new ColorDialog{Color=Color.FromArgb(settings[key]|unchecked((int)0xff000000)),FullOpen=true}){
            if((dialog.Visible?d.ShowDialog(dialog):d.ShowDialog())==DialogResult.OK){
                settings[key]=d.Color.ToArgb()&0xffffff;
                Save();
            }
        }
    }
    void ResetColors(){
        Array.Copy(defaults,settings,4);
        Save();
    }
    void BuildSettings(){
        dialog.SuspendLayout();
        dialog.Text=t[0]+"  |  "+t[9];
        dialog.Icon=icon.Icon;
        dialog.StartPosition=FormStartPosition.CenterScreen;
        dialog.FormBorderStyle=FormBorderStyle.FixedSingle;
        dialog.MaximizeBox=false;
        using(var g=Graphics.FromHwnd(IntPtr.Zero))scale=g.DpiX/96f;
        dialog.AutoScaleMode=AutoScaleMode.None;
        dialog.Font=new Font(Labels.FontName,10);
        dialog.ClientSize=new Size(Px(500),Px(390));
        Caption(t[15],24,16,280,true);
        status=Caption(t[6],312,16,164,true);
        status.TextAlign=ContentAlignment.MiddleRight;
        for(int i=0;i<2;i++){
            int key=i;
            tint[i]=Place(new CheckBox(),24+232*i,50,220,28,string.Format(t[1],names[i]));
            tint[i].CheckedChanged+=delegate{if(!syncing){settings[2+key]=tint[key].Checked?1:0;Save();}};
            colors[i]=ActionButton(names[i],24+232*i,84,220,delegate{PickColor(key);});
        }
        Caption(t[7],24,142,452,true);
        autoStart=Place(new CheckBox(),24,177,452,28,t[11]);
        autoStart.CheckedChanged+=delegate{ChangeStartup();};
        startHidden=Place(new CheckBox(),24,209,452,28,t[12]);
        startHidden.CheckedChanged+=delegate{if(!syncing){settings[4]=startHidden.Checked?1:0;Save();}};
        Caption(t[16],24,248,452);
        ActionButton(t[4],24,288,160,ResetColors);
        pauseButton=ActionButton(t[3],193,288,120,delegate{paused=!paused;RefreshControls();Render();});
        ActionButton(t[13],322,288,154,delegate{dialog.WindowState=FormWindowState.Minimized;});
        ActionButton(t[5],356,338,120,delegate{ExitThread();});
        Caption("v"+DiagnosticLog.Version,24,341,80);
        ActionButton(t[21],112,338,232,ShowHelp);
        dialog.LocationChanged+=delegate{
            if(dialog.WindowState==FormWindowState.Normal && dialog.Left>-30000 && dialog.Width>300)
                normalBounds=dialog.Bounds;
        };
        dialog.Resize+=delegate{
            if(dialog.WindowState!=FormWindowState.Minimized)return;
            dialog.BeginInvoke((Action)delegate{
                if(dialog.WindowState!=FormWindowState.Minimized)return;
                dialog.Hide();
                dialog.WindowState=FormWindowState.Normal;
            });
        };
        dialog.FormClosing+=delegate(object sender,FormClosingEventArgs e){
            if(!done && e.CloseReason==CloseReason.UserClosing){e.Cancel=true;dialog.Hide();}
        };
        dialog.Activated+=delegate{Theme();RefreshControls();};
        Theme();
        RefreshControls();
        dialog.ResumeLayout(true);
    }
    [System.Runtime.InteropServices.DllImport("user32.dll")]
    static extern bool ShowWindow(IntPtr h,int command);
    void OpenSettings(){
        if(dialog.WindowState==FormWindowState.Minimized)dialog.WindowState=FormWindowState.Normal;
        if(!dialog.Visible)dialog.Show();
        ShowWindow(dialog.Handle,9); // Restore the native window after a tray hide.
        if(normalBounds.Width>300 && (dialog.Left<=-30000 || dialog.Width<300))
            dialog.Bounds=normalBounds;
        if(dialog.Left>-30000 && dialog.Width>300)normalBounds=dialog.Bounds;
        dialog.Activate();
    }
    void RefreshControls(){
        syncing=true;
        try{
            startHidden.Checked=settings[4]==1;
            ReadStartup();
            for(int i=0;i<2;i++){
                var c=Color.FromArgb(settings[i]|unchecked((int)0xff000000));
                bool enabled=settings[2+i]==1;
                tint[i].Checked=enabled;
                colors[i].Text=names[i]+"   "+ColorLabel(i);
                colors[i].AccessibleName=colors[i].Text;
                colors[i].Enabled=enabled;
                colors[i].BackColor=enabled?c:dialog.BackColor;
                colors[i].ForeColor=enabled?((c.R*299+c.G*587+c.B*114)>127000?Color.Black:Color.White):dialog.ForeColor;
            }
            pauseButton.Text=paused?t[17]:t[3];
            pauseButton.AccessibleName=pauseButton.Text;
        }finally{syncing=false;}
    }
}
