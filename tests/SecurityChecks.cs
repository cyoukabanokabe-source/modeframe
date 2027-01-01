// COLOR-007: linked only with the isolated test executable.
using System;
using System.IO;
using System.Linq;
using System.Windows.Forms;

static class SecurityChecks {
    public static bool Interrupt;
    [STAThread] static int Main(string[] args){
        Guid id;
        if(args.Length==1 && Guid.TryParseExact(args[0],"N",out id)){
            string folder=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"case-"+id.ToString("N"));
            Interrupt=true;
            LocalFiles.Store(Path.Combine(folder,"caption.txt"),new[]{0,1,0,1,1});
            return 2;
        }
        try { ModeFrame.CheckSafety(); return 0; }
        catch(Exception e){ Console.Error.WriteLine(e.Message); return 1; }
    }
}
static class TestPrompt {
    public static int Count;
    public static void Show(params object[] args){ Count++; }
}
sealed class TestHive : IDisposable {
    public static readonly TestHive CurrentUser=new TestHive();
    public object value;
    public int Changes;
    public TestHive OpenSubKey(string key){return this;}
    public TestHive CreateSubKey(string key){return this;}
    public object GetValue(string key,object fallback,Microsoft.Win32.RegistryValueOptions options){return value;}
    public void SetValue(string key,string data,Microsoft.Win32.RegistryValueKind kind){Changes++;value=data;}
    public void DeleteValue(string key){Changes++;value=null;}
    public void Dispose(){}
}
sealed partial class ModeFrame {
    ModeFrame(string testPath){
        path=testPath;
        settings=(int[])defaults.Clone();
        BuildSettings();
    }
    static int passed;
    static void Verify(bool ok,string name){
        if(!ok)throw new Exception("FAIL "+name);
        Console.WriteLine("PASS "+name);
        passed++;
    }
    void Invalid(string name,params string[] lines){
        File.WriteAllLines(path,lines);
        int before=TestPrompt.Count;
        LoadOptions();
        Verify(TestPrompt.Count==before+1 && settings.SequenceEqual(defaults) &&
            File.ReadAllLines(path).SequenceEqual(lines), name);
    }
    public static void CheckSafety(){
        string dir=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"case-"+Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        using(var app=new ModeFrame(Path.Combine(dir,"caption.txt"))){
            app.LoadOptions();
            Verify(app.settings.SequenceEqual(app.defaults),"missing file");
            Verify(app.settings.SequenceEqual(LocalFiles.Expand(new[]{0x00ae73,0xf27a16,1,1,0})),"both modes tinted on first launch");
            app.Invalid("empty");
            app.Invalid("truncated","1","2");
            app.Invalid("extra data","1","2","1","0","1","unrelated");
            app.Invalid("invalid RGB","-1","2","1","0","0");
            app.Invalid("RGB out of range","16777216","2","1","0","0");
            app.Invalid("integer overflow","999999999999999","0","1","0","0");
            app.Invalid("invalid flag","0","1","2","0","0");
            app.Invalid("non numeric","sample-text","2","1","0","1");
            app.Invalid("long line",new string('x',8192),"0","1","0","0");
            app.settings=new[]{0,16777215,1,0,1};
            app.Persist();
            app.LoadOptions();
            Verify(app.settings.SequenceEqual(LocalFiles.Expand(new[]{0,16777215,1,0,1})) &&
                Directory.GetFiles(dir).Length==1,"numeric round trip");
            Verify(Parse("モード切り替え、現在のモード: Codex")==0 &&
                Parse("モード切り替え、現在のモード: ChatGPT")==1,"exact mode labels");
            Verify(Parse("Codex")==-1 && Parse("モード切り替え、現在のモード: Codex extra")==-1 &&
                Parse("")==-1,"unknown mode ignored");
            Verify(!VisibleWindow(IntPtr.Zero),"missing window ignored");
            var hive=TestHive.CurrentUser;
            string expected="\""+Application.ExecutablePath+"\" --login";
            Verify(LoginCommand==expected && OurCommand(expected) && !OurCommand(expected+" extra") &&
                !OurCommand(null),"quoted executable and exact arguments");
            app.RefreshControls();
            Verify(hive.Changes==0 && !app.autoStart.Checked,"passive settings read");
            app.autoStart.Checked=true;
            Verify(hive.Changes==1 && OurCommand(hive.value),"enable in memory");
            app.autoStart.Checked=false;
            Verify(hive.Changes==2 && hive.value==null,"disable in memory");
            hive.value="different owner";
            int n=TestPrompt.Count;
            app.autoStart.Checked=true;
            Verify(TestPrompt.Count==n+1 && hive.Changes==2 && (string)hive.value=="different owner" &&
                !app.autoStart.Enabled,"preserve conflicting registration");
            Verify(Directory.GetFiles(dir).Length==1,"no extra log files");
            Verify(SafeStartup(Application.ExecutablePath) && !SafeStartup(new string('a',251)) &&
                !SafeStartup(@"\\server\test\ModeFrame.exe") && !SafeStartup("x%var%") &&
                !SafeStartup("file\"name"),"reject unsuitable startup paths");
            hive.value=expected;
            app.RefreshControls();
            Verify(app.autoStart.Checked && hive.Changes==2,"existing entry read only");
            hive.value="other registration";
            app.autoStart.Checked=false;
            Verify(hive.Changes==2 && (string)hive.value=="other registration","preserve replaced entry during disable");
            Verify(!Target.Trusted(System.Diagnostics.Process.GetCurrentProcess().Id),"non-package process rejected");
            string folder=Path.Combine(dir,"Package");
            string chat=Path.Combine(folder,"app","ChatGPT.exe");
            Verify(Target.Match(Target.Family,folder,chat) && !Target.Match("Different",folder,chat)
                   && !Target.Match(Target.Family,folder,Path.Combine(dir,"ChatGPT.exe")),"package identity and full path");
            var desktop=Path.Combine(folder,"app","claude.exe");
            Verify(Target.Match(Target.ClaudeFamily,folder,desktop,true) &&
                !Target.Match(Target.ClaudeFamily,folder,desktop) &&
                !Target.Match(Target.Family,folder,chat,true) &&
                !Target.Match(Target.ClaudeFamily,folder,Path.Combine(folder,"claude-code","claude.exe"),true) &&
                !Target.Match(Target.ClaudeFamily,folder,chat,true),"only packaged Claude desktop executable");
            Verify(ClaudeMode(false,true)==0 && ClaudeMode(true,false)==1 &&
                ClaudeMode(true,true)==-1 && ClaudeMode(false,false)==-1,"exclusive Claude mode selection");
            app.Invalid("over size limit",new string('1',LocalFiles.ConfigLimit+1));
            int[] first={12,34,1,0,1}, second={0,1,0,1,0};
            LocalFiles.Store(app.path,first);
            string backup=app.path+".bak";
            Verify(!File.Exists(backup),"do not back up rejected file");
            LocalFiles.Store(app.path,second);
            Verify(LocalFiles.ReadOptions(backup,false,first).SequenceEqual(first) &&
                   LocalFiles.ReadOptions(app.path,false,first).SequenceEqual(second),"replace and rotate valid backup");
            var start=new System.Diagnostics.ProcessStartInfo(Application.ExecutablePath,Path.GetFileName(dir).Substring(5));
            start.UseShellExecute=false;
            start.CreateNoWindow=true;
            using(var child=System.Diagnostics.Process.Start(start)){
                Verify(child.WaitForExit(10000) && child.ExitCode==73,"simulated exit after flush before replace");
            }
            var tmp=Directory.GetFiles(dir,"caption-*.tmp").Single();
            app.LoadOptions();
            Verify(app.settings.SequenceEqual(LocalFiles.Expand(second)) && LocalFiles.ReadOptions(backup,false,first).SequenceEqual(first),
                "ignore incomplete transaction after exit");
            File.Delete(tmp);
            bool failed=false;
            using(var locked=new FileStream(app.path,FileMode.Open,FileAccess.Read,FileShare.Read)){
                try{LocalFiles.Store(app.path,first);}catch(IOException){failed=true;}
            }
            Verify(failed && Directory.GetFiles(dir).Length==2 &&
                LocalFiles.ReadOptions(app.path,false,first).SequenceEqual(second),"failed replace keeps original and cleans staging");
            File.WriteAllText(app.path,"incomplete");
            app.LoadOptions();
            Verify(app.settings.SequenceEqual(LocalFiles.Expand(first)),"recover damaged primary");
            LocalFiles.Store(app.path,second);
            Verify(LocalFiles.ReadOptions(backup,false,first).SequenceEqual(first),"preserve last valid backup");
            File.Delete(app.path);
            app.LoadOptions();
            Verify(app.settings.SequenceEqual(LocalFiles.Expand(first)),"recover missing primary");
            File.Delete(backup);
            string legacy=Path.Combine(dir,"colors.txt");
            File.WriteAllLines(legacy,new[]{"15890966","44659","6","3","35","22","1","1"});
            app.LoadOptions();
            Verify(app.settings.SequenceEqual(app.defaults),"legacy defaults");
            File.Delete(legacy);
            app.settings=new[]{1,2,0,0,1};
            app.ResetColors();
            Verify(app.settings.SequenceEqual(LocalFiles.Expand(new[]{0x00ae73,0xf27a16,1,1,1})) &&
                   app.tint[0].Checked && app.tint[1].Checked && app.colors[1].Enabled,
                   "reset restores both tints and preserves tray preference");
            app.Persist();
            app.LoadOptions();
            Verify(app.settings.SequenceEqual(LocalFiles.Expand(new[]{0x00ae73,0xf27a16,1,1,1})),"reset survives reload");
            File.Delete(app.path);
            app.styles[2].SelectedIndex=2;
            app.widths[2].Value=160;
            app.transparency[2].Value=95;
            app.settings[5]=0xabcdef;
            app.tint[3].Checked=false;
            app.Persist();
            app.LoadOptions();
            Verify(app.settings[5]==0xabcdef && app.settings[0]==0x00ae73 && app.settings[3]==1 &&
                app.settings[8]==0 && app.settings[9]==0 && app.settings[15]==2 && app.settings[16]==160 &&
                app.settings[17]==95 && !app.widths[0].Enabled && app.widths[2].Enabled,"independent styles and colors saved");
            var original=File.ReadAllLines(app.path);
            app.Invalid("truncated new settings",original.Take(5).ToArray());
            foreach(var index in new[]{16,17,18}){
                var invalid=(string[])original.Clone();
                invalid[index]="200";
                app.Invalid("out of range field "+index,invalid);
            }
            File.Delete(app.path);
            var lang=Directory.CreateDirectory(Path.Combine(dir,"lang"));
            var langfile=Path.Combine(lang.FullName,"fr-FR.txt");
            File.WriteAllLines(langfile,new[]{"Fenêtre","{1}",""});
            var text=Labels.Get(new System.Globalization.CultureInfo("fr-FR"),dir);
            Verify(text[0]=="Fenêtre" && text[1]=="Color {0}" && text[2]=="No tint","custom translation and placeholder fallback");
            File.Delete(langfile);
            lang.Delete(false);
            var log=Path.Combine(dir,"diagnostics.log");
            app.diagnostics=new DiagnosticLog(app.path);
            Verify(app.diagnostics.Preview().EndsWith(" | 0\r\n") && !File.Exists(log),"empty preview without file creation");
            app.Note(Fault.Paint);app.Note(Fault.Paint);
            var report=app.diagnostics.Preview();
            Verify(File.ReadAllLines(log).Length==1 && report.EndsWith(" Paint"),"coalesce repeated fault");
            string copied=null,opened=null;
            ShareReport(report,s=>copied=s,s=>opened=s);
            Verify(copied==report && opened==ContactPage && opened.StartsWith("https://ashide-lab.booth.pm/items/9592230#") &&
                !opened.Contains("Paint") && !opened.Contains("?"),"preview copied with fixed private contact destination");
            opened=null;
            try{ShareReport(report,s=>{throw new IOException();},s=>opened=s);}catch(IOException){}
            Verify(opened==null,"copy failure stops browser");
            for(int i=0;i<21;i++)new DiagnosticLog(app.path).Record(Fault.Browser);
            Verify(File.ReadAllLines(log).Length==20 && !app.diagnostics.Preview().Contains("Paint"),"latest 20 only");
            foreach(var bad in new[]{"2026-12-31 12:00Z 0.6.0 Paint\nsecret=dummy","2026-12-31 12:00Z 0.6.0 Unknown",new string('x',2049)}){
                File.WriteAllText(log,bad);
                bool blocked=false;
                try{app.diagnostics.Preview();}catch(InvalidDataException){blocked=true;}
                Verify(blocked,"invalid diagnostic data rejected");
            }
            app.Note(Fault.Browser);
            Verify(File.ReadAllText(log).Length==2049,"preserve malformed log");
            File.Delete(log);

            Directory.Delete(dir,false);
        }
        Console.WriteLine("Total: "+passed);
    }
}
