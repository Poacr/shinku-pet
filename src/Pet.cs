using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Threading;
using System.Windows.Forms;
using Timer = System.Windows.Forms.Timer;

namespace ShinkuPet
{
    internal sealed partial class Pet : Layer
    {
        private readonly Art art;
        private readonly Icon badge;
        private readonly Preferences prefs;
        private readonly EventWaitHandle recall;
        private readonly bool smoke;
        private readonly Motion motion=new Motion();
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

        public Pet(Art art,Icon icon,Preferences prefs,EventWaitHandle recall,bool smoke) : base(prefs.Through)
        {
            this.art=art; this.badge=icon; this.prefs=prefs; this.recall=recall; this.smoke=smoke;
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
            if(smoke) Location=new Point(SystemInformation.VirtualScreen.Left-1400,SystemInformation.VirtualScreen.Top-1400);

            BuildMenu();
            tray.Icon=icon;
            tray.ContextMenuStrip=menu;
            tray.MouseClick+=delegate(object o,MouseEventArgs e){if(e.Button==MouseButtons.Left && !dialog) ToggleVisible();};
            input.KeyChanged+=OnKeyChanged;
            input.MouseChanged+=OnMouseChanged;
            input.MouseMoved+=OnMouseMoved;
            input.PadPressed+=delegate(string key)
            {
                if(Interactive && motion.Board.Active) motion.NoteInput(Now);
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
                tray.Visible=true;
                UpdateInput();
                if(prefs.First) Save();
                motion.Play(motion.Holding ? "wink" : prefs.Outfit==0 ? "wave":"peek",Now,980);
            }
            else {motion.Key("A",Now,true); PassThrough(true);}
            Draw();
            timer.Interval=30;
            timer.Start();
        }

        private void Wake() { if(Visible && timer.Interval>16) timer.Interval=16; }

        private void ShowLetter()
        {
            mailPending=false;
            motion.Play("mail",Now,3500);
            Wake();
        }

        internal void ManageMail()
        {
            ShowPanel(delegate {
                using(var form=new OutlookSetup(art.Get(0,"mail"),badge,mail)) form.ShowDialog();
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
            if(!dialog && recall!=null && recall.WaitOne(0))
            {
                motion.NoteInput(Now);
                if(!Visible) ToggleVisible();
                else { Home(); Save(); }
                motion.Play(motion.Holding ? "wink":"peek",Now,740);
            }
            long t=Now;
            if(mail!=null && mail.Tick(t,Visible && !prefs.Paused)) mailPending=true;
            if(!Visible) return;
            SyncGame(t);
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
            if(!smoke && !motion.Dragging && Fit(Location)!=Location) Location=Fit(Location);
            Draw();
            int rate=(motion.Board.Animating || render.Panel.Moving || render.EyesMoving || t<motion.Until || motion.TouchStart>=0) ? 16 :
                motion.Bubbles.Count!=0 || render.AnimatingPose ? 24 : render.FloatingHearts ? 32 : 52;
            if(timer.Interval!=rate) timer.Interval=rate;
        }

        private void Draw()
        {
            long t=Now;
            if(!smoke) KeepBoardOnScreen();
            Point? pointer=null;
            if(!smoke && Interactive && prefs.MouseMotion && prefs.Outfit!=3 && !motion.Board.Active &&
                !motion.Holding && motion.TouchStart<0 && demo<0)
                pointer=PointToClient(Control.MousePosition);
            if(render.Draw(prefs.Outfit,t,prefs.ShowGameKeys,prefs.Headset,pointer)) Present(render.Frame);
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
            bubbles.Present(overlay);
            if(!bubbles.Visible) bubbles.Show(this);
        }

        private void Save()
        {
            if(smoke) return;
            var position=desktopPosition ?? Location;
            prefs.X=position.X; prefs.Y=position.Y;
            try { prefs.Save(Preferences.Config); }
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
            bool enable=Visible && !prefs.Paused && !dialog && !closing;
            SyncGame(Now);
            PassThrough(Through);
            input.KeyboardEnabled=prefs.Keyboard;
            input.SetEnabled(enable,prefs.Pad);
            tray.Text=!Visible ? "真红桌宠 · 左键唤回" : prefs.Paused ? "真红桌宠 · 互动已暂停" :
                prefs.Through ? "真红桌宠 · 右键关闭穿透" : "真红桌宠 · 左键隐藏，右键设置";
            if(enable && !input.Available)
                tray.ShowBalloonTip(3800,"暂时无法接收键鼠输入","请尝试暂停后重新开启互动。",ToolTipIcon.Warning);
        }

        private void ToggleVisible()
        {
            motion.NoteInput(Now);
            StopDemo();
            motion.Clear(Now);
            bubbles.Hide();
            if(Visible) { Hide(); timer.Interval=400; }
            else
            {
                Location=Fit(Location);
                Show();
                motion.Play(motion.Holding ? "wink":"peek",Now,520);
                Wake();
                Draw();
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
            desktopPosition=null;
            Rectangle work=Screen.PrimaryScreen.WorkingArea;
            Location=new Point(work.Right-Width-12,work.Bottom-Height-12);
        }

        private Point Fit(Point p)
        {
            var work=Screen.FromRectangle(new Rectangle(p,Size)).WorkingArea;
            int margin=prefs.Size/11;
            return new Point(Math.Max(work.Left-margin,Math.Min(p.X,work.Right-Width+margin)),
                Math.Max(work.Top,Math.Min(p.Y,work.Bottom-Height)));
        }

        private void Rebuild()
        {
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
            if(e.Button!=MouseButtons.Left || menuActive || dialog || Through) return;
            StopDemo();
            down=Control.MousePosition;
            origin=Location;
            motion.NoteInput(Now);
            motion.TouchStart=Now;
            motion.Dragging=false;
            motion.Until=Now;
            Capture=true;
            Wake();
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if(motion.TouchStart<0 || prefs.Locked || Through) return;
            Point p=Control.MousePosition;
            int dx=p.X-down.X,dy=p.Y-down.Y;
            if(Math.Abs(dx)+Math.Abs(dy)>6) motion.Dragging=true;
            if(motion.Dragging) { desktopPosition=null; Location=Fit(new Point(origin.X+dx,origin.Y+dy)); }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if(e.Button==MouseButtons.Right && !dialog && !Through)
            {
                menu.Show(Control.MousePosition);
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
            if(moved) { motion.EndDrag(t); Save(); }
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
                bubbles.Dispose();
                if(render!=null) render.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
