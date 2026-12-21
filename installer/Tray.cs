using System;
using System.IO;
using System.Threading;
using System.Windows.Forms;
using System.Drawing;
using System.Diagnostics;
using System.Threading.Tasks;
using System.Globalization;

class Tray {
    static bool ru=CultureInfo.CurrentUICulture.TwoLetterISOLanguageName=="ru";
    static string T(string en,string r){return ru?r:en;}
    [STAThread] static void Main(){
        bool first;
        using(var mutex=new Mutex(true,@"Local\VodkaDualSense172Tray",out first))
        using(var icon=new NotifyIcon{Icon=SystemIcons.Application,Text=Update.App})
        using(var timer=new System.Windows.Forms.Timer{Interval=1500}){
            if(!first||!Update.Enabled)return;
            var menu=new ContextMenuStrip();
            string last="",stamp="",info=T("Watching Vodka","Ожидание сборки Vodka");
            bool working=false;
            menu.Items.Add(T("Status","Состояние"),null,delegate{MessageBox.Show(info,Update.App);});
            var retry=menu.Items.Add(T("Check again","Проверить снова"),null,delegate{last="";stamp="";});
            var quit=menu.Items.Add(T("Exit until next sign-in","Выход до следующего входа"),null,delegate{Application.Exit();});
            icon.ContextMenuStrip=menu;icon.Visible=true;
            timer.Tick+=async delegate{
                if(working)return;
                try {
                    if(!Update.Enabled){Application.Exit();return;}
                    if(Component.Busy()||Process.GetProcessesByName("cargo").Length!=0){stamp="";return;}
                    var c=new Component(false);
                    if(!c.Installed)return;
                    var f=new FileInfo(c.Target);
                    if(!f.Exists)return;
                    string key=f.LastWriteTimeUtc.Ticks+"-"+f.Length+"-"+File.GetLastWriteTimeUtc(Path.Combine(c.Root,".launcher-source")).Ticks;
                    if(key==last)return;
                    if(key!=stamp){stamp=key;return;}
                    if(Component.Hash(Component.Read(c.Target))==c.Mod){last=key;return;}
                    string ver;
                    string rev=Component.Revision(c.Root,out ver);
                    working=true;quit.Enabled=retry.Enabled=false;
                    info=T("Building for Vodka ","Сборка для Vodka ")+ver;
                    icon.ShowBalloonTip(4000,Update.App,info,ToolTipIcon.Info);
                    await Task.Run(delegate{
                        using(var gate=new Mutex(false,@"Local\VodkaDualSense172Change")){
                            if(!gate.WaitOne(0))return;
                            try {if(Update.Enabled)new Component(false).Install(true);}
                            finally {gate.ReleaseMutex();}
                        }
                    });
                    if(new Component(false).Status()=="OK"){
                        last=key;info=T("Patch applied","Патч установлен");
                        icon.ShowBalloonTip(4000,Update.App,info,ToolTipIcon.Info);
                    }
                } catch(Exception ex){
                    if(last!=stamp){last=stamp;info=ex.Message;
                        icon.ShowBalloonTip(5000,Update.App,T("Check status in tray","Откройте состояние в трее"),ToolTipIcon.Warning);}
                }finally {working=false;quit.Enabled=retry.Enabled=true;}
            };
            timer.Start();Application.Run();icon.Visible=false;
        }
    }
}
