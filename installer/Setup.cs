using System;
using System.IO;
using System.Windows.Forms;
using System.Drawing;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;

sealed class Setup:Form {
    bool ru=Profile.Russian(CultureInfo.CurrentUICulture),working,found;
    readonly CheckBox usb=new CheckBox(),art=new CheckBox(),auto=new CheckBox();
    readonly TextBox vodka=new TextBox(),game=new TextBox();
    readonly Button install=new Button(),repair=new Button(),remove=new Button(),pickUsb=new Button(),pickGame=new Button();
    readonly Label first=new Label(),second=new Label(),hint=new Label(),status=new Label(),badgeU=new Label(),badgeA=new Label();
    readonly ComboBox language=new ComboBox();
    readonly CheckBox tools=new CheckBox(),desktop=new CheckBox(),signIn=new CheckBox();
    readonly ProgressBar progress=new ProgressBar();
    readonly Color navy=Color.FromArgb(18,31,62),blue=Color.FromArgb(35,85,217),grey=Color.FromArgb(76,93,121);
    string stateU,stateA;
    string T(string en,string r){return ru?r:en;}
    [STAThread] static void Main(){
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        try{Application.Run(new Setup());}catch(Exception ex){MessageBox.Show(ex.Message,global::Update.App);}
    }
    void Put(Control parent,Control c,int x,int y,int w,int h){
        c.SetBounds(x,y,w,h);parent.Controls.Add(c);
    }
    void Style(Button b,Color back,Color fore){
        b.FlatStyle=FlatStyle.Flat;b.FlatAppearance.BorderSize=0;b.BackColor=back;b.ForeColor=fore;b.Cursor=Cursors.Hand;
    }
    void Row(CheckBox box,Label desc,Label badge,TextBox path,Button pick,int y){
        var card=new Panel{BackColor=Color.White};
        Put(this,card,20,y,680,112);
        box.Font=new Font("Segoe UI",11,FontStyle.Bold);
        Put(card,box,16,8,476,28);
        badge.TextAlign=ContentAlignment.MiddleRight;badge.Font=new Font("Segoe UI",9,FontStyle.Bold);
        Put(card,badge,493,9,169,26);
        desc.ForeColor=grey;
        Put(card,desc,37,39,634,24);
        Put(card,path,37,70,510,30);
        Style(pick,Color.FromArgb(229,237,255),blue);
        Put(card,pick,556,66,106,33);
        pick.Click+=delegate{
            using(var dlg=new FolderBrowserDialog{Description=desc.Text,ShowNewFolderButton=false}){
                if(Directory.Exists(path.Text))dlg.SelectedPath=path.Text;
                if(dlg.ShowDialog(this)==DialogResult.OK)path.Text=dlg.SelectedPath;
            }
        };
        box.CheckedChanged+=delegate{path.Enabled=pick.Enabled=box.Checked&&!path.ReadOnly;};
        path.Enabled=pick.Enabled=false;
    }
    Setup(){
        Text="DualSense Enhanced    /    Vodka";Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        Font=new Font("Segoe UI",10);ForeColor=navy;
        BackColor=Color.FromArgb(240,244,251);
        AutoScaleMode=AutoScaleMode.Dpi;AutoScaleDimensions=new SizeF(96,96);
        FormBorderStyle=FormBorderStyle.FixedDialog;MaximizeBox=false;StartPosition=FormStartPosition.CenterScreen;
        ClientSize=new Size(720,675);
        var head=new Panel{BackColor=navy};
        Put(this,head,0,0,720,104);
        var pic=new PictureBox{SizeMode=PictureBoxSizeMode.Zoom};
        using(var stream=new MemoryStream(Component.Resource("preview.png")))
        using(var img=Image.FromStream(stream))pic.Image=new Bitmap(img);
        Put(head,pic,23,15,108,73);
        Put(head,new Label{Text="DualSense Enhanced",Font=new Font("Segoe UI",18,FontStyle.Bold),ForeColor=Color.White},150,16,390,43);
        Put(head,new Label{Text="VODKA   /   USB     •     v1.7.3     •     Windows x64",ForeColor=Color.FromArgb(172,202,255)},153,60,401,28);
        language.DropDownStyle=ComboBoxStyle.DropDownList;
        language.Items.AddRange(new object[]{"English","Русский"});
        language.SelectedIndex=ru?1:0;
        Put(head,language,565,35,132,30);
        language.SelectedIndexChanged+=delegate{ru=language.SelectedIndex==1;Translate();};
        Row(usb,first,badgeU,vodka,pickUsb,120);
        Row(art,second,badgeA,game,pickGame,242);
        var card=new Panel{BackColor=Color.White};
        Put(this,card,20,364,680,165);
        auto.Font=new Font("Segoe UI",10,FontStyle.Bold);
        Put(card,auto,16,7,651,28);
        hint.ForeColor=grey;Put(card,hint,37,36,631,25);
        Put(card,desktop,37,61,334,28);Put(card,signIn,375,61,291,28);
        tools.Font=auto.Font;Put(card,tools,16,97,651,28);
        var note=new Label{ForeColor=grey,Name="toolsHint"};
        Put(card,note,37,128,631,30);
        Put(this,status,25,540,675,54);
        Put(this,progress,21,596,678,4);progress.Visible=false;
        Style(remove,Color.White,Color.FromArgb(171,42,56));Style(repair,Color.White,blue);Style(install,blue,Color.White);
        install.Font=new Font("Segoe UI",10,FontStyle.Bold);
        Put(this,remove,20,612,168,43);Put(this,repair,330,612,155,43);Put(this,install,495,612,205,43);
        remove.Click+=delegate{Run(2);};repair.Click+=delegate{Run(1);};install.Click+=delegate{Run(0);};
        usb.CheckedChanged+=delegate{tools.Enabled=auto.Enabled=usb.Checked;if(!usb.Checked)tools.Checked=auto.Checked=false;};
        auto.CheckedChanged+=delegate{
            desktop.Enabled=signIn.Enabled=auto.Checked;
            if(!auto.Checked)desktop.Checked=signIn.Checked=false;
        };
        FormClosing+=delegate(object s,FormClosingEventArgs e){if(working)e.Cancel=true;};
        LoadState();
    }
    void Badge(Label b,string s){
        b.ForeColor=s=="OK"?Color.SeaGreen:s=="—"?grey:Color.Firebrick;
        b.Text=Profile.Status(s,ru);
    }
    void Translate(){
        language.AccessibleName=T("Language","Язык");
        usb.Text=T("DualSense over USB","Поддержка DualSense по USB");
        art.Text=T("Replace the Xbox image with DualSense","Заменить изображение Xbox на DualSense");
        first.Text=T("Vodka release folder with vodka.exe and .al-release.txt","Папка релиза Vodka с файлами vodka.exe и .al-release.txt");
        second.Text=T(@"Game folder with the original data\ttdb\ui\platform.ttpf",@"Папка Game с оригинальным файлом data\ttdb\ui\platform.ttpf");
        pickUsb.Text=pickGame.Text=T("Browse…","Обзор…");
        auto.Text=T("Auto-patch after Vodka updates","Автопатч после обновления Vodka");
        hint.Text=T("Starts in the tray now. Choose how to launch it next time.","Запустится в трее. Выберите, как открывать помощник в дальнейшем.");
        desktop.Text=T("DualSense Enhanced desktop shortcut","Создать ярлык на рабочем столе");
        signIn.Text=T("Start at Windows sign-in","Автозапуск при входе в Windows");
        tools.Text=T("Install Git and Cargo if missing","Установить Git и Cargo, если их нет");
        tools.Parent.Controls["toolsHint"].Text=T("Uses WinGet and Rustup. Downloads require internet access.",
            "Загрузка через WinGet и Rustup. Для скачивания нужен интернет.");
        Badge(badgeU,stateU);Badge(badgeA,stateA);
        status.Text=found?T("Repair checks installed components. Remove all restores the original files and disables the helper.",
            "Починка проверяет установленные компоненты. Удаление возвращает оригиналы и отключает помощник."):
            T("Close the game. USB requires a clean Vodka 0.9.1 build, Git and Cargo. Local compilation takes several minutes.",
            "Закройте игру. Для USB нужны чистая Vodka 0.9.1, Git и Cargo. Сборка на этом компьютере займёт несколько минут.");
        remove.Text=T("Remove all","Удалить всё");repair.Text=T("Repair","Починить");
        install.Text=found?T("Apply","Применить"):T("Install","Установить");
    }
    void LoadState(){
        var u=new Component(false);var a=new Component(true);
        var dirs=Profile.Detect(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData));
        bool release=ReleasePatch.Installed;
        found=release||u.Installed||a.Installed;
        usb.Checked=art.Checked=false;
        vodka.ReadOnly=release||u.Installed;game.ReadOnly=a.Installed;
        usb.Enabled=!release&&!u.Installed;art.Enabled=!a.Installed;
        usb.Checked=release||u.Installed||!found;art.Checked=a.Installed;
        vodka.Text=u.Root??Path.GetDirectoryName(ReleasePatch.Marker(null));
        game.Text=a.Root??dirs.GameFolder??"";
        tools.Enabled=auto.Enabled=usb.Checked;auto.Checked=usb.Checked&&(global::Update.Enabled||File.Exists(global::Update.Helper)||global::Update.Shortcut);
        desktop.Enabled=signIn.Enabled=auto.Checked;
        desktop.Checked=auto.Checked&&global::Update.Shortcut;
        signIn.Checked=auto.Checked&&global::Update.Enabled;
        remove.Enabled=found||global::Update.Enabled||File.Exists(global::Update.Helper);repair.Enabled=found;
        stateU=release?ReleasePatch.Status():u.Installed?"Remove old / Удалите старую":u.Status();stateA=a.Status();Translate();
    }

    async void Run(int action){
        if(working)return;
        string result="";
        try{
            bool useUsb=usb.Checked,useImage=art.Checked,watch=auto.Checked&&useUsb&&action!=2;
            bool start=watch&&signIn.Checked,link=watch&&desktop.Checked;
            bool provision=tools.Checked&&useUsb&&action!=2&&(action==0||!usb.Enabled);
            if(!useUsb&&!useImage&&action==0)throw new IOException(T("Select a component","Выберите компонент"));
            string u=vodka.Text.Trim(),a=game.Text.Trim();
            string msg=action==2?T("Disable auto-patch, restore originals and remove all components?","Отключить автопатч, вернуть оригиналы и удалить все компоненты?"):
                action==1?T("Repair installed components?","Починить установленные компоненты?"):T("Apply selected options?","Применить настройки?");
            if(useUsb)msg+="\n\n"+u;
            if(useUsb&&action!=2)msg+=T("\nBuild scripts may run as your user. Continue only with trusted Vodka sources.","\nСборка выполняется от вашего имени. Продолжайте только при доверии к исходникам Vodka.");
            if(useUsb&&action!=2)msg+=T("\nDownloads source and dependencies for a local build. The original EXE is backed up.","\nСкачает исходники и зависимости для локальной сборки. Оригинал EXE сохранится отдельно.");
            if(useImage)msg+="\n\n"+a;
            if(provision)msg+=T("\n\nInstall missing Git and Rust with Cargo via WinGet and Rustup? Continuing accepts their source and package agreements. Windows may request permission. Tools remain after patch removal.",
                "\n\nУстановить недостающие Git и Rust с Cargo через WinGet и Rustup? Продолжая, вы принимаете условия источника и пакетов. Windows может запросить подтверждение. Инструменты останутся после удаления патча.");
            if(watch){
                msg+=T("\n\nStart the tray helper and allow automatic local builds of trusted Vodka updates?","\n\nЗапустить помощник в трее и разрешить локальную сборку доверенных обновлений Vodka?");
                msg+=start?T("\nWindows startup enabled.","\nАвтозапуск при входе включён."):T("\nManual launch.","\nРучной запуск.");
                msg+=link?T("\nDesktop shortcut enabled.","\nБудет создан ярлык DualSense Enhanced на рабочем столе."):T("\nNo desktop shortcut.","\nБез ярлыка на рабочем столе.");
            }
            else if(global::Update.Enabled)msg+=T("\n\nDisable auto-patch.","\n\nАвтопатч будет отключён.");
            if(MessageBox.Show(this,msg,Text,MessageBoxButtons.OKCancel,MessageBoxIcon.Question)!=DialogResult.OK)return;
            working=true;Enabled=false;progress.Style=ProgressBarStyle.Marquee;progress.Visible=true;
            status.Text=action==2?T("Restoring originals…","Возвращаем оригиналы…"):T("Checking files and preparing components. Please wait…","Проверяем файлы и готовим компоненты. Дождитесь завершения…");
            await Task.Run(delegate{
                using(var gate=new Mutex(false,@"Local\VodkaDualSense172Change")){
                    if(!gate.WaitOne(0))throw new IOException(T("Wait for the active build.","Дождитесь завершения сборки."));
                    try{
                        if(Component.Busy()||System.Diagnostics.Process.GetProcessesByName("cargo").Length>0)
                            throw new IOException(T("Close Vodka and wait for builds to finish.","Закройте Vodka и дождитесь завершения сборки."));
                        var driver=new Component(false);var image=new Component(true,useImage?a:null);
                        if(action==2){
                            if(global::Update.Enabled||File.Exists(global::Update.Helper)||global::Update.Shortcut)global::Update.Configure(false);
                            ReleasePatch.Remove();
                            if(driver.Installed)ReleaseRoute.Restore(driver.Root);
                            driver.Remove();image.Remove();global::Update.Empty();
                        } else {
                            if(driver.Installed)throw new IOException(T("Remove the old source patch first.","Сначала удалите старый патч через «Удалить всё»."));
                            if(provision||(useUsb&&!ReleasePatch.Installed&&action==0)){
                                new Prerequisites(ru,delegate(string text){
                                    BeginInvoke(new Action(delegate{status.Text=text;}));
                                }).Ensure(provision);
                            }
                            if(!watch&&(global::Update.Enabled||File.Exists(global::Update.Helper)||global::Update.Shortcut))global::Update.Configure(false);
                            if(watch){global::Update.Tool("git");global::Update.Tool("cargo");}
                            if(useUsb&&(action==0||ReleasePatch.Installed))ReleasePatch.Install(u,ru);
                            if(useImage&&(action==0||image.Installed))image.Install();
                            if(watch&&ReleasePatch.Installed)global::Update.Configure(true,start,link);
                        }
                    }finally{gate.ReleaseMutex();}
                }
            });
            result=action==2?T("Uninstalled","Патч удалён"):T("Done","Готово");
        }catch(Exception ex){result=ex.Message+T("\nCheck component status. Completed steps are retained.","\nПроверьте состояние компонентов. Завершённые изменения сохранены.");}
        finally{
            if(working){working=false;Enabled=true;progress.Visible=false;try{LoadState();}catch(Exception ex){result+="\n"+ex.Message;}}
        }
        MessageBox.Show(this,result,Text);
    }
}
