using System;
using System.Drawing;
using System.IO;

namespace ShinkuPet
{
    internal static class CasualGlassesTests
    {
        private static void Check(bool ok,string message)
        {
            if(!ok) throw new Exception("Casual glasses: "+message);
        }

        private static void Settings()
        {
            string path=Path.GetTempFileName();
            try
            {
                File.WriteAllText(path,"Keyboard=1\r\nOutfit=2\r\n");
                var prefs=Preferences.Load(path);
                Check(prefs.Keyboard && prefs.Outfit==2 && prefs.CasualGlasses,"old settings must keep glasses");
                prefs.CasualGlasses=false;
                prefs.Outfit=1;
                prefs.Save(path);
                prefs=Preferences.Load(path);
                Check(!prefs.CasualGlasses && prefs.Outfit==1,"remember across outfits");
                prefs.CasualGlasses=true;
                prefs.Save(path);
                Check(Preferences.Load(path).CasualGlasses,"remember re-enabled state");
            }
            finally {File.Delete(path);}
        }

        private static void Schedule()
        {
            var prefs=new Preferences{CasualGlasses=false};
            var motion=new Motion(82,prefs);
            bool tea=false,read=false,adjust=false;
            for(int t=0;t<150000;t+=100)
            {
                motion.NoteInput(t);
                string pose=motion.Pose(t,2);
                Check(pose!="adjust","gesture while disabled");
                tea|=pose=="tea";
                read|=pose=="read";
            }
            Check(tea && read,"other idle actions disappeared");
            prefs.CasualGlasses=true;
            for(int t=150000;t<310000;t+=100)
            {
                motion.NoteInput(t);
                if(motion.Pose(t,2)!="adjust") continue;
                adjust=true;
                prefs.CasualGlasses=false;
                Check(motion.Pose(t,2)=="idle","active adjustment did not release");
                Check(motion.Pose(t+Motion.SleepAfter,2)=="sleep","idle deadline changed");
                break;
            }
            Check(adjust,"adjustment did not return");
        }

        private static int Difference(Bitmap a,Bitmap b)
        {
            Check(a.Size==b.Size,"resized sprite");
            int changed=0;
            for(int y=0;y<a.Height;y+=2)
            for(int x=0;x<a.Width;x+=2)
            {
                if(a.GetPixel(x,y)!=b.GetPixel(x,y)) changed++;
            }
            return changed;
        }

        private static void Toggle(Art art,Renderer scene,string pose)
        {
            art.CasualGlasses=true;
            scene.Draw(2,1250);
            using(var on=(Bitmap)scene.Frame.Clone())
            {
                art.CasualGlasses=false;
                Check(scene.Draw(2,1250),"cached frame "+pose);
                Check(Difference(on,scene.Frame)>35,"no visual change "+pose);
                art.CasualGlasses=true;
                scene.Draw(2,1250);
                Check(Difference(on,scene.Frame)==0,"stale frame after switching back "+pose);
            }
        }

        internal static void Run(Art art)
        {
            Settings();
            Schedule();
            var m=new Motion(35);
            using(var scene=new Renderer(art,m,256))
            {
                foreach(string pose in new[]{"idle","blink","peek","wheel","left","right","point","cheer",
                    "type","pad","jump","wink","focus","surprise","love","mail","tea","sleep","read","feather"})
                {
                    m.Play(pose,1000,2400);
                    Toggle(art,scene,pose);
                }
                m.SwitchGame(GameProfile.Defaults()[0],0);
                Toggle(art,scene,"game");
            }

            var reference=art.Get(0,"idle");
            art.CasualGlasses=false;
            Check(ReferenceEquals(reference,art.Get(0,"idle")),"affected another outfit");
            Check(ReferenceEquals(art.Get(2,"adjust"),art.Get(2,"idle")),"missing bare fallback");
            foreach(string key in new[]{"idle","left","right","point","cheer","wheel","type","blink"})
            {
                var b=art.Get(2,key);
                // The smiling mouth is higher on the shared daily face.
                // Measure the wire, not the lip, at the new bridge position.
                art.CasualGlasses=true;
                var framed=art.Get(2,key);
                art.CasualGlasses=false;
                int wire=0;
                for(int x=159;x<176;x++)
                for(int y=160;y<181;y++)
                    if(b.GetPixel(x,y).G-framed.GetPixel(x,y).G>80) wire++;
                Check(wire>=30,"bridge did not come off on "+key);
            }
            art.CasualGlasses=true;
        }
    }
}
