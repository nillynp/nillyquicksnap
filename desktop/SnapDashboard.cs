using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Runtime.InteropServices;
namespace NillyQuickSnap {
    internal sealed partial class Dashboard : Form {
        internal readonly SnapProfile Profile;
        private SnapProfile.Preferences Pref {get{return Profile.Options;}}
        private bool Dark {get{return Pref.Dark;}}
        private Color Surface {get{return Dark?Color.FromArgb(37,40,49):Color.FromArgb(234,238,245);}}
        private Color Card {get{return Dark?Color.FromArgb(30,32,39):Color.White;}}
        private Color Ink {get{return Dark?Color.FromArgb(242,244,247):Color.FromArgb(25,29,39);}}
        private Color Orange {get{return Dark?Color.FromArgb(252,150,31):Color.FromArgb(211,103,7);}}
        private Color Muted {get{return Dark?Color.FromArgb(166,177,196):Color.FromArgb(78,93,119);}}
        private Color Line {get{return Dark?Color.FromArgb(55,60,72):Color.FromArgb(210,217,228);}}
        private AkButton _theme,_start;
        private AkButton[] modes=new AkButton[2], delays=new AkButton[3];
        private NillyHub.ConsentBox _edit,_save;
        private Label _title,_subtitle,_status;
        private Panel _art,_footer;
        [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr w,int key, ref int val,int len);
        private void UpdateTitleBar(){try{int val=Dark?1:0;if(DwmSetWindowAttribute(Handle,20,ref val,4)!=0)DwmSetWindowAttribute(Handle,19,ref val,4);}catch{}}
        private AkButton Btn(Control host,int x,int y,int w,int h,string text,AkIcon icon,Action click){
            var b=new AkButton{Text=text,Bounds=new Rectangle(x,y,w,h),Radius=9,Icon=icon,Kind=AkKind.Secondary,Font=new Font("Segoe UI",9.25f,FontStyle.Bold),Cursor=Cursors.Hand};
            b.Click+=delegate{click();};host.Controls.Add(b);return b;
        }
        private Label Caption(Control host,string text,int x,int y,int w,int h,float size,string tag,bool center){
            var l=new Label{Text=text,Bounds=new Rectangle(x,y,w,h),Tag=tag,Font=new Font("Segoe UI",size,tag=="muted"?FontStyle.Regular:FontStyle.Bold),TextAlign=center?ContentAlignment.MiddleCenter:ContentAlignment.MiddleLeft,UseMnemonic=false};
            host.Controls.Add(l);return l;
        }
        internal Dashboard(SnapProfile profile,Action<int,bool,bool> capture){
            Profile=profile;_signed=Profile.Member;
            Text="NillyQuickSnap";ClientSize=new Size(832,504);FormBorderStyle=FormBorderStyle.FixedSingle;MaximizeBox=false;
            AutoScaleMode=AutoScaleMode.None;StartPosition=FormStartPosition.CenterScreen;DoubleBuffered=true;
            try{Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);}catch{}
            _topBar=new Panel{Bounds=new Rectangle(0,0,832,62)};
            Controls.Add(_topBar);BuildSuiteBar();
            _topBar.Paint+=delegate(object o,PaintEventArgs e){using(var p=new Pen(Line))e.Graphics.DrawLine(p,0,61,831,61);};
            Btn(_topBar,559,13,143,35,"Φάκελος λήψεων",AkIcon.Folder,delegate{OpenFolder(Profile);});
            _theme=Btn(_topBar,711,13,36,35,"",AkIcon.Sun,ChangeTheme);
            _art=new Panel{Bounds=new Rectangle(16,78,458,362)};
            Controls.Add(_art);
            _art.Paint+=PaintArt;
            _title=Caption(_art,"",5,160,448,40,17,"ink",true);
            _subtitle=Caption(_art,"",5,201,448,26,10,"muted",true);
            _start=Btn(_art,132,248,194,44,"Νέα λήψη",AkIcon.Plus,delegate{
                if(Busy)return;
                capture(new[]{0,3,5}[Pref.Delay],Pref.Edit,Pref.Full);
            });
            _start.Kind=AkKind.Primary;_start.Font=new Font("Segoe UI",10.5f,FontStyle.Bold);
            AcceptButton=_start;
            Caption(_art,"Ctrl + Alt + S    ·    Γρήγορη λήψη",10,302,438,24,9,"muted",true);
            Caption(this,"ΠΕΡΙΟΧΗ ΛΗΨΗΣ",500,89,305,23,8.5f,"section",false);
            modes[0]=Btn(this,500,120,143,40,"Επιλογή",AkIcon.Split,delegate{Pref.Full=false;Changed();});
            modes[1]=Btn(this,651,120,154,40,"Πλήρης οθόνη",AkIcon.None,delegate{Pref.Full=true;Changed();});
            Caption(this,"ΧΡΟΝΟΔΙΑΚΟΠΤΗΣ",500,181,305,23,8.5f,"section",false);
            for(int i=0;i<3;i++){int j=i;delays[i]=Btn(this,500+i*104,212,97,38,new[]{"Άμεσα","3 δευτ.","5 δευτ."}[i],AkIcon.None,delegate{Pref.Delay=j;Changed();});}
            Caption(this,"ΜΕΤΑ ΤΗ ΛΗΨΗ",500,273,305,23,8.5f,"section",false);
            _edit=Option("Σχεδίαση πριν την αντιγραφή",303,Pref.Edit);
            _save=Option("Αυτόματη αποθήκευση PNG",342,Pref.AutoSave);
            _edit.Click+=delegate{Pref.Edit=_edit.Checked;Changed();};
            _save.Click+=delegate{Pref.AutoSave=_save.Checked;Changed();};
            _status=Caption(this,"",500,380,312,51,9,"muted",false);
            _footer=new Panel{Bounds=new Rectangle(0,456,832,48)};
            Controls.Add(_footer);
            Caption(_footer,_signed?"Συνδεδεμένος   ·   Τοπικές ρυθμίσεις":"Επισκέπτης   ·   Προσωρινές ρυθμίσεις",18,0,325,48,9,"muted",false);
            var trayLabel=Caption(_footer,"Με το κλείσιμο παραμένει δίπλα στο ρολόι των Windows.",344,0,468,48,9,"muted",false);
            trayLabel.TextAlign=ContentAlignment.MiddleRight;
            KeyPreview=true;KeyDown+=delegate(object sender,KeyEventArgs e){if(e.KeyCode==Keys.Escape)Close();};
            HandleCreated+=delegate{UpdateTitleBar();};
            ApplyPalette();
        }
        private NillyHub.ConsentBox Option(string text,int y,bool value){
            var c=new NillyHub.ConsentBox{Bounds=new Rectangle(500,y,312,34),Text=text,Checked=value,Cursor=Cursors.Hand,Font=new Font("Segoe UI",10f)};
            Controls.Add(c);return c;
        }
        internal static void OpenFolder(SnapProfile p){
            try {Process.Start("explorer.exe","\""+p.EnsureFolder()+"\"");}
            catch(Exception){MessageBox.Show("Ο φάκελος λήψεων δεν είναι διαθέσιμος.","NillyQuickSnap");}
        }
        private void Changed(){
            RefreshOptions();
            if(Profile.Member && !Profile.SaveSettings())_status.Text="Δεν αποθηκεύτηκαν οι ρυθμίσεις.";
        }
        internal void RefreshOptions(){
            _edit.Checked=Pref.Edit;_save.Checked=Pref.AutoSave;
            for(int i=0;i<2;i++)modes[i].Kind=((i==1)==Pref.Full)?AkKind.AccentOutline:AkKind.Secondary;
            for(int i=0;i<3;i++)delays[i].Kind=Pref.Delay==i?AkKind.AccentOutline:AkKind.Secondary;
            _title.Text=Pref.Full?"Λήψη πλήρους οθόνης":"Λήψη περιοχής";
            _subtitle.Text=Pref.Full?"Συμπεριλαμβάνονται όλες οι συνδεδεμένες οθόνες.":"Σύρε για να επιλέξεις το τμήμα της οθόνης.";
            _status.Text=Pref.AutoSave?"Η εικόνα αντιγράφεται στο πρόχειρο και αποθηκεύεται στον φάκελο λήψεων.":"Η εικόνα αντιγράφεται μόνο στο πρόχειρο.";
            Invalidate(true);
        }
        private void ChangeTheme(){Profile.ChangeTheme();ApplyPalette();}
        private void ApplyPalette(){
            BackColor=Dark?Color.FromArgb(20,21,25):Color.FromArgb(246,248,251);
            _topBar.BackColor=_footer.BackColor=_art.BackColor=Card;
            _theme.Icon=Dark?AkIcon.Sun:AkIcon.Moon;
            _theme.Hint=_theme.AccessibleName=Dark?"Φωτεινό θέμα":"Σκούρο θέμα";
            _account.BackColor=Card;
            foreach(Control host in new Control[]{this,_topBar,_art,_footer})foreach(Control c in host.Controls){
                var b=c as AkButton;if(b!=null)b.Dark=Dark;
                var box=c as NillyHub.ConsentBox;if(box!=null)box.Ink=Muted;
                c.ForeColor=(c.Tag as string)=="section"?Orange:(c.Tag as string)=="muted"?Muted:Ink;
            }
            if(IsHandleCreated)UpdateTitleBar();
            RefreshOptions();
        }

        private void PaintArt(object sender,PaintEventArgs e){
            var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
            using(var dot=new SolidBrush(Line))
            for(int y=40;y<=145;y+=15)for(int x=64;x<=395;x+=15)if(Math.Abs(x-229)>107)g.FillEllipse(dot,x,y,2,2);
            using(var fill=new SolidBrush(Color.FromArgb(32,Orange)))g.FillRectangle(fill,141,39,176,101);
            using(var p=new Pen(Orange,2)){p.DashPattern=new float[]{4,3};g.DrawRectangle(p,141,39,176,101);
                p.DashStyle=DashStyle.Solid;
                using(var brush=new SolidBrush(Card))foreach(int x in new[]{141,317})foreach(int y in new[]{39,140}){g.FillRectangle(brush,x-4,y-4,8,8);g.DrawRectangle(p,x-4,y-4,8,8);}}
            using(var brush=new SolidBrush(Color.FromArgb(255,199,89)))g.FillEllipse(brush,245,58,24,24);
            using(var brush=new SolidBrush(Color.FromArgb(162,Orange)))g.FillPolygon(brush,new[]{new Point(200,121),new Point(258,86),new Point(296,121)});
            using(var brush=new SolidBrush(Orange))g.FillPolygon(brush,new[]{new Point(162,121),new Point(210,69),new Point(260,121)});
            var mouse=new[]{new Point(288,109),new Point(294,148),new Point(303,138),new Point(314,154),new Point(322,149),new Point(311,133),new Point(325,130)};
            g.FillPolygon(Brushes.Black,mouse);using(var p=new Pen(Color.White,2){LineJoin=LineJoin.Round})g.DrawPolygon(p,mouse);
        }
    }
}
