using System;
using System.Windows.Forms;
using System.Drawing;
using System.Drawing.Drawing2D;
using Glyph=NillyHub.AkIcon;
using Draw=NillyHub.AkDraw;
namespace NillyQuickSnap
{
    internal sealed partial class Dashboard
    {
        private Button _account;
        private Label _logo;
        private Panel _topBar;
        private void BuildSuiteBar() {
            _logo=new Label {Text="NillyQuickSnap",Font=new Font("Segoe UI",11.5f,FontStyle.Bold),Bounds=new Rectangle(50,0,144,60),TextAlign=ContentAlignment.MiddleLeft};
            _topBar.Controls.Add(_logo);
            var logo=NillyHub.IconLoader.LoadEmbeddedResourceIcon("NillyQuickSnap.ico",22);
            if(logo==null && Icon!=null)logo=Icon.ToBitmap();
            _topBar.Paint+=delegate(object sender,PaintEventArgs e) {
                if(logo!=null)e.Graphics.DrawImage(logo,20,19,22,22);
                
            };
            _topBar.Disposed+=delegate {if(logo!=null)logo.Dispose();};
            _account=new Button {Text="",FlatStyle=FlatStyle.Flat,Width=57,Height=42,Cursor=Cursors.Hand,AccessibleName="Λογαριασμός"};
            _account.FlatAppearance.BorderSize=0;
            _account.Paint+=delegate(object sender,PaintEventArgs e){
                var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
                var c=!_signed?Ink:Orange;
                using(var brush=new SolidBrush(Surface))g.FillEllipse(brush,4,5,32,32);
                using(var p=new Pen(!_signed?Muted:c,1f))g.DrawEllipse(p,4,5,32,32);
                Draw.DrawIcon(g,Glyph.Person,20,21,19,c);
                using(var p=new Pen(c,1.5f))g.DrawLines(p,new Point[]{new Point(43,19),new Point(47,23),new Point(51,19)});
            };
            _account.Click+=delegate{ShowAccountMenu();};
            _topBar.Controls.Add(_account);
            _account.Location=new Point(ClientSize.Width-72,9);
            _account.Anchor=AnchorStyles.Top|AnchorStyles.Right;
        }
        private void ShowAccountMenu() {
            var menu=NillyHub.HubMenuColors.CreateMenu(Dark,new Font("Segoe UI",10f));
            var header=menu.Items.Add(Profile.Member?"Nilly Graphics   ·   Συνδεδεμένος":"Nilly Graphics   ·   Επισκέπτης");
            header.ForeColor=Orange;
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(Profile.Member?"Ο λογαριασμός μου":"Σύνδεση / Εγγραφή",null,delegate {BeginInvoke((Action)ManageAccount);});
            menu.Items.Add(Dark?"Φωτεινό θέμα":"Σκούρο θέμα",null,delegate{ChangeTheme();});
            foreach(ToolStripItem item in menu.Items)if(!(item is ToolStripSeparator))item.Padding=new Padding(10,9,10,9);
            menu.Closed+=delegate {BeginInvoke((Action)delegate{menu.Dispose();});};
            menu.Show(_account,new Point(_account.Width-menu.PreferredSize.Width,_account.Height+4));
        }

        private bool _signed;
        internal bool Busy;
        private void ManageAccount(){
            if(Busy || IsDisposed)return;
            Busy=true;
            try {Profile.ManageAccount(this);}
            finally{Busy=false;}
            if(Profile.ReloadProfile)Close();
        }
    }
}
