using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace ShinkuPet
{
    // Coordinates match the three 320px typing sprites. The headset shares
    // their movement, while the keyboard and the fingertips stay in screen space.
    internal sealed class CatHeadset : IDisposable
    {
        private static readonly Color Ink=Color.FromArgb(48,28,49);
        private static readonly Color Plum=Color.FromArgb(76,51,83);
        private static readonly Color Violet=Color.FromArgb(131,105,149);
        private static readonly Color Rose=Color.FromArgb(240,177,195);
        internal const int Padding=22;
        private Bitmap housing,source;

        public void Draw(Graphics g,Bitmap body,bool beret,float x,float y,bool left,bool right)
        {
            if(source!=body)
            {
                if(housing!=null) housing.Dispose();
                housing=Build(body,beret);
                source=body;
            }
            // Reserve headroom for the ears without enlarging the desktop window.
            const float scale=251f/(320+Padding);
            var state=g.Save();
            g.TranslateTransform(x+(251-320*scale)/2,y+Padding*scale);
            g.ScaleTransform(scale,scale);
            g.DrawImage(housing,0,-Padding,320,housing.Height/2);
            if(left) Paw(g,true);
            if(right) { Mirror(g); Paw(g,true); }
            g.Restore(state);
        }

        private static Bitmap Build(Bitmap body,bool beret)
        {
            // Cache the fur and pads at 2x. Only the paw lights change on input.
            var image=new Bitmap(640,(Padding+320)*2,PixelFormat.Format32bppPArgb);
            using(var g=Graphics.FromImage(image))
            {
                g.SmoothingMode=SmoothingMode.AntiAlias;
                g.InterpolationMode=InterpolationMode.HighQualityBicubic;
                g.ScaleTransform(2,2);
                g.TranslateTransform(0,Padding);
                using(var border=Curve(68,65,88,-10,232,-10,252,65))
                    Stroke(g,border,Color.White,17);
                g.DrawImage(body,0,0,320,320);
                Band(g,body,beret,false);
                for(int side=0;side<2;side++)
                {
                    Cup(g);
                    Paw(g,false);
                    Mirror(g);
                }
                Mic(g);
            }
            return image;
        }

        private static void Mirror(Graphics g)
        {
            g.TranslateTransform(320,0);
            g.ScaleTransform(-1,1);
        }

        private static GraphicsPath Curve(float x,float y,params float[] points)
        {
            var path=new GraphicsPath();
            for(int i=0;i<points.Length;i+=6)
            {
                path.AddBezier(x,y,points[i],points[i+1],points[i+2],points[i+3],points[i+4],points[i+5]);
                x=points[i+4]; y=points[i+5];
            }
            return path;
        }

        private static void Stroke(Graphics g,GraphicsPath path,Color c,float width)
        {
            using(var pen=new Pen(c,width))
            {
                pen.StartCap=pen.EndCap=LineCap.Round;
                pen.LineJoin=LineJoin.Round;
                g.DrawPath(pen,path);
            }
        }

        private static void Paint(Graphics g,GraphicsPath path,Color light,Color shadow,Color rim,float width)
        {
            using(var fill=new LinearGradientBrush(path.GetBounds(),light,shadow,85))
                g.FillPath(fill,path);
            Stroke(g,path,rim,width);
        }

        internal static void DrawHeadband(Graphics g,Bitmap body,int size)
        {
            var origin=g.Save();
            g.ScaleTransform(size/320f,size/320f);
            g.InterpolationMode=InterpolationMode.HighQualityBicubic;
            Band(g,body,false,true);
            g.Restore(origin);
        }

        // On desktop the band ends at the temples, leaving the original
        // wheel gesture intact. The game version continues to the earcups.
        private static void Band(Graphics g,Bitmap body,bool beret,bool hairband)
        {
            for(int side=0;side<2;side++)
            {
                var pair=g.Save();
                if(hairband)
                {
                    g.TranslateTransform(23,0);
                    g.ScaleTransform(.83f,.83f);
                }
                Ear(g);
                g.Restore(pair);
                Mirror(g);
            }
            if(!beret)
                using(var lining=Curve(130,13,139,15,159,17,171,13))
                    Stroke(g,lining,Plum,14);
            using(var band=hairband
                ? Curve(44,114,52,60,107,10,160,10,216,10,265,58,276,114)
                : Curve(41,148,45,70,102,10,160,10,218,10,270,71,279,148))
            {
                Stroke(g,band,Ink,11);
                Stroke(g,band,Plum,7);
                Stroke(g,band,Color.FromArgb(115,131,107,153),3);
            }
            if(beret) return;
            var saved=g.Save();
            using(var fringe=hairband
                ? Curve(81,55,100,33,118,13,128,13,135,13,144,23,148,27,
                    156,16,162,9,170,10,184,11,214,30,236,53)
                : Curve(81,55,99,32,116,6,128,6,135,6,144,15,151,24,
                    158,15,162,6,172,6,185,6,213,30,232,55))
                g.SetClip(fringe,CombineMode.Intersect);
            g.DrawImage(body,0,0,320,320);
            g.Restore(saved);
        }

        private static void Ear(Graphics g)
        {
            // Little uneven tufts along the outside, a soft pink fold inside.
            using(var fur=new GraphicsPath())
            {
                fur.AddBezier(69,58,65,52,62,45,60,36);
                fur.AddLine(60,36,58,39); fur.AddLine(58,39,58,26);
                fur.AddLine(58,26,55,29); fur.AddLine(55,29,56,15);
                fur.AddLine(56,15,53,17); fur.AddLine(53,17,55,4);
                fur.AddLine(55,4,53,6);
                fur.AddBezier(53,6,54,-2,54,-11,58,-15);
                fur.AddBezier(58,-15,62,-17,69,-12,75,-8);
                fur.AddLine(75,-8,74,-11); fur.AddLine(74,-11,86,-2);
                fur.AddLine(86,-2,85,-6); fur.AddLine(85,-6,95,5);
                fur.AddLine(95,5,95,1); fur.AddLine(95,1,105,14);
                fur.AddLine(105,14,106,10); fur.AddLine(106,10,113,24);
                fur.AddBezier(113,24,95,30,81,45,69,58);
                Stroke(g,fur,Color.White,8);
                Paint(g,fur,Violet,Plum,Ink,2.4f);
            }
            using(var inner=Curve(71,50, 65,35,60,10,62,-3, 63,-7,65,-7,70,-4,
                83,4,93,13,103,27, 90,33,80,42,71,50))
            {
                Paint(g,inner,Color.FromArgb(255,218,220),Color.FromArgb(210,131,155),Plum,2);
            }
            using(var crease=Curve(79,40, 75,30,69,15,68,7, 72,17,78,26,90,34))
            using(var pink=new SolidBrush(Color.FromArgb(162,255,220,221)))
                g.FillPath(pink,crease);
            using(var light=Curve(67,1, 69,4,73,6,75,9))
                Stroke(g,light,Color.FromArgb(160,255,247,247),2.8f);
        }

        private static void Cup(Graphics g)
        {
            var saved=g.Save();
            g.TranslateTransform(41,161);
            g.RotateTransform(-8);
            using(var hinge=Renderer.Pill(-5,-41,16,26,5))
            {
                Paint(g,hinge,Violet,Plum,Ink,2.6f);
                using(var p=new Pen(Rose,2)) g.DrawLine(p,-4,-34,9,-34);
            }
            using(var pad=Renderer.Pill(-10,-27,34,57,16))
                Paint(g,pad,Plum,Ink,Ink,2.7f);
            using(var cover=Renderer.Pill(-20,-25,35,50,17))
                Paint(g,cover,Violet,Plum,Ink,2.7f);
            using(var face=new GraphicsPath())
            {
                face.AddEllipse(-16,-19,25,38);
                Paint(g,face,Plum,Ink,Color.FromArgb(202,145,176),1.5f);
            }
            g.Restore(saved);
        }

        private static void Paw(Graphics g,bool lit)
        {
            var saved=g.Save();
            g.TranslateTransform(37.5f,161.5f);
            g.RotateTransform(-8);
            if(lit)
            {
                using(var glow=new SolidBrush(Color.FromArgb(172,241,107,154)))
                using(var rim=new Pen(Color.FromArgb(255,209,216),2))
                {
                    g.FillEllipse(glow,-12,-19,25,38);
                    g.DrawEllipse(rim,-12,-19,25,38);
                }
            }
            using(var fill=new SolidBrush(lit ? Color.White:Rose))
            {
                g.FillEllipse(fill,-9,-5,3.5f,5);
                g.FillEllipse(fill,-5.6f,-10,4.3f,6);
                g.FillEllipse(fill,1,-10,4.3f,6);
                g.FillEllipse(fill,5.5f,-5,3.5f,5);
                using(var paw=Curve(0,-2, -4,-2,-11,11,-4,9, -1,8,1,8,4,9, 11,11,4,-2,0,-2))
                    g.FillPath(fill,paw);
            }
            g.Restore(saved);
        }

        private static void Mic(Graphics g)
        {
            using(var boom=Curve(287,178, 283,202,257,213,222,209))
            {
                Stroke(g,boom,Ink,5.5f);
                Stroke(g,boom,Violet,1.6f);
            }
            var saved=g.Save();
            g.TranslateTransform(216,208);
            g.RotateTransform(9);
            using(var tip=Renderer.Pill(-11,-5.5f,22,11,5.5f))
            {
                Paint(g,tip,Violet,Plum,Ink,2.2f);
                using(var light=new SolidBrush(Rose)) g.FillEllipse(light,-7,-2,4,4);
            }
            g.Restore(saved);
        }

        public void Dispose()
        {
            if(housing!=null) housing.Dispose();
        }
    }
}
