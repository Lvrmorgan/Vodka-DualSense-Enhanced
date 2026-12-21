using System;
using System.IO;
using System.Text;
using System.Reflection;
using System.Security.Cryptography;
using System.Linq;
using System.Diagnostics;
using System.Text.RegularExpressions;

internal sealed class Component {
    const string StockArt="3e64d01e062ed55d290aaf3a7b9694d562a8591cf461e638dd135d388d4b5e5c";
    internal const string Commit="da4549a766325faecbd58d7c0b830b1614d2b44b";
#if TEST
    internal static string Home;
#else
    internal static readonly string Home=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"VodkaDualSense172");
#endif
    internal static string At(string f) { return Path.Combine(Home,f); }
    internal static byte[] Resource(string name) {
        using(var s=Assembly.GetExecutingAssembly().GetManifestResourceStream(name))
        using(var m=new MemoryStream()) { if(s==null)throw new IOException(name); s.CopyTo(m); return m.ToArray(); }
    }
    internal static string Hash(byte[] b) {
        using(var h=SHA256.Create())return BitConverter.ToString(h.ComputeHash(b)).Replace("-","").ToLowerInvariant();
    }
    internal static void Local(string path) {
        if(!Path.IsPathRooted(path)||path.StartsWith(@"\\")||new DriveInfo(Path.GetPathRoot(path)).DriveType!=DriveType.Fixed)
            throw new IOException("Local drive required / Нужен локальный диск");
        for(var dir=new DirectoryInfo(path);dir!=null;dir=dir.Parent)
            if(dir.Exists && (dir.Attributes&FileAttributes.ReparsePoint)!=0)
                throw new IOException("Use a physical path / Укажите путь без ссылок");
    }
    internal static byte[] Read(string path) {
        Local(Path.GetDirectoryName(path));
        var f=new FileInfo(path);
        if(!f.Exists||f.Length>150000000||(f.Attributes&FileAttributes.ReparsePoint)!=0)
            throw new IOException("Invalid or missing file / Проверьте файл\n"+path);
        return File.ReadAllBytes(path);
    }
    internal static void Write(string dest, byte[] b,string expected) {
        Local(Path.GetDirectoryName(dest));
        Directory.CreateDirectory(Path.GetDirectoryName(dest));
        string tmp=Path.Combine(Path.GetDirectoryName(dest),Guid.NewGuid().ToString("N")+".tmp");
        try {
            using(var s=new FileStream(tmp,FileMode.CreateNew,FileAccess.Write)){s.Write(b,0,b.Length);s.Flush(true);}
            if(Hash(Read(tmp))!=Hash(b))throw new IOException("Write error");
            if(expected==null)File.Move(tmp,dest);
            else {
                if(Hash(Read(dest))!=expected)throw new IOException("File changed / Файл изменился");
                File.Replace(tmp,dest,null);
            }
        } finally {if(File.Exists(tmp))File.Delete(tmp);}
    }
    internal static bool Busy() {
#if TEST
        return false;
#else
        return Process.GetProcessesByName("vodka").Length>0;
#endif
    }
    internal static string Revision(string root,out string version) {
        string s=Encoding.UTF8.GetString(Read(Path.Combine(root,".launcher-source"))).TrimStart('\uFEFF');
        var lines=s.Replace("\r","").Split('\n');
        var h=lines.SingleOrDefault(x=>Regex.IsMatch(x,"^head=[0-9a-f]{40}$"));
        var t=lines.SingleOrDefault(x=>Regex.IsMatch(x,@"^tag=v\d+\.\d+\.\d+$"));
        if(h==null||t==null||!lines.Contains("built="+h.Substring(5)))
            throw new IOException("Finish building Vodka / Завершите сборку Vodka");
        version=t.Substring(5);
        return h.Substring(5);
    }
    internal static bool Runner(byte[] b,string version,bool patched) {
        int pe=b.Length>=64?BitConverter.ToInt32(b,60):-1;
        if(b.Length<1000000||b[0]!=77||b[1]!=90||pe<64||pe>b.Length-6||
           BitConverter.ToInt32(b,pe)!=0x4550||BitConverter.ToUInt16(b,pe+4)!=0x8664)return false;
        var s=Encoding.ASCII.GetString(b);
        return s.Contains("larp_hle") && s.Contains(version) &&
            (patched?s.Contains("DualSense USB 1.7.2"):!s.Contains("DualSense USB 1."));
    }
    static byte[] Artwork(byte[] stock) {
        if(Hash(stock)!=StockArt||stock.Length!=222976)throw new IOException("Original platform.ttpf 1.0.2.1 required / Нужна оригинальная текстура");
        var r=new byte[stock.Length];Array.Copy(stock,r,4352);
        r[10]=32;r[36]=128;r[273]=199;r[274]=255;Resource("controller.zlib").CopyTo(r,4352);
        return r;
    }
    internal readonly bool Art;
    internal readonly string Root,Target,RevisionId,Original,Mod;
    readonly string record,key,manifestHash;
    internal bool Installed {get{return Original!=null;}}
    internal Component(bool art,string root=null) {
        Art=art; key=art?"image":"usb";record=At(key+".state");Local(Home);
        if(File.Exists(record)){
            var bytes=Read(record);manifestHash=Hash(bytes);
            var fields=Encoding.UTF8.GetString(bytes).Split('\n');
            if(fields.Length!=4||!Regex.IsMatch(fields[2],"^[a-f0-9]{64}$")||!Regex.IsMatch(fields[3],"^[a-f0-9]{64}$"))
                throw new IOException("Invalid state / Повреждены данные установки");
            root=fields[0];RevisionId=fields[1];Original=fields[2];Mod=fields[3];
        }
        if(root==null)return;
        if(String.IsNullOrWhiteSpace(root)||!Path.IsPathRooted(root))throw new IOException("Select a folder / Выберите папку");
        Root=Path.GetFullPath(root);Local(Root);
        Target=Path.Combine(Root,art?@"data\ttdb\ui\platform.ttpf":@"target\release\vodka.exe");
    }
    internal string Status() {
        if(!Installed)return "—";
        if(!File.Exists(Target))return "missing / отсутствует";
        if(!File.Exists(Cache(Original))||!File.Exists(Cache(Mod)))return "backup missing / нет копии";
        if(Hash(Read(Target))!=Mod)return "changed / изменено";
        try {Cached(Original);Cached(Mod);}catch(IOException){return "damaged / повреждено";}
        return "OK";
    }
    string Cache(string hash){return At(key+"-"+hash+".bin");}
    byte[] Cached(string hash){
        byte[] b=Read(Cache(hash));if(Hash(b)!=hash)throw new IOException("Backup damaged / Копия повреждена");
        return b;
    }
    void Save(string hash,byte[] b) {
        if(File.Exists(Cache(hash)))Cached(hash);else Write(Cache(hash),b,null);
    }
    void Prune(string a,string b) {
        if(!Directory.Exists(Home))return;
        foreach(var file in Directory.GetFiles(Home,key+"-*.bin")){
            string name=Path.GetFileName(file);
            if(!Regex.IsMatch(name,"^"+key+@"-[a-f0-9]{64}\.bin$"))continue;
            string id=name.Substring(key.Length+1,64);
            if(id!=a&&id!=b&&Hash(Read(file))==id)File.Delete(file);
        }
    }
    internal void Install(bool automatic=false) {
        if(Busy())throw new IOException("Close Vodka / Закройте Vodka");
        byte[] current=File.Exists(Target)?Read(Target):null;
        string now=current==null?null:Hash(current);
        string v="",rev=Art?"image":Revision(Root,out v);
        if(Installed && RevisionId==rev && (now==Mod||now==Original||now==null)){
            Cached(Original);
            byte[] saved;
            try {saved=Cached(Mod);}
            catch(IOException) {
                if(now==Mod)saved=current;
                else if(Art)saved=Artwork(Cached(Original));
                else if(now==Original||now==null){
                    byte[] rebuilt=Update.Build(Root,rev,v);
                    if(!Runner(rebuilt,v,true)||Busy()||Revision(Root,out v)!=rev)throw new IOException("Build changed / Проверьте сборку");
                    string rebuiltId=Hash(rebuilt);
                    if(rebuiltId==Mod)Write(Cache(Mod),rebuilt,File.Exists(Cache(Mod))?Hash(Read(Cache(Mod))):null);
                    else {
                        Save(rebuiltId,rebuilt);
                        Write(record,Encoding.UTF8.GetBytes(Root+"\n"+rev+"\n"+Original+"\n"+rebuiltId),manifestHash);
                    }
                    Write(Target,rebuilt,now);Prune(Original,rebuiltId);return;
                }
                else throw;
                if(Hash(saved)!=Mod)throw;
                Write(Cache(Mod),saved,File.Exists(Cache(Mod))?Hash(Read(Cache(Mod))):null);
            }
            if(now!=Mod)Write(Target,saved,now);
            Prune(Original,Mod);return;
        }
        if(current==null || (Installed && rev==RevisionId))
            throw new IOException("Unknown change. Rebuild stock Vodka / Неизвестное изменение. Соберите оригинал");
        if(!Art && !Runner(current,v,false))throw new IOException("Expected stock Vodka / Нужна оригинальная Vodka");
        if(!Art && rev!=Commit && (!Installed||!automatic))
            throw new IOException("Requires Vodka 0.8.1 / Нужна Vodka 0.8.1");
        byte[] mod=Art?Artwork(current):Update.Build(Root,rev,v);
        if(!Art && (!Runner(mod,v,true)||Revision(Root,out v)!=rev||Busy()))throw new IOException("Build changed / Проверьте сборку");
        string id=Hash(mod);
        if(Hash(Read(Target))!=now)throw new IOException("File changed / Файл изменился");
        Save(now,current);Save(id,mod);
        Write(record,Encoding.UTF8.GetBytes(Root+"\n"+rev+"\n"+now+"\n"+id),manifestHash);
        Write(Target,mod,now);
        Prune(now,id);
    }
    internal void Remove() {
        if(!Installed)return;
        if(Busy())throw new IOException("Close Vodka / Закройте Vodka");
        string now=File.Exists(Target)?Hash(Read(Target)):null;
        string v;
        if(now==Mod||now==null){
            if(!Art&&Revision(Root,out v)!=RevisionId)throw new IOException("Rebuild stock Vodka first / Сначала соберите новую Vodka");
            var b=Cached(Original);Write(Target,b,now);
            if(Hash(Read(Target))!=Original)throw new IOException("Restore failed");
        }else if(now!=Original && (Art||Revision(Root,out v)==RevisionId||!Runner(Read(Target),v,false)))
            throw new IOException("File changed, preserved / Изменённый файл оставлен без изменений");
        File.Delete(record);Prune(null,null);
    }
}
