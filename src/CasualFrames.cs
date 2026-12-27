using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace ShinkuPet
{
    // The "I have a plan" emote has fine red wire below clear lenses.
    // Keep the reflection fixed in the face coordinate system during gaze.
    internal static class CasualFrames
    {
        private static readonly Color Red=Color.FromArgb(222,49,76);
        private struct Fit
        {
            internal readonly int Left,A,Inner,B,Middle,C,Right,D,FloorL,FloorR,Bridge;
            // Outer and inner ends of both half-rims, then their lowest
            // points and the top of the bridge. Each atlas cell differs.
            internal Fit(int left,int a,int inner,int b,int innerRight,int c,int right,int d,
                         int floorL,int floorR,int bridge)
            {
                Left=left; A=a; Inner=inner; B=b; Middle=innerRight; C=c;
                Right=right; D=d; FloorL=floorL; FloorR=floorR; Bridge=bridge;
            }
        }

        private static Fit Position(string pose)
        {
            switch(pose)
            {
                case "idle":     return new Fit(106,186,155,179,183,177,231,175,197,190,180);
                case "blink":    return new Fit(102,190,153,184,181,182,229,177,202,196,184);
                case "peek":     return new Fit(105,189,153,182,181,181,230,178,199,195,184);
                case "type":     return new Fit(104,182,152,180,180,180,227,180,197,196,182);
                case "left":     return new Fit(106,188,155,178,185,176,232,175,196,190,179);
                case "right":    return new Fit(107,187,155,182,184,181,231,179,199,196,183);
                case "wheel":    return new Fit(106,184,154,177,183,176,232,174,194,190,179);
                case "pad":      return new Fit(102,192,151,188,180,188,228,185,203,201,189);
                case "jump":     return new Fit(102,185,151,173,185,172,235,168,188,180,174);
                case "wink":     return new Fit(102,181,153,177,180,177,232,178,190,190,178);
                case "focus":    return new Fit(104,181,151,179,179,179,228,177,193,192,180);
                case "surprise": return new Fit(103,179,152,175,179,175,229,176,189,188,176);
                case "game":     return new Fit(102,184,151,177,179,179,227,177,193,193,180);
                default: throw new ArgumentException("Missing rim registration: "+pose);
            }
        }

        // Follow the antialiased ink of the existing lower wire exactly.
        // Limit the tint to a narrow U, clear of eyelashes and skin.
        private static void Tint(Bitmap image,int l,int a,int r,int b,int bottom)
        {
            for(int x=l-2;x<=r+2;x++)
            {
                double u=Math.Max(0,Math.Min(1,(x-l)/(double)(r-l)));
                int start=(int)(a+(b-a)*u);
                double curve=Math.Pow(Math.Max(0,1-Math.Pow(Math.Abs(u*2-1),3.1)),1/3.1);
                double y0=start+(bottom-start)*curve;
                int low=Math.Min(bottom+2,(int)y0+5);
                if(x<=l+2 || x>=r-2) low=bottom-1;
                TintColumn(image,x,Math.Max(start-2,(int)y0-5),low);
            }
        }

        private static void TintColumn(Bitmap image,int x,int y0,int y1)
        {
            float ratio=image.Width/320f;
            for(int vx=(int)(x*ratio);vx<(int)((x+1)*ratio);vx++)
            for(int y=(int)(y0*ratio);y<(int)((y1+1)*ratio);y++)
            {
                Color c=image.GetPixel(vx,y);
                if(c.R>=211 || c.G>=165 || c.B>=178) continue;
                int alpha=Math.Min(255,Math.Min(223-c.R,187-c.G)*255/158);
                image.SetPixel(vx,y,Color.FromArgb(c.A,c.R+(Red.R-c.R)*alpha/255,
                    c.G+(Red.G-c.G)*alpha/255,c.B+(Red.B-c.B)*alpha/255));
            }
        }

        internal static Bitmap Complete(Bitmap source,string pose)
        {
            var image=source.Clone(new Rectangle(0,0,source.Width,source.Height),PixelFormat.Format32bppArgb);
            Fit f=Position(pose);
            Tint(image,f.Left,f.A,f.Inner,f.B,f.FloorL);
            Tint(image,f.Middle,f.C,f.Right,f.D,f.FloorR);
            for(int x=f.Inner-1;x<=f.Middle+1;x++)
                TintColumn(image,x,f.Bridge-3,f.Bridge+6);
            using(var g=Graphics.FromImage(image)) { g.ScaleTransform(source.Width/320f,source.Width/320f);Glass(g,pose); }
            return image;
        }

        private static void Lens(Graphics g,float l,float a,float r,float b,float bottom,bool trace)
        {
            using(var upper=new GraphicsPath())
            using(var lower=new GraphicsPath())
            {
                float top=bottom-40;
                float dy=(b-a)*.38f;
                upper.AddBezier(l,a,l-1,top+9-dy,l+1,top+1-dy,l+12,top-dy);
                upper.AddBezier(l+12,top-dy,l+19,top-1-dy,r-15,top-1+dy,r-9,top+1+dy);
                upper.AddBezier(r-9,top+1+dy,r+1,top+4+dy,r,top+12+dy,r,b);
                float mid=(l+r)/2;
                lower.AddBezier(l,a,l,bottom-2,l+8,bottom,mid,bottom);
                lower.AddBezier(mid,bottom,r-7,bottom,r,bottom-3,r,b);
                using(var lens=(GraphicsPath)upper.Clone())
                using(var coating=new LinearGradientBrush(new PointF(mid,top-10),new PointF(mid,bottom+2),
                    Color.FromArgb(67,255,255,255),Color.FromArgb(9,255,245,246)))
                {
                    lower.Reverse();
                    lens.AddPath(lower,true);
                    g.FillPath(coating,lens);
                }
                using(var glow=new Pen(Color.FromArgb(159,255,255,255),1.8f))
                    g.DrawPath(glow,upper);
                using(var gleam=new Pen(Color.FromArgb(185,255,255,255),1.6f){StartCap=LineCap.Round,EndCap=LineCap.Round})
                    g.DrawBezier(gleam,l+4,top+13-dy,l+5,top+8-dy,l+8,top+5-dy,l+13,top+4-dy);
                if(trace) using(var wire=Wire()) g.DrawPath(wire,lower);
            }
        }

        private static Pen Wire()
        {
            return new Pen(Red,2.25f){StartCap=LineCap.Round,EndCap=LineCap.Round,LineJoin=LineJoin.Round};
        }

        internal static void Glass(Graphics g,string pose)
        {
            var state=g.Save();
            g.SmoothingMode=SmoothingMode.AntiAlias;
            if(pose=="read" || pose=="love" || pose=="tea" || pose=="sleep" || pose=="mail" ||
               pose=="point" || pose=="cheer")
            {
                if(pose=="point") {g.TranslateTransform(159,177);g.RotateTransform(-17);}
                if(pose=="cheer") {g.TranslateTransform(169,176);g.RotateTransform(-18);}
                if(pose=="love") {g.TranslateTransform(173,150); g.RotateTransform(-17);}
                if(pose=="sleep") {g.TranslateTransform(167,206); g.RotateTransform(-19);}
                if(pose=="tea") {g.TranslateTransform(169,186); g.RotateTransform(-6);}
                if(pose=="mail") {g.TranslateTransform(170,176); g.RotateTransform(-15);}
                if(pose=="read") {g.TranslateTransform(168,181); g.RotateTransform(-3);}
                Lens(g,-67,-4,-10,-4,12,true);
                Lens(g,10,-4,67,-4,12,true);
                using(var wire=Wire()) g.DrawBezier(wire,-10,0,-7,-4,7,-4,10,0);
            }
            else
            {
                Fit f=Position(pose);
                Lens(g,f.Left,f.A,f.Inner,f.B,f.FloorL,false);
                Lens(g,f.Middle,f.C,f.Right,f.D,f.FloorR,false);
            }
            g.Restore(state);
        }

        internal const int Padding=36;
        internal static void Accessories(Graphics g,Bitmap uniform,string pose)
        {
            var state=g.Save();
            bool tilted=pose=="sleep";
            bool smile=pose=="love";
            bool pointing=pose=="point" || pose=="cheer";
            g.TranslateTransform(tilted?134:smile?142:pointing?139:154,tilted?51:smile?18:pointing?26:24);
            g.RotateTransform(tilted?-17:smile?-10:pointing?-13:-4);
            g.InterpolationMode=InterpolationMode.HighQualityBicubic;
            g.TranslateTransform(-160,-40);
            using(var hat=new GraphicsPath())
            {
                // A narrow bound edge fills the gap between the original
                // cap and the different hairlines of the four resting poses.
                hat.AddBezier(62,66,58,23,125,-12,191,1);
                hat.AddBezier(191,1,219,6,261,34,257,63);
                hat.AddBezier(257,63,248,65,235,72,225,69);
                hat.AddBezier(225,69,200,53,177,45,166,45);
                hat.AddBezier(166,45,157,46,155,52,151,55);
                hat.AddBezier(151,55,145,49,140,43,135,44);
                hat.AddBezier(135,44,116,50,99,57,87,63);
                hat.AddBezier(87,63,76,68,69,67,62,66);
                var cut=g.Save();
                g.SetClip(hat);
                g.DrawImage(uniform,0,0,320,320);
                g.Restore(cut);
                g.SmoothingMode=SmoothingMode.AntiAlias;
                using(var band=new GraphicsPath())
                {
                    band.AddBezier(70,65,93,62,115,48,135,44);
                    band.AddBezier(135,44,145,44,148,53,151,54);
                    band.AddBezier(151,54,158,47,161,44,169,45);
                    band.AddBezier(169,45,194,48,215,64,232,70);
                    band.AddBezier(232,70,215,66,180,47,166,49);
                    band.AddBezier(166,49,159,51,155,55,151,59);
                    band.AddBezier(151,59,143,52,140,46,133,48);
                    band.AddBezier(133,48,112,54,88,72,70,65);
                    using(var silk=new SolidBrush(Color.FromArgb(131,17,43))) g.FillPath(silk,band);
                    using(var edge=new Pen(Color.FromArgb(70,12,31),1.35f){LineJoin=LineJoin.Round})
                        g.DrawPath(edge,band);
                }
            }
            g.Restore(state);
            Glass(g,pose);
        }
    }
}
