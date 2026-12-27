using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace ShinkuPet
{
    // Hat coordinates share the 320px hair silhouette of the winter poses.
    // The extra room above the crown is also included in the exported theme.
    internal static class SantaHat
    {
        private const int Padding=56;
        internal static int CanvasWidth(int bodyWidth) { return bodyWidth*(320+Padding)/320; }
        private static readonly Color Ink=Color.FromArgb(68,19,34);
        private static readonly Color Cream=Color.FromArgb(255,252,244);
        private static readonly Color Pink=Color.FromArgb(229,180,191);

        private static GraphicsPath Curve(float x,float y,params float[] segments)
        {
            var path=new GraphicsPath();
            for(int i=0;i<segments.Length;i+=6)
            {
                path.AddBezier(x,y,segments[i],segments[i+1],segments[i+2],segments[i+3],segments[i+4],segments[i+5]);
                x=segments[i+4]; y=segments[i+5];
            }
            return path;
        }

        private static void Line(Graphics g,GraphicsPath path,Color color,float size)
        {
            using(var pen=new Pen(color,size))
            {
                pen.LineJoin=LineJoin.Round;
                pen.StartCap=pen.EndCap=LineCap.Round;
                g.DrawPath(pen,path);
            }
        }

        private static void Fill(Graphics g,GraphicsPath path,Color top,Color bottom)
        {
            using(var brush=new LinearGradientBrush(path.GetBounds(),top,bottom,88))
                g.FillPath(brush,path);
            Line(g,path,Ink,3.6f);
        }

        private static void Crown(Graphics g)
        {
            using(var cap=Curve(57,50, 64,16,103,-21,153,-39, 184,-51,218,-54,243,-34,
                264,-18,276,10,283,47, 259,54,240,19,223,19, 231,26,237,37,240,49, 193,14,110,18,57,50))
            {
                Line(g,cap,Color.White,11);
                Fill(g,cap,Color.FromArgb(248,62,72),Color.FromArgb(145,8,47));
            }
            // Reflected light on the velvet fold, then its shaded underside.
            using(var light=Curve(75,22, 112,-25,187,-59,220,-41,
                174,-43,159,-9,144,-9, 119,-11,96,3,75,22))
            using(var shine=new SolidBrush(Color.FromArgb(173,255,107,103))) g.FillPath(shine,light);
            using(var fold=Curve(133,-4, 151,0,172,-7,191,-19,
                173,-2,157,2,149,2, 159,5,172,8,184,6, 167,15,140,12,133,-4))
            using(var shadow=new SolidBrush(Color.FromArgb(168,19,50))) g.FillPath(shadow,fold);
            using(var seam=Curve(199,-17, 217,-5,251,1,271,38,
                261,46,231,18,223,19, 207,11,212,-5,199,-17))
            using(var shade=new SolidBrush(Color.FromArgb(120,5,40))) g.FillPath(shade,seam);
            using(var tail=Curve(205,-16, 235,5,255,-2,274,28))
                Line(g,tail,Color.FromArgb(245,68,73),3.2f);
            using(var edge=Curve(273,40, 246,11,220,25,212,-3)) Line(g,edge,Ink,2.7f);
            using(var sheen=Curve(128,-20, 142,-27,157,-34,172,-36))
                Line(g,sheen,Color.FromArgb(255,173,149),3.2f);
        }

        private static void Brim(Graphics g)
        {
            using(var fur=Curve(44,55, 39,41,50,27,65,26, 69,14,82,9,94,10,
                104,0,119,-2,133,2, 146,-5,164,-6,175,0, 189,-4,205,2,212,9,
                227,9,236,16,240,24, 256,26,267,44,261,55, 266,73,249,81,237,70,
                225,72,215,64,211,58, 198,62,184,56,178,49, 167,54,149,53,141,49,
                128,57,114,58,103,55, 97,62,85,68,75,66, 65,76,42,79,44,55))
            {
                // A warm contact shadow on the bangs, just below the wool.
                using(var shade=Curve(51,66, 64,74,87,63,103,55, 119,57,131,53,141,49,
                    153,53,168,54,178,49, 193,59,204,60,211,58, 223,69,231,71,243,70))
                {
                    Line(g,shade,Color.FromArgb(36,121,36,52),13);
                    Line(g,shade,Color.FromArgb(62,124,40,54),7);
                }
                Fill(g,fur,Cream,Pink);
                using(var lit=Curve(46,53, 46,37,53,32,68,30, 72,17,83,14,96,14,
                    108,1,123,2,134,6, 149,-2,164,-1,176,4, 187,1,204,5,209,13,
                    228,11,233,22,237,28, 255,29,261,43,258,51, 250,48,248,56,237,53,
                    228,59,218,51,212,43, 204,50,186,45,181,38, 168,46,148,40,141,38,
                    132,47,110,46,103,42, 98,54,86,53,80,52, 74,62,52,70,46,53))
                using(var white=new SolidBrush(Cream)) g.FillPath(white,lit);
            }
            using(var wool=new Pen(Color.FromArgb(188,123,142),2.3f))
            {
                wool.StartCap=wool.EndCap=LineCap.Round;
                g.DrawBezier(wool,72,45,74,42,79,38,81,41);
                g.DrawBezier(wool,120,18,124,15,127,14,130,16);
                g.DrawBezier(wool,160,34,161,33,166,33,169,35);
                g.DrawBezier(wool,227,38,229,36,234,39,235,42);
            }
        }

        private static void Pom(Graphics g)
        {
            using(var puff=Curve(258,43, 256,36,266,27,274,31, 284,22,292,32,293,35,
                305,35,308,46,305,51, 313,57,309,69,301,71, 300,81,290,85,282,82,
                270,89,260,79,261,74, 252,76,246,62,252,56, 247,49,251,44,258,43))
            {
                using(var rim=Curve(274,31, 284,22,292,32,293,35, 305,35,308,46,305,51,
                    313,57,309,69,301,71)) Line(g,rim,Color.White,11);
                Fill(g,puff,Cream,Pink);
                using(var highlight=Curve(255,55, 252,47,255,45,263,45, 258,37,269,31,275,35,
                    279,28,289,31,291,39, 301,37,305,51,298,53, 301,63,288,67,284,63,
                    279,72,265,68,264,62, 257,64,252,61,255,55))
                using(var white=new SolidBrush(Cream)) g.FillPath(white,highlight);
                using(var fold=Curve(286,72, 290,73,296,70,295,65))
                    Line(g,fold,Color.FromArgb(188,123,142),2.6f);
            }
        }

        // Measured from the hair part and the ribbon roots in each 320 px cell.
        // The brim stays in the same place when only the eyelids change.
        private struct Fit
        {
            public readonly float X,Y,Angle;
            public Fit(float x,float y,float angle) { X=x; Y=y; Angle=angle; }
        }

        private static Fit Placement(string pose)
        {
            switch(pose)
            {
                case "idle": case "blink": case "peek": return new Fit(160,50,-2);
                case "type": return new Fit(162,51,1);
                case "left": return new Fit(163,48,-1.5f);
                case "right": return new Fit(162,50,.7f);
                case "point": return new Fit(140,57,-13);
                case "cheer": return new Fit(143,56,-11);
                case "wheel": return new Fit(163,50,-1);
                case "pad": return new Fit(159,51,.5f);
                case "jump": return new Fit(159,48,-2.5f);
                case "wink": return new Fit(159,49,-1.5f);
                case "focus": return new Fit(160,52,.5f);
                case "surprise": return new Fit(160,48,0);
                case "tea": case "cocoa": return new Fit(146,58,-9);
                case "mail": return new Fit(140,56,-11);
                case "read": return new Fit(164,55,-3);
                case "sleep": return new Fit(130,80,-16);
                case "love": return new Fit(155,49,-8);
                default: throw new ArgumentException("Unknown winter pose: "+pose);
            }
        }

        // Smooth zero-velocity endpoints. Use the gesture's own clock, never
        // the system clock or the position of the cursor.
        internal static float Flex(string pose,float progress)
        {
            if(pose=="love") progress/=.42f;
            if(progress<=0 || progress>=1) return 0;
            double t=Math.PI*progress;
            double ease=Math.Sin(t);
            float bend=(float)(Math.Sin(2*t)*ease*ease);
            switch(pose)
            {
                case "type": case "pad": return .58f*bend;
                case "left": return 1.12f*bend;
                case "right": return -.95f*bend;
                case "point": return .92f*bend;
                case "cheer": return -.86f*bend;
                case "wheel": return -1.16f*bend;
                case "jump": return 1.32f*bend;
                case "wink": case "focus": case "surprise": return .66f*bend;
                case "love": return .76f*bend;
                default: return 0;
            }
        }

        private static void Paint(Graphics g,Fit fit,float flex)
        {
            var start=g.Save();
            g.SmoothingMode=SmoothingMode.AntiAlias;
            g.TranslateTransform(fit.X,fit.Y);
            // The white sticker edge runs behind both shapes. Drawing it
            // on the fur itself leaves a white cut across the red velvet.
            var edge=g.Save();
            g.RotateTransform(fit.Angle);
            g.TranslateTransform(-160,-45);
            using(var rim=Curve(44,55,39,41,50,27,65,26,69,14,82,9,94,10))
                Line(g,rim,Color.White,11);
            g.Restore(edge);
            // Keep the crown seated under the fur. Its tip hangs a little
            // lower on inclined heads and carries the pom with it.
            float angle=fit.Angle*.62f+flex*1.65f;
            var swivel=g.Save();
            g.RotateTransform(angle);
            g.TranslateTransform(-160,-45);
            Crown(g);
            g.Restore(swivel);
            var band=g.Save();
            g.RotateTransform(fit.Angle);
            g.TranslateTransform(-160,-45);
            Brim(g);
            g.Restore(band);
            g.RotateTransform(angle);
            g.TranslateTransform(-160-flex,-45+1.3f*flex);
            Pom(g);
            g.Restore(start);
        }

        public static void Dress(Bitmap target,Bitmap body,string pose,float flex)
        {
            using(var g=Graphics.FromImage(target))
            {
                g.Clear(Color.Transparent);
                float ratio=target.Width/(float)(320+Padding);
                g.ScaleTransform(ratio,ratio);
                g.TranslateTransform(Padding/2,Padding);
                g.DrawImage(body,new Rectangle(0,0,320,320),0,0,body.Width,body.Height,GraphicsUnit.Pixel);
                Paint(g,Placement(pose),flex);
            }
        }

        public static Bitmap Still(Bitmap body,string pose)
        {
            var image=new Bitmap(320+Padding,320+Padding,PixelFormat.Format32bppArgb);
            Dress(image,body,pose,0);
            return image;
        }

        public static void Game(Graphics g,float x,float y,bool headset,float flex)
        {
            var state=g.Save();
            float scale=headset ? 161/320f : 235/320f;
            g.TranslateTransform(x+(headset?45:8),y+(headset?-5:0));
            g.ScaleTransform(scale,scale);
            Paint(g,headset ? new Fit(160,46,0) : Placement("type"),flex);
            g.Restore(state);
        }
    }
}
