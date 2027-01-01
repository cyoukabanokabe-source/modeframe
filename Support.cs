using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;

enum Fault { ReadSettings, BackupUsed, SaveSettings, ReadStartup, ChangeStartup, DetectMode, Paint, Restore, Browser, Clipboard }

sealed class DiagnosticLog {
    readonly string file;
    readonly Dictionary<Fault,long> last=new Dictionary<Fault,long>();
    const int Limit=20;
    const string Stamp="yyyy-MM-dd HH:mm";
    static readonly CultureInfo Inv=CultureInfo.InvariantCulture;
    static readonly Regex Line=new Regex(@"\A([0-9]{4}-[0-9]{2}-[0-9]{2} [0-9]{2}:[0-9]{2})Z ([0-9]{1,5}\.[0-9]{1,5}\.[0-9]{1,5}) ([A-Za-z]{1,20})\z");
    bool writeFailed;
    internal DiagnosticLog(string settingsPath) {
        file=Path.Combine(Path.GetDirectoryName(settingsPath),"diagnostics.log");
    }
    internal static string Version {get{return typeof(ModeFrame).Assembly.GetName().Version.ToString(3);}}
    string[] Read(){
        string[] lines;
        try{lines=LocalFiles.ReadLines(file,2048);}
        catch(FileNotFoundException){return new string[0];}
        catch(DirectoryNotFoundException){return new string[0];}
        if(lines.Length>Limit)throw new InvalidDataException();
        foreach(var s in lines){
            var m=Line.Match(s);
            DateTime time;
            if(!m.Success || !DateTime.TryParseExact(m.Groups[1].Value,Stamp,Inv,DateTimeStyles.None,out time)
                || !Enum.IsDefined(typeof(Fault),m.Groups[3].Value))throw new InvalidDataException();
        }
        return lines;
    }
    internal void Record(Fault code){
        lock(last){
            if(!Enum.IsDefined(typeof(Fault),code))return;
            long now=Stopwatch.GetTimestamp(), prior;
            if(last.TryGetValue(code,out prior) && now-prior<Stopwatch.Frequency*300L)return;
            last[code]=now;
            try{
                if(!Path.IsPathRooted(file)||file.StartsWith(@"\\",StringComparison.Ordinal))throw new IOException();
                Directory.CreateDirectory(Path.GetDirectoryName(file));
                LocalFiles.CheckPath(file);
                var items=Read().ToList();
                items.Add(DateTime.UtcNow.ToString(Stamp,Inv)+"Z "+Version+" "+code);
                Store(items.Skip(Math.Max(0,items.Count-Limit)));
                writeFailed=false;
            }catch(Exception){writeFailed=true;}
        }
    }
    void Store(IEnumerable<string> items){
        string stage=file+"."+Guid.NewGuid().ToString("N")+".tmp";
        bool made=false;
        try{
            using(var stream=new FileStream(stage,FileMode.CreateNew,FileAccess.Write,FileShare.None)){
                made=true;
                var bytes=Encoding.ASCII.GetBytes(string.Join("\r\n",items));
                stream.Write(bytes,0,bytes.Length);
            }
            LocalFiles.CheckPath(file);
            if(File.Exists(file))File.Replace(stage,file,null);
            else File.Move(stage,file);
            made=false;
        }finally{if(made)File.Delete(stage);}
    }
    internal string Preview(){
        lock(last){
            if(writeFailed)throw new IOException();
            var rows=Read();
            return "ChatGPT・Codex色分け "+Version+" | UTC | "+rows.Length.ToString(Inv)+"\r\n"+
                string.Join("\r\n",rows.Reverse());
        }
    }
}

sealed partial class ModeFrame {
    DiagnosticLog diagnostics;
    void Note(Fault code){if(diagnostics!=null)diagnostics.Record(code);}
    const string ProductPage="https://ashide-lab.booth.pm/items/9592230";
    const string IssuesPage="https://github.com/cyoukabanokabe-source/modeframe/issues/new";
    static readonly string ContactPage=ProductPage+"#:~:text="+Uri.EscapeDataString("ショップへのお問い合わせ");
    const string SupportPage=ProductPage+"#variations";
    internal static void ShareReport(string preview,Action<string> copy,Action<string> open){
        copy(preview);
        open(ContactPage);
    }
    void Browse(Form f,string url){
        try{Process.Start(new ProcessStartInfo(url){UseShellExecute=true});}
        catch(Exception){Note(Fault.Browser);MessageBox.Show(f,t[30],t[21]);}
    }
    Form HelpForm(){
        var f=new Form{Text=t[21],Font=dialog.Font,BackColor=dialog.BackColor,ForeColor=dialog.ForeColor,
            AutoScaleMode=AutoScaleMode.None,FormBorderStyle=FormBorderStyle.FixedDialog,
            MaximizeBox=false,MinimizeBox=false,ShowInTaskbar=false,StartPosition=FormStartPosition.CenterScreen,
            Icon=dialog.Icon,ClientSize=new Size(Px(500),Px(434))};
        Action<Control,int,int,int,int,string> put=(c,x,y,w,h,label)=>{
            c.SetBounds(Px(x),Px(y),Px(w),Px(h));
            c.Text=label;c.AccessibleName=label;f.Controls.Add(c);
        };
        Func<int,int,int,int,Button> button=(i,x,y,w)=>{
            var b=new Button{FlatStyle=FlatStyle.Flat};
            b.FlatAppearance.BorderColor=Color.FromArgb(140,150,165);
            put(b,x,y,w,35,t[i]);return b;
        };
        button(22,20,16,145).Click+=delegate{Browse(f,ContactPage);};
        button(23,174,16,152).Click+=delegate{Browse(f,IssuesPage);};
        button(24,335,16,145).Click+=delegate{Browse(f,SupportPage);};
        put(new Label(),20,60,460,52,t[25]);
        put(new Label(),20,115,460,24,t[26]);
        string report=null;
        try{report=diagnostics.Preview();}catch(Exception){}
        var view=new TextBox{Multiline=true,ReadOnly=true,WordWrap=false,ScrollBars=ScrollBars.Both,
            BackColor=f.BackColor,ForeColor=f.ForeColor};
        put(view,20,144,460,146,report??t[29]);view.AccessibleName=t[26];
        var hint=new Label();put(hint,20,302,460,70,t[27]);
        var send=button(28,20,380,317);send.Enabled=report!=null;
        send.Click+=delegate{
            try{
                ShareReport(report,Clipboard.SetText,url=>{
                    hint.Text=t[33];hint.AccessibleName=t[33];Browse(f,url);
                });
            }catch(Exception){Note(Fault.Clipboard);MessageBox.Show(f,t[31],t[21]);}
        };
        var close=button(32,348,380,132);close.DialogResult=DialogResult.Cancel;
        f.CancelButton=close;
        return f;
    }
    Form help;
    void ShowHelp(){
        if(help!=null){help.Activate();return;}
        using(var f=HelpForm()){
            help=f;
            try{if(dialog.Visible)f.ShowDialog(dialog);else f.ShowDialog();}
            finally{help=null;}
        }
    }
}
