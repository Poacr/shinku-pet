using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Linq;

namespace ShinkuPet
{
    // These compare decoded production frames. No test-only poses or image files.
    internal static class ReviewTests
    {
        static void Check(bool pass,string detail)
        {
            if(!pass) throw new Exception("Continuity: "+detail);
        }
        static int[] Pixels(Bitmap b)
        {
            var data=b.LockBits(new Rectangle(Point.Empty,b.Size),ImageLockMode.ReadOnly,PixelFormat.Format32bppPArgb);
            var pixels=new int[b.Width*b.Height];
            try { Marshal.Copy(data.Scan0,pixels,0,pixels.Length); }
            finally { b.UnlockBits(data); }
            return pixels;
        }

        static void Gesture(Art art,int id,bool beret)
        {
            art.CasualGlasses=true;
            art.CasualBeret=beret;
            bool day=id==0;
            int frames=day?96:88, duration=day?3800:3400;
            var motion=new Motion(24);
            motion.Preview(day?"study":"adjust",1000,duration);
            using(var view=new Renderer(art,motion,256))
            {
                int[] start=null,previous=null;
                int steps=0;
                for(int i=0;i<frames;i++)
                {
                    view.Draw(id,1000+i*duration/frames,pointer:new Point(40+3*i,100));
                    var frame=Pixels(view.Frame);
                    if(i==0) start=frame;
                    if(i>0 && !previous.SequenceEqual(frame)) steps++;
                    previous=frame;
                    for(int j=0;j<frame.Length;j++)
                    {
                        if(frame[j]==start[j])continue;
                        int x=j%320,y=j/320;
                        bool rim=day ? x>=94 && x<=209 && y>=174 && y<=227 :
                            x>=114 && x<=222 && y>=157 && y<=206;
                        bool finger=day ? x>=80 && x<=111 && y>=198 && y<=228 :
                            x>=94 && x<=124 && y>=193 && y<=220;
                        if(!rim && !finger)
                            throw new Exception("Face moved on "+id+" frame "+i+" at "+x+","+y);
                    }
                }
                Check(steps>10 && steps<=frames/3,"gesture timing "+id+" "+steps);
            }
        }
        static void Accessories(Art art)
        {
            var prefs=new Preferences {Outfit=2};
            using(var p=new WardrobePlayer(art,prefs,false))
            {
                int samples=0;
                for(int group=0;group<WardrobePlayer.Sections.Length;group++)
                foreach(var clip in WardrobePlayer.Clips(2,group,true))
                {
                    // Mail has a separately approved full drawing per option.
                    if(clip.Key=="mail")continue;
                    bool game=group==2;
                    for(int i=0;i<3;i++)
                    {
                        int[] basis=null;
                        for(int state=0;state<4;state++)
                        {
                            if((state&1)!=0 && clip.Key=="adjust")continue;
                            prefs.CasualGlasses=art.CasualGlasses=(state&1)==0;
                            prefs.CasualBeret=art.CasualBeret=(state&2)==0;
                            p.Select(clip);
                            var pixels=Pixels(p.Frame(clip.Length*i/5));
                            if(state==0) {basis=pixels;continue;}
                            int top=game?194:clip.Key=="sleep"?251:226;
                            if((state&1)==0 && !game) top=clip.Key=="wheel"?164:145;
                            for(int j=top*320;j<pixels.Length;j++)
                                if(pixels[j]!=basis[j])throw new Exception("Body moved on "+clip.Key+" "+state+" at "+j%320+","+j/320);
                            Check(!pixels.SequenceEqual(basis),"missing accessory "+clip.Key);
                            samples++;
                        }
                    }
                }
                Console.WriteLine("Accessory checks passed on "+samples+" frame pairs.");
            }
            art.CasualGlasses=art.CasualBeret=true;
        }
        static void Repeated(Art art)
        {
            var m=new Motion(22,new Preferences{ClickImmediate=true});
            foreach(int id in new[]{0,1,2,4})
            foreach(string key in new[]{"left","right","x1","x2","wheelUp"})
            using(var view=new Renderer(art,m,256))
            {
                m.Clear(0);
                m.Mouse(key,100);
                view.Draw(id,100);
                view.Draw(id,220);
                view.Draw(id,285);
                var before=Pixels(view.Frame);
                m.Mouse(key,285);
                view.Draw(id,285);
                var after=Pixels(view.Frame);
                // A new click can relight the accent and move ribbons, but
                // cannot reset the previously visible angle of the face.
                int delta=0;
                for(int y=135;y<192;y++)
                for(int x=121;x<204;x++)
                    {
                        var first=Color.FromArgb(before[y*320+x]);
                        var second=Color.FromArgb(after[y*320+x]);
                        // GDI+ can round premultiplied channels differently
                        // when the moving Christmas hat is redrawn.
                        if(Math.Abs(first.R-second.R)>3 || Math.Abs(first.G-second.G)>3 ||
                           Math.Abs(first.B-second.B)>3 || first.A!=second.A)delta++;
                    }
                Check(delta<32,"press reset "+id+" "+key+" changed="+delta);
            }
        }
        internal static void Run()
        {
            string f=Path.GetTempFileName();
            try
            {
                var prefs=new Preferences {Outfit=2,CasualBeret=false};
                prefs.Save(f);
                var copy=Preferences.Load(f);
                Check(!copy.CasualBeret && copy.CasualGlasses,"independent preferences");
            }
            finally {File.Delete(f);}
            using(var art=new Art())
            {
                Gesture(art,0,true);
                Gesture(art,2,true);
                Gesture(art,2,false);
                Accessories(art);
                Repeated(art);
            }
            Console.WriteLine("272 glasses frames and repeated click transitions passed.");
        }
    }
}
