using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;

internal static class ReleasePatch {
#if TEST
    internal static string Stock;
#else
    internal const string Stock="b9df5fb8354f0c940c2549e86c330996f026f0b571927f3e58c8b7a2148aa346";
#endif
    const string Revision="b97d1a94dc5a3dd8f063efb51b03c734fbf9af59";
    static string State {get{return Component.At("release173.state");}}
    internal static bool Installed { get{return File.Exists(State);} }
    internal static string Folder(string version){return Component.At("release-173-"+version);}
    internal static string Marker(string root){
        if(!Installed)return ReleaseRoute.Location(root);
        string dir=Encoding.UTF8.GetString(Component.Read(State));
        Component.Local(dir);
        return Path.Combine(dir,".al-release.txt");
    }
    internal static string Key(string root){
        string marker=Marker(root);
        var exe=new FileInfo(Path.Combine(Path.GetDirectoryName(marker),"vodka.exe"));
        return marker+"|"+File.GetLastWriteTimeUtc(marker).Ticks+"|"+(exe.Exists?exe.LastWriteTimeUtc.Ticks+"-"+exe.Length:"missing");
    }
    internal static string Status(){
        if(!Installed)return "—";
        try{
            string marker=Marker(null),version=ReadVersion(Component.Read(marker));
            string[] ids=Ids(version);
            string exe=Path.Combine(Path.GetDirectoryName(marker),"vodka.exe");
            if(Component.Hash(Component.Read(exe))==ids[1]&&Component.Hash(Component.Read(Path.Combine(Folder(version),"stock.exe.bak")))==ids[0])return "OK";
        }catch(IOException){}
        return "Check / Проверить";
    }
    static string[] Ids(string version){
        var ids=Encoding.ASCII.GetString(Component.Read(Path.Combine(Folder(version),"checksums.txt"))).Split('\n');
        if(ids.Length!=2||ids.Any(x=>!Regex.IsMatch(x,"^[a-f0-9]{64}$"))||(version=="0.9.1"&&ids[0]!=Stock))throw Conflict();
        return ids;
    }
    internal static void Install(string dir,bool ru){
        if(Component.Busy())throw Conflict();
        if(!Installed){
            Component.Local(dir);
            dir=Path.GetFullPath(dir);
            string marker=Path.Combine(dir,".al-release.txt");
            if(ReadVersion(Component.Read(marker))!="0.9.1")throw Conflict();
            byte[] stock=Component.Read(Path.Combine(dir,"vodka.exe"));
            if(Component.Hash(stock)!=Stock)throw Conflict();
            if(!File.Exists(Path.Combine(Folder("0.9.1"),"checksums.txt"))){
#if TEST
                byte[] build=Update.TestBuild;
#else
                byte[] build=Update.FromTag("0.9.1",Revision);
#endif
                Register("0.9.1",stock,build);
            }
            Component.Write(State,Encoding.UTF8.GetBytes(dir),null);
        }
        bool changed;
        if(!Process(ReleaseRoute.Source,ru,out changed))throw Conflict();
    }
    internal static void Remove(){
        if(!Installed)return;
        string marker=Marker(null),version=ReadVersion(Component.Read(marker));
        string path=Path.Combine(Path.GetDirectoryName(marker),"vodka.exe");
        if(File.Exists(Path.Combine(Folder(version),"checksums.txt"))){
            string[] ids=Ids(version);
            string now=Component.Hash(Component.Read(path));
            if(now==ids[1]){
                var stock=Component.Read(Path.Combine(Folder(version),"stock.exe.bak"));
                if(Component.Hash(stock)!=ids[0]||Component.Busy())throw Conflict();
                Component.Write(path,stock,now);
            }else if(now!=ids[0])throw Conflict();
        }
        File.Delete(State);
        foreach(string folder in Directory.GetDirectories(Component.Home,"release-173-*")){
            if(!Regex.IsMatch(Path.GetFileName(folder),@"^release-173-\d+\.\d+\.\d+$"))continue;
            Component.Local(folder);
            foreach(string file in new[]{"stock.exe.bak","patched.bin","checksums.txt"})File.Delete(Path.Combine(folder,file));
            if(!Directory.EnumerateFileSystemEntries(folder).Any())Directory.Delete(folder);
        }
    }
    static IOException Conflict(){return new IOException("Версия или файл Vodka изменились. Ничего не заменено. / Unexpected Vodka release.");}
    static void Keep(string path,byte[] data){
        if(!File.Exists(path))Component.Write(path,data,null);
        if(Component.Hash(Component.Read(path))!=Component.Hash(data))throw Conflict();
    }
    internal static void Register(string version,byte[] original,byte[] mod){
        string folder=Folder(version),from=Component.Hash(original),to=Component.Hash(mod);
        if(!Component.Runner(original,version,false)||!Component.Runner(mod,version,true))throw Conflict();
        if(version=="0.9.1"&&from!=Stock)throw Conflict();
        Keep(Path.Combine(folder,"stock.exe.bak"),original);
        Keep(Path.Combine(folder,"patched.bin"),mod);
        Keep(Path.Combine(folder,"checksums.txt"),Encoding.ASCII.GetBytes(from+"\n"+to));
    }
    static string ReadVersion(byte[] raw){
        var lines=Encoding.UTF8.GetString(raw).TrimStart('\uFEFF').TrimEnd('\r','\n').Replace("\r","").Split('\n');
        if(lines.Length!=6||!lines.Contains("url=https://git.gtahub.st/skuza/vodka")||
            !lines.Contains("exe=vodka.exe")||!lines.Contains("active=1")||
            !lines.Contains("asset=vodka-win64.zip")||!lines.Contains("prerelease=0"))throw Conflict();
        string tag=lines.SingleOrDefault(x=>Regex.IsMatch(x,@"^tag=v[0-9]{1,4}\.[0-9]{1,4}\.[0-9]{1,4}$"));
        if(tag==null)throw Conflict();
        return tag.Substring(5);
    }
    internal static bool Process(string root,bool ru,out bool changed){
        changed=false;
        string marker=Marker(root);
        if(!File.Exists(marker))throw Conflict();
        byte[] raw=Component.Read(marker);
        string version=ReadVersion(raw),tag="v"+version,folder=Folder(version),manifest=Path.Combine(folder,"checksums.txt");
        string path=Path.Combine(Path.GetDirectoryName(marker),"vodka.exe");
        byte[] current=Component.Read(path);
        string hash=Component.Hash(current);
        if(!File.Exists(manifest)){
            var match=Regex.Match(Encoding.ASCII.GetString(current),@"VODKA-BUILD-ID:([a-f0-9]{12})-[0-9]{14};");
            if(!match.Success||!Component.Runner(current,version,false)||new Version(version)<=new Version("0.9.1"))throw Conflict();
            var question=ru?"Скачать исходники с git.gtahub.st/skuza/vodka и собрать патч для "+tag+"? Сборочные скрипты выполняются от вашего имени. Если вы не доверяете новому тегу, нажмите «Нет».":"Download sources from git.gtahub.st/skuza/vodka and build "+tag+"? Build scripts run as your user. Approve only if you trust the new tag.";
            if(MessageBox.Show(question,Update.App,MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)
                throw new IOException(ru?"Оставлен оригинал. Для повтора нажмите «Проверить снова».":"Stock retained. Use Check again to retry.");
            Register(version,current,Update.FromTag(version,match.Groups[1].Value));
        }
        string[] ids=Encoding.ASCII.GetString(Component.Read(manifest)).Split('\n');
        if(ids.Length!=2||ids.Any(x=>!Regex.IsMatch(x,"^[a-f0-9]{64}$"))||(version=="0.9.1"&&ids[0]!=Stock))throw Conflict();
        if(hash==ids[1]){
            if(Component.Hash(Component.Read(Path.Combine(folder,"stock.exe.bak")))!=ids[0])throw Conflict();
            return true;
        }
        if(hash!=ids[0]||Component.Hash(Component.Read(Path.Combine(folder,"stock.exe.bak")))!=hash)throw Conflict();
        byte[] patched=Component.Read(Path.Combine(folder,"patched.bin"));
        if(Component.Hash(patched)!=ids[1]||!Component.Runner(patched,version,true))throw Conflict();
        if(Component.Busy()||Marker(root)!=marker||!raw.SequenceEqual(Component.Read(marker)))throw Conflict();
        Component.Write(path,patched,hash);
        changed=true;
        return true;
    }
}
