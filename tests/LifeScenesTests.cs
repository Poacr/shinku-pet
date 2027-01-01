using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace ShinkuPet
{
    internal static class LifeScenesTests
    {
        private static void Check(bool pass,string detail)
        {
            if(!pass) throw new Exception("Idle scenes: "+detail);
        }

        private static string First(int seed,int outfit,int hour,int day=24,bool glasses=true)
        {
            DateTime now=new DateTime(2026,12,day,hour,0,0);
            var m=new Motion(seed,new Preferences{CasualGlasses=glasses},()=>now);
            for(int t=12000;t<=18000;t+=100)
            {
                float progress;
                string name=m.Resolve(t,outfit,out progress);
                if(name=="idle" || name=="blink") continue;
                Check(progress==0,"start "+name);
                now=now.AddHours(12);
                Check(m.Pose(t+200,outfit)==name,"wall clock interrupted "+name);
                m.Key("A",t+250,false);
                Check(m.Pose(t+250,outfit)=="type","input did not interrupt "+name);
                return name;
            }
            throw new Exception("No scheduled pose");
        }

        private static void Schedule()
        {
            int diary=0,tea=0,afternoon=0,gift=0,rub=0,yawn=0,horizon=0,butterfly=0;
            for(int seed=0;seed<160;seed++)
            {
                string am=First(seed,0,7),pm=First(seed,0,13),night=First(seed,0,23);
                string evening=First(seed,1,18),day=First(seed,0,11);
                Check(am!="yawn" && pm!="yawn" && night!="rub" && pm!="rub","time of day");
                if(day=="diary") diary++;
                if(day=="tea" || day=="read") tea++;
                if(pm=="tea" || pm=="read") afternoon++;
                if(am=="rub") rub++;
                if(night=="yawn") yawn++;
                if(evening=="horizon") horizon++;
                if(evening=="butterfly") butterfly++;
                string casual=First(seed,2,18,25,false);
                Check(casual=="tea" || casual=="read","unframed private outfit");
                string normal=First(seed,4,14),special=First(seed,4,14,25);
                Check(normal!="gift" && special==(normal=="cocoa" ? "gift" : normal),"December 25");
                if(special=="gift") gift++;
                int id=new[]{0,1,2,4}[seed%4];
                var clock=new Motion(seed,null,()=>new DateTime(2026,12,25,seed%24,0,0));
                for(int t=0;t<60000;t+=100) clock.Pose(t,id);
                Check(clock.Pose(60000,id)=="sleep","sleep deadline");
            }
            Check(diary>0 && gift>0 && rub>0 && yawn>0 && horizon>0 && butterfly>0,"missing gesture");
            Check(tea<afternoon,"afternoon weighting");
        }

        private static Rectangle Envelope(Bitmap b)
        {
            int x0=b.Width,y0=b.Height,x1=0,y1=0;
            var data=b.LockBits(new Rectangle(Point.Empty,b.Size),ImageLockMode.ReadOnly,PixelFormat.Format32bppPArgb);
            try
            {
                var pixels=new int[b.Width*b.Height];
                Marshal.Copy(data.Scan0,pixels,0,pixels.Length);
                for(int y=0;y<b.Height;y++)
                for(int x=0;x<b.Width;x++)
                {
                    if(pixels[y*b.Width+x]>=0) continue; // alpha < 128
                    if(x==0 || y==0 || x==b.Width-1 || y==b.Height-1)
                        throw new Exception("Idle scene touches window edge");
                    if(y>b.Height/2) {x0=Math.Min(x0,x);x1=Math.Max(x1,x);}
                    if(x>b.Width/4 && x<b.Width*3/4) {y0=Math.Min(y0,y);y1=Math.Max(y1,y);}
                }
            }
            finally { b.UnlockBits(data); }
            return Rectangle.FromLTRB(x0,y0,x1+1,y1+1);
        }

        private static void Scene(Art art,int id,string name)
        {
            var m=new Motion(71);
            using(var renderer=new Renderer(art,m,256))
            {
                renderer.Draw(id,0);
                var idle=Envelope(renderer.Frame);
                m.Preview(name,0,3000);
                for(int t=0;t<3000;t+=250)
                {
                    Check(renderer.Draw(id,t),name+" frozen");
                    var rect=Envelope(renderer.Frame);
                    Check(Math.Abs(rect.Width-idle.Width)<=3 && Math.Abs(rect.Height-idle.Height)<=12,
                        name+" silhouette "+rect+" vs "+idle);
                    Check(Math.Abs(rect.Bottom-idle.Bottom)<=6,name+" baseline "+rect.Bottom);
                }
                Check(m.Pose(3000,id)=="idle" && renderer.Draw(id,3000),name+" finish");
            }
        }

        internal static void Run()
        {
            Schedule();
            using(var art=new Art())
            {
                foreach(var name in new[]{"rub","yawn","diary","horizon"}) Scene(art,0,name);
                Scene(art,1,"butterfly");
                Scene(art,1,"horizon");
                Scene(art,4,"gift");
                Scene(art,4,"horizon");
            }
            Console.WriteLine("Daytime, holiday and outfit slots passed; 96 idle scene frames registered.");
        }
    }
}
