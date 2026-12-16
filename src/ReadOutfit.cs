using System.Drawing;
using System.Drawing.Drawing2D;

namespace ShinkuPet
{
    // The open book hides the shoulders. Work up from the elbows in the
    // exposed corners and leave the book, the grip and the page edges intact.
    internal static class ReadOutfit
    {
        private const int Ink=0x48131e;
        private static Color C(int color) { return Color.FromArgb(color | (255<<24)); }

        private static GraphicsPath Curve(float x,float y,params float[] points)
        {
            var p=new GraphicsPath();
            for(int i=0;i<points.Length;i+=6)
            {
                p.AddBezier(x,y,points[i],points[i+1],points[i+2],points[i+3],points[i+4],points[i+5]);
                x=points[i+4];y=points[i+5];
            }
            return p;
        }

        private static void Shape(Graphics g,GraphicsPath p,int top,int bottom,float width=0)
        {
            using(p)
            using(var fill=new LinearGradientBrush(p.GetBounds(),C(top),C(bottom),83))
            {
                p.CloseFigure();
                g.FillPath(fill,p);
                if(width>0)
                    using(var pen=new Pen(C(Ink),width){LineJoin=LineJoin.Round}) g.DrawPath(pen,p);
            }
        }

        private static void Line(Graphics g,GraphicsPath p,int color,float width)
        {
            using(p)
            using(var pen=new Pen(C(color),width){StartCap=LineCap.Round,EndCap=LineCap.Round})
                g.DrawPath(pen,p);
        }

        private static void Forearm(Graphics g)
        {
            // Restore the small wedge of hair behind the uncovered arm.
            Shape(g,Curve(51,289, 53,276,66,261,72,257, 73,273,85,281,95,283,
                98,289,104,298,101,302, 89,312,67,308,51,296, 50,294,50,291,51,289),
                0xe68a84,0xca656c);
            Line(g,Curve(50,285, 53,294,57,296,64,299),Ink,2.4f);
            Shape(g,Curve(76,302, 81,296,90,285,96,281, 97,288,104,298,101,301,
                97,301,83,304,76,302),0xfffaff,0xe8d9e9,2);
            Line(g,Curve(54,303, 67,308,86,311,101,304),0xffffff,7f);
            Line(g,Curve(72,303,86,304,93,301,102,300),Ink,2.1f);
            Shape(g,Curve(73,260, 68,267,59,279,58,289, 56,305,72,311,83,302,
                88,298,91,290,94,282, 87,280,78,279,73,260),0xffede5,0xffdfd1);
            Shape(g,Curve(60,295, 66,304,81,303,90,286, 85,303,67,313,60,295),
                0xffdfd3,0xf7b4a4);
            Line(g,Curve(72,261, 68,267,59,279,58,289, 56,305,72,311,83,302,
                88,298,91,290,94,282),Ink,2.2f);
            Line(g,Curve(83,282,86,284,90,284,94,282),0xc77771,1.25f);
        }

        private static void Sleeve(Graphics g,bool winter)
        {
            Shape(g,Curve(72,260, 65,270,53,280,52,291, 51,303,80,314,98,304,
                105,300,100,291,96,281, 86,288,74,277,72,260),
                winter?0xe3384e:0xfffafa,winter?0x9c0c2b:0xe9dbe7,2.1f);
            if(winter)
            {
                Line(g,Curve(56,291,59,299,71,304,80,304),0xffcc68,1.7f);
                Shape(g,Curve(72,260, 66,257,62,266,63,271, 55,272,56,285,62,285,
                    61,293,70,297,76,295, 80,303,91,303,94,297,
                    103,298,105,284,96,281, 85,288,74,278,72,260),
                    0xfffcf4,0xffe5df,2);
                Line(g,Curve(65,284,65,287,67,288,69,288),0xe9aeae,1.4f);
                Line(g,Curve(82,294,84,295,87,295,88,293),0xe9aeae,1.4f);
            }
            else
            {
                Shape(g,Curve(60,285,61,294,81,304,91,305,80,308,62,302,60,285),
                    0xd7bbcf,0xe4d0e1);
                Shape(g,Curve(73,260, 70,263,66,267,64,270, 61,283,76,297,91,298,
                    95,294,98,289,96,281, 87,287,74,279,73,260),
                    0xfffdfc,0xf8edf2,1.8f);
                using(var button=new SolidBrush(C(0x842640))) g.FillEllipse(button,83,288,4,4);
            }
        }

        internal static void Draw(Graphics g,Bitmap original,Bitmap uniform,int outfit)
        {
            if(outfit!=1 && outfit!=2 && outfit!=4) return;
            var state=g.Save();
            try
            {
                g.SmoothingMode=SmoothingMode.AntiAlias;
                g.PixelOffsetMode=PixelOffsetMode.Default;
                if(outfit==1) Forearm(g);
                else Sleeve(g,outfit==4);

                // The right grip is two pixels lower and its sleeve is narrower.
                g.TranslateTransform(280,262);
                g.ScaleTransform(-.91f,.96f);
                g.TranslateTransform(-52,-260);
                if(outfit==1) Forearm(g);
                else Sleeve(g,outfit==4);
            }
            finally { g.Restore(state); }
        }
    }
}
