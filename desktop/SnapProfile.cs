using System;
using System.IO;
using System.Text;
using System.Security.Cryptography;
using System.Windows.Forms;
using NillyShellAI;
using NillyHub;

namespace NillyQuickSnap
{
    internal sealed class SnapProfile : IDisposable
    {
        private readonly FileStream _lease;
        private readonly string _owner="";
        private bool _unreadable;
        internal bool ReloadProfile { get; private set; }

        internal bool Member {
            get {
                if(_owner=="" || _lease==null || !AccountScope.CanPersist || _owner!=AccountScope.Key) return false;
                string current;
                return HubIdentity.Load(out current)!="" && current==_owner;
            }
        }
        private string ThemePath {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"NillyHub","profiles",_owner,"suite.theme"); }
        }
        internal void ChangeTheme(){
            Options.Dark=!Options.Dark;
            if(!Member) return;
            try {
                Directory.CreateDirectory(Path.GetDirectoryName(ThemePath));
                WriteAtomic(ThemePath,Encoding.ASCII.GetBytes(Options.Dark ? "dark" : "light"));
            } catch(IOException) {} catch(UnauthorizedAccessException) {}
        }
        private static void WriteAtomic(string file, byte[] data) {
            string tmp=Path.Combine(Path.GetDirectoryName(file),Guid.NewGuid().ToString("N")+".tmp");
            try {
                File.WriteAllBytes(tmp,data);
                if(File.Exists(file)) File.Replace(tmp,file,null);
                else File.Move(tmp,file);
            } finally { if(File.Exists(tmp))File.Delete(tmp); }
        }
        private byte[] Entropy(string path) {
            return Encoding.UTF8.GetBytes("NillyQuickSnap|"+_owner+"|"+Path.GetFileName(path));
        }
        private void WritePrivate(string path,byte[] plain) {
            try {
                if(!Member)throw new UnauthorizedAccessException();
                WriteAtomic(path, ProtectedData.Protect(plain,Entropy(path),DataProtectionScope.CurrentUser));
            } finally { Array.Clear(plain,0,plain.Length); }
        }
        private byte[] ReadPrivate(string path) {
            if(!Member)throw new UnauthorizedAccessException();
            return ProtectedData.Unprotect(File.ReadAllBytes(path),Entropy(path),DataProtectionScope.CurrentUser);
        }
        internal string SettingsPath {
            get {return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"NillyQuickSnap","profiles",_owner,"settings.bin");}
        }
        internal sealed class Preferences {
            internal bool Dark=true, AutoSave, Edit=true, Full;
            internal int Delay;
            internal readonly string GuestFolder="Guest-"+Guid.NewGuid().ToString("N");
        }
        private static Preferences guest=new Preferences();
        internal readonly Preferences Options;
        internal SnapProfile() {
            try{ _lease=AccountScope.Open(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),true); }
            catch(IOException){}catch(UnauthorizedAccessException){}
            if(_lease!=null && AccountScope.CanPersist)_owner=AccountScope.Key;
            if(!Member){_owner="";Options=guest;return;}
            guest=new Preferences();
            Options=new Preferences{AutoSave=true};
            try {
                if(File.Exists(ThemePath)) Options.Dark=File.ReadAllText(ThemePath).Trim()!="light";
                if(!File.Exists(SettingsPath))return;
                var b=ReadPrivate(SettingsPath);
                if(b.Length!=3||b[0]!=1||b[1]>7||b[2]>2){_unreadable=true;return;}
                Options.AutoSave=(b[1]&1)!=0; Options.Edit=(b[1]&2)!=0; Options.Full=(b[1]&4)!=0;
                Options.Delay=b[2];
            }catch(IOException){_unreadable=true;}catch(UnauthorizedAccessException){_unreadable=true;}catch(CryptographicException){_unreadable=true;}
        }
        internal bool CanUse { get {return _owner=="" || Member;} }
        internal string Folder {
            get {
                if(!CanUse)throw new UnauthorizedAccessException();
                string baseDir=Environment.GetFolderPath(Environment.SpecialFolder.MyPictures);
                if(string.IsNullOrEmpty(baseDir))throw new DirectoryNotFoundException();
                return Path.Combine(baseDir,"Screenshots","NillyQuickSnap",_owner==""?Options.GuestFolder:_owner);
            }
        }
        internal string EnsureFolder(){return Directory.CreateDirectory(Folder).FullName;}
        internal string SaveImage(System.Drawing.Bitmap bitmap){
            string dir=EnsureFolder();
            string filename="Screenshot "+DateTime.Now.ToString("yyyy-MM-dd HHmmss_fff")+"-"+Guid.NewGuid().ToString("N").Substring(0,6)+".png";
            string path=Path.Combine(dir,filename);
            using(var output=new FileStream(path,FileMode.CreateNew,FileAccess.Write,FileShare.None))
                bitmap.Save(output,System.Drawing.Imaging.ImageFormat.Png);
            return path;
        }
        internal bool SaveSettings(){
            if(!Member || _unreadable)return false;
            try {
                Directory.CreateDirectory(Path.GetDirectoryName(SettingsPath));
                WritePrivate(SettingsPath,new byte[]{1,(byte)((Options.AutoSave?1:0)|(Options.Edit?2:0)|(Options.Full?4:0)),(byte)Options.Delay});
                return true;
            }catch(IOException){}catch(UnauthorizedAccessException){}catch(CryptographicException){}
            return false;
        }
        public void Dispose(){if(_lease!=null)_lease.Dispose();}
        internal void ManageAccount(Form owner) {
            if(Member && !SaveSettings()) {
                MessageBox.Show(owner,"Δεν αποθηκεύτηκαν οι ρυθμίσεις.","NillyQuickSnap");
            }
            if(_lease==null) {
                MessageBox.Show(owner,"Ο λογαριασμός δεν είναι διαθέσιμος. Άνοιξε ξανά την εφαρμογή αφού κλείσεις το παράθυρο σύνδεσης της σουίτας.","NillyQuickSnap");
                return;
            }
            bool available=false;
            
            try {
                available=AccountScope.Change(_lease,delegate {
                    using(var dialog=new AccountDialog(Options.Dark,1f,HubIdentity.Load(),delegate(string value,string scope){
                        if(value=="")HubIdentity.Forget();else HubIdentity.Remember(value,scope);
                    },HubIdentity.Post)) dialog.ShowDialog(owner);
                    return true;
                });
            } catch(IOException){} catch(UnauthorizedAccessException){}
            string next;
            HubIdentity.Load(out next);
            if(next!=_owner || (next!="" && !Member) ) {
                ReloadProfile=true;

                guest=new Preferences();
                return;
            }
            
            if(!available) MessageBox.Show(owner,"Κλείσε τις άλλες εφαρμογές της σουίτας που χρησιμοποιούν τον λογαριασμό και δοκίμασε ξανά.","NillyQuickSnap");
        }
    }
}