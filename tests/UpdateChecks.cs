using System;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Windows.Forms;

static class UpdateChecks {
    static int passed;
    static void Check(bool ok,string name){
        if(!ok)throw new Exception(name);
        Console.WriteLine("PASS "+name);
        passed++;
    }
    static void Reject(Action a,string name){
        try{a();}catch(InvalidDataException){Check(true,name);return;}
        throw new Exception(name);
    }
    static byte[] Sign(string text,RSACryptoServiceProvider key){
        return Encoding.UTF8.GetBytes(text+"\n"+Convert.ToBase64String(key.SignData(Encoding.UTF8.GetBytes(text),"SHA256")));
    }
    [STAThread] static int Main(string[] args){
        if(args.Length>0 && args[0]=="--apply")return Updates.Worker(args);
        string root=Path.GetDirectoryName(Application.ExecutablePath);
        Directory.SetCurrentDirectory(root);
        var original=File.ReadAllBytes("ModeFrame.exe");
        var exe=File.ReadAllBytes("fixture.exe");
        string zip="ModeFrame-0.9.1-windows.zip";
        using(var f=File.Create(zip))
        using(var a=new ZipArchive(f,ZipArchiveMode.Create)){
            using(var s=a.CreateEntry("ModeFrame.exe").Open())s.Write(exe,0,exe.Length);
            using(var s=a.CreateEntry("../ignored").Open())s.WriteByte(0);
        }
        var data=File.ReadAllBytes(zip);
        var line="ModeFrame-1|win-x64|dev|0.9.1|"+Updates.Digest(data)+"|"+Updates.Digest(exe);
        using(var key=new RSACryptoServiceProvider(2048)){
            key.PersistKeyInCsp=false;
            Updates.PublicKey=key.ToXmlString(false);
            byte[] signed=Sign(line,key);
            var pkg=new Updates.Package(signed,"0.9.1","dev","0.9.0");
            Check(pkg.Extract(data).SequenceEqual(exe) && !File.Exists("../ignored"),"exact EXE entry only");
            Reject(()=>new Updates.Package(signed,"0.9.1","public","0.9.0"),"channel mismatch");
            Reject(()=>new Updates.Package(signed,"0.9.1","dev","0.9.1"),"replay");
            Reject(()=>new Updates.Package(signed,"0.9.1","dev","0.9.2"),"downgrade");
            Reject(()=>new Updates.Package(signed,"0.9.2","dev","0.9.0"),"tag mismatch");
            Reject(()=>new Updates.Package(Sign(line.Replace("win-x64","win-arm"),key),"0.9.1","dev","0.9.0"),"platform mismatch");
            Reject(()=>new Updates.Package(Sign(line.Replace("ModeFrame-1","Other"),key),"0.9.1","dev","0.9.0"),"other product");
            var bad=(byte[])signed.Clone();bad[0]^=1;
            Reject(()=>new Updates.Package(bad,"0.9.1","dev","0.9.0"),"modified manifest");
            using(var other=new RSACryptoServiceProvider(2048)){
                other.PersistKeyInCsp=false;
                Reject(()=>new Updates.Package(Sign(line,other),"0.9.1","dev","0.9.0"),"wrong publisher");
            }
            Reject(()=>pkg.Extract(data.Take(data.Length-1).ToArray()),"interrupted download");
            Reject(()=>Updates.ReadBounded(new MemoryStream(data),10),"oversize blocked");
            Reject(()=>new Updates.Package(Sign(line.Substring(0,line.Length-64)+new string('0',64),key),
                "0.9.1","dev","0.9.0").Extract(data),"EXE hash mismatch");
            string json="[{\"tag_name\":\"v0.9.1-beta\",\"draft\":false,\"assets\":[{\"name\":\"ModeFrame-update.txt\"},{\"name\":\""+zip+"\"}]}]";
            Check(Updates.FindVersion(Encoding.UTF8.GetBytes(json),"0.9.0")=="0.9.1","public beta discovery");
            Check(Updates.FindVersion(Encoding.UTF8.GetBytes(json.Replace("false","true")),"0.9.0")==null,"no drafts");
            Check(Updates.Preference()==1,"exit policy default");
            for(int i=0;i<4;i++){Updates.SetPreference(i);Check(Updates.Preference()==i,"policy "+i);}
            File.WriteAllText("ModeFrame.dev","");
            Directory.CreateDirectory("updates");
            File.WriteAllBytes("updates/ModeFrame-update.txt",signed);
            File.WriteAllBytes("updates/"+zip,data);
            var token=CancellationToken.None;
            Check(Updates.Latest(token)=="0.9.1","local channel discovery");
            Updates.Prepare("0.9.1",token);
            string next=Path.GetFullPath(".ModeFrame-update/next.exe");
            Check(Updates.Smoke(next),"candidate starts");
            var target=Path.GetFullPath("rollback.exe");
            File.WriteAllBytes(target,original);
            Reject(()=>Updates.Replace(pkg,next,target,p=>false),"failed post-install check");
            Check(File.ReadAllBytes(target).SequenceEqual(original),"automatic rollback");
            Updates.Prepare("0.9.1",token);
            File.AppendAllText(next,"tampered");
            Reject(()=>Updates.Replace(pkg,next,target,p=>true),"staged tampering");
            Check(File.ReadAllBytes(target).SequenceEqual(original),"original preserved");
            Updates.Prepare("0.9.1",token);
            File.WriteAllText("fixture-key.txt",Updates.PublicKey);
            Check(File.ReadAllBytes("ModeFrame.exe").SequenceEqual(original),"not replaced before exit");
            Console.WriteLine("Total: "+passed);
            Updates.Apply("0.9.1",false);
        }
        return 0;
    }
}
