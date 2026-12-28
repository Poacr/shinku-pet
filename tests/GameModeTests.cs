using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using RawBody = ShinkuPet.InputMonitor.RawBody;

namespace ShinkuPet
{
    internal static class GameModeTests
    {
        private static void Check(bool pass,string label)
        {
            if(!pass) throw new Exception("Game mode: "+label);
        }

        private static bool Changed(Bitmap before,Bitmap after,Rectangle area)
        {
            for(int y=area.Top;y<area.Bottom;y++)
                for(int x=area.Left;x<area.Right;x++)
                    if(before.GetPixel(x,y)!=after.GetPixel(x,y)) return true;
            return false;
        }

        private static void CheckMouseOnly(Art art,GameProfile game)
        {
            var m=new Motion();
            // At 256 px the frame matches the 320-unit game coordinates.
            // Freeze the breathing clock so only mouse input can change pixels.
            using(var r=new Renderer(art,m,256))
            foreach(int outfit in new[]{0,1,2,Art.Christmas})
            foreach(bool headset in new[]{false,true})
            {
                m.SwitchGame(game,0);
                r.Draw(outfit,100,true,headset);
                using(var before=(Bitmap)r.Frame.Clone())
                {
                    m.Board.Move(500,500);
                    m.Prune(100);
                    Check(r.Draw(outfit,100,true,headset),"redraw on pad movement");
                    Check(!Changed(before,r.Frame,new Rectangle(0,0,320,194)),"mouse cannot move head or torso");
                    Check(Changed(before,r.Frame,new Rectangle(220,230,90,32)),"mouse hand follows");
                    Check(Changed(before,r.Frame,new Rectangle(220,282,90,26)),"mouse follows on mat");
                    Check(!r.Draw(outfit,100,true,headset),"cache settled pose");
                }
            }
        }

        // Project an interior point on a button onto the rendered desk. Front
        // points toward the viewer, so the positive X cap is Shinku's left.
        private static Rectangle ButtonArea(bool right,bool swap,float x,float y)
        {
            float dir=right?-1:1;
            float dx=(right!=swap?81:231)-160+x*.97f, dy=1+y*.91f;
            int u=(int)Math.Round(160+.95f*dx-dir*.465f*dy);
            int v=(int)Math.Round(260.6f+dir*.058f*dx+.78f*dy);
            return new Rectangle(u-2,v-2,4,4);
        }

        // Antialiasing at the rim of the wheel can pick up a few pixels
        // from either adjacent cap. Count only substantial interior changes.
        private static int ButtonPixels(Bitmap rest,Bitmap pressed,Rectangle area)
        {
            int count=0;
            for(int y=area.Top;y<area.Bottom;y++)
            for(int x=area.Left;x<area.Right;x++) {
                Color a=rest.GetPixel(x,y),b=pressed.GetPixel(x,y);
                if(Math.Abs(a.R-b.R)+Math.Abs(a.G-b.G)+Math.Abs(a.B-b.B)>60)count++;
            }
            return count;
        }

        private static void CheckMouseButtons(Art art,GameProfile game)
        {
            // Input comes from the device. Its physical 1 is XButton2 and
            // physical 2 is XButton1. Check actual pixels, not just input flags.
            ushort[] bits={1,4,0x100,0x40,0x10};
            string[] names={"left","right","x1","x2","middle"};
            var m=new Motion();
            using(var input=new InputMonitor())
            using(var r=new Renderer(art,m,256))
            {
                long time=0;
                input.MouseChanged+=(name,down)=>m.GameEvent(name,down,true,time);
                foreach(bool right in new[]{false,true})
                foreach(bool swap in new[]{false,true})
                {
                    r.Panel.FaceRight=right; r.Panel.ReverseDevices=swap;
                    var areas=new[]{ButtonArea(right,swap,11,16),ButtonArea(right,swap,-11,16),
                        ButtonArea(right,swap,25,13),ButtonArea(right,swap,26,-3),ButtonArea(right,swap,0,17)};
                    m.SwitchGame(game,time);
                    r.Draw(0,time);
                    using(var rest=(Bitmap)r.Frame.Clone())
                    foreach(ushort mask in new ushort[]{1,4,0x100,0x40,0x10,5,0x140,0x101})
                    {
                        input.Dispatch(0,IntPtr.Zero,new RawBody { MouseFlags=mask });
                        r.Draw(0,time);
                        time+=165; m.Prune(time); r.Draw(0,time);
                        for(int i=0;i<bits.Length;i++) {
                            bool down=(mask & bits[i])!=0;
                            string label=names[i]+" mask "+mask+" facingRight="+right+" reverse="+swap;
                            Check(m.Board.Lit(names[i])==down,"raw button "+label);
                            int changed=ButtonPixels(rest,r.Frame,areas[i]);
                            Check((changed>=5)==down,"button position "+label+" changed="+changed);
                        }
                        input.Dispatch(0,IntPtr.Zero,new RawBody { MouseFlags=(ushort)(mask<<1) });
                        r.Draw(0,time);
                        time+=120; m.Prune(time); r.Draw(0,time);
                        foreach(var area in areas)Check(ButtonPixels(rest,r.Frame,area)==0,"mouse button release "+area);
                    }
                }
            }
        }

        private static void CheckDesk(Art art,GameProfile game)
        {
            var m=new Motion();
            m.SwitchGame(game,0);
            using(var r=new Renderer(art,m,256))
            {
                foreach(bool headset in new[]{false,true})
                {
                    r.Draw(0,0,false,headset);
                    // The default side view exposes a triangle of blue vest
                    // between the near shoulder, white collar and bow.
                    int blue=0;
                    for(int y=207;y<234;y++)
                    for(int x=145;x<191;x++)
                    {
                        var c=r.Frame.GetPixel(x,y);
                        if(c.B>=151 && c.B>c.R+53 && c.B>c.G+52) blue++;
                    }
                    Check(blue>=30,"game vest visible with or without headset");
                }
                // Hold W while the hand moves to Shift. Hidden key names must
                // not turn off the visible feedback for the first switch.
                using(var before=(Bitmap)r.Frame.Clone())
                {
                    m.GameEvent("W",true,false,1);
                    m.GameEvent("Shift",true,false,2);
                    r.Draw(0,2,false);
                    m.Prune(120);
                    r.Draw(0,120,false);
                    int highlighted=0;
                    for(int y=244;y<261;y++)
                    for(int x=54;x<78;x++)
                    {
                        Color c=r.Frame.GetPixel(x,y);
                        if(c.R>c.G+70 && c.R>c.B+55 && before.GetPixel(x,y).G>130) highlighted++;
                    }
                    Check(highlighted>60,"unlabelled movement key stays lit in a chord");
                }
                var packed=new GameProfile("Dense","dense",new[]{
                    "Backspace","Shift","Num Enter","Caps Lock","Delete","W",
                    "Insert","NumLock","Space","Enter","Ctrl","Q"});
                long time=150;
                foreach(bool reverse in new[]{false,true})
                foreach(bool right in new[]{false,true})
                {
                    r.Panel.FaceRight=right;
                    r.Panel.ReverseDevices=reverse;
                    m.SwitchGame(packed,time);
                    r.Draw(0,time);
                    foreach(var pair in r.Panel.Caps) {
                        var inside=pair.Value;
                        inside.Inflate(-2,-2);
                        Check(inside.Contains(r.Panel.Target(pair.Key)),"packed layout contact "+pair.Key);
                    }
                    foreach(int step in new[]{-1000,1000})
                    {
                        m.Board.Move(step,step);
                        time+=500;
                        m.Prune(time);
                        r.Draw(0,time);
                        var center=r.Panel.MouseCenter;
                        Check(center.X-21>=191 && center.X+33<=274 &&
                              center.Y-23>=233 && center.Y+28<=302,"mouse and side buttons inside mat");
                    }
                }
            }
        }

        private static void CheckGameSleep(Art art,GameProfile game)
        {
            foreach(int outfit in new[]{0,1,2,Art.Christmas})
            {
                var m=new Motion();
                m.SwitchGame(game,0);
                using(var r=new Renderer(art,m,192))
                using(var desktop=new Renderer(art,new Motion(),192))
                {
                    var area=new Rectangle(Point.Empty,r.Frame.Size);
                    Check(m.Pose(59999,outfit)=="type" && r.Draw(outfit,59999),"game before deadline");
                    Check(m.Pose(60000,outfit)=="sleep" && m.Board.Active && r.Draw(outfit,60000),
                        "game sleeps without dropping the profile");
                    desktop.Draw(outfit,60000);
                    Check(!Changed(desktop.Frame,r.Frame,area),"same sleep artwork as desktop "+outfit);
                    Check(m.GameEvent("W",true,false,60001) && m.Pose(60001,outfit)=="type" &&
                        m.Board.Lit("W") && r.Draw(outfit,60001) && Changed(desktop.Frame,r.Frame,area),
                        "first key wakes game and registers on the keyboard");
                    m.GameEvent("W",false,false,60010);
                    m.Prune(60200);
                    Check(m.Pose(120009,outfit)=="type" && m.Pose(120010,outfit)=="sleep",
                        "game sleeps one minute after key release");
                    Check(!m.MovePointer(1,0,120011) && m.MovePointer(8,0,120012) &&
                        m.Pose(120012,outfit)=="type","deliberate movement wakes game");
                    Check(m.Pose(180012,outfit)=="sleep" && !m.GameEvent("unmapped",true,false,180013)
                        && m.Pose(180013,outfit)=="type","a filtered key still wakes the game");
                }
            }
        }

        public static void Run()
        {
            var profiles=GameProfile.Defaults();
            var world=ForegroundGame.Find(profiles,"monsterhunterWORLD");
            Check(world!=null && ForegroundGame.Find(profiles,"MonsterHunterWorldLauncher")==null,"exact process");
            Check(ForegroundGame.Find(profiles,null)==null,"no foreground");
            var m=new Motion {Fixed=true};
            m.Key("P",0,true);
            m.SwitchGame(world,50);
            Check(!m.Holding && m.Pose(50,0)=="type" && m.Bubbles.Count==0,"fixed and no old labels");
            Check(!m.GameEvent("P",true,false,54) && !m.Board.Lit("P") && m.Until==50,"filtered");
            m.GameEvent("W",true,false,70);
            Check(!m.GameEvent("W",true,false,71),"ignore auto-repeat");
            m.GameEvent("Shift",true,false,72);
            m.GameEvent("left",true,true,73);
            m.GameEvent("x1",true,true,74);
            m.GameEvent("x2",true,true,75);
            m.GameEvent("x1",false,true,76);
            m.GameEvent("wheelUp",true,true,77);
            m.Pad("B",78);
            m.Prune(90);
            Check(m.Board.Lit("x2") && m.Board.Lit("wheelUp"),"very short taps visible");
            m.Prune(400);
            Check(m.Board.Lit("W") && m.Board.Lit("Shift") && m.Board.Lit("left") && m.Board.Lit("x1")
                && !m.Board.Lit("x2") && !m.Board.Lit("wheelUp"),"independent holds");
            Check(m.Pose(401,2)=="type" && m.Bubbles.Count==0 && !m.UsingPad,"no pose or label takeover");
            m.GameEvent("W",false,false,402);
            Check(!m.Board.Lit("W") && m.Board.Lit("Shift"),"release");
            m.Board.Move(4,7);m.Board.Move(6,-15);m.Prune(410);
            Check(m.Board.PadX>0 && m.Board.PadY<0,"aggregate moves");
            m.Prune(700);
            Check(!m.Board.Animating && m.Board.Lit("left"),"settle while held");
            m.SwitchGame(profiles[3],800);
            Check(!m.Board.Lit("Shift") && !m.Board.Lit("left") && !m.GameEvent("W",true,false,820),"switch layouts");
            m.SwitchGame(null,840);
            Check(m.Holding && m.Pose(850,2)=="pad","restore fixed controller");
            m.Mouse("x1",851);
            Check(m.Pose(852,2)=="wink" && m.Until==1296,"first side button keeps fixed controller wink");
            m.Mouse("x2",853);
            Check(m.Pose(854,2)=="focus" && m.Until==1298 && m.Bubbles.Count==0,"second side button keeps fixed controller focus");
            m.Fixed=false;
            m.Mouse("x1",860);m.Mouse("x2",870);
            Check(m.Bubbles.Count==0 && m.Pose(872,0)=="cheer","first desktop side button points right without interruption");
            m.Mouse("x2",2150);
            Check(m.Bubbles.Count==0 && m.Pose(2151,0)=="point","second desktop side button points left without labels");

            using(var art=new Art())
            {
                CheckMouseOnly(art,world);
                CheckMouseButtons(art,world);
                CheckDesk(art,world);
                CheckGameSleep(art,world);
                art.SetCustom(new Dictionary<string,Bitmap>{{"idle",new Bitmap(2,2)}});
                foreach(int size in Preferences.Sizes)
                using(var renderer=new Renderer(art,m,size))
                {
                    foreach(var p in profiles)
                    {
                        m.SwitchGame(p,0);
                        Check(renderer.Draw(3,0,true),"refresh on profile");
                        Check(!renderer.Draw(3,0,true),"idle panel is cached");
                        Check(renderer.Frame.GetPixel(0,0).A==0,"transparent corners");
                        Check(renderer.Draw(3,0,false),"hide key names");
                        Check(renderer.Panel.Caps.Count==p.Keys.Length,"hidden labels keep the same layout");
                        Check(m.GameEvent(p.Keys[0],true,false,5),"configured key");
                        Check(renderer.Draw(3,20,true),"update on press");
                        Check(renderer.Panel.Moving,"start keypress");
                        renderer.Draw(3,100);
                        var pos=renderer.Panel.Target(p.Keys[0]);
                        Check(pos.Y>240 && renderer.Panel.Left.Position==pos,"hit key below character");
                        var frame=renderer.Frame;
                        Check(frame.GetPixel(frame.Width/2,frame.Height/2).A>100,"custom theme type fallback");
                    }
                }
                using(var r=new Renderer(art,m,256))
                {
                    var layouts=new List<GameProfile>(profiles);
                    layouts.Add(new GameProfile("Full","full","W A S D Q R 1 2 3 4 5 Shift".Split(' ')));
                    layouts.Add(new GameProfile("Solo","solo",new[]{"Space"}));
                    foreach(var p in layouts)
                    {
                        m.SwitchGame(p,0);
                        r.Draw(0,0);
                        PointF mouse=r.Panel.MouseCenter;
                        PointF rest=r.Panel.Left.Position;
                        long time=5;
                        foreach(string key in p.Keys)
                        {
                            m.GameEvent(key,true,false,time);
                            r.Draw(0,time);
                            m.GameEvent(key,false,false,time+1);
                            r.Draw(0,time+80);
                            var point=r.Panel.Target(key);
                            Check(r.Panel.Caps[key].Contains(point) && point.Y>240,"key target");
                            Check(r.Panel.Left.Position==point && r.Panel.MouseCenter==mouse,"keyboard hand on "+key);
                            m.Prune(time+114);
                            r.Draw(0,time+114);
                            r.Draw(0,time+231);
                            Check(!r.Panel.Moving && r.Panel.Left.Position==rest && r.Panel.MouseCenter==mouse,"return to rest");
                            time+=240;
                        }
                    }
                    m.SwitchGame(world,0);
                    m.GameEvent("Shift",true,false,5);m.GameEvent("W",true,false,6);
                    r.Draw(0,10);r.Draw(0,90);
                    var centre=r.Panel.MouseCenter;
                    Check(r.Panel.Left.Position==r.Panel.Target("W") && m.Board.Lit("Shift"),"newest chord key");
                    m.GameEvent("W",false,false,90);m.GameEvent("W",true,false,91);
                    r.Draw(0,91);r.Draw(0,108);
                    Check(r.Panel.Moving && r.Panel.Left.Position.Y<r.Panel.Target("W").Y,"repeat bounce");
                    r.Draw(0,110,false);r.Draw(0,180,false);
                    Check(r.Panel.Left.Position==r.Panel.Target("W") && r.Panel.MouseCenter==centre,"hidden names preserve hand roles");
                    m.GameEvent("W",false,false,200);
                    m.Board.Move(400,-500);
                    m.Prune(205);r.Draw(0,205,false);
                    r.Draw(0,283,false);
                    Check(r.Panel.MouseCenter.X>centre.X && r.Panel.MouseCenter.Y<centre.Y &&
                        r.Panel.Left.Position==r.Panel.Target("Shift"),"mouse travels while key hand returns to held key");
                    m.GameEvent("left",true,true,284);
                    m.Board.Move(-900,1200);
                    m.Prune(298);r.Draw(0,298,false);
                    Check(r.Panel.MouseCenter.X<centre.X && r.Panel.MouseCenter.Y>centre.Y && m.Board.Lit("left") &&
                        r.Panel.Left.Position==r.Panel.Target("Shift"),"dragging across the mat while holding Shift");
                }
            }

            string path=Path.Combine(Path.GetTempPath(),Guid.NewGuid()+".ini");
            try
            {
                File.WriteAllLines(path,new[]{"Keyboard=1","Labels=1","X=100","Y=-100","Size=256","Locked=1"});
                var prefs=Preferences.Load(path);
                Check(prefs.AutoGame && prefs.MouseMotion && !prefs.Through && prefs.Labels && prefs.ShowGameKeys && prefs.Locked,"upgrade");
                File.WriteAllLines(path,new[]{"Keyboard=1","Labels=0","X=100","Y=-100","Size=256","Locked=1"});
                prefs=Preferences.Load(path);
                Check(!prefs.Labels && !prefs.ShowGameKeys,"old hidden labels stay hidden on upgrade");
                prefs.GameKeys=true;
                prefs.AutoGame=prefs.MouseMotion=false;
                prefs.Through=true;
                prefs.Save(path);
                prefs=Preferences.Load(path);
                Check(!prefs.AutoGame && !prefs.MouseMotion && prefs.Through && prefs.Size==256 && prefs.Y==-100,"save flags");
                Check(!prefs.Labels && prefs.ShowGameKeys,"show keys only in games");
                prefs.Keyboard=false;
                Check(!prefs.ShowGameKeys,"keyboard off overrides game display");
                prefs.Keyboard=prefs.Labels=true;
                prefs.GameKeys=false;
                prefs.Save(path);
                prefs=Preferences.Load(path);
                Check(prefs.Labels && !prefs.ShowGameKeys,"desktop only");
            }
            finally {if(File.Exists(path)) File.Delete(path);}
        }
    }

    internal sealed partial class Pet
    {
        internal void CheckGameWindow()
        {
            prefs.Paused=false;
            prefs.Keyboard=prefs.GameKeys=true;
            prefs.Labels=false;
            prefs.MouseMotion=false;
            prefs.GameMouseMotion=true;
            var profile=profiles[0];
            ApplyGame(profile,true,Now);
            if (Through || (ReadStyle(Handle,-20)&0x20)!=0) throw new Exception("Game ignored global pass-through setting");
            prefs.Through=true;
            PassThrough(Through);
            if ((ReadStyle(Handle,-20)&0x20)==0) throw new Exception("Game pass-through");
            input.Dispatch(1,IntPtr.Zero,new RawBody{ VirtualKey=80 });
            input.Dispatch(1,IntPtr.Zero,new RawBody{ VirtualKey=87 });
            input.Dispatch(0,IntPtr.Zero,new RawBody{ X=20,Y=-2,MouseFlags=0x145 });
            motion.Prune(Now);
            Draw();
            if(bubbles.Visible || motion.Bubbles.Count!=0 || !motion.Board.Lit("W") || motion.Board.Lit("P")
                || !motion.Board.Lit("x1") || !motion.Board.Lit("x2") || motion.Board.PadX<=0 || motion.Board.PadY>=0)
                throw new Exception("Game overlay input");
            ApplyGame(profile,true,Now);
            if(motion.Board.Lit("W") || motion.Board.Lit("x1") || motion.Board.PadX!=0) throw new Exception("Focus change");
            prefs.GameMouseMotion=false;
            prefs.MouseMotion=true;
            input.Dispatch(0,IntPtr.Zero,new RawBody{ X=140,Y=60,MouseFlags=0x04 });
            motion.Prune(Now);
            if(motion.Board.PadX!=0 || motion.Board.PadY!=0 || !motion.Board.Lit("right"))
                throw new Exception("Game movement disabled independently of desktop and buttons");
            ApplyGame(null,true,Now);
            if (!Through || (ReadStyle(Handle,-20)&0x20)==0) throw new Exception("Lost pass-through leaving the game");
            prefs.Through=false;
            PassThrough(Through);
            OnKeyChanged("W",true);
            Draw();
            if((ReadStyle(Handle,-20)&0x20)!=0 || bubbles.Visible || motion.Bubbles.Count!=0 || motion.ActionName!="type")
                throw new Exception("Desktop keyboard animation without labels after leaving game");
            motion.SwitchGame(profile,Now);
            prefs.Paused=true;
            ResetInput();
            if(motion.Board.Active || bubbles.Visible) throw new Exception("Pause");
        }
    }
}
