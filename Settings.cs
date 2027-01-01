using System;
using System.Drawing;
using System.Windows.Forms;
using Microsoft.Win32;

sealed partial class ModeFrame {
    readonly Form dialog=new Form();
    readonly Timer saveDelay=new Timer{ Interval=400 };
    readonly Button[] colors=new Button[4];
    Label status;
    readonly CheckBox[] tint=new CheckBox[4];
    readonly ComboBox[] styles=new ComboBox[4];
    readonly NumericUpDown[] widths=new NumericUpDown[4],transparency=new NumericUpDown[4];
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
        key=LocalFiles.ColorSlot(key);
        return settings[2+key]==0?t[2]:"#"+settings[key].ToString("X6");
    }
    void PickColor(int key){
        key=LocalFiles.ColorSlot(key);
        using(var d=new ColorDialog{Color=Color.FromArgb(settings[key]|unchecked((int)0xff000000)),FullOpen=true}){
            if((dialog.Visible?d.ShowDialog(dialog):d.ShowDialog())==DialogResult.OK){
                settings[key]=d.Color.ToArgb()&0xffffff;
                Save();
            }
        }
    }
    void ResetColors(){
        int hidden=settings[4];
        settings=(int[])defaults.Clone();
        settings[4]=hidden;
        Save();
    }
    NumericUpDown Number(int row,int slot,int x,int y,int min,int max,string label){
        var n=Place(new NumericUpDown{Minimum=min,Maximum=max,Value=min},x,y,96,30,min.ToString());
        n.AccessibleName=pairNames[row]+" "+label;
        n.ValueChanged+=delegate{if(!syncing){settings[slot]=(int)n.Value;ScheduleSave();}};
        return n;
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
        dialog.ClientSize=new Size(Px(688),Px(500));
        Caption(t[15],24,10,300,true);
        status=Caption(t[6],324,10,340,true);
        status.TextAlign=ContentAlignment.MiddleRight;
        int[] columns={24,168,280,446,568};
        for(int i=0;i<5;i++)Caption(t[34+i],columns[i],44,i==4?100:columns[i+1]-columns[i]);
        for(int i=0;i<4;i++){
            int key=i,slot=LocalFiles.ColorSlot(i)+2,s=LocalFiles.StyleSlot(i),y=75+44*i;
            tint[i]=Place(new CheckBox(),24,y+4,142,28,pairNames[i]);
            tint[i].CheckedChanged+=delegate{if(!syncing){settings[slot]=tint[key].Checked?1:0;Save();}};
            colors[i]=ActionButton(pairNames[i],168,y,100,delegate{PickColor(key);});
            styles[i]=Place(new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList},280,y+4,154,30,"");
            styles[i].AccessibleName=pairNames[i]+" "+t[36];
            for(int k=0;k<=LocalFiles.LastStyle;k++)styles[i].Items.Add(t[39+k]);
            styles[i].SelectedIndexChanged+=delegate{
                if(!syncing && styles[key].SelectedIndex>=0){settings[s]=styles[key].SelectedIndex;Save();}
            };
            widths[i]=Number(i,s+1,446,y+4,1,LocalFiles.MaxWidth,t[37]);
            transparency[i]=Number(i,s+2,568,y+4,0,LocalFiles.MaxTransparency,t[38]);
        }
        Caption(t[46],24,248,640);
        Caption(t[7],24,282,640,true);
        autoStart=Place(new CheckBox(),24,312,640,28,t[11]);
        autoStart.CheckedChanged+=delegate{ChangeStartup();};
        startHidden=Place(new CheckBox(),24,342,640,28,t[12]);
        startHidden.CheckedChanged+=delegate{if(!syncing){settings[4]=startHidden.Checked?1:0;Save();}};
        Caption(t[16],24,372,640);
        ActionButton(t[4],24,407,198,ResetColors);
        pauseButton=ActionButton(t[3],234,407,186,delegate{paused=!paused;RefreshControls();Render();});
        ActionButton(t[13],432,407,232,delegate{dialog.WindowState=FormWindowState.Minimized;});
        ActionButton(t[5],510,452,154,delegate{ExitThread();});
        ActionButton(t[47]+"  v"+DiagnosticLog.Version,24,452,198,ShowUpdates);
        ActionButton(t[21],234,452,264,ShowHelp);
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
            for(int i=0;i<4;i++){
                int slot=LocalFiles.ColorSlot(i),s=LocalFiles.StyleSlot(i);
                var c=Color.FromArgb(settings[slot]|unchecked((int)0xff000000));
                bool enabled=settings[2+slot]==1;
                styles[i].SelectedIndex=settings[s];
                styles[i].Enabled=enabled;
                widths[i].Value=settings[s+1];
                transparency[i].Value=settings[s+2];
                widths[i].Enabled=transparency[i].Enabled=enabled && settings[s]!=0;
                tint[i].Checked=enabled;
                colors[i].Text=ColorLabel(i);
                colors[i].AccessibleName=pairNames[i]+" "+colors[i].Text;
                colors[i].Enabled=enabled;
                colors[i].BackColor=enabled?c:dialog.BackColor;
                colors[i].ForeColor=enabled?((c.R*299+c.G*587+c.B*114)>127000?Color.Black:Color.White):dialog.ForeColor;
            }
            pauseButton.Text=paused?t[17]:t[3];
            pauseButton.AccessibleName=pauseButton.Text;
        }finally{syncing=false;}
    }
}
