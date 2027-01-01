using System;
using System.IO;
using System.Windows.Forms;
using System.Threading;
namespace NillyQuickSnap {
    internal sealed partial class QuickSnapTrayApp {
        private Dashboard _window;
        private void ShowDashboard(){
            if(!_running || _capturing)return;
            if(_window!=null){
                if(_window.Busy)return;
                _window.WindowState=FormWindowState.Normal;
                _window.Activate();return;
            }
            var p=new SnapProfile();
            _window=new Dashboard(p,RunCapture);
            _window.FormClosed+=delegate{
                bool reopen=p.ReloadProfile;
                _window=null;
                p.Dispose();
                if(_running && reopen)_invoker.BeginInvoke((Action)ShowDashboard);
            };
            _window.Show();
        }
        // While idle in the tray, do not hold a suite login lock or cache member settings.
        private void WithProfile(Action<SnapProfile> action){
            if(!_running || _capturing || (_window!=null && _window.Busy))return;
            if(_window!=null)action(_window.Profile);
            else using(var p=new SnapProfile())action(p);
        }
        private void RunCapture(int delay,bool edit,bool full){
            WithProfile(delegate(SnapProfile profile){
                if(!profile.CanUse){if(_window!=null)_window.Close();ShowDashboard();return;}
                _capturing=true;
                var w=_window;
                bool restore=w!=null && w.Visible && w.WindowState!=FormWindowState.Minimized;
                try{
                    if(restore){w.Hide();Thread.Sleep(160);}
                    else if(full)Thread.Sleep(150);
                    using(var snap=new SnapForm(delay,edit,profile,full)){
                        if(snap.InitOk)snap.ShowDialog();
                        else MessageBox.Show("Δεν ήταν δυνατή η λήψη οθόνης.","NillyQuickSnap");
                    }
                }catch(Exception){MessageBox.Show("Η λήψη δεν ολοκληρώθηκε.","NillyQuickSnap");}
                finally{
                    _capturing=false;
                    _swallowedS=false;
                    _lWinDown=_rWinDown=_lShiftDown=_rShiftDown=_lCtrlDown=_rCtrlDown=false;
                    if(restore && !w.IsDisposed){w.Show();w.Activate();}
                    Native.TrimMemory();
                }
            });
        }
    }
}
