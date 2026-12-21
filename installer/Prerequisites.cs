using System;
using System.IO;
using System.Diagnostics;
using System.Collections.Generic;

// Only setup may install system tools. The tray program does not include this code.
internal class Prerequisites {
    internal const string Pinned="1.98.1-x86_64-pc-windows-msvc";
    internal const string Git="Git.Git", Rust="Rustlang.Rustup";
    readonly bool ru;
    readonly Action<string> notify;
    internal Prerequisites(bool russian,Action<string> progress){ru=russian;notify=progress;}
    string T(string en,string r){return ru?r:en;}
    internal virtual string Find(string name){
        if(name=="winget"){
            string exe=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),@"Microsoft\WindowsApps\winget.exe");
            return File.Exists(exe)?exe:null;
        }
        try{return Update.Tool(name);}catch(IOException){return null;}
    }
    internal virtual int Execute(string path,string args,bool probe,out string output){
        var si=new ProcessStartInfo(path,args){
            WorkingDirectory=Environment.SystemDirectory,UseShellExecute=false,CreateNoWindow=true,
            RedirectStandardOutput=true,RedirectStandardError=true,RedirectStandardInput=true
        };
        si.EnvironmentVariables["RUSTUP_AUTO_INSTALL"]="0";
        using(var process=Process.Start(si)){
            process.StandardInput.Close();
            var stdout=process.StandardOutput.ReadToEndAsync();
            var stderr=process.StandardError.ReadToEndAsync();
            if(probe&&!process.WaitForExit(15000)){
                try {process.Kill();} catch(InvalidOperationException){}
                throw new IOException(T("Timed out checking ","Превышено время проверки ")+Path.GetFileName(path));
            }
            process.WaitForExit();
            output=stdout.Result.Trim();
            stderr.Wait();
            return process.ExitCode;
        }
    }
    bool Ready(string path,string args,string expected){
        if(path==null)return false;
        string output;
        return Execute(path,args,true,out output)==0&&output.StartsWith(expected,StringComparison.OrdinalIgnoreCase);
    }
    void Install(string name){
        string winget=Find("winget");
        if(winget==null)throw new IOException(T("WinGet unavailable. Install or update App Installer from Microsoft Store, then try again.",
            "WinGet недоступен. Установите или обновите «Установщик приложений» в Microsoft Store и повторите попытку."));
        notify(T("Installing ","Устанавливаем ")+name+"…");
        RunInstall(winget,"install --exact --id "+name+" --source winget --no-upgrade --silent --disable-interactivity --accept-source-agreements --accept-package-agreements",name);
    }
    void RunInstall(string file,string args,string component){
        string output;
        int code=Execute(file,args,false,out output);
        if(code!=0)throw new IOException(component+" (0x"+code.ToString("X8")+")\n"+
            T("Installation did not complete. Check internet access and Windows prompts, then retry.",
              "Установка не завершена. Проверьте интернет и запросы Windows, затем повторите попытку."));
    }
    internal void Ensure(bool allow){
        notify(T("Checking Git and Cargo…","Проверяем Git и Cargo…"));
        var git=Find("git");
        if(git==null&&allow){Install(Git);git=Find("git");}
        if(!Ready(git,"--version","git version "))throw new IOException(git==null?
            T("Git is missing. Select Install Git and Cargo.","Нет Git. Отметьте «Установить Git и Cargo»."):
            T("Git could not start. Check the existing installation.","Git не запускается. Проверьте установленную версию."));
        var rustup=Find("rustup");
        var cargo=Find("cargo");
        if(rustup==null&&cargo==null&&allow){
            Install(Rust);rustup=Find("rustup");cargo=Find("cargo");
        }
        if(rustup!=null){
            string ignored;
            if(!Ready(rustup,"--version","rustup "))throw new IOException(T("Rustup is not working.","Не удалось запустить Rustup."));
            if(Execute(rustup,"which --toolchain "+Pinned+" cargo",true,out ignored)!=0){
                if(!allow)throw new IOException(T("Select Install Git and Cargo to add Rust 1.98.1.","Для Rust 1.98.1 отметьте «Установить Git и Cargo»."));
                notify(T("Installing Rust 1.98.1 with Cargo…","Устанавливаем Rust 1.98.1 с Cargo…"));
                RunInstall(rustup,"toolchain install "+Pinned+" --profile minimal --component rustfmt,clippy --no-self-update","Rust 1.98.1");
                cargo=Find("cargo");
            }
        }
        if(!Ready(cargo,rustup!=null?"+"+Pinned+" --version":"--version","cargo 1.98.1 "))
            throw new IOException(T("Cargo 1.98.1 unavailable. Check Rustup and the Cargo path. Existing installations were not replaced.",
                "Cargo 1.98.1 недоступен. Проверьте Rustup и путь к Cargo. Установленные программы не заменялись."));
        notify(T("Git and Cargo ready. Preparing patch…","Git и Cargo готовы. Подготавливаем патч…"));
    }
}
