using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace ShinkuPet
{
    // The original atlas is a 320 px square. Keep the three outfits' own
    // shoulders, necklines and wrists behind each small held prop.
    internal static class OutfitMoves
    {
        private const int Ink=0x401021;
        private static Color C(int color) { return Color.FromArgb(color | (255<<24)); }

        private static GraphicsPath Path(float x,float y,params float[] points)
        {
            var p=new GraphicsPath();
            for(int i=0;i<points.Length;i+=6)
            {
                p.AddBezier(x,y,points[i],points[i+1],points[i+2],points[i+3],points[i+4],points[i+5]);
                x=points[i+4]; y=points[i+5];
            }
            return p;
        }

        private static void Paint(Graphics g,GraphicsPath path,int top,int bottom,float width=0,int edge=Ink)
        {
            using(path)
            using(var fill=new LinearGradientBrush(path.GetBounds(),C(top),C(bottom),88))
            {
                path.CloseFigure();
                g.FillPath(fill,path);
                if(width>0) using(var pen=new Pen(C(edge),width){LineJoin=LineJoin.Round})
                    g.DrawPath(pen,path);
            }
        }

        private static void Line(Graphics g,int color,float width,float x,float y,params float[] points)
        {
            using(var path=Path(x,y,points))
            using(var pen=new Pen(C(color),width){StartCap=LineCap.Round,EndCap=LineCap.Round})
                g.DrawPath(pen,path);
        }

        // Replace the lower edge of the atlas cuffs under the new torso.
        private static void Backing(Graphics g,Bitmap uniform,int id)
        {
            g.FillRectangle(Brushes.White,76,305,178,6);
            g.FillRectangle(Brushes.White,91,310,148,2);
            TeaOutfit.DrawBody(g,uniform,id);
        }

        internal static Bitmap Flower(Bitmap tea,Bitmap uniform)
        {
            var result=new Bitmap(320,320,PixelFormat.Format32bppArgb);
            using(var g=Graphics.FromImage(result))
            {
                g.DrawImage(tea,0,3,320,320);
                g.SmoothingMode=SmoothingMode.AntiAlias;
                Backing(g,uniform,1);

                // Lower her chin toward the flower without moving either wrist.
                var chin=g.Save();
                using(var edge=Path(110,194,135,192,192,184,220,203,
                    214,225,198,233,163,234,125,238,102,236,110,194))
                {
                    g.SetClip(edge);
                    g.DrawImage(tea,0,3,320,320);
                }
                g.Restore(chin);
                // Violet blossom with two olive-green leaves curving around
                // the stem. The petals lean toward the tilted face.
                Line(g,0x594438,6,155,238,168,253,160,278,168,301);
                Line(g,0x8fae63,3.3f,155,238,168,253,160,278,168,301);
                Paint(g,Path(163,276,149,275,141,270,137,253,153,254,161,261,163,276),
                    0xd1dc83,0x538259,1.6f,0x543435);
                Line(g,0x568055,1.3f,144,260,152,265,157,270,163,276);
                Paint(g,Path(164,270,166,252,177,247,194,246,188,262,182,268,164,270),
                    0xdfe594,0x5c935b,1.6f,0x543435);
                Line(g,0x568055,1.3f,164,270,171,262,179,257,186,252);
                for(int i=0;i<6;i++)
                {
                    var state=g.Save();
                    g.TranslateTransform(157,240);
                    g.RotateTransform(60*i-12);
                    Paint(g,Path(0,4,-4,-1,-16,-15,-9,-21, -5,-25,-2,-23,0,-21,
                        3,-25,9,-23,10,-19,13,-12,5,-1,0,4),0xfffaf9,0xc590cf,1.6f,0x652841);
                    Line(g,0xf3cadc,1.7f,-4,-16,-4,-12,-1,-8,0,-3);
                    g.Restore(state);
                }
                Paint(g,Path(150,240,150,230,164,231,164,240,164,249,150,250,150,240),
                    0xffeb81,0xf18c37,1.7f,0x762a33);
                Line(g,0xfff8dd,2.8f,154,238,155,237,156,236,157,236);
                for(int side=-1;side<=1;side+=2)
                {
                    var state=g.Save();
                    g.TranslateTransform(165,0);
                    g.ScaleTransform(side,1);
                    Paint(g,Path(46,278,40,276,36,272,29,269,20,264,6,264,4,269,
                        1,270,0,274,1,277, -1,279,-1,282,1,284,
                        0,288,3,290,6,291,9,296,24,298,38,298,42,296,45,289,46,278),
                        0xfffbf5,0xffdfd2);
                    Paint(g,Path(7,292,20,294,29,298,46,295,39,301,17,298,7,292),
                        0xffddca,0xf6ac9c);
                    Line(g,Ink,2.05f,32,271,19,264,7,264,4,269,
                        1,270,0,274,1,277, -1,279,-1,282,1,284,
                        0,288,3,290,6,291,9,296,26,300,42,299);
                    Line(g,0xb5645f,1.35f,4,269,7,268,13,268,13,270);
                    Line(g,0xb5645f,1.35f,1,277,5,274,10,275,13,276);
                    Line(g,0xb5645f,1.35f,1,284,6,281,10,282,14,284);
                    Line(g,0xb5645f,1.35f,6,291,9,289,14,289,17,291);
                    g.Restore(state);
                }
            }
            return result;
        }

        internal static Bitmap Cocoa(Bitmap tea)
        {
            var result=(Bitmap)tea.Clone();
            using(var g=Graphics.FromImage(result))
            {
                g.SmoothingMode=SmoothingMode.AntiAlias;
                // Ceramic cup follows the inside contour of both palms.
                Paint(g,Path(139,260,143,255,187,255,191,260,
                    191,263,191,266,190,268,181,268,178,283,184,289,
                    184,298,182,301,165,301,148,301,146,298,146,289,
                    152,283,149,268,140,268,139,266,139,263,139,260),
                    0xf75a54,0x931438,1.9f);
                Line(g,0xffc368,2.3f,149,294,157,297,175,297,181,294);
                Paint(g,Path(138,260,138,252,192,252,192,260,192,269,138,269,138,260),
                    0xfffefb,0xffdfbd,1.6f);
                Paint(g,Path(142,261,142,255,188,255,188,261,188,266,142,266,142,261),
                    0x593022,0xb95f3d);
                for(int i=0;i<3;i++)
                {
                    var s=g.Save();
                    g.TranslateTransform(i==0?165:i==1?156:173,i==0?252:257);
                    g.RotateTransform(i==0?12:i==1?-11:18);
                    Paint(g,Path(-6,-4,-6,-7,6,-7,6,-4,7,0,7,4,5,5,
                        3,6,-4,6,-6,5,-7,2,-7,-2,-6,-4),0xfffafa,0xffdfcf,1.25f,0x813834);
                    g.Restore(s);
                }
                for(int i=0;i<6;i++)
                {
                    var s=g.Save();
                    g.TranslateTransform(165,281);
                    g.RotateTransform(i*60);
                    Line(g,0xfff7df,1.9f,0,0,0,-2,0,-5,0,-9);
                    Line(g,0xfff7df,1.55f,-2.5f,-7,-2,-6,0,-5,0,-5,0,-5,2,-6,2.5f,-7);
                    g.Restore(s);
                }
            }
            return result;
        }

    }
}
