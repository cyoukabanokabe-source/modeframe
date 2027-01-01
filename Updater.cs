using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using System.Linq;
using System.Runtime.InteropServices;

static partial class Updates {
    const string StageName=".ModeFrame-update";
    internal const string MutexName=@"Local\ModeFrame-26B0131E";
    static readonly string Data=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"ModeFrame");
    static string SettingsFile {get{return Path.Combine(Data,"update-mode.txt");}}
    static string Journal {get{return Path.Combine(Data,"update-history.txt");}}
    static string Home {get{return Path.GetDirectoryName(Application.ExecutablePath);}}
    static string Stage {get{return Path.Combine(Home,StageName);}}
    static string Channel(string root){return File.Exists(Path.Combine(root,"ModeFrame.dev"))?"dev":"public";}
    internal static bool Developer {get{return Channel(Home)=="dev";}}
    internal static int Preference(){
        try{
            if(!File.Exists(SettingsFile))return 1;
            var s=LocalFiles.ReadLines(SettingsFile,16);
            if(s.Length==1 && s[0].Length==1 && s[0][0]>='0' && s[0][0]<='3')return s[0][0]-'0';
        }catch(Exception){}
        return 3;
    }
    static void Put(string path,byte[] bytes){
        LocalFiles.CheckPath(path);
        var tmp=path+"."+Guid.NewGuid().ToString("N");
        try{
            using(var f=new FileStream(tmp,FileMode.CreateNew,FileAccess.Write,FileShare.None)){
                f.Write(bytes,0,bytes.Length);f.Flush(true);
            }
            if(File.Exists(path))File.Replace(tmp,path,null);
            else File.Move(tmp,path);
        }finally{if(File.Exists(tmp))File.Delete(tmp);}
    }
    internal static void SetPreference(int policy){
        if(policy<0 || policy>3)throw new InvalidDataException();
        Directory.CreateDirectory(Data);
        Put(SettingsFile,Encoding.ASCII.GetBytes(policy.ToString()));
    }
    internal static string[] History(){
        try{return LocalFiles.ReadLines(Journal,8192).Where(s=>s.Length>0 && s.Length<150).Take(20).ToArray();}
        catch(Exception){return new string[0];}
    }
    internal static void Record(string version,string message){
        try{
            Directory.CreateDirectory(Data);
            string row=DateTime.Now.ToString("yyyy-MM-dd HH:mm")+"  "+version+"  "+message;
            Put(Journal,Encoding.UTF8.GetBytes(string.Join("\r\n",new[]{row}.Concat(History().Take(19)))));
        }catch(Exception){}
    }
    internal static string Latest(CancellationToken token){
        string current=DiagnosticLog.Version;
        if(Developer){
            string file=Path.Combine(Home,"updates",Manifest);
            if(!File.Exists(file))return null;
            var fields=Encoding.UTF8.GetString(Local(file,2048)).Split('|');
            if(fields.Length!=6)throw new InvalidDataException();
            return Parse(fields[3])>Parse(current)?fields[3]:null;
        }
        return FindVersion(Download(Index,1024*1024,token),current);
    }
    static byte[] Fetch(string version,string asset,int limit,CancellationToken token){
        return Developer?Local(Path.Combine(Home,"updates",asset),limit):Download(Root(version)+asset,limit,token);
    }
    internal static void Prepare(string version,CancellationToken token){
        Parse(version);
        var data=Fetch(version,Manifest,2048,token);
        var pkg=new Package(data,version,Channel(Home),DiagnosticLog.Version);
        var exe=pkg.Extract(Fetch(version,ZipName(version),Limit,token));
        token.ThrowIfCancellationRequested();
        if(!Environment.Is64BitOperatingSystem || !Environment.Is64BitProcess ||
            !string.Equals(Path.GetFileName(Application.ExecutablePath),"ModeFrame.exe",StringComparison.OrdinalIgnoreCase) ||
            new DriveInfo(Path.GetPathRoot(Home)).DriveType!=DriveType.Fixed)throw new InvalidDataException();
        LocalFiles.CheckPath(Application.ExecutablePath);
        Directory.CreateDirectory(Stage);
        string candidate=Path.Combine(Stage,"next.exe");
        Put(candidate,exe);
        pkg.Check(candidate);
        Put(Path.Combine(Stage,Manifest),data);
        Put(Path.Combine(Stage,"worker.exe"),Local(Application.ExecutablePath,Limit));
    }
    internal static void Apply(string version,bool restart){
        string worker=Path.Combine(Stage,"worker.exe");
        if(Digest(Local(worker,Limit))!=Digest(Local(Application.ExecutablePath,Limit)))throw new InvalidDataException();
        using(var p=Process.GetCurrentProcess())
        using(var launched=Process.Start(new ProcessStartInfo(worker,"--apply "+p.Id+" "+Parse(version)+(restart?" restart":"")){
            WorkingDirectory=Stage,UseShellExecute=false,CreateNoWindow=true})){
            if(launched==null)throw new IOException();
        }
    }
    internal static bool Smoke(string path){
        using(var p=Process.Start(new ProcessStartInfo(path,"--check-update"){
            WorkingDirectory=Path.GetDirectoryName(path),UseShellExecute=false,CreateNoWindow=true})){
            return p!=null && p.WaitForExit(15000) && p.ExitCode==0;
        }
    }
    internal static void Replace(Package package,string candidate,string target,Func<string,bool> verify){
        package.Check(candidate);
        string backup=Path.Combine(Path.GetDirectoryName(candidate),"previous.exe");
        LocalFiles.CheckPath(target);LocalFiles.CheckPath(backup);
        if(File.Exists(backup))File.Delete(backup);
        var oldHash=Digest(Local(target,Limit));
        try{
            File.Replace(candidate,target,backup);
            package.Check(target);
            if(!verify(target))throw new InvalidDataException();
        }catch{
            if(File.Exists(backup) && Digest(Local(backup,Limit))==oldHash){
                if(!File.Exists(target))File.Move(backup,target);
                else if(Digest(Local(target,Limit))==package.ExeHash)File.Replace(backup,target,null);
            }
            throw;
        }
    }
    internal static int Worker(string[] args){
        string root=Path.GetDirectoryName(Home);
        if((args.Length!=3 && args.Length!=4) || Path.GetFileName(Home)!=StageName ||
           Path.GetFileName(Application.ExecutablePath)!="worker.exe" || string.IsNullOrEmpty(root))return 2;
        var target=Path.Combine(root,"ModeFrame.exe");
        try{
            int pid=int.Parse(args[1]);
            try{using(var parent=Process.GetProcessById(pid))if(!parent.WaitForExit(30000))return 3;}
            catch(ArgumentException){}
            bool first;
            using(var mutex=new Mutex(true,MutexName,out first)){
                if(!first)throw new IOException();
                if(Digest(Local(target,Limit))!=Digest(Local(Application.ExecutablePath,Limit)))throw new InvalidDataException();
                var pkg=new Package(Local(Path.Combine(Home,Manifest),2048),args[2],Channel(root),DiagnosticLog.Version);
                Replace(pkg,Path.Combine(Home,"next.exe"),target,Smoke);
                Record(pkg.Version,Labels.Text[60]);
            }
        }catch(Exception){Record(DiagnosticLog.Version,Labels.Text[59]);return 4;}
        if(args.Length==4 && args[3]=="restart"){
            try{using(var p=Process.Start(new ProcessStartInfo(target,"--resume"){WorkingDirectory=root,UseShellExecute=false})){}}
            catch(Exception){return 5;}
        }
        return 0;
    }
}
