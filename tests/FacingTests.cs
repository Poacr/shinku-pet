using System;
using System.Drawing;
using System.IO;

namespace ShinkuPet
{
    internal static class FacingTests
    {
        private static void Check(bool value,string message)
        {
            if(!value) throw new Exception("Game facing: "+message);
        }

        internal static void Run()
        {
            var display=new Rectangle(-1920,-420,1920,1080);
            var facing=new Facing();
            Check(facing.Update(new Point(-961,40),display) && facing.Right,"left of midpoint");
            Check(!facing.Update(new Point(-960,40),display) && facing.Right,"midpoint from left");
            Check(facing.Update(new Point(-959,40),display) && !facing.Right,"right of midpoint");
            Check(!facing.Update(new Point(-960,40),display) && !facing.Right,"midpoint from right");

            display=new Rectangle(250,0,1601,720);
            Check(facing.Update(new Point(1050,300),display) && facing.Right,"odd monitor width");
            Check(facing.Update(new Point(1051,300),display) && !facing.Right,"other half");
            facing.Choice=Facing.Mode.Right;
            Check(facing.Update(new Point(1600,300),display) && facing.Right,"manual right");
            facing.Choice=Facing.Mode.Left;
            Check(facing.Update(new Point(300,300),display) && !facing.Right,"manual left");
            facing.Choice=Facing.Mode.Auto;
            Check(facing.Update(new Point(300,300),display) && facing.Right,"back to automatic");

            string path=Path.Combine(Path.GetTempPath(),Guid.NewGuid()+".ini");
            try
            {
                var p=Preferences.Load(path);
                Check(p.First && p.Size==200 && p.GameFacing==Facing.Mode.Auto && p.ReverseDevices,"defaults");
                File.WriteAllLines(path,new[]{"Keyboard=1","GameKeys=1","Size=256","X=-100","Y=12"});
                p=Preferences.Load(path);
                Check(p.GameFacing==Facing.Mode.Auto && p.ReverseDevices && p.Size==256,"upgrade");
                foreach(int size in new[]{112,152,200,256,320,400,480})
                foreach(Facing.Mode mode in Enum.GetValues(typeof(Facing.Mode)))
                foreach(bool reverse in new[]{false,true})
                {
                    p.Size=size;
                    p.GameFacing=mode;
                    p.ReverseDevices=reverse;
                    p.Save(path);
                    p=Preferences.Load(path);
                    Check(p.GameFacing==mode && p.ReverseDevices==reverse && p.Size==size,"save and load");
                    Check(p.Placed && p.X==-100 && p.Y==12 && !p.Labels && p.ShowGameKeys,"preserve settings");
                }
                File.WriteAllLines(path,new[]{"Keyboard=1","GameFacing=-1","ReverseDevices=2","Size=399"});
                p=Preferences.Load(path);
                Check(p.GameFacing==Facing.Mode.Auto && p.ReverseDevices && p.Size==200,"invalid values");
            }
            finally { File.Delete(path); }
        }
    }
}
