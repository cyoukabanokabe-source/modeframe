using System;
using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Diagnostics;

static partial class Updates {
    internal const int Limit=8*1024*1024;
    internal static string Digest(byte[] data){
        using(var h=SHA256.Create())return BitConverter.ToString(h.ComputeHash(data)).Replace("-","");
    }
    internal static byte[] ReadBounded(Stream s,int max){
        using(var buf=new MemoryStream()){
            var block=new byte[16384];
            int n;
            while((n=s.Read(block,0,block.Length))>0){
                if(buf.Length+n>max)throw new InvalidDataException();
                buf.Write(block,0,n);
            }
            return buf.ToArray();
        }
    }
    internal static byte[] Local(string file,int max){
        LocalFiles.CheckPath(file);
        using(var f=File.OpenRead(file))return ReadBounded(f,max);
    }
    internal static Version Parse(string s){
        if(!Regex.IsMatch(s,@"\A(0|[1-9][0-9]{0,3})\.(0|[1-9][0-9]{0,3})\.(0|[1-9][0-9]{0,3})\z"))throw new InvalidDataException();
        return new Version(s);
    }
    internal sealed class Package {
        internal readonly string Version,ZipHash,ExeHash;
        internal Package(byte[] manifest,string expected,string channel,string current){
            if(manifest.Length>2048)throw new InvalidDataException();
            var parts=new UTF8Encoding(false,true).GetString(manifest).Split('\n');
            if(parts.Length!=2)throw new InvalidDataException();
            using(var rsa=new RSACryptoServiceProvider()){
                rsa.PersistKeyInCsp=false;
                rsa.FromXmlString(PublicKey);
                if(!rsa.VerifyData(Encoding.UTF8.GetBytes(parts[0]),"SHA256",Convert.FromBase64String(parts[1])))
                    throw new InvalidDataException();
            }
            var f=parts[0].Split('|');
            if(f.Length!=6 || f[0]!="ModeFrame-1" || f[1]!="win-x64" || f[2]!=channel ||
                f[3]!=expected || Parse(f[3])<=Parse(current) ||
                !Regex.IsMatch(f[4],@"\A[A-F0-9]{64}\z") || !Regex.IsMatch(f[5],@"\A[A-F0-9]{64}\z"))
                throw new InvalidDataException();
            Version=f[3];ZipHash=f[4];ExeHash=f[5];
        }
        internal byte[] Extract(byte[] zip){
            if(zip.Length>Limit || Digest(zip)!=ZipHash)throw new InvalidDataException();
            using(var archive=new ZipArchive(new MemoryStream(zip),ZipArchiveMode.Read)){
                var entry=archive.GetEntry("ModeFrame.exe");
                if(entry==null || entry.Length>Limit)throw new InvalidDataException();
                using(var stream=entry.Open()){
                    var exe=ReadBounded(stream,Limit);
                    if(Digest(exe)!=ExeHash)throw new InvalidDataException();
                    return exe;
                }
            }
        }
        internal void Check(string exe){
            if(Digest(Local(exe,Limit))!=ExeHash)throw new InvalidDataException();
            var info=FileVersionInfo.GetVersionInfo(exe);
            if(info.ProductName!="ChatGPT・Codex色分け" || info.FileVersion!=Version+".0")throw new InvalidDataException();
        }
    }
}
