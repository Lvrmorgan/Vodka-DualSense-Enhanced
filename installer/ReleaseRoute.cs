using System;
using System.IO;
using System.Text;
using System.Linq;
using System.Runtime.Serialization.Json;

// Americas Launcher 3.5.4 keeps the installed ZIP when a source build is selected.
internal static class ReleaseRoute {
    static string Local { get { return Path.GetDirectoryName(Component.Home); } }
    static string Launcher { get { return Path.Combine(Local,"AmericasLauncher"); } }
    static string Config { get { return Path.Combine(Launcher,"config.json"); } }
    static string Receipt { get { return Component.At("route.state"); } }
    internal static string External { get { return Component.At("external.sha256"); } }
    internal static string Source { get { return Path.Combine(Launcher,@"sources\vodka"); } }
    static readonly UTF8Encoding Utf8=new UTF8Encoding(false,true);
    const string Stock="f48d913f99a127c7f398f8f8f375a77fc6ed1d9192754c05b188052cdefda0a5";
#if TEST
    internal static string TestStock;
#endif
    internal static string Location(string root){
        var cfg=new Profile();
        if(File.Exists(Config)){
            if(new FileInfo(Config).Length>4194304)throw Invalid();
            using(var s=new MemoryStream(Utf8.GetBytes(Utf8.GetString(Component.Read(Config)).TrimStart('\uFEFF'))))
                cfg=(Profile)new DataContractJsonSerializer(typeof(Profile)).ReadObject(s);
            if(cfg==null)throw Invalid();
        }
        string dir=String.IsNullOrWhiteSpace(cfg.VodkaInstallDir)?Path.Combine(Local,"vodka"):cfg.VodkaInstallDir;
        Component.Local(dir);
        var file=Path.Combine(dir,".al-release.txt");
        if(!File.Exists(file))return file;
        string sources=String.IsNullOrWhiteSpace(cfg.CustomRunnersDir)?Launcher:cfg.CustomRunnersDir;
        Component.Local(sources);
        if((root!=null&&!String.Equals(Path.GetFullPath(Path.Combine(sources,@"sources\vodka")),Path.GetFullPath(root).TrimEnd('\\'),StringComparison.OrdinalIgnoreCase))
           ||(cfg.LinkedRunners!=null && cfg.LinkedRunners.vodka!=null))throw Invalid();
        return file;
    }
    static IOException Invalid(){return new IOException("Check Vodka release, source and launcher paths / Проверьте релиз, исходники и пути Vodka");}
    static string Stamp(string path){
        var f=new FileInfo(path);
        return f.Exists?f.LastWriteTimeUtc.Ticks+"-"+f.Length:"-";
    }
    static string configStamp,marker;
    internal static string Key(string root){
        string cfg=Stamp(Config)+"|"+root;
        if(cfg!=configStamp||marker==null){
            marker=Location(root);configStamp=cfg;
        }
        return cfg+"|"+Stamp(marker)+"|"+Stamp(Path.Combine(Path.GetDirectoryName(marker),"vodka.exe"));
    }
    internal static bool Select(string root,string expected){
        string path=Location(root);
        if(!File.Exists(path))return false;
        if(Component.Busy())throw Invalid();
        if(new FileInfo(path).Length>4096)throw Invalid();
        byte[] bytes=Component.Read(path);
        string text=Utf8.GetString(bytes);
        var lines=text.TrimStart('\uFEFF').Replace("\r\n","\n").TrimEnd('\n').Split('\n');
        if(lines.Length!=6 || !lines.Contains("exe=vodka.exe") || !lines.Contains("prerelease=0") ||
           !lines.Contains("asset=vodka-win64.zip") || !lines.Contains("url=https://github.com/skuza-oss/vodka") ||
           !lines.Contains("tag=v0.8.1") || !(lines.Contains("active=1")||lines.Contains("active=0")))throw Invalid();
        string ver;
        if(Component.Revision(root,out ver)!=Component.Commit||ver!="0.8.1")throw Invalid();
        if(lines.Contains("active=0"))return false;
        string stock=Stock;
#if TEST
        if(TestStock!=null)stock=TestStock;
#endif
        if(Component.Hash(Component.Read(Path.Combine(Path.GetDirectoryName(path),"vodka.exe")))!=stock)throw Invalid();
        byte[] build=Component.Read(Path.Combine(root,@"target\release\vodka.exe"));
        if(Component.Hash(build)!=expected||!Component.Runner(build,ver,true)||Component.Busy())throw Invalid();
        byte[] next=Utf8.GetBytes(text.Replace("active=1","active=0"));
        string proof=path+"\n"+Component.Hash(next);
        Component.Write(Receipt,Utf8.GetBytes(proof),File.Exists(Receipt)?Component.Hash(Component.Read(Receipt)):null);
        if(Component.Busy()||Location(root)!=path)throw Invalid();
        Component.Write(path,next,Component.Hash(bytes));
        return true;
    }
    internal static void Restore(string root){
        if(!File.Exists(Receipt))return;
        string path=Location(root);
        if(File.Exists(path)){
            if(new FileInfo(path).Length>4096)throw Invalid();
            byte[] current=Component.Read(path);
            string hash=Component.Hash(current);
            if(Utf8.GetString(Component.Read(Receipt))==path+"\n"+hash)
                Component.Write(path,Utf8.GetBytes(Utf8.GetString(current).Replace("active=0","active=1")),hash);
        }
        File.Delete(Receipt);
    }
}
