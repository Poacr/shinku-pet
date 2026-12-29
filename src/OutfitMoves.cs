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

        internal static Bitmap Letter(Bitmap mail,Bitmap uniform,int id)
        {
            int pad=id==2?CasualFrames.Padding:0;
            var result=new Bitmap(320+pad,320+pad,PixelFormat.Format32bppArgb);
            using(var g=Graphics.FromImage(result))
            {
                g.TranslateTransform(pad/2,pad);
                g.SmoothingMode=SmoothingMode.AntiAlias;
                g.DrawImage(mail,0,0,320,320);
                var body=g.Save();
                g.TranslateTransform(7,0);
                Backing(g,uniform,id);
                // The envelope, seal and both sets of knuckles form a single
                // layer. Seat both palms directly inside the new cuffs.
                var s=g.Save();
                g.TranslateTransform(165,281);
                g.ScaleTransform(.925f,.94f);
                g.TranslateTransform(-176,-291);
                using(var hands=Path(148,280,
                    148,278,148,275,148,273, 157,273,197,273,207,273, 207,275,207,279,207,281,
                    221,276,228,289,228,302, 228,310,213,311,203,306,
                    195,307,159,307,150,306, 139,310,123,310,123,302, 123,288,134,276,148,280))
                using(var brush=new TextureBrush(mail,WrapMode.Clamp))
                {
                    g.InterpolationMode=InterpolationMode.HighQualityBicubic;
                    g.FillPath(brush,hands);
                }
                Line(g,Ink,1.65f,149,273,167,273,187,273,206,273);
                g.Restore(s);
                if(id==1) TeaOutfit.Wrists(g,true);

                g.Restore(body);
                if(id==2) CasualFrames.Beret(g,uniform,"mail");
            }
            return result;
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

        internal static Bitmap Adjust(Bitmap idle,Bitmap left)
        {
            var result=new Bitmap(320,320,PixelFormat.Format32bppArgb);
            PaintAdjustment(result,idle,left,1);
            return result;
        }

        internal static void RedrawAdjustment(Bitmap target,Art art,float progress)
        {
            PaintAdjustment(target,art.Get(2,"idle"),art.AdjustmentBase,progress);
        }

        private static void PaintAdjustment(Bitmap target,Bitmap idle,Bitmap left,float progress)
        {
            using(var g=Graphics.FromImage(target))
            {
                g.Clear(Color.Transparent);
                g.DrawImage(idle,0,0,320,320);
                g.SmoothingMode=SmoothingMode.AntiAlias;
                // Keep the whole idle head, including both lenses, the chin
                // and the locks beside the cheek. Only borrow the shirt and
                // resting hand. The other fingertip is painted in front.
                var s=g.Save();
                using(var shirt=Path(85,239, 94,236,109,235,130,225,
                    156,233,176,232,200,225, 215,230,215,238,234,241,
                    238,257,238,267,242,277, 245,291,237,304,234,320,
                    179,320,139,320,110,320, 108,307,106,299,99,293,
                    79,278,73,258,85,239))
                {
                    g.SetClip(shirt);
                    g.CompositingMode=CompositingMode.SourceCopy;
                    g.DrawImage(left,0,0,320,320);
                }
                g.Restore(s);
                // An angled sleeve, with a separate narrow cuff and folded button.
                Paint(g,Path(147,237,137,231,131,235,125,236,
                    123,226,117,220,113,218,108,223,95,225,91,230,62,245,75,281,92,289,
                    115,300,138,288,145,266,147,257,148,247,147,237),
                    0xfffefa,0xf3dce6,2.15f);
                Paint(g,Path(91,241,75,252,80,280,100,284,
                    115,288,132,276,132,273,126,286,105,295,91,285,77,275,75,255,91,241),
                    0xf1dce4,0xe3bfd2);
                Line(g,0xc299af,1.5f,127,249,130,255,132,263,137,266);
                // Ease the cuff and finger into contact, then relax the
                // pressure. The rounded elbow stays anchored to the shirt.
                float phase=Math.Min(1,Math.Max(0,progress/.16f));
                bool press=phase<.72f;
                float time=press ? phase/.72f : (phase-.72f)/.28f;
                float ease=time*time*(3-2*time);
                float lift=press ? 4.5f-5.3f*ease : -.8f*(1-ease);
                g.TranslateTransform(-.55f*lift,lift);
                Paint(g,Path(84,224,93,218,112,218,119,222,125,236,124,248,116,255,
                    103,262,87,257,83,251,79,244,80,237,84,224),
                    0xfffcfc,0xedd9e5,2.05f);
                Line(g,0xb3778a,1.25f,115,234,115,239,115,245,116,248);
                Paint(g,Path(108,245,108,241,113,241,113,245,113,249,108,249,108,245),
                    0xffffff,0xffdbcc,1.2f,0x965869);
                // The extended fingertip touches the left end of the red wire.
                Paint(g,Path(84,231,82,213,87,203,102,186,110,176,118,184,112,192,
                    110,195,106,199,105,202,114,201,120,205,117,211,
                    121,213,119,220,116,221,117,224,115,228,112,229,
                    110,236,103,237,96,236,90,235,87,234,84,231),
                    0xfffaf4,0xffd8cb,2.15f);
                Paint(g,Path(85,229,99,234,109,230,114,226,108,236,97,238,85,229),
                    0xffddce,0xf5ab9a);
                Line(g,0xe98a7a,1.3f,105,202,101,202,99,203,97,204);
                Line(g,0xc6736a,1.45f,117,211,111,209,105,209,102,210);
                Line(g,0xc6736a,1.45f,116,221,113,218,108,218,104,218);
                Line(g,0xc6736a,1.3f,112,229,110,227,106,227,104,227);
            }
        }
    }
}
