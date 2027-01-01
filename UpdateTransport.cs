using System;
using System.IO;
using System.Net;
using System.Text;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Threading;

static partial class Updates {
    [DataContract] sealed class Release {
        [DataMember(Name="tag_name")] public string Tag {get;set;}
        [DataMember(Name="draft")] public bool Draft {get;set;}
        [DataMember(Name="assets")] public Asset[] Assets {get;set;}
    }
    [DataContract] sealed class Asset {
        [DataMember(Name="name")] public string Name {get;set;}
    }
    const string Repository="cyoukabanokabe-source/modeframe";
    const string Index="https://api.github.com/repos/"+Repository+"/releases?per_page=20";
    const string Manifest="ModeFrame-update.txt";
    static byte[] Download(string url,int max,CancellationToken token){
        ServicePointManager.SecurityProtocol=SecurityProtocolType.SystemDefault;
        Uri uri=new Uri(url);
        for(int i=0;i<4;i++){
            token.ThrowIfCancellationRequested();
            if(uri.Scheme!="https" || !uri.IsDefaultPort || uri.UserInfo!="" ||
                (uri.Host!="api.github.com" && uri.Host!="github.com" && uri.Host!="release-assets.githubusercontent.com" &&
                 uri.Host!="objects.githubusercontent.com"))throw new InvalidDataException();
            var req=(HttpWebRequest)WebRequest.Create(uri);
            req.AllowAutoRedirect=false;
            req.UserAgent="ModeFrame-Updater";
            req.Timeout=15000;
            req.ReadWriteTimeout=15000;
            req.UseDefaultCredentials=false;
            req.CachePolicy=new System.Net.Cache.RequestCachePolicy(System.Net.Cache.RequestCacheLevel.NoCacheNoStore);
            using(token.Register(req.Abort))
            using(var resp=(HttpWebResponse)req.GetResponse()){
                int code=(int)resp.StatusCode;
                if(code==301 || code==302 || code==307 || code==308){
                    uri=new Uri(uri,resp.Headers["Location"]);continue;
                }
                if(code!=200 || resp.ContentLength>max)throw new InvalidDataException();
                using(var data=resp.GetResponseStream()){
                    var bytes=ReadBounded(data,max);
                    if(resp.ContentLength>=0 && bytes.Length!=resp.ContentLength)throw new EndOfStreamException();
                    return bytes;
                }
            }
        }
        throw new InvalidDataException();
    }
    internal static string FindVersion(byte[] json,string current){
        Version best=Parse(current);
        string result=null;
        using(var input=new MemoryStream(json)){
            var list=(Release[])new DataContractJsonSerializer(typeof(Release[])).ReadObject(input);
            if(list==null)throw new InvalidDataException();
            foreach(var item in list){
                if(item==null || item.Draft || item.Assets==null || item.Tag==null ||
                    !item.Tag.StartsWith("v",StringComparison.Ordinal) || !item.Tag.EndsWith("-beta",StringComparison.Ordinal)
                    || item.Tag.Length<11)continue;
                string version=item.Tag.Substring(1,item.Tag.Length-6);
                Version v;
                try{v=Parse(version);}catch(InvalidDataException){continue;}
                if(v<=best || !Array.Exists(item.Assets,x=>x!=null && x.Name==Manifest) ||
                   !Array.Exists(item.Assets,x=>x!=null && x.Name==ZipName(version)))continue;
                best=v;result=version;
            }
        }
        return result;
    }
    internal static string ZipName(string version){return "ModeFrame-"+version+"-windows.zip";}
    static string Root(string version){return "https://github.com/"+Repository+"/releases/download/v"+version+"-beta/";}
}
