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
    [STAThread] static void Main(string[] args){
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        bool first;
        using(var mutex=new Mutex(true,@"Local\VodkaDualSense172Tray",out first))
        using(var wake=new EventWaitHandle(false,EventResetMode.AutoReset,@"Local\DualSenseEnhancedOpen"))
        using(var stream=new MemoryStream(Component.Resource("pad.ico")))
        using(var logo=new Icon(stream,96,96))
        using(var small=new Icon(logo,16,16))
        using(var icon=new NotifyIcon{Icon=small,Text=Update.App})
        using(var panel=new Dashboard(ru,logo))
        using(var timer=new System.Windows.Forms.Timer{Interval=1500}){
            if(!first){wake.Set();return;}
            if(!Update.Available)return;
            var menu=new ContextMenuStrip();
            string last=null,stamp="",info=T("Watching Vodka","Ожидание сборки Vodka");
            bool working=false,waiting=false;
            panel.Retry=delegate{if(!working){last=null;stamp="";panel.Set(0,null);}};
            panel.Quit=delegate{if(!working)Application.Exit();};
            menu.Items.Add(T("Open","Открыть"),null,delegate{panel.Open();});
            var retry=menu.Items.Add(T("Check again","Проверить снова"),null,delegate{panel.Retry();});
            var quit=menu.Items.Add(T("Exit","Выход"),null,delegate{panel.Quit();});
            icon.MouseClick+=delegate(object sender,MouseEventArgs e){if(e.Button==MouseButtons.Left)panel.Open();};
            icon.BalloonTipClicked+=delegate{panel.Open();};
            icon.ContextMenuStrip=menu;icon.Visible=true;
            timer.Tick+=async delegate{
                if(wake.WaitOne(0))panel.Open();
                if(working)return;
                try {
                    if(!Update.Available){Application.Exit();return;}
                    if(Component.Busy()||Process.GetProcessesByName("cargo").Length!=0){
                        if(!waiting)panel.Set(2,null);
                        waiting=true;last=null;stamp="";return;
                    }
                    if(waiting){waiting=false;panel.Set(0,null);}
                    var c=new Component(false);
                    if(!ReleasePatch.Installed&&!File.Exists(ReleaseRoute.External))throw new IOException(T("Patch not installed","Патч не установлен"));
                    string root=c.Installed?c.Root:ReleaseRoute.Source;
                    var f=new FileInfo(Path.Combine(root,@"target\release\vodka.exe"));
                    string key=(f.Exists?f.LastWriteTimeUtc.Ticks+"-"+f.Length:"missing")+"-"+File.GetLastWriteTimeUtc(Path.Combine(root,".launcher-source")).Ticks+"|"+ReleasePatch.Key(root);
                    if(key==last){stamp=key;return;}
                    if(key!=stamp){stamp=key;panel.Set(0,null);return;}
                    working=true;quit.Enabled=retry.Enabled=false;
                    bool changed=false,done=false;
                    info=T("Checking Vodka","Проверка Vodka");
                    await Task.Run(delegate{
                        using(var gate=new Mutex(false,@"Local\VodkaDualSense172Change")){
                            if(!gate.WaitOne(0))return;
                            try {
                                if(!Update.Available||Component.Busy())return;
                                done=ReleasePatch.Process(root,ru,out changed);
                            }finally {gate.ReleaseMutex();}
                        }
                    });
                    if(done){
                        last=key;info=T("Patch active","Патч активен");
                        panel.Set(1,null);
                        if(changed)icon.ShowBalloonTip(4000,Update.App,info,ToolTipIcon.Info);
                    }
                } catch(Exception ex){
                    panel.Set(3,ex.Message);
                    if(last!=stamp||info!=ex.Message){last=stamp;info=ex.Message;
                        icon.ShowBalloonTip(5000,Update.App,T("Auto-patch stopped. Check status in tray","Автопатч остановлен. Проверьте состояние в трее"),ToolTipIcon.Warning);}
                }finally {working=false;quit.Enabled=retry.Enabled=true;}
            };
            if(args.Length==0||args[0]!="--tray")panel.Open();
            timer.Start();Application.Run();icon.Visible=false;
        }
    }
}
