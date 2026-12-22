using System;
using System.IO;
using System.Diagnostics;
using System.Text;
using System.Linq;
using System.Threading;
using Microsoft.Win32;

internal static class Update {
    internal const string App="Vodka DualSense Enhanced";
    internal static string Helper { get{return Component.At("DualSense-Auto.exe");} }
    static string Startup { get{return "\""+Helper+"\"";} }
    const string RunKey=@"Software\Microsoft\Windows\CurrentVersion\Run";
    internal static bool Enabled {
        get {
            try {using(var k=Registry.CurrentUser.OpenSubKey(RunKey))return k!=null && Startup.Equals(k.GetValue(App));}
            catch(System.Security.SecurityException){return false;}
            catch(UnauthorizedAccessException){return false;}
        }
    }
    internal static void Configure(bool on) {
        Component.Local(Component.Home);
        using(var k=Registry.CurrentUser.CreateSubKey(RunKey)){
            object value=k.GetValue(App);
            if(value!=null && !Startup.Equals(value))throw new IOException("Startup entry conflict / Конфликт автозагрузки");
            byte[] exe=Component.Resource("auto.exe");
            string prior=File.Exists(Helper)?Component.Hash(Component.Read(Helper)):null;
            bool upgrade=prior=="637615ac7ffec1906cef2d77d5b0e81d09552fc48e3554aa9d9fcb487d7d9cd8";
            if(prior!=null&&!upgrade&&prior!=Component.Hash(exe))
                throw new IOException("Unexpected helper / Другая версия помощника");
            if(!on||upgrade){
                if(value!=null)k.DeleteValue(App);
                if(File.Exists(Helper)){
                    for(int i=0;i<40;i++)try{File.Delete(Helper);break;}catch(IOException){Thread.Sleep(100);}
                    if(File.Exists(Helper))throw new IOException("Exit the tray helper / Закройте помощник в трее");
                }
                if(!on)return;
            }
            if(!File.Exists(Helper))Component.Write(Helper,exe,null);
            k.SetValue(App,Startup);
            Process.Start(new ProcessStartInfo(Helper){UseShellExecute=false,WorkingDirectory=Component.Home});
        }
    }
    internal static string Tool(string name){
        string cargo=Environment.GetEnvironmentVariable("CARGO_HOME");
        if(String.IsNullOrWhiteSpace(cargo))cargo=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),".cargo");
        string[] dirs=name=="git"?new[]{
          Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),@"Git\cmd"),
          Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),@"Programs\Git\cmd")
        }:new[]{Path.Combine(cargo,"bin")};
        foreach(string d in dirs.Concat((Environment.GetEnvironmentVariable("PATH")??"").Split(';'))){
            string dir=d.Trim().Trim('"');
            if(dir.Length<3||dir[1]!=':'||dir[2]!='\\')continue;
            string path=Path.Combine(dir,name+".exe");
            if(File.Exists(path)){Component.Local(dir);return path;}
        }
        throw new IOException("Missing / Не найден "+name);
    }
    static string Run(string dir,string tool,string args){
        var si=new ProcessStartInfo(tool,args){UseShellExecute=false,WorkingDirectory=dir,
            CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true};
        si.EnvironmentVariables["GIT_TERMINAL_PROMPT"]="0";
        si.EnvironmentVariables["GIT_NO_REPLACE_OBJECTS"]="1";
        si.EnvironmentVariables["CARGO_NET_OFFLINE"]="true";
        si.EnvironmentVariables["CARGO_TARGET_DIR"]=Path.Combine(dir,"target");
        si.EnvironmentVariables["CARGO_PROFILE_RELEASE_DEBUG"]="0";
        si.EnvironmentVariables["CARGO_PROFILE_RELEASE_STRIP"]="debuginfo";
        si.EnvironmentVariables["RUSTC_WORKSPACE_WRAPPER"]="";
        si.EnvironmentVariables["RUSTC_WRAPPER"]="";
        si.EnvironmentVariables["RUSTUP_AUTO_INSTALL"]="0";
        si.EnvironmentVariables["PATH"]=Path.GetDirectoryName(tool)+";"+si.EnvironmentVariables["PATH"];
        using(var p=new Process{StartInfo=si}){
            var err=new StringBuilder();
            p.ErrorDataReceived+=delegate(object o,DataReceivedEventArgs e){if(e.Data!=null){err.AppendLine(e.Data);if(err.Length>2000)err.Remove(0,err.Length-2000);}};
            p.Start();p.BeginErrorReadLine();
            string result=p.StandardOutput.ReadToEnd();p.WaitForExit();
            if(p.ExitCode!=0)throw new IOException(Path.GetFileName(tool)+" failed / ошибка\n"+err);
            return result.Trim();
        }
    }
    internal static void Prepare(string root,string rev,string v,string work){
        string git=Tool("git");
        if(!System.Text.RegularExpressions.Regex.IsMatch(rev,"^[0-9a-f]{40}$")||
           !System.Text.RegularExpressions.Regex.IsMatch(v,@"^\d+\.\d+\.\d+$")||
           !System.Text.RegularExpressions.Regex.IsMatch(Run(root,git,"remote get-url origin"),@"^https://github\.com/skuza-oss/vodka(\.git)?/?$")||
           Run(root,git,"rev-parse HEAD")!=rev || Run(root,git,"rev-parse refs/tags/v"+v+"^{commit}")!=rev)
            throw new IOException("Unexpected Vodka source or tag / Проверьте репозиторий и тег Vodka");
        Directory.CreateDirectory(work);
        Run(root,git,"archive --format=tar --output=\""+Path.Combine(work,"src.tar")+"\" "+rev);
        Run(work,Path.Combine(Environment.SystemDirectory,"tar.exe"),"-xf src.tar");
        Component.Write(Path.Combine(work,"ds.patch"),Component.Resource("controller.patch"),null);
        Run(work,git,"apply --no-index --whitespace=nowarn --check ds.patch");
        Run(work,git,"apply --no-index --whitespace=nowarn ds.patch");
        Run(work,git,"apply --no-index --reverse --check --whitespace=nowarn ds.patch");
        if(!File.Exists(Path.Combine(work,@"crates\larp-hle\src\modules\gameinput\drive141.rs")))
            throw new IOException("Source patch skipped / Патч не применён");
    }
    static void Clean(string dir) {
        if((File.GetAttributes(dir)&FileAttributes.ReparsePoint)!=0)return;
        foreach(string child in Directory.GetDirectories(dir))Clean(child);
        foreach(string file in Directory.GetFiles(dir))File.Delete(file);
        Directory.Delete(dir);
    }
    internal static byte[] Build(string root,string rev,string version) {
#if TEST
        if(TestBuild!=null)return TestBuild;
#endif
        string work=Component.At("job-"+Guid.NewGuid().ToString("N").Substring(0,12));
        try {
            Prepare(root,rev,version,work);
            Run(work,Tool("cargo"),"build --offline --locked --release -p larp");
            return Component.Read(Path.Combine(work,@"target\release\vodka.exe"));
        } finally {if(Directory.Exists(work))Clean(work);}
    }
#if TEST
    internal static byte[] TestBuild;
#endif
    internal static void Empty(){
        if(Directory.Exists(Component.Home)&&!Directory.EnumerateFileSystemEntries(Component.Home).Any())Directory.Delete(Component.Home);
    }
}
