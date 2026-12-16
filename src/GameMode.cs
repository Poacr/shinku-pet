using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace ShinkuPet
{
    internal sealed partial class Pet
    {
        private List<GameProfile> profiles;
        private GameProfile manual;
        private readonly ForegroundGame foreground = new ForegroundGame();
        private bool Interactive { get { return Visible && !closing && !dialog && !prefs.Paused && !menuActive; } }
        private bool Through { get { return prefs.Through || (manual==null && motion.Board.Active && prefs.GameThrough); } }

        // Desktop mode allows the transparent edge outside the work area.
        // The game mouse and keycaps occupy that margin, so shift temporarily.
        private void KeepBoardOnScreen()
        {
            if(!motion.Board.Active)
            {
                if(desktopPosition.HasValue) Location=Fit(desktopPosition.Value);
                desktopPosition=null;
                return;
            }
            var work=Screen.FromControl(this).WorkingArea;
            var p=new Point(Math.Max(work.Left,Math.Min(Left,work.Right-Width)),
                Math.Max(work.Top,Math.Min(Top,work.Bottom-Height)));
            if(p==Location) return;
            if(!desktopPosition.HasValue && !motion.Dragging) desktopPosition=Location;
            Location=p;
        }

        private void SyncGame(long t)
        {
            if (smoke || menuActive) return;
            bool enabled=Interactive && demo<0 && (manual!=null || prefs.AutoGame);
            bool changed=enabled && foreground.Refresh(t);
            GameProfile next=!enabled ? null : manual ?? foreground.Match(profiles);
            ApplyGame(next,changed,t);
        }

        private void ApplyGame(GameProfile next, bool changed, long t)
        {
            if (motion.Board.Profile==next && (!changed || next==null)) return;
            if (motion.TouchStart>=0)
            {
                if(motion.Dragging) Save();
                Capture=false;
            }
            motion.SwitchGame(next,t);
            PassThrough(Through);
            bubbles.Hide();
            Wake();
        }

        private void OnKeyChanged(string key,bool downNow)
        {
            if(!Interactive || !prefs.Keyboard) return;
            long t=Now;
            if(downNow) StopDemo();
            SyncGame(t);
            if(motion.Board.Active)
            {
                if(motion.GameEvent(key,downNow,false,t)) Wake();
            }
            else if(downNow)
            {
                motion.Key(key,t,prefs.Labels);
                Wake();
            }
            else motion.NoteInput(t);
        }

        private void OnMouseChanged(string key,bool downNow)
        {
            if(!Interactive) return;
            long t=Now;
            if(downNow) StopDemo();
            SyncGame(t);
            if(motion.Board.Active)
            {
                if(motion.GameEvent(key,downNow,true,t)) Wake();
                return;
            }
            motion.NoteInput(t);
            if(!downNow || motion.TouchStart>=0) return;
            if(!Through && (key=="left" || key=="right"))
            {
                Point p=PointToClient(Control.MousePosition);
                if(ClientRectangle.Contains(p) && render.Frame.GetPixel(p.X,p.Y).A>0) return;
            }
            motion.Mouse(key,t);
            Wake();
        }

        private void OnMouseMoved(int dx,int dy)
        {
            if(!Interactive || motion.TouchStart>=0) return;
            // The gaze and mouse display preferences affect graphics only.
            long now=Now;
            bool asleep=motion.Sleeping(now);
            if(!motion.MovePointer(dx,dy,now)) return;
            if(asleep) Wake();
            if(motion.Holding || demo>=0) return;
            if(motion.Board.Active)
            {
                if(!prefs.GameMouseMotion) return;
                motion.Board.Move(dx,dy);
            }
            else
            {
                if(!prefs.MouseMotion || prefs.Outfit==3) return;
            }
            // Desktop gaze samples the real pointer once per frame, even if
            // multiple raw input packets arrive in the same timer interval.
            Wake();
        }

        private void GameMenu(ToolStripItemCollection root)
        {
            var items=Item(root,"游戏模式",null).DropDownItems;
            string status=manual!=null ? "手动 · "+manual.Name : !prefs.AutoGame ? "游戏模式已关闭" :
                motion.Board.Active ? "正在玩 · "+motion.Board.Profile.Name : "等待已配置的游戏进入前台";
            Item(items,status.Replace("&","&&"),null).Enabled=false;
            Item(items,"配置游戏与按键…",EditGames).ForeColor=Color.FromArgb(170,51,85);
            items.Add(new ToolStripSeparator());
            Item(items,"自动识别前台游戏",delegate { manual=null; prefs.AutoGame=true; ResetInput(); },manual==null && prefs.AutoGame);
            var choose=Item(items,"手动固定游戏",null,manual!=null);
            choose.Enabled=profiles.Count>0;
            foreach(var p in profiles)
            {
                var profile=p;
                Item(choose.DropDownItems,profile.Name.Replace("&","&&"),delegate {
                    manual=profile;
                    if(!Visible) ToggleVisible();
                    ResetInput();
                },manual==profile);
            }
            Item(items,"关闭游戏模式",delegate { manual=null; prefs.AutoGame=false; ResetInput(); },manual==null && !prefs.AutoGame);
            items.Add(new ToolStripSeparator());
            Item(items,"佩戴猫耳耳机",delegate { prefs.Headset=!prefs.Headset; Wake(); },prefs.Headset);
            Item(items,"鼠标跟随",delegate { prefs.GameMouseMotion=!prefs.GameMouseMotion; ResetInput(); },prefs.GameMouseMotion);
            Item(items,"自动识别时穿透桌宠",delegate{prefs.GameThrough=!prefs.GameThrough;PassThrough(Through);},prefs.GameThrough);
            var show=Item(items,"显示游戏键位",delegate { prefs.GameKeys=!prefs.GameKeys; ResetInput(); },prefs.ShowGameKeys);
            show.Enabled=prefs.Keyboard;
            if(!prefs.Keyboard) Item(items,"需先开启键盘互动",null).Enabled=false;
        }

        private void EditGames()
        {
            ShowPanel(delegate
            {
                var draft=new List<GameProfile>(profiles);
                using(var editor=new GameEditor(draft,art.Get(prefs.Outfit,"type"),badge,prefs.ShowGameKeys))
                {
                    if(editor.ShowDialog()!=DialogResult.OK) return;
                    GameProfile.Save(Preferences.Games,draft);
                    profiles=draft;
                    if(manual!=null) manual=ForegroundGame.Find(profiles,manual.ProcessName);
                }
            });
        }
    }
}
