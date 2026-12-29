using System;
using System.Collections.Generic;
using System.Drawing;

namespace ShinkuPet
{
    internal static class PaletteTests
    {
        // Sample broad areas in the original body coordinates. Hats add space
        // above the head and on both sides. Ignore antialiased edges and use
        // channel medians so a moved highlight or sleeve fold cannot dominate.
        private static Color Median(Bitmap image,Rectangle region,Predicate<Color> match,string name)
        {
            int body=image.Width>=400 ? image.Width : 320;
            int pad=image.Width-body;
            var red=new List<byte>();
            var green=new List<byte>();
            var blue=new List<byte>();
            for(int y=region.Top;y<region.Bottom;y+=3)
            for(int x=region.Left;x<region.Right;x+=3)
            {
                Color c=image.GetPixel(x*body/320+pad/2,y*body/320+pad);
                if(c.A<230 || !match(c)) continue;
                red.Add(c.R);
                green.Add(c.G);
                blue.Add(c.B);
            }
            if(red.Count<50) throw new Exception("Too few palette samples for "+name);
            red.Sort();
            green.Sort();
            blue.Sort();
            int midpoint=red.Count/2;
            return Color.FromArgb(red[midpoint],green[midpoint],blue[midpoint]);
        }

        private static Color Hair(Bitmap image,string name)
        {
            return Median(image,new Rectangle(0,0,320,150),
                c=>c.R>225 && c.G>175 && c.G-c.B>36 && c.R-c.G>5,name+" hair");
        }

        private static Color Skin(Bitmap image,string name)
        {
            return Median(image,new Rectangle(96,172,128,40),
                c=>c.R>230 && c.G>162 && c.B>160 && Math.Abs(c.G-c.B)<15 && c.R-c.B>6,name+" skin");
        }

        private static Color Fabric(Bitmap image,string name)
        {
            return Median(image,new Rectangle(68,227,184,93),
                c=>c.R>175 && c.G>148 && c.B>161 && c.B>=c.R-6 && c.R-c.G<40,name+" fabric");
        }

        private static void Compare(Color idle,Color pose,int tolerance,string name)
        {
            if(Math.Abs(idle.R-pose.R)>tolerance || Math.Abs(idle.G-pose.G)>tolerance ||
                Math.Abs(idle.B-pose.B)>tolerance)
                throw new Exception("Palette drift on "+name+" from "+idle+" to "+pose);
        }

        internal static void Run(Art art)
        {
            foreach(int id in new[]{0,1,2,Art.Christmas})
            {
                var idle=art.Get(id,"idle");
                Color gold=Hair(idle,id+"/idle");
                Color face=Skin(idle,id+"/idle");
                Color cloth=Fabric(idle,id+"/idle");
                foreach(string key in new[]{"left","right","point","cheer"})
                {
                    string name=id+"/"+key;
                    var image=art.Get(id,key);
                    Compare(gold,Hair(image,name),4,name+" hair");
                    Compare(face,Skin(image,name),5,name+" skin");
                    Compare(cloth,Fabric(image,name),7,name+" fabric");
                }

                // Books, controllers and cups can obscure the face or shirt.
                // The hair remains visible even in the tilted sleeping pose.
                var other=new List<string>{"blink","peek","wheel","type","pad","jump","wink","focus","surprise","tea","love","mail","read","sleep"};
                if(id==0) other.AddRange(new[]{"pencil","think","wave","cat","punch","study","pout"});
                Compare(gold,Hair(art.DesktopBody(id),id+"/type HD"),4,id+"/type HD");
                if(id==1) other.Add("flower");
                if(id==2) other.Add("adjust");
                if(id==Art.Christmas) other.Add("cocoa");
                foreach(string key in other)
                {
                    string name=id+"/"+key;
                    Compare(gold,Hair(art.Get(id,key),name),4,name+" hair");
                }
            }
        }
    }
}
