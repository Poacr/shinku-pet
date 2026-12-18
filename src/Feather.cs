using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace ShinkuPet
{
    // Coordinates are local to the unpadded, 320-unit standing pose.
    internal sealed class Feather : IDisposable
    {
        public const int Duration=5400;
        private static float Ease(float u,float a,float b)
        {
            return QuietMotion.Ease((u-a)/(b-a));
        }

        internal static PointF Center(float u,int outfit)
        {
            // A soft pendulum follows the left ribbon, tucks in beside
            // the cheek, and floats back out along the ends of the hair.
            float top=outfit==Art.Christmas ? -68 : outfit==2 ? -39 : -23;
            float v=Math.Min(1,u/.943f);
            float fall=v*.76f+Ease(v,0,1)*.24f-.012f*(float)Math.Sin(v*Math.PI*6);
            float x=25 + 29*Ease(v,0,.177f) - 32*Ease(v,.177f,.349f)
                + 38*Ease(v,.349f,.505f) - 9*Ease(v,.505f,.60f)
                + 30*Ease(v,.6f,.70f) - 43*Ease(v,.70f,.899f) + 15*Ease(v,.90f,1);
            return new PointF(x,top+(330-top)*fall);
        }

        internal static PointF Look(float u,int outfit)
        {
            var p=Center(u,outfit);
            float y0=outfit==1 ? 165 : outfit==2 ? 169 : outfit==Art.Christmas ? 162 : 158;
            float focus=Ease(u,0,.124f)*(1-Ease(u,.883f,1));
            double x=p.X-168, y=p.Y-y0;
            double span=Math.Sqrt(x*x+y*y+55*55);
            return new PointF((float)(focus*(outfit==2 ? 4.45 : 7.42)*x/span),
                              (float)(focus*(outfit==2 ? 3.0 : 5.5)*y/span));
        }

        private static GraphicsPath Shape()
        {
            var p=new GraphicsPath();
            // The tip bends up into the breeze. Barbs follow the sweep
            // of the rachis and break at uneven intervals along the vane.
            p.AddBezier(-33,-21,-26,-14,-14,-16,-4,-10);
            p.AddBezier(-4,-10,0,-8,2,-6,4,-3);
            p.AddLine(4,-3,1,-9);
            p.AddBezier(1,-9,10,-6,10,1,17,4);
            p.AddLine(17,4,15,0);
            p.AddBezier(15,0,19,2,20,5,23,6);
            p.AddLine(23,6,22,3);
            p.AddBezier(22,3,24,6,26,7,28,7);
            p.AddBezier(28,7,23,10,20,10,16,10);
            p.AddLine(16,10,20,8);
            p.AddBezier(20,8,13,10,4,11,-5,7);
            p.AddLine(-5,7,3,7);
            p.AddBezier(3,7,-7,5,-14,5,-22,-4);
            p.AddLine(-22,-4,-15,-2);
            p.AddBezier(-15,-2,-25,-7,-30,-11,-33,-21);
            p.CloseFigure();
            return p;
        }

        private Bitmap cel;
        private readonly PointF[] position = new PointF[1];

        public void Dispose()
        {
            if(cel!=null) cel.Dispose();
            cel=null;
        }

        public void Paint(Graphics g,float u,int outfit,float scale)
        {
            float opacity=Ease(u,.012f,.084f)*(1-Ease(u,.844f,.944f));
            if(opacity<=0) return;
            position[0]=Center(u,outfit);
            // The vane turns a little before each reversal of the drift.
            float roll=(float)(27*Math.Sin(u*17.8+.9)+9*Math.Sin(u*8.1-.4)-10);
            float tilt=1-.19f*(float)Math.Pow(Math.Sin(u*12+.4),2);
            // Downsample only the moving feather, independently of the sprite.
            g.TransformPoints(CoordinateSpace.Device,CoordinateSpace.World,position);
            int d=(int)Math.Ceiling(scale*49);
            int x=(int)Math.Floor(position[0].X)-d, y=(int)Math.Floor(position[0].Y)-d;
            const int ss=4;
            // Keep the small supersampled surface across frames. A costume
            // change can alter the drawing scale even at the same window size.
            int side=2*d*ss;
            if(cel==null || cel.Width!=side)
            {
                if(cel!=null) cel.Dispose();
                cel=new Bitmap(side,side,PixelFormat.Format32bppPArgb);
            }
            using(var ink=Graphics.FromImage(cel))
            {
                ink.Clear(Color.Transparent);
                ink.SmoothingMode=SmoothingMode.AntiAlias;
                ink.PixelOffsetMode=PixelOffsetMode.Half;
                ink.TranslateTransform(ss*(position[0].X-x),ss*(position[0].Y-y));
                ink.ScaleTransform(ss*scale,ss*scale);
                ink.RotateTransform(roll);
                ink.ScaleTransform(.94f,1.07f*tilt);
                ink.TranslateTransform(2,0);
                Plume(ink);
            }
            var saved=g.Save();
            g.ResetTransform();
            g.InterpolationMode=InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode=PixelOffsetMode.Half;
            using(var ia=new ImageAttributes())
            {
                // Fade the finished silhouette and its fine barbs together.
                ia.SetColorMatrix(new ColorMatrix { Matrix33=opacity });
                g.DrawImage(cel,new Rectangle(x,y,2*d,2*d),0,0,side,side,GraphicsUnit.Pixel,ia);
            }
            g.Restore(saved);
        }

        private static void Plume(Graphics g)
        {
            using(var shape=Shape())
            using(var upper=new LinearGradientBrush(new PointF(4,-13),new PointF(-4,10),
                Color.White,Color.AliceBlue))
            using(var shadow=new Pen(Color.FromArgb(45,65,47,105),3.4f){LineJoin=LineJoin.Round})
            using(var edge=new Pen(Color.FromArgb(224,114,104,163),1.34f){LineJoin=LineJoin.Round})
            using(var light=new Pen(Color.White,1.56f){StartCap=LineCap.Round,EndCap=LineCap.Round})
            using(var shaft=new Pen(Color.FromArgb(142,149,205),2.3f){EndCap=LineCap.Round})
            using(var pale=new Pen(Color.FromArgb(239,255,254,255),1.04f){StartCap=LineCap.Round,EndCap=LineCap.Round})
            using(var shade=new Pen(Color.FromArgb(198,161,172,224),.94f){StartCap=LineCap.Round,EndCap=LineCap.Round})
            {
                upper.WrapMode=WrapMode.TileFlipXY;
                upper.InterpolationColors=new ColorBlend {
                    Colors=new[]{Color.FromArgb(246,238,249),Color.White,
                        Color.FromArgb(251,250,255),Color.FromArgb(204,217,255),Color.FromArgb(177,187,239)},
                    Positions=new[]{0f,.23f,.48f,.76f,1f}
                };
                var sh=g.Save();
                g.TranslateTransform(.15f,1.05f);
                g.DrawPath(shadow,shape);
                g.Restore(sh);
                g.DrawBezier(shaft,17,6,23,7,32,9,34,9);
                g.FillPath(upper,shape);
                g.DrawPath(edge,shape);
                var inner=g.Save();
                g.SetClip(shape,CombineMode.Intersect);
                g.DrawBezier(light,-29,-17,-20,-12,-14,-14,-6,-9);
                g.DrawBezier(shade,-29,-16,-15,-1,-7,2,20,7);
                g.DrawBezier(pale,-23,-11,-17,-11,-12,-10,-5,-3);
                g.DrawBezier(shade,-18,-11,-12,-10,-9,-7,-5,-4);
                g.DrawBezier(pale,-9,-10,-2,-8,1,-5,6,2);
                g.DrawBezier(shade,3,-5,6,-3,8,1,10,3);
                g.DrawBezier(pale,0,-7,4,-5,5,-1,8,3);
                g.DrawBezier(pale,1,3,-7,1,-10,2,-17,-1);
                g.DrawBezier(pale,9,5,4,6,-1,7,-6,6);
                g.DrawBezier(pale,18,6,16,8,14,8,10,8);
                g.Restore(inner);
                g.DrawBezier(light,-30,-18,-13,-2,-5,1,16,5);
                g.DrawBezier(light,16,5,23,6,30,8,34,9);
                // Fine down runs along the quill.
                g.DrawBezier(pale,14,6,20,8,23,5,24,4);
                g.DrawBezier(pale,17,9,22,12,24,11,27,10);
                g.DrawBezier(pale,12,6,15,6,17,4,18,3);
                g.DrawBezier(pale,22,7,27,8,27,6,28,5);
            }
        }
    }
}
