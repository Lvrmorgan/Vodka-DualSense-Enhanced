using System;
using System.IO;
using System.Linq;
class Test {
    sealed class Tools:Prerequisites {
        internal bool git,cargo,rustup,pinned,manager=true,fail,noEffect,broken;
        internal string steps="";
        internal Tools():base(false,delegate(string s){}){}
        internal override string Find(string name){
            return (name=="git"?git:name=="rustup"?rustup:name=="cargo"?cargo:manager)?name:null;
        }
        internal override int Execute(string path,string args,bool probe,out string output){
            output="";
            if(probe){
                if(path=="git")output=broken?"bad":"git version 2";
                if(path=="rustup"&&args.StartsWith("which"))return pinned?0:1;
                if(path=="rustup")output="rustup 1.29";
                if(path=="cargo")output=pinned?"cargo 1.98.1 (test)":"cargo 1.90.0";
                return 0;
            }
            if(path=="winget"&&args.Contains("--source winget")&&args.Contains("--exact")&&args.Contains("--no-upgrade")){
                if(args.Contains("--id Git.Git ")){steps+="G";git=!noEffect&&!fail;}
                else if(args.Contains("--id Rustlang.Rustup ")){steps+="R";rustup=cargo=!noEffect&&!fail;}
                else throw new Exception("Unexpected package");
            }else if(path=="rustup"&&args.StartsWith("toolchain install "+Pinned+" ")){
                steps+="T";pinned=!noEffect&&!fail;
            }else throw new Exception("Unexpected operation");
            return fail?1223:0;
        }
        internal void Check(string expected,bool reject=false,bool allowed=true){
            if(reject)Reject(()=>Ensure(allowed));else Ensure(allowed);
            if(steps!=expected)throw new Exception("Wrong package selection "+steps);
        }
    }
    static void Dependencies(){
        new Tools{git=true,cargo=true,rustup=true,pinned=true,manager=false}.Check("");
        new Tools{cargo=true,rustup=true,pinned=true}.Check("G");
        new Tools{git=true}.Check("RT");
        new Tools{git=true,cargo=true,rustup=true}.Check("T");
        var empty=new Tools();empty.Check("GRT");empty.steps="";empty.Check("");
        new Tools().Check("",true,false);
        new Tools{manager=false}.Check("",true);
        new Tools{git=true,cargo=true,rustup=true,manager=false}.Check("T");
        new Tools{git=true,broken=true}.Check("",true);
        new Tools{fail=true}.Check("G",true);
        new Tools{noEffect=true}.Check("G",true);
        new Tools{git=true,fail=true}.Check("R",true);
        new Tools{git=true,cargo=true,rustup=true,fail=true}.Check("T",true);
        Console.WriteLine("14 dependency scenarios passed (simulated processes)");
    }
    static void Reject(Action a) {
        try { a(); } catch(IOException) { return; }
        throw new Exception("Unsafe operation accepted");
    }
    static void Main(string[] args) {
        Dependencies();
        if(args.Length>0)new Prerequisites(false,Console.WriteLine).Ensure(false);
        var root=Directory.CreateDirectory(Path.Combine(Path.GetTempPath(),"ds-"+Guid.NewGuid().ToString("N").Substring(0,16))).FullName;
        Component.Home=Path.Combine(root,"profile");
        Update.DesktopFolder=Directory.CreateDirectory(Path.Combine(root,"Test Desktop")).FullName;
        try {
            Directory.CreateDirectory(Component.Home);
            File.WriteAllBytes(Update.Helper,new byte[0]);
            Update.SetShortcut(false);
            if(Update.Shortcut)throw new Exception("Unexpected shortcut");
            Update.SetShortcut(true);Update.SetShortcut(true);
            if(!Update.Shortcut)throw new Exception("Shortcut missing");
            Update.SetShortcut(false);
            if(Directory.GetFiles(Update.DesktopFolder).Length!=0)throw new Exception("Shortcut cleanup");
            File.Delete(Update.Helper);
            Console.WriteLine("Manual helper shortcut round trip passed");
            foreach(var name in new[]{"Player One","Игрок два"}){
                var local=Path.Combine(root,name);
                var launcher=Directory.CreateDirectory(Path.Combine(local,"AmericasLauncher")).FullName;
                var custom=Directory.CreateDirectory(Path.Combine(local,"Vodka source")).FullName;
                var game=Path.Combine(local,"Game");
                Directory.CreateDirectory(Path.Combine(game,@"data\ttdb\ui"));
                File.WriteAllText(Path.Combine(game,@"data\ttdb\ui\platform.ttpf"),"");
                File.WriteAllText(Path.Combine(custom,".launcher-source"),"");
                File.WriteAllText(Path.Combine(launcher,"config.json"),"{\"VodkaRoot\":\""+custom.Replace("\\","\\\\")+"\",\"GameFolder\":\""+game.Replace("\\","\\\\")+"\",\"ignored\":true}");
                var detected=Profile.Detect(local);
                if(detected.GameFolder!=game||detected.VodkaRoot!=custom)throw new Exception("Profile discovery");
                File.WriteAllText(Path.Combine(launcher,"config.json"),"invalid");
                var standard=Directory.CreateDirectory(Path.Combine(launcher,@"sources\vodka")).FullName;
                File.WriteAllText(Path.Combine(standard,".launcher-source"),"");
                if(Profile.Detect(local).VodkaRoot!=standard||Profile.Detect(local).GameFolder!=null)throw new Exception("Fallback");
            }
            Console.WriteLine("Verified independent launcher profiles and fallback");
            var exe=Path.Combine(root,@"target\release\vodka.exe");
            Directory.CreateDirectory(Path.GetDirectoryName(exe));
            var marker=Path.Combine(root,".launcher-source");
            var data=new byte[1200000];data[0]=77;data[1]=90;
            data[60]=128;data[128]=80;data[129]=69;data[132]=100;data[133]=134;
            System.Text.Encoding.ASCII.GetBytes("larp_hle 0.8.1").CopyTo(data,256);
            Update.TestBuild=(byte[])data.Clone();
            System.Text.Encoding.ASCII.GetBytes("DualSense USB 1.7.3").CopyTo(Update.TestBuild,512);
            if(args.Length>4)Update.TestBuild=File.ReadAllBytes(args[4]);
            if(args.Length>1&&args[1]!="-")data=File.ReadAllBytes(args[1]);
            File.WriteAllBytes(exe,data);
            File.WriteAllText(marker,"tag=v0.7.7");
            Reject(()=>new Component(false,root).Install());
            File.WriteAllText(marker,"tag=v0.8.1\nhead="+Component.Commit+"\nbuilt="+Component.Commit);
            RoundTrip(root,false,exe);
            Routes(root,data);
            var zip=Directory.CreateDirectory(Path.Combine(root,"release")).FullName;
            var releaseExe=Path.Combine(zip,"vodka.exe");
            var state=Path.Combine(zip,".al-release.txt");
            File.WriteAllText(state,"tag=v0.9.1\nexe=vodka.exe\nasset=vodka-win64.zip\nprerelease=0\nactive=1\nurl=https://git.gtahub.st/skuza/vodka\n");
            System.Text.Encoding.ASCII.GetBytes("larp_hle 0.9.1").CopyTo(data,256);
            var patched=(byte[])data.Clone();
            System.Text.Encoding.ASCII.GetBytes("DualSense USB 1.7.3").CopyTo(patched,512);
            Update.TestBuild=patched;
            ReleasePatch.Stock=Component.Hash(data);
            File.WriteAllBytes(releaseExe,data);
            ReleasePatch.Install(zip,false);
            if(ReleasePatch.Status()!="OK")throw new Exception("Release install");
            File.WriteAllBytes(releaseExe,data);
            ReleasePatch.Install(zip,false);
            if(!File.ReadAllBytes(releaseExe).SequenceEqual(patched))throw new Exception("Reapply");
            File.WriteAllText(releaseExe,"foreign");Reject(()=>ReleasePatch.Remove());
            File.WriteAllBytes(releaseExe,patched);
            ReleasePatch.Remove();
            if(!File.ReadAllBytes(releaseExe).SequenceEqual(data)||ReleasePatch.Installed)throw new Exception("Release restore");
            Console.WriteLine("Vodka 0.9.1 install, reapply, conflict and uninstall passed");
            var art=Path.Combine(root,@"data\ttdb\ui\platform.ttpf");
            Directory.CreateDirectory(Path.GetDirectoryName(art));
            File.WriteAllBytes(art,new byte[222976]);
            Reject(()=>new Component(true,root).Install());
            if(args.Length>0) {
                File.Copy(args[0],art,true);
                RoundTrip(root,true,art);
            }
            if(args.Length>2){
                var mirror=Path.Combine(root,"mirror");
                Update.Prepare(args[2],Component.Commit,"0.8.1",mirror);
                if(!File.Exists(Path.Combine(mirror,@"crates\larp-hle\src\modules\gameinput\drive141.rs")))throw new Exception("Patch skipped");
                if(args.Length>3)foreach(var path in Directory.GetFiles(args[3],"*.rs",SearchOption.AllDirectories)){
                    var rel=path.Substring(args[3].Length+1);
                    if(File.ReadAllText(path).Replace("\r","")!=File.ReadAllText(Path.Combine(mirror,rel)).Replace("\r",""))throw new Exception(rel);
                }
                Console.WriteLine("Verified update source preparation");
            }
            Console.WriteLine("All selected tests passed");
        } finally { Directory.Delete(root,true); }
    }
    static void Routes(string root,byte[] stock){
        var dir=Directory.CreateDirectory(Path.Combine(root,"vodka")).FullName;
        var cfg=Path.Combine(root,"AmericasLauncher","config.json");
        string src=ReleaseRoute.Source;
        string target=Path.Combine(src,@"target\release\vodka.exe");
        Directory.CreateDirectory(Path.GetDirectoryName(target));
        File.Copy(Path.Combine(root,".launcher-source"),Path.Combine(src,".launcher-source"));
        File.WriteAllBytes(target,Update.TestBuild);
        string hash=Component.Hash(Update.TestBuild);
        string marker=Path.Combine(dir,".al-release.txt");
        File.WriteAllBytes(Path.Combine(dir,"vodka.exe"),stock);
        ReleaseRoute.TestStock=Component.Hash(stock);
        string original="tag=v0.8.1\r\nexe=vodka.exe\r\nasset=vodka-win64.zip\r\nprerelease=0\r\nactive=1\r\nurl=https://github.com/skuza-oss/vodka\r\n";
        if(ReleaseRoute.Select(src,hash))throw new Exception("No release");
        File.WriteAllText(marker,original);
        string before=ReleaseRoute.Key(src);
        if(!ReleaseRoute.Select(src,hash)||ReleaseRoute.Select(src,hash))throw new Exception("Routing");
        if(File.ReadAllText(marker)!=original.Replace("active=1","active=0"))throw new Exception("Wrong field");
        File.WriteAllText(marker,original);
        File.SetLastWriteTimeUtc(marker,DateTime.UtcNow.AddSeconds(2));
        if(before==ReleaseRoute.Key(src)||!ReleaseRoute.Select(src,hash))throw new Exception("Reinstall");
        ReleaseRoute.Restore(src);
        if(File.ReadAllText(marker)!=original)throw new Exception("Restore selection");
        Reject(()=>ReleaseRoute.Select(src,"unknown"));
        Reject(()=>ReleaseRoute.Select(root,hash));
        ReleaseRoute.TestStock="unknown";Reject(()=>ReleaseRoute.Select(src,hash));
        ReleaseRoute.TestStock=Component.Hash(stock);
        foreach(var bad in new[]{original+"active=1",original.Replace("0.8.1","0.8.2"),original.Replace("skuza","other"),original.Replace("vodka.exe",@"..\vodka.exe")}){
            File.WriteAllText(marker,bad);Reject(()=>ReleaseRoute.Select(src,hash));
            if(File.ReadAllText(marker)!=bad)throw new Exception("Conflict");
        }
        File.WriteAllText(marker,original);
        Directory.CreateDirectory(Path.GetDirectoryName(cfg));
        File.WriteAllText(cfg,"{\"LinkedRunners\":{\"vodka\":\"other\"}}");Reject(()=>ReleaseRoute.Select(src,hash));
        var other=Path.Combine(root,"Релиз 2");
        Directory.Move(dir,other);
        File.WriteAllText(cfg,"{\"LinkedRunners\":{},\"VodkaInstallDir\":\""+other.Replace("\\","\\\\")+"\"}");
        if(!ReleaseRoute.Select(src,hash))throw new Exception("Custom location");
        marker=Path.Combine(other,".al-release.txt");
        File.AppendAllText(marker,"changed");ReleaseRoute.Restore(src);
        if(!File.ReadAllText(marker).EndsWith("changed"))throw new Exception("Preserve user edits");
        Update.Empty();
        Console.WriteLine("Release switch, repeated update, conflicts, custom path and rollback passed");
    }
    static void RoundTrip(string root,bool art,string file){
        byte[] old=File.ReadAllBytes(file);
        new Component(art,root).Install();
        var c=new Component(art);
        byte[] mod=File.ReadAllBytes(file);
        if(mod.SequenceEqual(old)||c.Status()!="OK")throw new Exception("Detection failed");
        File.WriteAllText(file,"changed");
        Reject(()=>c.Remove());Reject(()=>c.Install());
        File.WriteAllBytes(file,old);
        c.Install(true);
        if(!File.ReadAllBytes(file).SequenceEqual(mod))throw new Exception("Reapply failed");
        File.Delete(file);c.Install();
        if(!File.ReadAllBytes(file).SequenceEqual(mod))throw new Exception("Repair failed");
        string copy=Directory.GetFiles(Component.Home,"*-"+c.Original+".bin").Single();
        File.WriteAllText(copy,"changed");Reject(()=>c.Remove());File.WriteAllBytes(copy,old);
        c.Remove();Update.Empty();
        if(!File.ReadAllBytes(file).SequenceEqual(old)||Directory.Exists(Component.Home))throw new Exception("Restore failed");
        Console.WriteLine("Verified detection, reapply, repair, conflict checks and removal: "+Path.GetFileName(file));
    }
}
