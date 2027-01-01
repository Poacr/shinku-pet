using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using Timer = System.Windows.Forms.Timer;

namespace ShinkuPet
{
    internal sealed partial class Pet : Layer
    {
        private readonly Art art;
        private readonly Icon badge;
        private readonly Preferences prefs;
        private readonly bool smoke;
        private readonly bool startHidden;
        private readonly Motion motion;
        private readonly OutlookWatch mail;
        private bool mailPending;
        private readonly InputMonitor input=new InputMonitor();
        private readonly Layer bubbles=new Layer(true);
        private readonly Stopwatch clock=Stopwatch.StartNew();
        private readonly Timer timer=new Timer();
        private readonly NotifyIcon tray=new NotifyIcon();
        private readonly ContextMenuStrip menu=new ContextMenuStrip();
        private Renderer render;
        private Point down, origin;
        private Point? desktopPosition;
        private bool dialog, closing, warned, menuActive;
        private int connected, demo = -1;
        private long demoNext;
        private static readonly string[] DemoInputs={"A","X","B","方向键↑","左摇杆←","右摇杆→","RB","LT","Y"};
        private long Now { get {return clock.ElapsedMilliseconds;} }

        public Pet(Art art,Icon icon,Preferences prefs,bool smoke,bool startHidden=false) : base(prefs.Through)
        {
            this.art=art; this.badge=icon; this.prefs=prefs; this.smoke=smoke;
            art.CasualGlasses=prefs.CasualGlasses;
            art.CasualBeret=prefs.CasualBeret;
            motion=new Motion(prefs);
            this.startHidden=startHidden;
            if(!smoke) mail=new OutlookWatch(Path.Combine(Preferences.Folder,"Outlook"));
            profiles=smoke ? GameProfile.Defaults() : GameProfile.Load(Preferences.Games);
            Text="真红桌宠";
            Icon=icon;
            Cursor=Cursors.Hand;
            motion.Fixed=prefs.Fixed;
            render=new Renderer(art,motion,prefs.Size);
            Size=render.Frame.Size;
            if(prefs.Placed) Location=Fit(new Point(prefs.X,prefs.Y));
            else Home();
            StartPositionMemory();
            if(smoke) Location=new Point(SystemInformation.VirtualScreen.Left-1400,SystemInformation.VirtualScreen.Top-1400);

            BuildMenu();
            tray.Icon=icon;
            tray.ContextMenuStrip=menu;
            tray.MouseDown+=PrepareTrayMenu;
            tray.MouseClick+=TrayClick;
            input.KeyChanged+=OnKeyChanged;
            input.MouseChanged+=OnMouseChanged;
            input.MouseMoved+=OnMouseMoved;
            input.PadPressed+=delegate(string key)
            {
                if(Interactive && motion.Board.Active) { motion.NoteInput(Now); Wake(); }
                if(Interactive && !motion.Board.Active)
                {
                    StopDemo();
                    motion.Pad(key,Now);
                    Wake();
                }
            };
            timer.Tick+=Tick;
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            if(!smoke)
            {
                art.PrepareReactions(prefs.Outfit);
                tray.Visible=true;
                if(startHidden) { ToggleVisible(); return; }
                UpdateInput();
                if(prefs.First) Save();
                SyncCinema(Now);
                if(Suppressed) return;
                motion.Play(motion.Holding ? "wink" : prefs.Outfit==0 ? "wave":"peek",Now,980);
            }
            else {motion.Key("A",Now,true); PassThrough(true);}
            Draw();
            timer.Interval=30;
            timer.Start();
        }

        private void Wake()
        {
            if(!Visible || Suppressed || closing) return;
            input.Sleeping=false;
            if(timer.Interval>16) timer.Interval=16;
        }

        private void ShowLetter()
        {
            mailPending=false;
            motion.Play("mail",Now,3500);
            Wake();
        }

        internal void ManageMail()
        {
            ShowPanel(delegate {
                using(var form=new OutlookSetup(art.Get(prefs.Outfit==3 ? 0 : prefs.Outfit,"mail"),badge,mail)) form.ShowDialog();
            });
            if(mail.Accounts.Count==0) mailPending=false;
        }

        private void Tick(object sender,EventArgs e)
        {
            if(smoke)
            {
                if(Now>=320){ Close(); return; }
                if(Now>=120){ PassThrough(false); motion.Pad("A",Now); }
            }
            long t=Now;
            if(!Visible || sessionLocked || closing) return;
            SyncGame(t);
            SyncCinema(t);
            if(Suppressed) return;
            if(mail!=null && mail.Tick(t,!prefs.Paused)) mailPending=true;
            if(mailPending && Interactive && !motion.Sleeping(t) && !motion.Board.Active && !motion.Holding &&
                motion.TouchStart<0 && demo<0 && t>=motion.Until) ShowLetter();
            // A timer tick can observe the release before the mouse-up message.
            if(motion.TouchStart>=0 && (Control.MouseButtons & MouseButtons.Left)==0)
                FinishTouch(t,Capture);
            if(demo>=0 && t>=demoNext)
            {
                if(demo>=DemoInputs.Length) StopDemo();
                else { motion.Pad(DemoInputs[demo++],t,false); demoNext=t+795; }
            }
            if(connected>0 && input.ConnectedCount==0 && demo<0 && !smoke && motion.UsingPad)
                motion.Clear(t);
            connected=input.ConnectedCount;
            if(menuActive) UpdateStatus();
            motion.Prune(t);
            Draw();
            UpdateFrameRate(t);
        }

        private void UpdateFrameRate(long t)
        {
            input.Sleeping=motion.Sleeping(t);
            int rate=(snapStart>=0 || fade.Animating) ? 16 : input.Sleeping ? 125 :
                (motion.Board.Animating || render.Panel.Moving || render.EyesMoving || t<motion.Until || motion.TouchStart>=0) ? 16 :
                motion.Bubbles.Count!=0 || render.AnimatingPose ? 24 : render.FloatingHearts ? 32 : 52;
            if(timer.Interval!=rate) timer.Interval=rate;
        }

        private void Draw(bool force=false)
        {
            if(Suppressed) return;
            long t=Now;
            if(!smoke) { StepSnap(t); KeepOnScreen(); }
            if(motion.Board.Active)
            {
                var centre=new Point(Left+Width/2,Top+Height/2);
                facing.Choice=prefs.GameFacing;
                facing.Update(centre,Screen.FromPoint(centre).Bounds);
                render.Panel.FaceRight=facing.Right;
                render.Panel.ReverseDevices=prefs.ReverseDevices;
            }
            Point? pointer=null;
            if(!smoke && Interactive && prefs.MouseMotion && prefs.Outfit!=3 && !motion.Board.Active &&
                !motion.Holding && motion.TouchStart<0 && demo<0)
                pointer=PointToClient(Control.MousePosition);
            bool opacityChanged=fade.Update(!smoke && Interactive && Through && prefs.SmartFade &&
                Bounds.Contains(Control.MousePosition),t);
            if(render.Draw(prefs.Outfit,t,prefs.ShowGameKeys,prefs.Headset,pointer) || opacityChanged || force)
                Present(render.Frame,fade.Alpha);
            if(motion.Board.Active || motion.Bubbles.Count==0 || !Visible)
            {
                if(bubbles.Visible) bubbles.Hide();
                return;
            }
            render.DrawLabels(t);
            Bitmap overlay=render.Labels;
            var work=Screen.FromControl(this).WorkingArea;
            int w=overlay.Width,h=overlay.Height;
            int x=Left+(Width-w)/2, y=Bottom-prefs.Size-h-6;
            if(!smoke)
            {
                x=Math.Max(work.Left,Math.Min(x,work.Right-w));
                y=Math.Max(work.Top,y);
            }
            var bounds=new Rectangle(x,y,w,h);
            if(bubbles.Bounds!=bounds) bubbles.Bounds=bounds;
            bubbles.Present(overlay,fade.Alpha);
            if(!bubbles.Visible) bubbles.Show(this);
        }

        private void Save()
        {
            if(smoke) return;
            var position=desktopPosition ?? (snapStart>=0 ? snapTo : Location);
            prefs.X=position.X; prefs.Y=position.Y;
            try
            {
                prefs.Save(Preferences.Config);
                RecordPosition(false);
                positions.Save(PositionFile);
            }
            catch(Exception ex)
            {
                if(!warned)
                {
                    warned=true;
                    tray.ShowBalloonTip(3500,"未能保存偏好",ex.Message,ToolTipIcon.Warning);
                }
            }
        }

        private void UpdateInput()
        {
            if(smoke) return;
            bool enable=Visible && !Suppressed && !prefs.Paused && !dialog && !closing;
            SyncGame(Now);
            PassThrough(Through);
            input.KeyboardEnabled=prefs.Keyboard;
            input.SetEnabled(enable,prefs.Pad);
            tray.Text="真红桌宠";
            if(enable && !input.Available)
                tray.ShowBalloonTip(3800,"暂时无法接收键鼠输入","请尝试暂停后重新开启互动。",ToolTipIcon.Warning);
        }

        private void ToggleVisible()
        {
            motion.NoteInput(Now);
            StopDemo();
            motion.Clear(Now);
            bubbles.Hide();
            if(Visible)
            {
                Hide();
                cinema=false;
                timer.Stop();
            }
            else
            {
                if(!smoke) Location=Fit(Location);
                Show();
                nextCinemaCheck=0;
                SyncCinema(Now);
                if(!Suppressed)
                {
                    motion.Play(motion.Holding ? "wink":"peek",Now,520);
                    Wake();
                    Draw(true);
                    timer.Start();
                }
            }
            UpdateInput();
        }

        private void StopDemo()
        {
            if(demo<0) return;
            demo=-1;
            motion.Clear(Now);
        }

        private void Home()
        {
            snapStart=-1;
            desktopPosition=null;
            Rectangle work=Screen.PrimaryScreen.WorkingArea;
            Location=new Point(work.Right-Width-12,work.Bottom-Height-12);
            RecordPosition(true);
        }

        // Only the standing sprite has transparent space to spare at the sides.
        // Use the same bounds for mouse events and painting, including the
        // last mouse event before a release saves the window position.
        private static Point FitToWorkArea(Point p,Rectangle work,Size frame,int margin)
        {
            return new Point(Math.Max(work.Left-margin,Math.Min(p.X,work.Right-frame.Width+margin)),
                Math.Max(work.Top,Math.Min(p.Y,work.Bottom-frame.Height)));
        }

        private Point Fit(Point p)
        {
            var work=Screen.FromRectangle(new Rectangle(p,Size)).WorkingArea;
            return FitToWorkArea(p,work,Size,prefs.Size/11);
        }

        private void KeepOnScreen()
        {
            if(!motion.Board.Active)
            {
                Point restored=Fit(desktopPosition ?? Location);
                desktopPosition=null;
                if(restored!=Location) Location=restored;
                return;
            }
            Point fitted=FitToWorkArea(Location,Screen.FromControl(this).WorkingArea,Size,0);
            if(fitted==Location) return;
            // Entering a game can temporarily pull the wider desk inwards.
            if(!desktopPosition.HasValue && !motion.Dragging) desktopPosition=Location;
            Location=fitted;
        }

        private void SetCasualGlasses(bool enabled)
        {
            if(prefs.Outfit!=2 || prefs.CasualGlasses==enabled) return;
            prefs.CasualGlasses=art.CasualGlasses=enabled;
            art.PrepareReactions(2);
            if(Visible) Draw(true);
            Wake();
        }

        private void Rebuild()
        {
            StepSnap(long.MaxValue);
            if(desktopPosition.HasValue){ Location=desktopPosition.Value; desktopPosition=null; }
            int x=Left+Width/2,y=Bottom;
            render.Dispose();
            render=new Renderer(art,motion,prefs.Size);
            Size=render.Frame.Size;
            Location=Fit(new Point(x-Width/2,y-Height));
            motion.Fixed=prefs.Fixed;
            StopDemo();
            motion.Clear(Now);
            SyncGame(Now);
            PassThrough(Through);
            if(Visible) Draw();
            Wake();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if(e.Button!=MouseButtons.Left || Suppressed || menuActive || dialog || Through) return;
            StopDemo();
            snapStart=-1;
            down=Control.MousePosition;
            origin=Location;
            motion.NoteInput(Now);
            motion.TouchStart=Now;
            motion.Drag.Reset(motion.TouchStart);
            motion.Dragging=false;
            motion.Until=Now;
            Capture=true;
            Wake();
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if(motion.TouchStart<0 || prefs.Locked || Through) return;
            DragTo(Control.MousePosition);
        }

        private void DragTo(Point p)
        {
            int dx=p.X-down.X,dy=p.Y-down.Y;
            if(!motion.Dragging && Math.Abs(dx)+Math.Abs(dy)<=6) return;
            motion.Dragging=true;
            var requested=new Point(origin.X+dx,origin.Y+dy);
            // Keep crossing between monitors possible even with the frame
            // pinned to an edge. Discard excess travel for instant reversal.
            var next=FitToWorkArea(requested,Screen.FromPoint(p).WorkingArea,Size,motion.Board.Active ? 0 : prefs.Size/11);
            down.Offset(requested.X-next.X,requested.Y-next.Y);
            if(next==Location) return;
            desktopPosition=null;
            Location=next;
            motion.Drag.Sample(Location.X-origin.X,Now);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if(e.Button==MouseButtons.Right && Visible && !dialog && !closing && !Through)
            {
                ShowPetMenu();
                return;
            }
            if(e.Button==MouseButtons.Left) FinishTouch(Now,true);
        }

        private void FinishTouch(long t,bool released)
        {
            if(motion.TouchStart<0) return;
            motion.NoteInput(t);
            bool moved=motion.Dragging;
            bool pat=t-motion.TouchStart>=230;
            motion.Dragging=false;
            motion.TouchStart=-1;
            if(Capture) Capture=false;
            if(moved) { motion.EndDrag(t); Settle(t); RecordPosition(true); Save(); }
            else if(released && !motion.Board.Active)
            {
                if(pat && !motion.Fixed) motion.UsingPad=false;
                motion.Play(motion.Holding ? "wink" : pat ? "love":"peek",t,pat?970:510);
            }
            Wake();
        }

        protected override void OnMouseCaptureChanged(EventArgs e)
        {
            base.OnMouseCaptureChanged(e);
            if(!Capture && motion.TouchStart>=0)
            {
                motion.TouchStart=-1;
                motion.Dragging=false;
            }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            closing=true;
            timer.Stop();
            tray.Visible=false;
            input.Dispose();
            bubbles.Hide();
            Save();
            base.OnFormClosing(e);
        }

        protected override void Dispose(bool disposing)
        {
            if(disposing)
            {
                if(mail!=null) mail.Dispose();
                input.Dispose();
                timer.Dispose();
                tray.Dispose();
                menu.Dispose();
                sunset.Dispose();
                bubbles.Dispose();
                if(render!=null) render.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
