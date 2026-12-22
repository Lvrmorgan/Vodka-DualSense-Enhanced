using System;
using System.IO;
using System.Globalization;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;

[DataContract]
internal sealed class Links {
    [DataMember] internal string vodka {get;set;}
}

[DataContract]
internal sealed class Profile {
    [DataMember] internal string VodkaRoot;
    [DataMember] internal string VodkaInstallDir {get;set;}
    [DataMember] internal string CustomRunnersDir {get;set;}
    [DataMember] internal Links LinkedRunners {get;set;}
    [DataMember] internal string GameFolder;
    internal static bool Russian(CultureInfo culture){return culture.TwoLetterISOLanguageName=="ru";}
    internal static string Status(string s,bool ru){
        if(s=="OK")return ru?"Установлено":"Installed";
        if(s=="—")return ru?"Не установлено":"Not installed";
        var parts=s.Split(new[]{" / "},StringSplitOptions.None);
        return parts[ru&&parts.Length>1?1:0];
    }
    static string Find(string candidate,string marker,string child){
        try{
            if(String.IsNullOrWhiteSpace(candidate)||candidate.Length<3||candidate[1]!=':'||
              (candidate[2]!='\\'&&candidate[2]!='/'))return null;
            string dir=Path.GetFullPath(candidate);
            Component.Local(dir);
            if(File.Exists(Path.Combine(dir,marker)))return dir;
            dir=Path.Combine(dir,child);
            Component.Local(dir);
            if(File.Exists(Path.Combine(dir,marker)))return dir;
        }catch(Exception){}
        return null;
    }
    internal static Profile Detect(string local){
        var result=new Profile();
        string home=Path.Combine(local,"AmericasLauncher");
        try{
            var file=new FileInfo(Path.Combine(home,"config.json"));
            Component.Local(home);
            if(file.Exists&&file.Length<4194304&&(file.Attributes&FileAttributes.ReparsePoint)==0){
                using(var reader=file.OpenText())
                using(var input=new MemoryStream(System.Text.Encoding.UTF8.GetBytes(reader.ReadToEnd()))){
                    var cfg=(Profile)new DataContractJsonSerializer(typeof(Profile)).ReadObject(input);
                    result.VodkaRoot=Find(cfg.VodkaRoot,".launcher-source","vodka");
                    if(!String.IsNullOrWhiteSpace(cfg.CustomRunnersDir))
                        result.VodkaRoot=Find(Path.Combine(cfg.CustomRunnersDir,@"sources\vodka"),".launcher-source","vodka")??result.VodkaRoot;
                    result.GameFolder=Find(cfg.GameFolder,@"data\ttdb\ui\platform.ttpf","Game");
                }
            }
        }catch(Exception){}
        if(result.VodkaRoot==null)result.VodkaRoot=Find(Path.Combine(home,@"sources\vodka"),".launcher-source","vodka");
        return result;
    }
}
