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
                Check(Red(b,new Rectangle(146,0,70,pad))>100,"missing beret");
            }
            if(id==Art.Christmas)
                Check(Red(b,new Rectangle(140,0,84,pad))>100,"missing Santa hat");
            if(id==1)
                Check(b.GetPixel(x-54,y).G>185,"missing dress arm");
        }

        private static void CheckAdjustment(Art art)
        {
            var still=art.Get(2,"adjust");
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
