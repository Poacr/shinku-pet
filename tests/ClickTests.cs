using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace ShinkuPet
{
    internal static class ClickTests
    {
        private static void Check(bool ok,string message)
        {
            if(!ok) throw new Exception("Desktop mouse: "+message);
        }

        private static void Timing(Preferences prefs)
        {
            var m=new Motion(prefs);
            int[] gaps={prefs.ClickSingle,prefs.ClickDouble,prefs.ClickBurst};
            for(int n=1;n<=3;n++)
            {
                for(int delta=-1;delta<=0;delta++)
                {
                    m.Clear(0);
                    for(int i=0;i<n;i++) m.Mouse(i%2==0?"left":"right",100*i);
                    int t=100*(n-1)+gaps[n-1]+delta;
                    m.Mouse("right",t);
                    Check(m.Activity==(delta==0?t:0),"wait from last input at depth "+n);
                    Check(m.Until==m.Activity+445,"constant duration");
                }
            }
            m.Clear(0);
            m.Mouse("left",0);
            for(int i=1;i<=8;i++) m.Mouse(i%2==0?"x1":"right",i*150);
            Check(m.Activity==0 && m.Pose(1200,2)=="idle" && m.Bubbles.Count==0,"no queued action");
            m.Mouse("x2",1200+prefs.ClickBurst);
            Check(m.ActionName=="point","burst ends at configured gap");
        }

        private static void Choices()
        {
            var p=new Preferences();
            Check(p.ClickSingle==650 && p.ClickDouble==900 && p.ClickBurst==1200,"defaults");
            var m=new Motion(p);
            using(var image=new Bitmap(32,32))
            using(var form=new ClickSettings(p,image,SystemIcons.Application))
            {
                var groups=form.Controls.OfType<Panel>().Where(g=>g.Controls.OfType<RadioButton>().Any())
                    .OrderBy(g=>g.Top).ToArray();
                Check(groups.Length==3,"three independent rows");
                for(int i=0;i<3;i++) groups[i].Controls.OfType<RadioButton>().Last().Checked=true;
                Check(p.ClickSingle==650 && p.ClickDouble==900 && p.ClickBurst==1200,"no unsaved edits");
                form.Apply(p);
                Check(p.ClickSingle==750 && p.ClickDouble==1000 && p.ClickBurst==1600,"all choices applied");
                m.Mouse("left",0);m.Mouse("right",700);
                Check(m.Activity==0,"live setting changes");
            }
            string path=Path.Combine(Path.GetTempPath(),Guid.NewGuid()+".ini");
            try
            {
                foreach(int s in Preferences.SingleIntervals)
                foreach(int d in Preferences.DoubleIntervals)
                foreach(int b in Preferences.BurstIntervals)
                {
                    p.ClickSingle=s;p.ClickDouble=d;p.ClickBurst=b;
                    p.Save(path);
                    var restored=Preferences.Load(path);
                    Check(restored.ClickSingle==s && restored.ClickDouble==d && restored.ClickBurst==b,"round trip");
                    Timing(restored);
                }
                new Preferences().Save(path);
                Check(!File.ReadAllText(path).Contains("Click"),"legacy file stays compact");
                File.AppendAllLines(path,new[]{"ClickSingle=-42","ClickDouble=800","ClickBurst=bad"});
                var fallback=Preferences.Load(path);
                Check(fallback.ClickSingle==650 && fallback.ClickDouble==800 && fallback.ClickBurst==1200,"safe fallback");
            }
            finally { if(File.Exists(path))File.Delete(path); }
        }

        private static double CenterX(Bitmap frame)
        {
            // Sample the whole silhouette so new costumes and eye details
            // don't tie this test to any particular accessory or finger.
            long moment=0, weight=0;
            for(int y=0;y<frame.Height;y+=3)
            for(int x=0;x<frame.Width;x+=3)
            {
                int alpha=frame.GetPixel(x,y).A;
                moment+=x*alpha;
                weight+=alpha;
            }
            return moment/(double)weight;
        }

        private static void Draw(Art art,int outfit,string key,string pose,int length)
        {
            var m=new Motion(1);
            using(var renderer=new Renderer(art,m,256))
            {
                m.Mouse(key,0);
                Check(m.Pose(0,outfit)==pose && m.Until==length,"pose start and duration");
                double start=0;
                foreach(int t in new[]{0,length/4,length/2,3*length/4,length-1})
                {
                    m.Mouse(key=="x1"?"x2":"left",t);
                    renderer.Draw(outfit,t);
                    Check(m.Bubbles.Count==0 && m.Activity==0 && m.Pose(t,outfit)==pose,"don't interrupt side gestures");
                    var frame=renderer.Frame;
                    if(t==0) start=CenterX(frame);
                    if(t==length/2)
                    {
                        double travel=(CenterX(frame)-start)*(key=="x1" ? 1 : -1);
                        Check(travel>2 && travel<10,"subtle lean toward the pointing hand");
                    }
                    if(t==length-1) Check(Math.Abs(CenterX(frame)-start)<1,"settle before standing");
                    int edge=frame.Width-1;
                    for(int i=0;i<=edge;i++)
                        Check(frame.GetPixel(i,0).A<16 && frame.GetPixel(i,edge).A<16 &&
                            frame.GetPixel(0,i).A<16 && frame.GetPixel(edge,i).A<16,"unclipped costume");
                }
                Check(m.Pose(length,outfit)=="idle" && renderer.Draw(outfit,length),"return directly to standing");
            }
        }

        public static void Run()
        {
            Choices();
            var m=new Motion();
            m.Mouse("left",0);m.Mouse("right",900);
            Check(m.ActionName=="right","distinct clicks 900 ms apart");
            m=new Motion(new Preferences { ClickSingle=500 });
            m.Mouse("x1",0);m.Mouse("left",500);
            Check(m.Pose(559,0)=="cheer" && m.Pose(560,0)=="idle","complete wink even after the shortest single-click interval");
            m.Clear(600);
            m.Mouse("x2",600);m.Mouse("left",1100);
            Check(m.Pose(1101,0)=="left","shorter point is finished at the shortest single-click interval");
            m.SwitchGame(GameProfile.Defaults()[0],1230);
            m.GameEvent("x1",true,true,1240);m.GameEvent("x2",true,true,1241);
            Check(m.Board.Lit("x1") && m.Board.Lit("x2"),"game inputs stay independent");
            m.SwitchGame(null,1250);m.Mouse("left",1251);
            Check(m.Activity==1251 && m.ActionName=="left","game switch clears history");
            for(int i=1;i<=240;i++)
            {
                int t=1251+i*200;
                m.Mouse("right",t);
                string pose=m.Pose(t,0);
                Check(m.Activity==1251 && (pose=="left"||pose=="idle"||pose=="blink"),"sustained clicks stay quiet");
            }
            Check(!m.Sleeping(109250) && m.Sleeping(109251),"suppressed clicks count as activity");
            using(var art=new Art())
            {
                var example=art.Example()["left"];
                for(int x=183;x<187;x++)
                for(int y=189;y<=191;y++)
                {
                    var mouth=example.GetPixel(x,y);
                    Check(mouth.A>240 && mouth.G<199,"continuous smile in the example theme");
                }
                foreach(int id in new[]{0,1,2,Art.Christmas})
                {
                    Draw(art,id,"x1","cheer",560);
                    Draw(art,id,"x2","point",480);
                }
            }
        }
    }
}
