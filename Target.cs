using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32.SafeHandles;

// Windows package identity and the executable's location must both match.
static class Target {
    internal const string ClaudeFamily="Claude_pzs8sxrjxfjjc";
    internal const string Family="OpenAI.Codex_2p2nqsd0c76g0";
    [DllImport("kernel32.dll")] static extern SafeProcessHandle OpenProcess(uint access,bool inherit,int pid);
    [DllImport("kernel32.dll",CharSet=CharSet.Unicode,ExactSpelling=true)]
    static extern int GetPackageFamilyName(SafeProcessHandle p,ref int length,StringBuilder family);
    [DllImport("kernel32.dll",CharSet=CharSet.Unicode,ExactSpelling=true)]
    static extern int GetPackageFullName(SafeProcessHandle p,ref int length,StringBuilder full);
    [DllImport("kernel32.dll",CharSet=CharSet.Unicode,ExactSpelling=true)]
    static extern int GetPackagePathByFullName(string full,ref int length,StringBuilder path);
    [DllImport("kernel32.dll",CharSet=CharSet.Unicode)]
    static extern bool QueryFullProcessImageName(SafeProcessHandle p,int flags,StringBuilder image,ref int length);

    internal static bool Match(string family,string folder,string image,bool claude=false) {
        return string.Equals(family,claude?ClaudeFamily:Family,StringComparison.OrdinalIgnoreCase) &&
            !string.IsNullOrEmpty(folder) && Path.IsPathRooted(folder) &&
            string.Equals(Path.Combine(folder,"app",claude?"claude.exe":"ChatGPT.exe"),image,StringComparison.OrdinalIgnoreCase);
    }
    internal static bool Trusted(int pid,bool claude=false) {
        if(pid<=0)return false;
        try{
            using(var p=OpenProcess(0x1000,false,pid)){
                if(p.IsInvalid)return false;
                int n=256;
                var family=new StringBuilder(n);
                if(GetPackageFamilyName(p,ref n,family)!=0 || !(claude?ClaudeFamily:Family).Equals(family.ToString(),StringComparison.OrdinalIgnoreCase))return false;
                n=256;
                var full=new StringBuilder(n);
                if(GetPackageFullName(p,ref n,full)!=0)return false;
                n=1024;
                var folder=new StringBuilder(n);
                if(GetPackagePathByFullName(full.ToString(),ref n,folder)!=0)return false;
                n=1024;
                var image=new StringBuilder(n);
                return QueryFullProcessImageName(p,0,image,ref n) && Match(family.ToString(),folder.ToString(),image.ToString(),claude);
            }
        }catch(Exception){return false;}
    }
}
