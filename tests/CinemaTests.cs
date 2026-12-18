using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace ShinkuPet
{
    internal static class CinemaTests
    {
        internal static void Run()
        {
            var display=new Rectangle(-1920,120,1920,1080);
            if(!Cinema.Covers(display,display) ||
               !Cinema.Covers(new Rectangle(-1921,119,1922,1082),display) ||
               Cinema.Covers(new Rectangle(-1920,120,1920,1040),display) ||
               Cinema.Covers(new Rectangle(0,120,1920,1080),display))
                throw new Exception("Fullscreen matching must be local to the pet's display");
            if(!Cinema.Player("PotPlayerMini64") || !Cinema.Player("powerpnt") || Cinema.Player("cs2") ||
               Cinema.Player("chrome") || Cinema.Browser("msedge","chrome") || Cinema.Browser("game","game") ||
               !Cinema.Browser("msedge","microsoftedge") || !Cinema.Browser("chrome","chrome"))
                throw new Exception("Only players, slides and matching browser media can cover the pet");

            string path=Path.Combine(Path.GetTempPath(),Guid.NewGuid()+".ini");
            try
            {
                File.WriteAllText(path,"Keyboard=1\n");
                var p=Preferences.Load(path);
                if(!p.Cinema) throw new Exception("Default cinema setting on upgrade");
                p.Cinema=false;
                p.Save(path);
                if(Preferences.Load(path).Cinema) throw new Exception("Cinema opt-out");
                p.Cinema=true;
                p.Save(path);
                if(!Preferences.Load(path).Cinema) throw new Exception("Cinema re-enable");
            }
            finally { if(File.Exists(path)) File.Delete(path); }

            using(var art=new Art())
            using(var icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath))
            using(var pet=new Pet(art,icon,new Preferences { First=false,Keyboard=true },true))
                pet.CheckCinema();
        }
    }

    internal sealed partial class Pet
    {
        // Exercise the window's session handler without changing the user's session.
        private void SimulateLock(bool locked)
        {
            var message=Message.Create(Handle,0x02b1,new IntPtr(locked ? 7 : 8),IntPtr.Zero);
            WndProc(ref message);
        }

        internal void CheckCinema()
        {
            Show();
            if(!CinemaEligible("vlc") || CinemaEligible(profiles[0].ProcessName))
                throw new Exception("Configured games win over cinema");
            manual=profiles[0];
            if(CinemaEligible("vlc")) throw new Exception("Pinned game takes priority");
            manual=null;
            prefs.Cinema=false;
            if(CinemaEligible("vlc")) throw new Exception("Cinema opt-out ignored");
            prefs.Cinema=true;

            motion.Key("A",Now,true);
            Draw();
            SetSuppression(false,true);
            if(!Visible || !Suppressed || Interactive || bubbles.Visible || motion.Bubbles.Count!=0 ||
               !timer.Enabled || timer.Interval<250)
                throw new Exception("Cinema should remove the pet and key bubbles and poll slowly");
            OnMouseDown(new MouseEventArgs(MouseButtons.Left,1,0,0,0));
            if(motion.TouchStart>=0) throw new Exception("Movie accepted a click");
            SimulateLock(true);
            if(timer.Enabled || Interactive) throw new Exception("Screen lock must suspend work");
            SimulateLock(false);
            if(!timer.Enabled || !Suppressed || Interactive) throw new Exception("Movie still fullscreen on unlock");
            SetSuppression(false,false);
            if(Suppressed || !Interactive || !timer.Enabled) throw new Exception("Restore on exit");

            SetSuppression(false,true);
            ToggleVisible();
            SimulateLock(true);
            SimulateLock(false);
            if(Visible || timer.Enabled) throw new Exception("Manual hide survives fullscreen and unlock");
            TrayClick(tray,new MouseEventArgs(MouseButtons.Left,1,0,0,0));
            if(!Visible || Suppressed || !timer.Enabled) throw new Exception("Tray recall");
            motion.Clear(Now);
            motion.NoteInput(Now-Motion.SleepAfter-1);
            UpdateFrameRate(Now);
            if(timer.Interval<100 || !input.Sleeping) throw new Exception("Slow sleep redraw");
            OnMouseMoved(1,0);
            if(!input.Sleeping) throw new Exception("Ignore sleeping mouse jitter");
            OnMouseMoved(9,0);
            if(timer.Interval!=16 || input.Sleeping) throw new Exception("Immediate pointer wake");
            motion.NoteInput(Now-Motion.SleepAfter-1);
            UpdateFrameRate(Now);
            OnKeyChanged("A",true);
            if(timer.Interval!=16 || input.Sleeping || motion.ActionName!="type") throw new Exception("Immediate key wake");
            timer.Stop();
            Hide();
        }
    }
}
