using System;
using System.Drawing;
using System.IO;

namespace ShinkuPet
{
    internal static class HeadsetTests
    {
        private static void Check(bool ok,string message)
        {
            if(!ok) throw new Exception("Game headset: "+message);
        }

        private static void Settings()
        {
            string path=Path.Combine(Path.GetTempPath(),Guid.NewGuid()+".ini");
            try
            {
                Check(Preferences.Load(path).Headset,"default on");
                File.WriteAllLines(path,new[]{"Keyboard=1","Labels=0","GameKeys=1","AutoGame=0","MouseMotion=0"});
                var p=Preferences.Load(path);
                Check(p.Headset,"upgrade from a settings file without the accessory");
                foreach(bool enabled in new[]{false,true})
                {
                    p.Headset=enabled;
                    p.Save(path);
                    p=Preferences.Load(path);
                    Check(p.Headset==enabled && !p.AutoGame && !p.MouseMotion && !p.Labels && p.ShowGameKeys,
                        "save independently of game detection, mouse motion and key labels");
                }
            }
            finally { File.Delete(path); }
        }

        // Compare regions at the same instant, independent of the palette and exact contours.
        private static bool Differs(Bitmap a,Bitmap b,int top,int bottom,int left=0,int right=100)
        {
            int step=Math.Max(1,a.Width/80);
            for(int y=a.Height*top/100;y<a.Height*bottom/100;y+=step)
                for(int x=a.Width*left/100;x<a.Width*right/100;x+=step)
                    if(a.GetPixel(x,y)!=b.GetPixel(x,y)) return true;
            return false;
        }

        public static void Run()
        {
            Settings();
            var game=new GameProfile("Test","test",new[]{"W","A","S","D"});
            var motion=new Motion();
            using(var art=new Art())
            {
                motion.SwitchGame(game,0);
                foreach(int size in Preferences.Sizes)
                using(var r=new Renderer(art,motion,size))
                {
                    foreach(int outfit in new[]{0,1,2,Art.Christmas})
                    {
                        string context=outfit+" at "+size;
                        bool labels=outfit!=1;
                        r.Draw(outfit,0,labels,false);
                        using(var bare=(Bitmap)r.Frame.Clone())
                        {
                            Check(r.Draw(outfit,0,labels),"toggle invalidates idle frame "+context);
                            Check(Differs(bare,r.Frame,0,35),"headwear visible "+context);
                            Check(!Differs(bare,r.Frame,85,100),"keyboard unchanged "+context);
                            Check(!r.Draw(outfit,0,labels,true),"idle frame cached "+context);
                            if(size==Preferences.Sizes[0])
                                Check(r.Draw(outfit,0,labels,false) && !Differs(bare,r.Frame,0,100),
                                    "removing headset restores original frame "+context);
                        }
                    }
                }

                using(var r=new Renderer(art,motion,256))
                {
                    r.Draw(0,0,false,true);
                    using(var idle=(Bitmap)r.Frame.Clone())
                    {
                        foreach(string button in new[]{"left","right"})
                        {
                            motion.SwitchGame(game,0);
                            motion.GameEvent(button,true,true,1);
                            r.Draw(0,5,false,true);
                            Check(!Differs(idle,r.Frame,35,55,0,35),"no far side flicker on mouse click");
                            Check(Differs(idle,r.Frame,35,55,50,100),"mouse cup on "+button);
                        }
                        motion.SwitchGame(game,0);
                        motion.GameEvent("W",true,false,1);
                        r.Draw(0,5,false,true);
                        Check(Differs(idle,r.Frame,35,55,60,80) && !Differs(idle,r.Frame,35,55,0,35),
                            "key lights the visible earcup");
                        r.Draw(0,5,false,false);
                        using(var bare=(Bitmap)r.Frame.Clone()){
                            motion.SwitchGame(game,0);
                            r.Draw(0,5,false,false);
                            Check(!Differs(bare,r.Frame,35,55,50,100),"no light without headset");
                        }
                    }
                    motion.SwitchGame(game,0);
                    motion.GameEvent("W",true,false,1);
                    motion.GameEvent("D",true,false,2);
                    r.Draw(0,5,false,true);
                    r.Draw(0,85,false,true);
                    Check(r.Panel.Left.Position==r.Panel.Target("D") && motion.Board.Lit("W"),
                        "keyboard hand stays on most recent chord key with hidden labels");
                    motion.SwitchGame(null,100);
                    motion.Key("W",100,false);
                    r.Draw(0,130,false,true);
                    using(var desktop=(Bitmap)r.Frame.Clone())
                    {
                        r.Draw(0,130,false,false);
                        Check(!Differs(desktop,r.Frame,0,100),"desktop typing unaffected after leaving game");
                    }
                }
            }
        }
    }
}
