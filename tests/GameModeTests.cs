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

        public static void Run()
        {
            var profiles=GameProfile.Defaults();
            var world=ForegroundGame.Find(profiles,"monsterhunterWORLD");
            Check(world!=null && ForegroundGame.Find(profiles,"MonsterHunterWorldLauncher")==null,"exact process");
            Check(ForegroundGame.Find(profiles,null)==null,"no foreground");
            var m=new Motion {Fixed=true};
            m.Key("P",0,true);
            m.SwitchGame(world,50);
            Check(!m.Holding && m.Pose(91000,0)=="type" && m.Bubbles.Count==0,"fixed and no old labels");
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
            Check(m.Board.Lit("x1") && m.Board.Lit("wheelUp"),"very short taps visible");
            m.Prune(400);
            Check(m.Board.Lit("W") && m.Board.Lit("Shift") && m.Board.Lit("left") && m.Board.Lit("x2")
                && !m.Board.Lit("x1") && !m.Board.Lit("wheelUp"),"independent holds");
            Check(m.Pose(401,2)=="type" && m.Bubbles.Count==0 && !m.UsingPad,"no pose or label takeover");
            m.GameEvent("W",false,false,402);
            Check(!m.Board.Lit("W") && m.Board.Lit("Shift"),"release");
            m.Board.Move(4,7);m.Board.Move(6,-15);m.Prune(410);
            Check(m.Board.X>0 && m.Board.Y<0,"aggregate moves");
            m.Prune(700);
            Check(!m.Board.Animating && m.Board.Lit("left"),"recenter");
            m.SwitchGame(profiles[3],800);
            Check(!m.Board.Lit("Shift") && !m.Board.Lit("left") && !m.GameEvent("W",true,false,820),"switch layouts");
            m.SwitchGame(null,840);
            Check(m.Holding && m.Pose(850,2)=="pad","restore fixed controller");
            m.Fixed=false;
            m.Mouse("x1",860);m.Mouse("x2",870);
            Check(m.Bubbles.Count==2 && m.Bubbles[1].Text=="侧键 2","desktop side buttons");

            using(var art=new Art())
            {
                art.SetCustom(new Dictionary<string,Bitmap>{{"idle",new Bitmap(2,2)}});
                foreach(int size in Preferences.Sizes)
                using(var renderer=new Renderer(art,m,size))
                {
                    foreach(var p in profiles)
                    {
                        m.SwitchGame(p,0);
                        Check(renderer.Panel.Update(m.Board,true),"refresh on profile");
                        Check(!renderer.Panel.Update(m.Board,true),"idle panel is cached");
                        Check(renderer.Panel.Image.GetPixel(0,0).A==0,"transparent corners");
                        Check(renderer.Panel.Update(m.Board,false),"hide key names");
                        Check(m.GameEvent(p.Keys[0],true,false,5),"configured key");
                        Check(renderer.Panel.Update(m.Board,true),"update on press");
                        renderer.Draw(3,20);
                        var frame=renderer.Frame;
                        Check(frame.GetPixel(frame.Width/2,frame.Height/2).A>100,"custom theme type fallback");
                    }
                }
            }

            string path=Path.Combine(Path.GetTempPath(),Guid.NewGuid()+".ini");
            try
            {
                File.WriteAllLines(path,new[]{"Keyboard=1","Labels=1","X=100","Y=-100","Size=256","Locked=1"});
                var prefs=Preferences.Load(path);
                Check(prefs.AutoGame && prefs.MouseMotion && prefs.GameThrough && prefs.Labels && prefs.Locked,"upgrade");
                prefs.AutoGame=prefs.MouseMotion=prefs.GameThrough=false;
                prefs.Save(path);
                prefs=Preferences.Load(path);
                Check(!prefs.AutoGame && !prefs.MouseMotion && !prefs.GameThrough && prefs.Size==256 && prefs.Y==-100,"save flags");
            }
            finally {if(File.Exists(path)) File.Delete(path);}
        }
    }

    internal sealed partial class Pet
    {
        internal void CheckGameWindow()
        {
            prefs.Paused=false;
            prefs.Keyboard=prefs.Labels=true;
            var profile=profiles[0];
            ApplyGame(profile,true,Now);
            if ((ReadStyle(Handle,-20)&0x20)==0) throw new Exception("Game auto pass-through");
            input.Dispatch(1,IntPtr.Zero,new RawBody{ VirtualKey=80 });
            input.Dispatch(1,IntPtr.Zero,new RawBody{ VirtualKey=87 });
            input.Dispatch(0,IntPtr.Zero,new RawBody{ X=20,Y=-2,MouseFlags=0x145 });
            motion.Prune(Now);
            Draw();
            if(!bubbles.Visible || motion.Bubbles.Count!=0 || !motion.Board.Lit("W") || motion.Board.Lit("P")
                || !motion.Board.Lit("x1") || !motion.Board.Lit("x2") || motion.Board.X<=0)
                throw new Exception("Game overlay input");
            ApplyGame(profile,true,Now);
            if(motion.Board.Lit("W") || motion.Board.Lit("x1")) throw new Exception("Focus change");
            ApplyGame(null,true,Now);
            Draw();
            if((ReadStyle(Handle,-20)&0x20)!=0 || bubbles.Visible) throw new Exception("Leave game");
            motion.SwitchGame(profile,Now);
            prefs.Paused=true;
            ResetInput();
            if(motion.Board.Active || bubbles.Visible) throw new Exception("Pause");
        }
    }
}
