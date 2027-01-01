using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Linq;
using System.Runtime.InteropServices;

namespace ShinkuPet
{
    internal static class HdTests
    {
        private static void Check(bool ok,string why)
        {
            if(!ok) throw new Exception("Desktop typing: "+why);
        }

        private static int[] Pixels(Bitmap frame)
        {
            var data=frame.LockBits(new Rectangle(Point.Empty,frame.Size),ImageLockMode.ReadOnly,PixelFormat.Format32bppPArgb);
            try
            {
                var result=new int[frame.Width*frame.Height];
                Marshal.Copy(data.Scan0,result,0,result.Length);
                return result;
            }
            finally { frame.UnlockBits(data); }
        }

        private static int[] Press(Renderer r,Motion m,int outfit,bool left,bool right)
        {
            // Identical action age keeps the hat and desktop baseline fixed.
            m.Clear(0);
            m.Play("type",0,350);
            if(left) m.Key("A",0,false);
            if(right) m.Key("J",0,false);
            r.Draw(outfit,44);
            return Pixels(r.Frame);
        }

        private static void Chords(Art art,int outfit,int size)
        {
            var m=new Motion(3);
            using(var r=new Renderer(art,m,size))
            {
                int[] rest=Press(r,m,outfit,false,false);
                int[] a=Press(r,m,outfit,true,false);
                int[] j=Press(r,m,outfit,false,true);
                int[] chord=Press(r,m,outfit,true,true);
                int l=0,h=0,w=r.Frame.Width;
                for(int i=0;i<rest.Length;i++)
                {
                    if(a[i]!=rest[i]) {l++; Check(i%w<w/2 && i/w>w*.75,"left hand bounds");}
                    if(j[i]!=rest[i]) {h++; Check(i%w>w/2 && i/w>w*.75,"right hand bounds");}
                    Check(chord[i]==(i%w<w/2?a[i]:j[i]),"simultaneous keys");
                }
                Check(l>0 && h>0,"both hands strike in outfit "+outfit);
                Check(m.Bubbles.Count==0,"hidden keyboard labels");
                r.Draw(outfit,170);
                var released=Pixels(r.Frame);
                // Sample a neutral typing cel at the same point in the breath.
                m.Clear(0);
                m.Play("type",0,350);
                r.Draw(outfit,170);
                var relaxed=Pixels(r.Frame);
                Check(relaxed.Skip(w*w*3/4).SequenceEqual(released.Skip(w*w*3/4)),"keys return to rest");
            }
        }

        private static void Interruptions(Art art,int outfit,int size)
        {
            var motion=new Motion(23);
            using(var r=new Renderer(art,motion,size))
            {
                long t=0;
                foreach(var pose in new[]{"read","tea","love","feather","sleep"})
                {
                    motion.Play(pose,t,1000);
                    r.Draw(outfit,t+380);
                    motion.Key("G",t+400,false);
                    r.Draw(outfit,t+444);
                    Check(motion.Pose(t+444,outfit)=="type" && !r.FloatingHearts,"interrupt "+pose);
                    using(var clean=new Renderer(art,motion,size))
                    {
                        // The previous reading/feather glance eases into a new
                        // mouse target. Compare the actual neutral frame first.
                        r.Draw(outfit,t+612);
                        clean.Draw(outfit,t+612);
                        Check(Pixels(r.Frame).SequenceEqual(Pixels(clean.Frame)),"stale gesture after "+pose);
                        var pointer=new Point(-1050,60);
                        clean.Draw(outfit,t+628,pointer:pointer);
                        r.Draw(outfit,t+628,pointer:pointer);
                        Check(Pixels(r.Frame).SequenceEqual(Pixels(clean.Frame)),"typing gaze after "+pose);
                    }
                    r.Draw(outfit,t+780);
                    Check(motion.Pose(t+780,outfit)=="idle","return after "+pose);
                    t+=1000;
                }
            }
        }

        internal static void Run()
        {
            int peak=DesktopTyping.Frame(44,false);
            Check(DesktopTyping.Frame(0,false)==0 && DesktopTyping.Frame(164,false)==0,"rest");
            Check(DesktopTyping.Frame(22,false)<peak && DesktopTyping.Frame(84,false)<peak &&
                  DesktopTyping.Frame(118,false)>0 && DesktopTyping.Frame(118,false)<8,"press and rebound");
            using(var art=new Art())
            {
                foreach(int id in new[]{0,1,2,Art.Christmas})
                {
                    Check(art.DesktopBody(id).Size==new Size(400,400),"HD source "+id);
                    foreach(int size in new[]{400,480})
                    {
                        Chords(art,id,size);
                        Interruptions(art,id,size);
                    }
                }
                Check(art.DesktopBody(3)==art.Get(3,"type"),"custom theme keeps its typing frame");
            }
        }
    }
}
