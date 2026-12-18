using System.Drawing;
using System.Drawing.Drawing2D;

namespace ShinkuPet
{
    internal static class TeaOutfit
    {
        private const int Ink=0x401021;

        private static Color C(int rgb) { return Color.FromArgb(rgb | (255<<24)); }

        private static GraphicsPath Curve(float x,float y,params float[] points)
        {
            var p=new GraphicsPath();
            for(int i=0;i<points.Length;i+=6)
            {
                p.AddBezier(x,y,points[i],points[i+1],points[i+2],points[i+3],points[i+4],points[i+5]);
                x=points[i+4]; y=points[i+5];
            }
            return p;
        }

        private static void Paint(Graphics g,int top,int bottom,float width,GraphicsPath p)
        {
            using(p)
            using(var fill=new LinearGradientBrush(p.GetBounds(),C(top),C(bottom),88))
            {
                p.CloseFigure();
                g.FillPath(fill,p);
                if(width>0)
                    using(var pen=new Pen(C(Ink),width){LineJoin=LineJoin.Round}) g.DrawPath(pen,p);
            }
        }

        private static void Line(Graphics g,int color,float width,GraphicsPath p)
        {
            using(p)
            using(var pen=new Pen(C(color),width){StartCap=LineCap.Round,EndCap=LineCap.Round})
                g.DrawPath(pen,p);
        }

        // The tea sticker's original white sleeves extend well beyond the
        // new elbows. Restore the hair beneath them, keeping the outer edge.
        private static void Hair(Graphics g)
        {
            Paint(g,0xd9787e,0xe88986,0,Curve(75,291,
                79,266,90,242,110,233, 127,225,140,232,162,230,
                177,229,196,222,212,225, 239,230,252,260,253,291,
                256,306,209,307,166,307, 122,307,71,307,75,291));
            for(int dir=-1;dir<=1;dir+=2)
            {
                var s=g.Save();
                g.TranslateTransform(165,0); g.ScaleTransform(dir,1);
                Paint(g,0xdf7f82,0xed9a86,0,Curve(70,244,
                    75,250,85,264,87,274, 86,285,82,290,87,297,
                    87,304,53,305,30,305, 56,292,70,276,70,244));
                Paint(g,0xffe59e,0xffe2a0,0,Curve(89,266,
                    85,285,78,299,66,303, 79,303,89,302,88,296,
                    85,289,89,277,89,266));
                Line(g,0xc46967,1.25f,Curve(71,228,69,274,61,293,34,302));
                Line(g,0x703039,1.6f,Curve(89,264,86,282,79,299,66,303));
                if(dir==-1)
                    Line(g,Ink,1.5f,Curve(89,264,89,277,88,291,86,297));
                Line(g,Ink,2.3f,Curve(88,299,85,306,64,307,43,306));
                g.Restore(s);
            }
        }

        private static void Uniform(Graphics g,Bitmap uniform,int outfit)
        {
            // Copy the actual neckline of the outfit behind the chin.
            var s=g.Save();
            using(var trim=outfit==4
                ? Curve(69,233, 73,228,77,225,84,222, 92,225,98,225,106,222,
                        134,236,185,233,224,214, 232,221,241,229,251,242,
                        255,264,257,282,260,296, 256,305,251,310,249,320, 193,320,110,320,73,320,
                        60,307,68,256,69,233)
                : outfit==1
                ? Curve(131,239, 131,234,132,231,143,230,
                        158,231,184,229,194,229, 198,231,200,233,199,238,
                        196,243,195,248,192,251, 183,254,180,248,165,248,
                        150,248,143,255,136,251, 135,248,133,241,131,239)
                : Curve(137,239, 138,233,142,231,146,231,
                        160,232,184,229,192,230, 196,238,190,251,179,252,
                        174,253,172,253,165,254, 158,254,155,252,151,252,
                        144,251,139,246,137,239))
            {
                g.SetClip(trim,CombineMode.Intersect);
                g.DrawImage(uniform,-6,0,320,320);
            }
            g.Restore(s);
        }

        private static void Dress(Graphics g)
        {
            Paint(g,0xfffdfc,0xf5eaf0,1.7f,Curve(136,248,150,246,181,246,194,248,
                197,270,205,284,215,301, 195,312,134,312,115,301,
                125,284,133,268,136,248));
            for(int side=-1;side<=1;side+=2)
            {
                var s=g.Save();
                g.TranslateTransform(165,0);g.ScaleTransform(side,1);
                Paint(g,0xe6cedf,0xefe0ea,0,Curve(13,279,17,283,25,294,26,306,
                    21,297,16,288,13,279));
                Paint(g,0xc62249,0xa81538,1.45f,Curve(0,278,6,281,10,291,12,307,
                    10,308,6,308,4,308, 5,296,4,288,0,278));
                Paint(g,0xf7b1a7,0xffede4,0,Curve(29,237,
                    42,236,55,268,59,280, 67,301,46,302,34,296,
                    25,292,20,284,29,275, 27,276,32,252,29,237));
                // The inner arm ends at the elbow crease; the forearm
                // continues without a cuff line separating it from the palm.
                Paint(g,0xfffbf5,0xffe1d6,0,Curve(33,238,
                    43,240,54,268,59,281, 65,300,44,299,31,294,
                    29,290,22,280,29,274, 37,273,35,250,33,238));
                Line(g,Ink,2.1f,Curve(32,237,
                    44,239,56,269,60,281, 68,305,42,303,27,295));
                Line(g,Ink,1.9f,Curve(29,249,32,257,30,266,30,271));
                Line(g,0xb45e5d,1.45f,Curve(30,271,36,271,46,276,49,279));
                g.Restore(s);
            }
        }

        private static void Casual(Graphics g)
        {
            Paint(g,0xd32b47,0x8f1533,2,Curve(105,297,118,281,134,278,164,278,
                196,278,215,285,225,298, 201,312,129,312,105,297));
            Paint(g,0xfffcfb,0xf1e2ee,1.9f,Curve(136,239,
                152,242,174,242,193,239, 199,248,203,268,203,285,
                185,290,144,290,126,285, 125,271,129,251,136,239));
            Paint(g,0xd22647,0xa00934,1.9f,Curve(160,249,
                161,264,157,278,153,286, 156,288,173,288,177,286,
                173,277,170,263,170,249, 166,247,163,247,160,249));
            for(int side=-1;side<=1;side+=2)
            {
                var s=g.Save();
                g.TranslateTransform(165,0);g.ScaleTransform(side,1);
                Paint(g,0xfffbfb,0xe9d1de,2.1f,Curve(27,238,
                    41,233,58,263,64,278, 72,298,53,306,37,305,
                    26,304,19,285,31,270, 32,256,29,249,27,238));
                Line(g,0xcfadbd,1.5f,Curve(32,268,40,266,54,269,59,275));
                Paint(g,0xfff8fb,0xebd9e3,1.8f,Curve(35,268,
                    50,266,68,274,62,293, 60,305,46,309,32,304,
                    20,300,23,271,35,268));
                Paint(g,0xfffdfa,0xf3e4eb,1.65f,Curve(35,269,
                    45,268,54,278,49,288, 44,299,34,301,26,295,
                    20,290,23,275,35,269));
                g.Restore(s);
            }
        }

        private static void Winter(Graphics g)
        {
            Paint(g,0xb91537,0x72081e,2,Curve(138,262,149,256,158,251,181,252,
                201,259,209,291,194,307, 181,311,145,311,131,307, 124,298,128,266,138,262));
            Paint(g,0xfeac71,0xffe59e,0,Curve(77,218,
                82,223,99,230,108,234, 99,227,89,218,84,205, 82,213,78,215,77,218));
            Line(g,Ink,1.65f,Curve(74,215,80,222,98,231,108,234, 99,227,89,218,84,205));
            Line(g,0x914344,1.4f,Curve(106,222,109,223,113,225,116,226));
            Line(g,Ink,1.6f,Curve(226,206,224,217,216,225,212,230));
            Line(g,Ink,1.25f,Curve(258,258,258,267,258,276,256,281));
            Line(g,Ink,1.4f,Curve(69,295,72,281,82,269,90,257));
            Paint(g,0xffef90,0xe88c24,1.8f,Curve(153,252,153,237,177,237,177,252,
                177,267,153,267,153,252));
            Line(g,0x8f470e,1.6f,Curve(154,250,160,252,170,252,176,250));
            Line(g,0xfffbd8,2.7f,Curve(158,247,159,245,161,244,164,244));
            for(int side=-1;side<=1;side+=2)
            {
                var s=g.Save();
                g.TranslateTransform(165,0);g.ScaleTransform(side,1);
                Paint(g,0xfffcfc,0xf1d3dc,2,Curve(31,260,
                    48,257,55,271,55,282, 60,292,49,307,37,307,
                    23,311,13,297,15,287, 15,273,19,262,31,260));
                Line(g,0x672030,2.5f,Curve(47,275,46,277,46,279,45,280));
                Line(g,0x672030,2.1f,Curve(46,292,45,294,43,295,41,296));
                g.Restore(s);
            }
        }

        private static void Hands(Graphics g,Bitmap original,bool bare)
        {
            // Keep the original fingers on the cup, excluding the sleeves.
            using(var hands=Curve(143,268, 148,261,182,261,187,268,
                203,265,214,283,207,301, 205,301,186,298,182,287,
                181,289,177,291,175,292, 182,299,148,299,155,292,
                152,291,149,288,148,287, 145,295,131,299,123,301,
                117,288,119,268,132,268, 137,267,139,267,143,268))
            using(var ink=new TextureBrush(original,WrapMode.Clamp))
                g.FillPath(ink,hands);
            Wrists(g,bare);
        }

        internal static void Wrists(Graphics g,bool bare)
        {
            if(!bare)
            {
                for(int side=-1;side<=1;side+=2)
                {
                    var s=g.Save();
                    g.TranslateTransform(165,0); g.ScaleTransform(side,1);
                    Paint(g,0xf4e3ea,0xebd4e0,0,Curve(26,297,
                        34,298,41,298,45,294, 46,296,45,301,42,303,
                        36,304,31,301,26,297));
                    Line(g,Ink,1.7f,Curve(20,291,28,300,43,301,43,292));
                    g.Restore(s);
                }
                return;
            }
            for(int side=-1;side<=1;side+=2)
            {
                var s=g.Save();
                g.TranslateTransform(165,0); g.ScaleTransform(side,1);
                Paint(g,0xffefe7,0xffded2,0,Curve(34,271,
                    39,271,45,276,50,281, 53,287,49,297,41,299,
                    36,299,31,297,25,294, 34,292,39,275,34,271));
                Line(g,0xf2998c,1.1f,Curve(23,291,28,295,33,297,41,297));
                Line(g,Ink,1.65f,Curve(21,291,28,297,42,303,52,299));
                Line(g,0x9d5650,1.45f,Curve(35,271,38,271,46,275,49,279));
                g.Restore(s);
            }
        }

        internal static void DrawBody(Graphics g,Bitmap uniform,int outfit)
        {
            Hair(g);
            if(outfit==1) Dress(g);
            if(outfit==2) Casual(g);
            Uniform(g,uniform,outfit);
            if(outfit==4) Winter(g);
        }

        internal static void Draw(Graphics g,Bitmap original,Bitmap uniform,int outfit)
        {
            var state=g.Save();
            g.SmoothingMode=SmoothingMode.AntiAlias;
            DrawBody(g,uniform,outfit);
            Hands(g,original,outfit==1);
            g.Restore(state);
        }
    }
}
