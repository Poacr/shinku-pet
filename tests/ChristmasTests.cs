using System;
using System.Drawing;
using System.IO;

namespace ShinkuPet
{
    internal static class ChristmasTests
    {
        private static void Check(bool ok,string message)
        {
            if(!ok) throw new Exception("Christmas: "+message);
        }

        private static bool RedHat(Bitmap frame)
        {
            // The velvet peak must sit in the space above the original hair.
            for(int y=0;y<frame.Height/6;y++)
            {
                var color=frame.GetPixel(frame.Width/2,y);
                if(color.A>150 && color.R>150 && color.R>color.G*2) return true;
            }
            return false;
        }

        private static void Eyes(Art art,int size)
        {
            var motion=new Motion();
            using(var r=new Renderer(art,motion,size))
            {
                foreach(string pose in new[]{"idle","blink","peek","type","left","right","wheel","point","cheer"})
                {
                    motion.Play(pose,0,500);
                    r.Draw(Art.Christmas,250,pointer:new Point(-900,180));
                    using(var before=(Bitmap)r.Frame.Clone())
                    {
                        r.Draw(Art.Christmas,250,pointer:new Point(900,180));
                        int changes=0,w=before.Width;
                        for(int y=0;y<w;y+=2)
                            for(int x=0;x<w;x+=2)
                            {
                                if(before.GetPixel(x,y)==r.Frame.GetPixel(x,y)) continue;
                                changes++;
                                // The head now uses the daily body's scale. Hat padding
                                // occupies the top margin, putting the eyes higher.
                                Check(y>w*.49 && y<w*.68 && x>w*.33 && x<w*.70,"gaze shifted outside eyes on "+pose);
                            }
                        Check((changes>0)==(pose!="blink"),"eye tracking for "+pose);
                    }
                }
                foreach(string key in new[]{"A","Y","左摇杆↑","右摇杆↑"})
                {
                    motion.Clear(0);
                    motion.Pad(key,0,false);
                    foreach(int t in new[]{127,200,255,306,383})
                    {
                        r.Draw(Art.Christmas,t);
                        for(int x=0;x<r.Frame.Width;x++)
                            Check(r.Frame.GetPixel(x,0).A<16,"clipped crown on "+key+" at size "+size);
                    }
                }
            }
        }

        private static bool Same(Bitmap first,Bitmap second,Rectangle area)
        {
            for(int y=area.Top;y<area.Bottom;y++)
            for(int x=area.Left;x<area.Right;x++)
                if(first.GetPixel(x,y)!=second.GetPixel(x,y)) return false;
            return true;
        }

        private static void HatMotion(Art art)
        {
            // The keyboard is planted. Compare two opposite points on the
            // crown's swing at the same instant, with neither fingertip down.
            var m=new Motion();
            using(var r=new Renderer(art,m,256))
            {
                m.Play("type",880,360);
                r.Draw(Art.Christmas,1000);
                using(var first=(Bitmap)r.Frame.Clone())
                {
                    m.Play("type",760,360);
                    r.Draw(Art.Christmas,1000);
                    Check(!Same(first,r.Frame,new Rectangle(75,60,170,36)),"cached hat suppressed motion");
                    Check(!Same(first,r.Frame,new Rectangle(220,123,46,35)),"stuck pom");
                    // Without the former whole-body typing bounce the brim
                    // sits 7 px lower. The moving pom ends at y=161.
                    Check(Same(first,r.Frame,new Rectangle(95,119,119,34)) &&
                        Same(first,r.Frame,new Rectangle(0,162,320,158)),"hat shifted face, fur or keyboard");
                }
            }
            Bitmap idle=art.Get(Art.Christmas,"idle");
            var crown=new Rectangle(85,0,200,45);
            Check(Same(idle,art.Get(Art.Christmas,"blink"),crown),"blink must not shift the hat");
            foreach(string pose in new[]{"type","left","right","point","cheer","wheel","pad","jump","wink","focus",
                "surprise","love","read","tea","sleep"})
            {
                Bitmap still=art.Get(Art.Christmas,pose);
                bool sharedHead=pose=="left" || pose=="right" || pose=="point" || pose=="cheer";
                Check(Same(idle,still,crown)==sharedHead,"wrong resting hat position on "+pose);
                using(var layer=new Bitmap(still.Width,still.Height))
                {
                    foreach(float progress in new[]{.33f,.67f})
                    {
                        float flex=SantaHat.Flex(pose,progress);
                        art.DrawWinter(layer,pose,flex);
                        for(int x=0;x<layer.Width;x++) Check(layer.GetPixel(x,0).A<80,"top edge cut on "+pose);
                        if(pose=="tea" || pose=="sleep" || pose=="read")
                            Check(flex==0,"stationary pose must not wobble");
                        // Simulate a moving crown over the same face. Fur,
                        // fringe and everything below the eyes must stay put.
                        Check(Same(still,layer,new Rectangle(111,93,133,111)),"brim slipped on "+pose);
                        Check(Same(still,layer,new Rectangle(0,205,layer.Width,layer.Height-205)),
                            "hat motion changed the outfit on "+pose);
                        if(flex!=0) Check(!Same(still,layer,crown),"stuck crown on "+pose);
                    }
                }
                Check(SantaHat.Flex(pose,0)==0 && SantaHat.Flex(pose,1)==0,"unsettled at boundary");
            }
        }

        public static void Run()
        {
            using(var art=new Art())
            {
                HatMotion(art);
                foreach(string pose in Art.Names)
                    Check(RedHat(art.Get(Art.Christmas,pose)),"missing hat on "+pose);
                foreach(string pose in new[]{"love","tea","read","sleep"})
                    Check(RedHat(art.Get(Art.Christmas,pose)),"missing hat on "+pose);
                var gift=art.Get(Art.Christmas,"love");
                int pad=gift.Width-320;
                // Clasp, star, velvet sleeve and cuff on the visible elbow.
                foreach(var p in new[]{new Point(181,234),new Point(229,228)})
                {
                    var c=gift.GetPixel(p.X+pad/2,p.Y+pad);
                    Check(c.R>210 && c.G>110 && c.B<155,"gold detail cut off at "+p);
                }
                // Fill only the pink lock between the original sleeve and hair.
                // Keep the gold trim in place and the blonde ends outside the elbow.
                var hair=gift.GetPixel(270+pad/2,286+pad);
                Check(hair.R>224 && hair.G>195 && hair.B>135,"elbow covers the back hair");
                var trim=gift.GetPixel(247+pad/2,278+pad);
                Check(trim.R>210 && trim.G>110 && trim.B<155,"elbow piping moved");
                foreach(var p in new[]{new Point(230,245),new Point(244,264),new Point(243,291),new Point(74,279),
                    new Point(248,234),new Point(259,248),new Point(267,264)})
                {
                    var c=gift.GetPixel(p.X+pad/2,p.Y+pad);
                    Check(c.A>235 && c.R>90 && c.G<75 && c.B<105,"disconnected velvet sleeve at "+p);
                }
                foreach(var p in new[]{new Point(82,285),new Point(215,282)})
                {
                    var c=gift.GetPixel(p.X+pad/2,p.Y+pad);
                    Check(c.A>235 && c.R>210 && c.G>170 && c.B>180,"missing fur on cuff at "+p);
                }
                string path=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString("N"));
                try
                {
                    new Preferences { Outfit=Art.Christmas }.Save(path);
                    Check(Preferences.Load(path).Outfit==Art.Christmas,"saved outfit");
                    ThemeFile.Export(path,art.Export(Art.Christmas));
                    art.SetCustom(ThemeFile.Load(path));
                    Check(RedHat(art.Get(3,"idle")) && art.Get(3,"idle")!=art.Get(Art.Christmas,"idle"),
                        "custom themes retain their own slot");
                }
                finally { if(File.Exists(path)) File.Delete(path); }
                foreach(int size in Preferences.Sizes)
                {
                    Eyes(art,size);
                    var m=new Motion();
                    m.SwitchGame(GameProfile.Defaults()[0],0);
                    using(var r=new Renderer(art,m,size))
                    {
                        foreach(bool headset in new[]{false,true})
                        {
                            r.Draw(Art.Christmas,1650,true,headset);
                            Check(RedHat(r.Frame),"game hat, headset="+headset);
                            for(int x=0;x<r.Frame.Width;x++)
                                Check(r.Frame.GetPixel(x,0).A<80,"game hat clipped");
                        }
                        m.GameEvent("D",true,false,1700);
                        r.Draw(Art.Christmas,1701);
                        r.Draw(Art.Christmas,1780);
                        Check(r.Panel.Left.Position==r.Panel.Target("D"),"game hand target");
                    }
                }
            }
        }
    }
}
