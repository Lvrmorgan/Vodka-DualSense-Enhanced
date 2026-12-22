using System;
using System.IO;
using System.Threading;
using System.Windows.Forms;
using System.Drawing;
using System.Diagnostics;
using System.Threading.Tasks;
using System.Globalization;
using System.Text;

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
            string last=null,stamp="",info=T("Watching Vodka","Ожидание сборки Vodka");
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
                    if(!c.Installed&&!File.Exists(ReleaseRoute.External))return;
                    string root=c.Installed?c.Root:ReleaseRoute.Source;
                    var f=new FileInfo(Path.Combine(root,@"target\release\vodka.exe"));
                    if(!f.Exists){last=null;stamp="";return;}
                    string key=f.LastWriteTimeUtc.Ticks+"-"+f.Length+"-"+File.GetLastWriteTimeUtc(Path.Combine(root,".launcher-source")).Ticks+"|"+ReleaseRoute.Key(root);
                    if(key==last){stamp=key;return;}
                    if(key!=stamp){stamp=key;return;}
                    working=true;quit.Enabled=retry.Enabled=false;
                    bool changed=false,done=false;
                    info=T("Checking Vodka","Проверка Vodka");
                    await Task.Run(delegate{
                        using(var gate=new Mutex(false,@"Local\VodkaDualSense172Change")){
                            if(!gate.WaitOne(0))return;
                            try {
                                if(!Update.Enabled||Component.Busy())return;
                                var current=new Component(false);
                                if(current.Installed!=c.Installed||current.Root!=c.Root)return;
                                string expected=current.Installed?current.Mod:Encoding.ASCII.GetString(Component.Read(ReleaseRoute.External)).Trim();
                                if(Component.Hash(Component.Read(f.FullName))!=expected){
                                    if(!current.Installed)throw new IOException(T("Verify the external build","Проверьте внешнюю сборку"));
                                    current.Install(true);
                                    expected=new Component(false).Mod;
                                    changed=true;
                                }
                                if(!Update.Enabled)return;
                                changed=ReleaseRoute.Select(root,expected)||changed;
                                done=true;
                            }finally {gate.ReleaseMutex();}
                        }
                    });
                    if(done){
                        last=key;info=T("Patch active","Патч активен");
                        if(changed)icon.ShowBalloonTip(4000,Update.App,info,ToolTipIcon.Info);
                    }
                } catch(Exception ex){
                    if(last!=stamp||info!=ex.Message){last=stamp;info=ex.Message;
                        icon.ShowBalloonTip(5000,Update.App,T("Check status in tray","Откройте состояние в трее"),ToolTipIcon.Warning);}
                }finally {working=false;quit.Enabled=retry.Enabled=true;}
            };
            timer.Start();Application.Run();icon.Visible=false;
        }
    }
}
