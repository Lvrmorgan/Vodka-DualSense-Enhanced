using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Text.RegularExpressions;
using System.Windows.Forms;
[assembly:System.Reflection.AssemblyTitle("DualSense Enhanced")]
[assembly:System.Reflection.AssemblyProduct("DualSense Enhanced")]
[assembly:System.Reflection.AssemblyDescription("Vodka • DualSense USB")]
[assembly:System.Reflection.AssemblyFileVersion("1.7.3.0")]
sealed class Dashboard:Form {
    readonly bool ru;
    readonly float scale;
    readonly Bitmap logo,brand;
    readonly Button check,folder,exit;
    string title,detail,version="—",backup="—",path,problem;
    int state;
    public Action Retry,Quit;
    string T(string en,string r){return ru?r:en;}
    static Color C(int rgb){return Color.FromArgb(255,Color.FromArgb(rgb));}
    int S(int n){return (int)Math.Round(n*scale);}
    Button Make(string label,int x,int y,int w,int bg,Action fn){
        var b=new Button{Text=label,FlatStyle=FlatStyle.Flat,BackColor=C(bg),ForeColor=Color.White,
            Cursor=Cursors.Hand,Font=new Font("Segoe UI Semibold",S(14),GraphicsUnit.Pixel)};
        b.FlatAppearance.BorderSize=0;b.SetBounds(S(x),S(y),S(w),S(42));
        b.Click+=delegate{fn();};Controls.Add(b);return b;
    }
    public Dashboard(bool russian,Icon icon){
        ru=russian;Icon=icon;
        using(var stream=new MemoryStream(Component.Resource("pad.png")))
        using(var png=Image.FromStream(stream))logo=new Bitmap(png);
        using(var stream=new MemoryStream(Component.Resource("gta.png")))
        using(var png=Image.FromStream(stream))brand=new Bitmap(png);
        Text="DualSense Enhanced";StartPosition=FormStartPosition.CenterScreen;
        FormBorderStyle=FormBorderStyle.FixedSingle;MaximizeBox=false;DoubleBuffered=true;
        AutoScaleMode=AutoScaleMode.None;
        using(var g=CreateGraphics())scale=Math.Max(1,g.DpiX/96);
        ClientSize=new Size(S(534),S(482));BackColor=C(0x101421);
        check=Make(T("Check patch","Проверить патч"),24,301,184,0x8541b7,delegate{if(Retry!=null)Retry();});
        folder=Make(T("Vodka folder","Папка Vodka"),220,301,150,0x273249,delegate{
            if(problem!=null){MessageBox.Show(this,problem,Text);return;}
            try{if(Directory.Exists(path))Process.Start(new ProcessStartInfo(path){UseShellExecute=true});}
            catch(Exception ex){MessageBox.Show(this,ex.Message,Text);}
        });
        Make(T("Hide to tray","В трей"),382,301,128,0x273249,Hide);
        exit=Make(T("Exit","Выход"),423,354,87,0x101421,delegate{if(Quit!=null)Quit();});
        exit.ForeColor=C(0xb3c5e1);
        foreach(Control control in Controls)control.Top+=S(76);
        FormClosing+=delegate(object o,FormClosingEventArgs e){if(e.CloseReason==CloseReason.UserClosing){e.Cancel=true;Hide();}};
        Resize+=delegate{if(WindowState==FormWindowState.Minimized)Hide();};
        Set(0,null);
    }
    public void Open(){if(!Visible)Show();WindowState=FormWindowState.Normal;Activate();}
    public void Set(int value,string error){
        if(String.IsNullOrEmpty(error))error=null;
        state=value;problem=error;path=null;version=backup="—";
        try{
            string file=ReleasePatch.Marker(ReleaseRoute.Source);
            path=Path.GetDirectoryName(file);
            var match=Regex.Match(File.ReadAllText(file),@"(?m)^tag=v(\d+\.\d+\.\d+)\r?$");
            if(match.Success){
                version=match.Groups[1].Value;
                backup=File.Exists(Path.Combine(ReleasePatch.Folder(version),"stock.exe.bak"))?T("Saved","Есть"):T("Not found","Нет");
            }
        }catch(Exception){}
        check.Enabled=value!=0&&value!=2;exit.Enabled=value!=0;
        folder.Text=error==null?T("Vodka folder","Папка Vodka"):T("Details","Подробнее");
        folder.Enabled=error!=null||Directory.Exists(path);
        title=value==1?T("Patch installed","Патч установлен"):value==2?T("Waiting for exit","Ожидание завершения"):
            value==3?T("Check failed","Проверка не пройдена"):T("Checking Vodka","Проверка Vodka");
        detail=value==1?T("Verified at ","Проверено в ")+DateTime.Now.ToString("HH:mm:ss"):
            value==2?T("Check resumes after Vodka or Cargo exits.","Проверка продолжится после выхода из Vodka или Cargo."):
            value==3?T("Open Details to see the cause.","Нажмите «Подробнее», чтобы узнать причину."):
            T("Checking version and build integrity…","Сверяем версию и контрольную сумму…");
        Invalidate();
    }
    protected override void OnPaint(PaintEventArgs e){
        var g=e.Graphics;g.ScaleTransform(scale,scale);g.SmoothingMode=SmoothingMode.AntiAlias;
        g.SetClip(new Rectangle(0,0,534,176));
        using(var fill=new LinearGradientBrush(new Point(0,-1),new Point(0,178),C(0x281854),C(0x17142e))){
            fill.InterpolationColors=new ColorBlend{Colors=new[]{C(0x211853),C(0xa34396),C(0xff827a),C(0x762862),C(0x101421)},Positions=new[]{0f,.46f,.68f,.81f,1f}};
            g.FillRectangle(fill,0,0,534,176);
        }
        using(var shade=new LinearGradientBrush(new Point(-1,0),new Point(425,0),C(0x13152d),Color.FromArgb(0,23,16,47))){
            shade.Blend=new Blend{Positions=new[]{0f,.53f,.68f,.84f,1f},Factors=new[]{0f,.20f,.37f,.86f,1f}};
            g.FillRectangle(shade,0,0,423,176);
        }
        g.InterpolationMode=InterpolationMode.HighQualityBicubic;
        g.DrawImage(brand,new Rectangle(21,12,106,81),833,272,780,596,GraphicsUnit.Pixel);
        g.DrawImage(logo,282,-27,230,230);
        g.ResetClip();
        LabelAt(g,"DualSense Enhanced",20,94,26,0xffffff,true);
        LabelAt(g,"VODKA    /    USB    •    1.7.3",23,136,12,0xffcdde,true);
        g.TranslateTransform(0,76);
        int accent=state==1?0x55e2b4:state==3?0xff997e:0x90baff;
        using(var pen=new SolidBrush(C(accent)))g.FillEllipse(pen,27,132,12,12);
        LabelAt(g,title,50,120,23,accent,true);LabelAt(g,detail,50,154,14,0xb3c5e1,false);
        using(var bg=new SolidBrush(C(0x1b2234)))g.FillRectangle(bg,24,198,486,82);
        using(var pen=new Pen(C(0x36425e)))g.DrawLine(pen,260,214,260,264);
        LabelAt(g,T("Runner","Раннер"),42,210,14,0xa9bada,false);LabelAt(g,"Vodka "+version,42,234,19,0xffffff,true);
        LabelAt(g,T("Original backup","Копия оригинала"),280,210,14,0xa9bada,false);LabelAt(g,backup,280,234,19,0xffffff,true);
        LabelAt(g,T("Closing this window keeps auto-patch running.","При закрытии окна автопатч останется в трее."),23,367,13,0xa9bada,false);
    }
    static void LabelAt(Graphics g,string text,int x,int y,int size,int color,bool bold){
        using(var font=new Font(bold?"Segoe UI Semibold":"Segoe UI",size,GraphicsUnit.Pixel))
        using(var brush=new SolidBrush(C(color)))g.DrawString(text,font,brush,x,y);
    }
    protected override void Dispose(bool disposing){if(disposing&&logo!=null)logo.Dispose();if(disposing&&brand!=null)brand.Dispose();base.Dispose(disposing);}
}
