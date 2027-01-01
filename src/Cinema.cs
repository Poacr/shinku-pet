using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace ShinkuPet
{
    // A fullscreen window by itself is not a movie: keep unlisted games,
    // maximized windows and applications on other monitors untouched.
    internal sealed class Cinema
    {
        private static readonly HashSet<string> Players = new HashSet<string>(StringComparer.OrdinalIgnoreCase) {
            "vlc","mpv","mpvnet","PotPlayerMini","PotPlayerMini64","PotPlayer","PotPlayer64",
            "mpc-hc","mpc-hc64","mpc-be","mpc-be64","wmplayer","Microsoft.Media.Player",
            "Video.UI","MoviesTV","KMPlayer","KMPlayer64","Bilibili","QQLive","iQIYI","Youku",
            "POWERPNT","wpp","soffice.bin"
        };

        [DllImport("user32.dll")] private static extern bool GetClientRect(IntPtr h, out Rectangle rect);
        [DllImport("user32.dll")] private static extern bool ClientToScreen(IntPtr h, ref Point point);
        [DllImport("user32.dll")] private static extern bool IsIconic(IntPtr h);

        internal static bool Covers(Rectangle client,Rectangle screen)
        {
            return Math.Abs(client.Left-screen.Left)<=2 && Math.Abs(client.Top-screen.Top)<=2 &&
                Math.Abs(client.Right-screen.Right)<=2 && Math.Abs(client.Bottom-screen.Bottom)<=2;
        }

        internal static bool Player(string process) { return Players.Contains(process); }

        internal bool Active(ForegroundGame foreground,Rectangle screen,long now)
        {
            IntPtr h=foreground.Window;
            string process=foreground.ProcessName;
            Rectangle client;
            Point origin=Point.Empty;
            // GetClientRect always has a zero origin. Exclude window borders,
            // title bars and shadows by checking just the client area.
            if(h==IntPtr.Zero || process==null || IsIconic(h) || !GetClientRect(h,out client) ||
                !ClientToScreen(h,ref origin) || !Covers(new Rectangle(origin,client.Size),screen)) return pause.Hold(h,false,false,now);
            string browser=process.ToLowerInvariant();
            bool player=Player(process);
            if(!player && !Browser(browser,null)) return pause.Hold(h,false,false,now);

            if(now-refreshAt>1500) { session=null; pause.Hold(h,false,false,now); }
            if(pending!=null && pending.IsCompleted)
            {
                session=pending.Result;
                pending=null;
            }
            if(pending==null && now>=refreshAt && !unavailable)
            {
                pending=Task.Run(()=>PlayingApp());
                refreshAt=now+1000;
            }
            // A native player or a slide show may not publish a system media
            // session. Preserve fullscreen detection for those applications.
            bool match=session!=null && (player ? session.App.Contains(browser) : Browser(browser,session.App));
            return pause.Hold(h,true,match ? session.Playing : player,now);
        }

        // Browser F11 is not enough. Require a matching active system media
        // session, without querying a webpage, window title or track metadata.
        internal static bool Browser(string process,string app)
        {
            switch(process)
            {
                case "msedge":return app==null || app.Contains("msedge") || app.Contains("microsoftedge");
                case "firefox":return app==null || app.Contains("firefox") || app=="308046b0af4a39cb" || app=="e7cf176e110c211b";
                case "chrome":case "brave":case "opera":case "vivaldi":case "chromium":
                    return app==null || app.Contains(process);
                case "applicationframehost":return app==null || app.Contains("zunevideo");
                default:return false;
            }
        }

        private readonly CinemaPause pause=new CinemaPause();
        private sealed class Playback { public string App; public bool Playing; }
        private Task<Playback> pending;
        private Playback session;
        private long refreshAt;
        private bool unavailable;
        private object manager;
        private Type managerType;

        // The .NET Framework app also runs on Windows editions without the
        // optional media API. Load WinRT lazily and keep COM off the UI thread.
        private Playback PlayingApp()
        {
            try
            {
                if(manager==null)
                {
                    managerType=Type.GetType("Windows.Media.Control.GlobalSystemMediaTransportControlsSessionManager, Windows.Media, ContentType=WindowsRuntime",true);
                    var operation=managerType.GetMethod("RequestAsync").Invoke(null,null);
                    var extensions=Type.GetType("System.WindowsRuntimeSystemExtensions, System.Runtime.WindowsRuntime, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089",true);
                    var asTask=extensions.GetMethods().First(m=>m.Name=="AsTask" && m.IsGenericMethod &&
                        m.GetGenericArguments().Length==1 && m.GetParameters().Length==1 &&
                        m.GetParameters()[0].ParameterType.Name=="IAsyncOperation`1");
                    var task=(Task)asTask.MakeGenericMethod(managerType).Invoke(null,new[]{operation});
                    if(!task.Wait(2500)) return null;
                    manager=task.GetType().GetProperty("Result").GetValue(task);
                }
                var current=managerType.GetMethod("GetCurrentSession");
                var session=current.Invoke(manager,null);
                if(session==null) return null;
                var getInfo=current.ReturnType.GetMethod("GetPlaybackInfo");
                var info=getInfo.Invoke(session,null);
                if(info==null) return null;
                string status=getInfo.ReturnType.GetProperty("PlaybackStatus").GetValue(info).ToString();
                var app=current.ReturnType.GetProperty("SourceAppUserModelId").GetValue(session) as string;
                return String.IsNullOrEmpty(app) ? null : new Playback { App=app.ToLowerInvariant(), Playing=status=="Playing" };
            }
            catch(Exception)
            {
                // Missing WinRT, a denied request or a session closed between
                // calls must leave the pet visible, never hide a browser by guess.
                unavailable=manager==null;
                return null;
            }
        }
    }

    // Never carry a paused session over a foreground-window or screen change.
    internal sealed class CinemaPause
    {
        private IntPtr active;
        private long since=-1;
        public bool Hold(IntPtr window,bool full,bool playing,long now)
        {
            if(!full || active!=window) { active=IntPtr.Zero; since=-1; }
            if(!full || window==IntPtr.Zero) return false;
            if(playing) { active=window; since=-1; return true; }
            if(active==IntPtr.Zero) return false;
            if(since<0) since=now;
            return now-since<4000;
        }
    }

    internal sealed partial class Pet
    {
        private readonly Cinema cinemaDetector=new Cinema();
        private bool cinema,sessionLocked;
        private long nextCinemaCheck;
        private bool Suppressed { get { return sessionLocked || cinema; } }

        private bool CinemaEligible(string program)
        {
            return prefs.Cinema && manual==null && !motion.Board.Active && demo<0 &&
                ForegroundGame.Find(profiles,program)==null;
        }

        private void SyncCinema(long t)
        {
            if(smoke || !Visible || sessionLocked || menuActive || dialog || motion.TouchStart>=0 || t<nextCinemaCheck) return;
            nextCinemaCheck=t+250;
            bool hide=false;
            if(prefs.Cinema)
            {
                foreground.Refresh(t);
                hide=CinemaEligible(foreground.ProcessName) && cinemaDetector.Active(foreground,Screen.FromControl(this).Bounds,t);
            }
            SetSuppression(false,hide);
        }

        // Keep Visible reserved for an explicit tray hide. A transparent,
        // non-hit-testable frame also lets a local update distinguish cinema
        // mode from a hidden installation that must restart with --start-hidden.
        private void SetSuppression(bool locked,bool watching)
        {
            if(locked==sessionLocked && watching==cinema) return;
            bool wasSuppressed=Suppressed;
            sessionLocked=locked;
            cinema=watching;
            if(!Visible || closing) return;
            if(Suppressed)
            {
                if(!wasSuppressed)
                {
                    if(Capture) Capture=false;
                    StopDemo();
                    motion.Clear(Now);
                    bubbles.Hide();
                    UpdateInput();
                    using(var blank=new Bitmap(Width,Height)) Present(blank);
                }
                if(locked) timer.Stop();
                else { timer.Interval=400; timer.Start(); }
                return;
            }
            UpdateInput();
            Draw(true);
            Wake();
            timer.Start();
        }

        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [DllImport("wtsapi32.dll")] private static extern bool WTSRegisterSessionNotification(IntPtr h,int scope);
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [DllImport("wtsapi32.dll")] private static extern bool WTSUnRegisterSessionNotification(IntPtr h);
        private IntPtr sessionWindow;

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            if(!smoke && WTSRegisterSessionNotification(Handle,0)) sessionWindow=Handle;
        }

        protected override void OnHandleDestroyed(EventArgs e)
        {
            if(sessionWindow!=IntPtr.Zero)
            {
                WTSUnRegisterSessionNotification(sessionWindow);
                sessionWindow=IntPtr.Zero;
            }
            base.OnHandleDestroyed(e);
        }

        protected override void WndProc(ref Message m)
        {
            if(m.Msg==0x02b1 && !closing) // WM_WTSSESSION_CHANGE, this session only
            {
                if(m.WParam==new IntPtr(7)) SetSuppression(true,cinema);
                if(m.WParam==new IntPtr(8))
                {
                    nextCinemaCheck=0;
                    SetSuppression(false,cinema);
                    SyncCinema(Now);
                }
            }
            base.WndProc(ref m);
            if(m.Msg==0x007e || (m.Msg==0x001a && m.WParam==new IntPtr(0x2f))) DisplayChanged();
        }
    }
}
