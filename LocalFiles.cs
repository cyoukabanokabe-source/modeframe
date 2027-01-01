using System;
using System.IO;
using System.Linq;
using System.Globalization;
using System.Text;

static class LocalFiles {
    public const int ConfigLimit=1024;
    internal static void CheckPath(string path){
        var dir=Path.GetDirectoryName(path);
        if(!Path.IsPathRooted(path) || path.StartsWith(@"\\",StringComparison.Ordinal) ||
           (File.GetAttributes(dir)&FileAttributes.ReparsePoint)!=0)
            throw new IOException();
        try{
            if((File.GetAttributes(path)&(FileAttributes.ReparsePoint|FileAttributes.Directory))!=0)throw new IOException();
        }catch(FileNotFoundException){}
    }
    public static string[] ReadLines(string path,int limit){
        CheckPath(path);
        using(var f=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.Read)){
            if(f.Length>limit)throw new InvalidDataException();
            using(var reader=new StreamReader(f,new UTF8Encoding(false,true),false)){
                string text=reader.ReadToEnd().TrimStart('\uFEFF');
                return text.TrimEnd('\r','\n').Split('\n').Select(line=>line.TrimEnd('\r')).ToArray();
            }
        }
    }
    // First five values retain the original settings in memory. Copy the shared
    // colors and switches once, then edit each application independently.
    internal const int Size=21, MaxWidth=160, MaxTransparency=95, LastStyle=6;
    internal static int ColorSlot(int row){return row<2?row:row+3;}
    internal static int StyleSlot(int row){return 9+3*row;}
    internal static int[] Expand(int[] v){
        if(v.Length==Size)return v;
        if(v.Length!=5)throw new InvalidDataException();
        return new[]{v[0],v[1],v[2],v[3],v[4],v[0],v[1],v[2],v[3],
            0,12,20, 0,12,20, 0,12,20, 0,12,20};
    }
    static void Validate(int[] v){
        if(v.Length!=Size || v[4]>1)throw new InvalidDataException();
        for(int i=0;i<4;i++){
            int c=ColorSlot(i),s=StyleSlot(i);
            if(v[c]>0xffffff || v[c+2]>1 || v[s]>LastStyle ||
               v[s+1]<1 || v[s+1]>MaxWidth || v[s+2]>MaxTransparency)throw new InvalidDataException();
        }
    }
    public static int[] ReadOptions(string file,bool legacy,int[] defaults){
        var v=ReadLines(file,ConfigLimit).Select(x=>int.Parse(x,NumberStyles.None,CultureInfo.InvariantCulture)).ToArray();
        if(!legacy && v.Length>0 && v[0]==80000000){
            var extended=v.Skip(1).ToArray();
            Validate(extended);
            return extended;
        }
        if(v.Length<2 || !v.Take(2).All(n=>n>=0 && n<=0xffffff))throw new InvalidDataException();
        if(!legacy){
            if((v.Length!=4 && v.Length!=5) || !v.Skip(2).All(n=>n==0 || n==1))throw new InvalidDataException();
            return v.Length==5?v:new[]{v[0],v[1],1,v[2],v[3]};
        }
        if(v.Length!=4 && v.Length!=7 && v.Length!=8)throw new InvalidDataException();
        int[] result=defaults.Take(5).ToArray();
        if(v[0]!=0xf27a16 && !(v.Length<8 && v[0]==0x1976ff))result[0]=v[0];
        if(v[1]!=0x00ae73){result[1]=v[1];result[3]=1;}
        return result;
    }
    public static void Store(string path,int[] data){
        string dir=Path.GetDirectoryName(path);
        if(path.StartsWith(@"\\",StringComparison.Ordinal))throw new IOException();
        Directory.CreateDirectory(dir);
        CheckPath(path);
        string backup=path+".bak";
        CheckPath(backup);
        string stage=Path.Combine(dir,"caption-"+Guid.NewGuid().ToString("N")+".tmp");
        var stored=data.Length==Size?new[]{80000000}.Concat(data):data;
        byte[] bytes=Encoding.UTF8.GetBytes(string.Join("\r\n",stored.Select(x=>x.ToString(CultureInfo.InvariantCulture)))+"\r\n");
        bool created=false;
        try{
            using(var f=new FileStream(stage,FileMode.CreateNew,FileAccess.Write,FileShare.None)){
                created=true;
                f.Write(bytes,0,bytes.Length);
                f.Flush(true);
            }
            if(!ReadOptions(stage,false,data).SequenceEqual(data))throw new InvalidDataException();
            if(File.Exists(path)){
                // Never rotate a corrupt primary over the last readable backup.
                bool valid=false;
                try{ReadOptions(path,false,data);valid=true;}
                catch(InvalidDataException){}catch(FormatException){}catch(OverflowException){}catch(DecoderFallbackException){}
                File.Replace(stage,path,valid?backup:null);
            }else File.Move(stage,path);
            created=false;
        }finally{
            if(created && File.Exists(stage))File.Delete(stage);
        }
    }
}
