using System;
using System.Drawing;

namespace ShinkuPet
{
    internal static class OutfitMoveTests
    {
        private static void Check(bool ok,string why)
        {
            if(!ok) throw new Exception("Outfit action: "+why);
        }

        private static int Red(Bitmap b,Rectangle area)
        {
            int count=0;
            for(int x=area.Left;x<area.Right;x++)
            for(int y=area.Top;y<area.Bottom;y++)
            {
                var c=b.GetPixel(x,y);
                if(c.A>200 && c.R>100 && c.R>2*c.G && c.B<c.R) count++;
            }
            return count;
        }

        private static void Letter(Art art,int id)
        {
            var b=art.Get(id,"mail");
            int pad=id==2 ? CasualFrames.Padding : id==Art.Christmas ? 56 : 0;
            Check(b.Width==320+pad && b.Height==b.Width,"letter headroom "+id);
            int x=(id==0 ? 177 : 173)+pad/2, y=(id==0 ? 290 : 281)+pad;
            Check(Red(b,new Rectangle(x-6,y-5,12,10))>48,"missing heart seal "+id);
            Check(b.GetPixel(x-14,y).R>225 && b.GetPixel(x+14,y).G>205,"envelope "+id);
            if(id==2)
            {
                Check(Red(b,new Rectangle(102+pad/2,180+pad,55,30))>32,"left wire missing");
                Check(Red(b,new Rectangle(185+pad/2,160+pad,55,25))>32,"right wire missing");
                // Match the crown to the idle pose. Accessory padding above
                // the body is headroom, not a required position for the hat.
                Check(Red(b,new Rectangle(146,pad,70,22))>360,"missing beret");
                Check(Red(b,new Rectangle(146,0,70,pad))<60,"floating beret");
            }
            if(id==Art.Christmas)
                Check(Red(b,new Rectangle(140,0,84,pad))>100,"missing Santa hat");
            if(id==1)
                Check(b.GetPixel(x-54,y).G>185,"missing dress arm");
        }

        // Compare the crown after compensating for the transparent margin.
        // On the four upright poses its visible top should follow the idle
        // beret to within four pixels, even when the head is tilted.
        private static int Crown(Bitmap image,string pose)
        {
            int pad=image.Width-320;
            for(int y=0;y<pad+40;y++)
            for(int x=110+pad/2;x<200+pad/2;x++)
                if(image.GetPixel(x,y).A>=128)
                    return (int)Math.Round((image.Height-y)*Renderer.PoseScale(2,pose));
            throw new Exception("No crown on "+pose);
        }

        private static void CheckAdjustment(Art art)
        {
            var still=art.Get(2,"adjust");
            var idle=art.Get(2,"idle");
            int top=Crown(idle,"idle");
            foreach(string key in new[]{"love","mail","tea","read"})
                Check(Math.Abs(Crown(art.Get(2,key),key)-top)<=4,"beret registration "+key);
            for(int y=138;y<200;y+=2)
            for(int x=128;x<233;x+=2)
            {
                // A GDI+ premultiplication round-trip can change a channel by one.
                Color a=idle.GetPixel(x,y),b=still.GetPixel(x,y);
                Check(Math.Abs(a.R-b.R)<=1 && Math.Abs(a.G-b.G)<=1 &&
                    Math.Abs(a.B-b.B)<=1 && a.A==b.A,"adjustment changed idle lenses");
            }
            using(var b=new Bitmap(320,320))
            {
                foreach(float p in new[]{0,.062f,.115f,.16f,1})
                {
                    OutfitMoves.RedrawAdjustment(b,art,p);
                    int count=0;
                    for(int x=0;x<320;x+=2)
                    for(int y=0;y<320;y+=2)
                    {
                        if(still.GetPixel(x,y)==b.GetPixel(x,y)) continue;
                        Check(x>=74 && x<=127 && y>=175 && y<=267,"moving elbow, face or lens");
                        count++;
                    }
                    Check(p<.16f ? count>40 : count==0,"adjustment did not settle");
                }
            }
        }

        internal static void Run()
        {
            using(var art=new Art())
            {
                foreach(int id in new[]{0,1,2,Art.Christmas}) Letter(art,id);
                CheckAdjustment(art);
                var petal=art.Get(1,"flower").GetPixel(157,240);
                Check(petal.R>220 && petal.G>130 && petal.B<165,"flower center");
                var cocoa=art.Get(Art.Christmas,"cocoa");
                Check(Red(cocoa,new Rectangle(178,328,30,24))>100,"red mug");
                Check(cocoa.GetPixel(193,337).G>190,"snowflake");
            }
        }
    }
}
