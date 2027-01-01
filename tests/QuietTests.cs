using System;
using System.Drawing;

namespace ShinkuPet
{
    internal static class QuietTests
    {
        private static void Check(bool ok,string label)
        {
            if(!ok) throw new Exception("Quiet: "+label);
        }

        private static void Drag()
        {
            var slow=new DragMotion();
            var fast=new DragMotion();
            var back=new DragMotion();
            for(int i=1;i<=18;i++)
            {
                slow.Sample(i*3,i*16);
                fast.Sample(i*25,i*16);
                back.Sample(i*-25,i*16);
            }
            float a=fast.Angle(288);
            Check(a>slow.Angle(288) && a<5.1 && slow.Angle(288)>0,"velocity controls lean");
            Check(back.Angle(288)==-a && back.Angle(650)==0,"sign and stationary");
            fast.Release(288);
            Check(fast.Angle(288)==a && fast.Angle(380)<a && fast.Angle(395)>0 && fast.Angle(575)==0,
                "settle smoothly without translating the window");
            fast.Reset(3300);
            Check(fast.Angle(3300)==0,"next touch");
        }

        private static void Visitor()
        {
            // Repeated short breaks over several hours, using the real
            // scheduler. A feather neither consumes an outfit slot nor wakes her.
            foreach(int outfit in new[]{0,1,2,Art.Christmas})
            {
                var m=new Motion(803);
                long prior=-1000000;
                int visits=0;
                for(int day=0;day<180;day++)
                {
                    long when=day*70000L;
                    m.NoteInput(when);
                    m.Clear(when);
                    for(int i=0;i<60000;i+=50)
                    {
                        long t=when+i;
                        if(m.Pose(t,outfit)!="feather") continue;
                        Check(i>=20000 && i+Feather.Duration<=60000 && t-prior>=720000 && t>=360000,"rare slot");
                        Check(m.Pose(t+Feather.Duration-1,outfit)=="feather" &&
                              m.Pose(t+Feather.Duration,outfit)==(i+Feather.Duration==60000?"sleep":"idle"),"complete feather pass");
                        visits++;
                        prior=t;
                        i+=Feather.Duration;
                    }
                    Check(m.Pose(when+60000,outfit)=="sleep","sleep has priority");
                }
                Check(visits>=2,"rare action can run on outfit "+outfit);
            }
        }

        private static bool Same(Bitmap a,Bitmap b,Rectangle area)
        {
            for(int y=area.Top;y<area.Bottom;y++)
            for(int x=area.Left;x<area.Right;x++)
                if(a.GetPixel(x,y)!=b.GetPixel(x,y)) return false;
            return true;
        }

        private static void WatchFeather(Art art,int id)
        {
            string label=" (outfit "+id+")";
            var start=Feather.Center(0,id);
            var cheek=Feather.Center(.52f,id);
            var end=Feather.Center(.73f,id);
            Check(start.Y<0 && cheek.X>50 && cheek.Y>180 && cheek.Y<225 &&
                end.X<cheek.X && end.Y>275,"upper left, cheek, then past hair"+label);
            Check(Feather.Look(0,id).IsEmpty && Feather.Look(1,id).IsEmpty,"neutral gaze at both ends"+label);
            float y=start.Y;
            for(int ms=0;ms<Feather.Duration;ms+=40)
            {
                var p=Feather.Center(ms/(float)Feather.Duration,id);
                Check(p.X>0 && p.X<90 && p.Y>=y && p.Y-y<6,"continuous descent"+label);
                y=p.Y;
            }

            // Compare against the standing pose at the same breathing phase.
            // The plume may cross the left sleeve but never the clasped hands.
            var still=new Motion(317);
            var motion=new Motion(317);
            using(var idle=new Renderer(art,still,256))
            using(var watch=new Renderer(art,motion,256))
            {
                motion.Play("feather",0,Feather.Duration);
                for(int i=0;i<30;i++)
                {
                    int ms=Feather.Duration*i/30;
                    Check(watch.Draw(id,ms),"feather should advance"+label);
                    Check(watch.Frame.GetPixel(0,0).A==0,"transparent corner"+label);
                    still.Clear(ms);
                    idle.Draw(id,ms);
                    Check(Same(idle.Frame,watch.Frame,new Rectangle(133,250,80,67)),"hands stay at rest"+label);
                    var u=ms/(float)Feather.Duration;
                    bool plume=!Same(idle.Frame,watch.Frame,new Rectangle(0,0,100,320));
                    if(u==0 || u>.84f) Check(!plume,"no residual feather"+label);
                    if(u>.1f && u<.72f) Check(plume,"visible feather"+label);
                    if(i==6 || i==24) GazeTests.CheckFeather(idle.Frame,watch.Frame,id,i==6);
                }
                Check(watch.Draw(id,Feather.Duration),"return to standing"+label);
                still.Clear(Feather.Duration);
                idle.Draw(id,Feather.Duration);
                Check(Same(idle.Frame,watch.Frame,new Rectangle(Point.Empty,idle.Frame.Size)),"clean return to idle"+label);
            }
        }

        private static void Render(Art art)
        {
            using(var gaze=new Gaze())
            {
                gaze.Pose(art.Get(0,"idle"),0,"idle");
                var p=new Point(1200,201);
                Check(gaze.Aim(p,0,0,320,0),"initial glance");
                Check(!gaze.Aim(p,0,0,320,2000),"steady glance");
                Check(gaze.Aim(p,0,0,320,5100),"return to neutral");
                Check(gaze.Aim(new Point(-900,45),0,0,320,5116) && gaze.Moving,"responsive after rest");
            }
            float blink;
            var first=QuietMotion.Read(.01f,out blink);
            var last=QuietMotion.Read(.205f,out blink);
            Check(last.X>first.X+4 && blink==0,"reading direction");
            QuietMotion.Read(3.46f/15,out blink);
            Check(blink>.98f,"blink at line break");
            Check(QuietMotion.Lift(1100,"sleep")<QuietMotion.Lift(1100,"idle")*.3,"sleeping breath");
            foreach(int id in new[]{0,1,2,Art.Christmas})
            {
                WatchFeather(art,id);
                var m=new Motion(317);
                using(var r=new Renderer(art,m,256))
                {
                    const int t=10000;
                    m.Play("read",t-3460,15000);
                    r.Draw(id,t);
                    using(var shut=(Bitmap)r.Frame.Clone())
                    {
                        m.Play("read",t-400,15000);
                        r.Draw(id,t);
                        Check(!Same(shut,r.Frame,new Rectangle(111,172,100,39)),"eyes move while reading");
                        Check(Same(shut,r.Frame,new Rectangle(0,242,320,78)),"still book and hands");
                    }
                    m.Play("feather",t,Feather.Duration);
                    int interrupt=t+Feather.Duration/2;
                    r.Draw(id,interrupt-16);
                    m.Key("Q",interrupt,false);
                    Check(m.Pose(interrupt,id)=="type" && r.Draw(id,interrupt),"input interrupts feather");
                    using(var body=(Bitmap)art.Get(id,"sleep").Clone())
                    {
                        var original=art.Get(id,"sleep");
                        QuietMotion.Accessories(body,id,5,true);
                        int pad=body.Width-320;
                        Check(Same(body,original,new Rectangle(57+pad/2,130+pad,205,180)),
                            "sleep pose fixed wrists and face");
                        Check(!Same(body,original,new Rectangle(pad/2,172+pad,54,130)),"tips move in sleep");
                    }
                }
            }
        }

        internal static void Run()
        {
            Drag();
            Visitor();
            using(var art=new Art()) Render(art);
        }
    }
}
