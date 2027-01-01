using System;
using System.Drawing;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace ShinkuPet
{
    internal static class DesktopTests
    {
        public static void Run()
        {
            var fade=new DesktopFade();
            fade.Update(true,0);
            fade.Update(true,249);
            if(fade.Alpha!=255 || fade.Animating) throw new Exception("Hover delay");
            fade.Update(true,250);
            fade.Update(true,380);
            if(fade.Alpha>=255 || fade.Alpha<=56) throw new Exception("Smooth fade");
            fade.Update(true,510);
            if(fade.Alpha!=56 || fade.Animating) throw new Exception("Dwell opacity");
            fade.Update(false,520);
            fade.Update(false,780);
            if(fade.Alpha!=255 || fade.Animating) throw new Exception("Exit opacity");

            var hold=new CinemaPause();
            var first=new IntPtr(15);
            if(hold.Hold(first,true,false,1) || !hold.Hold(first,true,true,100) ||
                !hold.Hold(first,true,false,200) || !hold.Hold(first,true,false,4199) ||
                hold.Hold(first,true,false,4200) || !hold.Hold(first,true,true,4250) ||
                hold.Hold(new IntPtr(18),true,false,4260) || !hold.Hold(first,true,true,4300) ||
                hold.Hold(first,false,false,4350)) throw new Exception("Cinema pause, resume or foreground change");

            using(var art=new Art())
            using(var icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath))
            using(var pet=new Pet(art,icon,new Preferences { First=false },true))
                pet.CheckDesktopDrag();

            string folder=Directory.CreateDirectory(Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString("N"))).FullName;
            try { CheckBackup(folder); }
            finally { Directory.Delete(folder,true); }

            var release=UpdateCheck.Parse("{\"tag_name\":\"v1.8.9\",\"assets\":[{\"name\":\"ShinkuPet-Windows.zip\","+
                "\"size\":3,\"digest\":\"sha256:ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad\"}]}");
            if(release.Number!=new Version(1,8,9) || release.Zip==null) throw new Exception("Update data");
            using(var sample=new MemoryStream(Encoding.UTF8.GetBytes("abc"))) UpdateCheck.Verify(sample,release.Zip);
            bool refused=false;
            try { using(var sample=new MemoryStream(Encoding.UTF8.GetBytes("abd"))) UpdateCheck.Verify(sample,release.Zip); }
            catch(InvalidDataException) { refused=true; }
            if(!refused) throw new Exception("Corrupt update accepted");
            Console.WriteLine("Desktop drag, snap, opacity, playback grace, display memory, config restore and update checks passed.");
        }

        private static void CheckBackup(string folder)
        {
            var anchors=new DesktopPositions();
            var frame=new Size(256,256);
            var a=new Rectangle(-1920,108,1920,1040);
            var b=new Rectangle(0,0,2560,1400);
            var aPos=new Point(-19-frame.Width,114);
            var bPos=new Point(888,545);
            if(DesktopPositions.Snap(aPos,a,frame)!=new Point(aPos.X,116) ||
                DesktopPositions.Snap(new Point(-1930,438),a,frame)!=new Point(-1912,438))
                throw new Exception("Snap range");
            anchors.Remember("A",a.Size,a,frame,aPos,19,true);
            anchors.Remember("A",b.Size,b,frame,bPos,19,true);
            anchors.Remember("B",a.Size,a,frame,a.Location,19,false);
            var pref=new Preferences { Keyboard=true, SmartFade=false, EdgeSnap=false, CasualBeret=false, Outfit=2 };
            var backup=new DesktopBackup{Settings=pref,Positions=anchors,Games=GameProfile.Defaults()};
            backup.Games.RemoveAt(0);
            string path=Path.Combine(folder,"test.zip");
            backup.Write(path);
            var read=DesktopBackup.Read(path);
            if(read.Positions.Preferred!="A" || read.Positions.Count!=3 ||
                read.Positions.Restore("A",a.Size,a,frame,19)!=aPos || read.Positions.Restore("A",b.Size,b,frame,19)!=bPos ||
                read.Positions.Restore("B",a.Size,a,frame,19)!=a.Location ||
                read.Games.Count!=backup.Games.Count || read.Settings.SmartFade || read.Settings.EdgeSnap ||
                read.Settings.CasualBeret || read.Settings.Outfit!=2) throw new Exception("Settings round trip");
            string cfg=Path.Combine(folder,"settings.ini"),games=Path.Combine(folder,"games.tsv");
            File.WriteAllText(cfg,"keep");
            File.WriteAllText(games,"keep");
            bool blocked=false;
            using(var locked=new FileStream(games,FileMode.Open,FileAccess.Read,FileShare.None))
                try { read.Restore(folder); } catch(IOException) { blocked=true; }
            if(!blocked || File.ReadAllText(cfg)!="keep" || File.ReadAllText(games)!="keep")
                throw new Exception("Partial config restore on locked game profiles");
            read.Restore(folder);
            if(Preferences.Load(cfg).SmartFade || GameProfile.Load(games).Count!=read.Games.Count)
                throw new Exception("Settings not restored");
            using(var file=File.Open(path,FileMode.Open,FileAccess.ReadWrite))
            using(var zip=new ZipArchive(file,ZipArchiveMode.Update))
            {
                if(zip.Entries.Count!=3) throw new Exception("Unexpected backup payload");
                zip.CreateEntry("../test.ini");
            }
            bool denied=false;
            try { DesktopBackup.Read(path); } catch(InvalidDataException) { denied=true; }
            if(!denied || File.Exists(Path.Combine(folder,"test.ini"))) throw new Exception("Unexpected zip entries accepted");
        }
    }

    internal sealed partial class Pet
    {
        internal void CheckDesktopDrag()
        {
            var work=Screen.PrimaryScreen.WorkingArea;
            origin=Location=new Point(work.Left+(work.Width-Width)/2,work.Top+(work.Height-Height)/2);
            down=new Point(Left+Width/2,Top+Height/2);
            motion.TouchStart=0;
            var start=new Point(work.Left,down.Y);
            DragTo(start);
            int edge=Left;
            DragTo(new Point(start.X+1,start.Y));
            if(Left!=edge+1) throw new Exception("Desktop drag reversal");
            FinishTouch(500,true);
            StepSnap(570);
            if(Left<=edge+1 || Left>=work.Left+8) throw new Exception("Snap movement");
            StepSnap(640);
            if(Left!=work.Left+8 || snapStart>=0) throw new Exception("Eight pixel gap");
            prefs.EdgeSnap=false;
            Location=new Point(work.Left,work.Top);
            Settle(660);
            if(snapStart>=0) throw new Exception("Snap disabled");
        }
    }
}
