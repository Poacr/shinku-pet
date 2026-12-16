using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace ShinkuPet
{
    // Hat coordinates share the 320px hair silhouette of the winter poses.
    // The extra room above the crown is also included in the exported theme.
    internal static class SantaHat
    {
        private const int Padding=56, Height=156;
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
                using(var rim=Curve(44,55, 39,41,50,27,65,26, 69,14,82,9,94,10)) Line(g,rim,Color.White,11);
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

        public static Bitmap Create()
        {
            var image=new Bitmap(640,2*Height,PixelFormat.Format32bppPArgb);
            using(var g=Graphics.FromImage(image))
            {
                g.SmoothingMode=SmoothingMode.AntiAlias;
                g.ScaleTransform(2,2);
                g.TranslateTransform(0,Padding);
                Crown(g);
                Brim(g);
                Pom(g);
            }
            return image;
        }

        public static Bitmap Dress(Bitmap body,Bitmap hat,bool sleeping=false)
        {
            var image=new Bitmap(320+Padding,320+Padding,PixelFormat.Format32bppArgb);
            using(var g=Graphics.FromImage(image))
            {
                g.DrawImage(body,new Rectangle(Padding/2,Padding,320,320),0,0,320,320,GraphicsUnit.Pixel);
                g.InterpolationMode=InterpolationMode.HighQualityBicubic;
                if(sleeping)
                {
                    g.TranslateTransform(Padding/2+137,Padding+83);
                    g.RotateTransform(-17);
                    g.TranslateTransform(-Padding/2-160,-Padding-45);
                }
                g.DrawImage(hat,Padding/2,0,320,Height);
            }
            return image;
        }
    }
}
