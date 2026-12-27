using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace ShinkuPet
{
    // The raised hand and the head come from the pointing cel. Work with the
    // pointing arm on the left for both poses so the original dress, ribbon
    // and other arm are one continuous layer, mirrored for the wink.
    internal static class DressPoint
    {
        private const int Ink=0x420f1d;

        private static Color Tone(int c) { return Color.FromArgb(c>>16,c>>8&255,c&255); }

        private static void Stroke(Graphics g,GraphicsPath p,int color,float width)
        {
            using(p)
            using(var pen=new Pen(Tone(color),width){StartCap=LineCap.Round,EndCap=LineCap.Round,LineJoin=LineJoin.Round})
                g.DrawPath(pen,p);
        }

        private static void Fill(Graphics g,GraphicsPath p,int a,int b,float line=0)
        {
            using(p)
            using(var brush=new LinearGradientBrush(p.GetBounds(),Tone(a),Tone(b),88))
            {
                p.CloseFigure();
                g.FillPath(brush,p);
                if(line>0)
                    using(var pen=new Pen(Tone(Ink),line){LineJoin=LineJoin.Round})
                        g.DrawPath(pen,p);
            }
        }

        private static void Hair(Graphics g,bool wink)
        {
            // Continue the locks exposed when the broad coat sleeves disappear.
            using(var erase=new SolidBrush(Color.Transparent))
            {
                g.CompositingMode=CompositingMode.SourceCopy;
                g.FillRectangle(erase,wink?98:50,289,wink?177:222,31);
                g.CompositingMode=CompositingMode.SourceOver;
            }
            Stroke(g,wink?
                PointArt.Curve(96,287,105,304,120,304,149,301,185,309,267,310,289,291):
                PointArt.Curve(54,286,66,309,104,297,131,305,180,307,242,308,274,292),0xffffff,12);
            Fill(g,wink?
                PointArt.Curve(100,173,112,168,115,173,124,187,134,203,148,218,167,228,
                    180,234,205,238,222,236,256,252,280,260,280,294,
                    245,306,145,310,103,294, 81,273,75,211,100,173):
                PointArt.Curve(64,205,98,194,106,224,136,232, 170,237,185,235,202,225,
                    226,224,264,244,271,293, 245,307,99,307,54,295, 42,276,51,253,64,205),
                0xd57c7f,0xe68b86);
            if(wink)
            {
                Fill(g,PointArt.Curve(100,167,124,156,118,191,114,195, 110,193,106,183,100,167),
                    0xffdfaa,0xffe9bb);
                Stroke(g,PointArt.Curve(122,170,120,178,118,188,114,195),Ink,1.9f);
                Fill(g,PointArt.Curve(97,198, 93,236,91,269,122,300, 101,302,87,290,90,258,
                    78,238,83,213,90,192),0xffe2ac,0xffe8b1);
                Stroke(g,PointArt.Curve(97,198, 93,236,91,269,122,300, 101,302,87,290,90,258),Ink,2.3f);
                Fill(g,PointArt.Curve(285,237,285,268,271,290,246,301,265,304,283,299,295,286),
                    0xffe7b6,0xffe2a7);
                Stroke(g,PointArt.Curve(285,237,285,268,271,290,246,301,265,304,283,299,295,286),Ink,2.2f);
                Stroke(g,PointArt.Curve(247,301,239,304,233,302,219,301),Ink,2.2f);
            }
            else
            {
                Fill(g,PointArt.Curve(59,222, 79,226,75,268,105,298, 70,310,36,292,54,254),
                    0xffe2ac,0xffe8b1);
                Stroke(g,PointArt.Curve(58,231, 53,262,37,288,70,298, 87,303,95,301,105,298),Ink,2.2f);
                Stroke(g,PointArt.Curve(77,234, 75,251,75,287,105,298),Ink,2.0f);
                Fill(g,PointArt.Curve(255,222,266,253,274,282,249,301,
                    266,302,287,294,290,271,281,257,266,235,257,227),
                    0xffe7b4,0xffe0a0);
                Fill(g,PointArt.Curve(251,230,261,247,268,267,258,281, 245,267,240,258,251,230),
                    0xe18983,0xe58b86);
                Stroke(g,PointArt.Curve(255,222,266,253,274,282,249,301,
                    266,302,287,294,290,271),Ink,2.15f);
                Stroke(g,PointArt.Curve(249,301,243,303,230,302,224,302),Ink,2.15f);
            }
            Stroke(g,PointArt.Curve(wink?122:105,wink?300:298,131,304,162,306,196,305),Ink,2.1f);
            Fill(g,PointArt.Curve(166,231,183,230,187,229,198,226,191,238,185,245,181,245),
                0xf7ad9f,0xffe3d9);
        }

        private static void Arm(Graphics g,bool wink)
        {
            // One contour from wrist through elbow to the sleeveless armhole.
            Fill(g,wink?
                PointArt.Curve(105,178, 116,187,122,210,125,229, 129,240,140,235,153,245,
                    155,253,155,262,153,268, 137,268,116,263,108,254,
                    98,243,96,214,96,195, 96,188,99,182,105,178):
                PointArt.Curve(76,205, 93,213,106,235,113,240, 125,246,140,231,154,240,
                    159,245,156,257,157,264, 131,269,111,273,96,263,
                    86,256,76,242,68,230, 68,222,71,214,76,205),
                0xfff4ee,0xffded2,2.25f);
            Fill(g,wink?
                PointArt.Curve(97,197,102,241,108,258,149,263,137,269,112,259,107,251,
                    101,241,96,207,97,197):
                PointArt.Curve(71,230,87,251,98,265,115,265, 132,265,142,261,151,261,
                    143,267,111,271,98,263, 87,257,80,243,71,230),
                0xffe0d4,0xf9b6a6);
            Stroke(g,wink?PointArt.Curve(125,229,128,233,127,238,124,243):
                PointArt.Curve(113,240,116,244,117,247,116,251),0xce7875,1.2f);
        }

        private static void Dress(Graphics g,Bitmap uniform,bool wink)
        {
            var state=g.Save();
            g.TranslateTransform(wink?8:11,wink?237:234);
            g.ScaleTransform(1,wink?.91f:.95f);
            g.TranslateTransform(0,-230);
            Stroke(g,PointArt.Curve(115,304,134,312,192,313,229,305),0xffffff,12);
            using(var mask=PointArt.Curve(139,238,137,231,148,231,152,231,
                160,229,181,228,188,230, 197,230,203,231,204,237,
                221,246,230,260,241,274, 250,288,241,306,230,303,
                210,314,133,313,113,305, 116,297,129,282,139,274,
                139,266,139,257,141,249,140,246,145,244,139,238))
            {
                g.SetClip(mask);
                g.DrawImage(uniform,0,0,320,320);
            }
            g.ResetClip();
            Stroke(g,PointArt.Curve(143,248,139,252,140,266,139,274),Ink,1.8f);
            Fill(g,PointArt.Curve(103,298,110,298,115,299,118,299,113,302,108,302,103,301),
                0xe58a85,0xe68b86);
            Stroke(g,PointArt.Curve(103,301,108,302,114,302,116,301),Ink,1.85f);
            Stroke(g,PointArt.Curve(139,274,128,283,120,293,114,304,
                140,312,193,313,229,305),Ink,1.65f);
            g.Restore(state);
        }

        public static Bitmap Create(Bitmap original,Bitmap uniform,string pose)
        {
            bool wink=pose=="cheer";
            var result=new Bitmap(320,320,PixelFormat.Format32bppArgb);
            using(var g=Graphics.FromImage(result))
            {
                g.SmoothingMode=SmoothingMode.AntiAlias;
                g.DrawImage(original,0,0,320,320);
                var state=g.Save();
                if(wink){g.TranslateTransform(362,0);g.ScaleTransform(-1,1);}
                Hair(g,wink);
                Arm(g,wink);
                Dress(g,uniform,wink);
                g.Restore(state);
                using(var chin=wink?
                    PointArt.Curve(105,203,109,250,191,248,217,214,251,186,250,150,181,150,
                        111,150,105,187,105,203):
                    PointArt.Curve(105,209,130,246,192,239,218,213,221,201,204,175,161,175,
                        140,175,105,192,105,209))
                {
                    g.SetClip(chin);
                    g.DrawImage(original,0,0,320,320);
                }
                g.ResetClip();
                if(wink)
                {
                    Fill(g,PointArt.Curve(169,237,176,235,194,229,198,225,192,235,184,239,169,237),
                        0xf7ad9f,0xffe3d9);
                    Stroke(g,PointArt.Curve(197,225,194,230,191,236,189,237),0x8b4246,1.35f);
                }
                Stroke(g,wink?PointArt.Curve(111,221,126,249,204,241,232,195):
                    PointArt.Curve(112,217,133,245,203,235,226,202),Ink,1.9f);
                // Preserve the original fingertip and knuckles over the wrist.
                using(var hand=wink?
                    PointArt.Curve(255,174,269,157,288,139,299,144,306,154,300,187,290,194,
                        267,211,249,194,255,174):
                    PointArt.Curve(24,172,46,172,75,191,81,203, 86,230,64,239,37,231,
                        27,216,27,189,24,172))
                {
                    g.SetClip(hand);
                    g.DrawImage(original,0,0,320,320);
                }
                g.ResetClip();
                if(wink)
                {
                    Stroke(g,PointArt.Curve(245,192,249,185,251,182,255,178),Ink,1.65f);
                    Stroke(g,PointArt.Curve(255,178,252,186,259,196,267,199),Ink,1.45f);
                }
                else
                    Stroke(g,PointArt.Curve(80,207,84,222,71,234,56,232),Ink,1.4f);
            }
            return result;
        }
    }
}
