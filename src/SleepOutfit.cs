using System.Drawing;
using System.Drawing.Drawing2D;

namespace ShinkuPet
{
    // Original sleeping pose, in the 320px coordinates below the tilted chin.
    internal static class SleepOutfit
    {
        private const int Ink=0x42131e, Fold=0x844450;
        private static Color C(int rgb) { return Color.FromArgb(rgb|unchecked((int)0xff000000)); }

        private static GraphicsPath Curve(float x,float y,params float[] knots)
        {
            var p=new GraphicsPath();
            for(int i=0;i<knots.Length;i+=6)
            {
                p.AddBezier(x,y,knots[i],knots[i+1],knots[i+2],knots[i+3],knots[i+4],knots[i+5]);
                x=knots[i+4]; y=knots[i+5];
            }
            return p;
        }

        private static void Stroke(Graphics g,GraphicsPath p,int color,float width)
        {
            using(p)
            using(var pen=new Pen(C(color),width){StartCap=LineCap.Round,EndCap=LineCap.Round,LineJoin=LineJoin.Round})
                g.DrawPath(pen,p);
        }

        private static void Paint(Graphics g,GraphicsPath p,int top,int bottom,float line=2.2f,int edge=Ink)
        {
            using(p)
            using(var brush=new LinearGradientBrush(p.GetBounds(),C(top),C(bottom),84))
            {
                p.CloseFigure();
                g.FillPath(brush,p);
                if(line>0) using(var pen=new Pen(C(edge),line){LineJoin=LineJoin.Round}) g.DrawPath(pen,p);
            }
        }

        // The slim bare arms expose hair that is hidden under the coat's sleeves.
        private static void Underlay(Graphics g)
        {
            var state=g.Save();
            g.CompositingMode=CompositingMode.SourceCopy;
            using(var outside=Curve(63,282,88,286,136,287,154,284,
                188,289,234,285,270,282,269,300,253,308,165,307,117,304,68,303,63,282))
                g.FillPath(Brushes.Transparent,outside);
            g.Restore(state);
            Stroke(g,Curve(58,282,77,280,82,285,103,285,124,286,142,283,152,284,
                168,285,182,285,198,284,224,284,240,286,269,280),0xffffff,11.3f);
            Paint(g,Curve(56,274,67,263,86,240,94,238,104,242,113,246,119,247,
                136,251,159,255,181,247,194,241,206,243,216,238,
                226,234,236,224,243,224,257,228,275,248,277,267,
                278,273,277,277,272,280,257,284,203,283,162,283,
                121,284,74,289,56,274),0xea908b,0xd97f81,0);
            Stroke(g,Curve(52,269,59,280,71,282,83,283, 107,285,138,283,151,283,
                185,283,227,285,257,282, 272,280,280,276,275,247),Ink,2.4f);
            Paint(g,Curve(52,274, 55,277,59,279,63,281, 59,281,56,281,52,280),0xffebac,0xffe69f,0);
            Stroke(g,Curve(42,279,48,281,59,282,69,281),Ink,2.25f);
            Paint(g,Curve(266,281,270,279,274,278,276,276,275,281,271,281,266,281),0xffedab,0xffe8ac,0);
            Stroke(g,Curve(266,281,274,281,281,280,287,276),Ink,2.3f);
            Stroke(g,Curve(210,240,225,232,235,226,243,212),0x693132,1.8f);
            Paint(g,Curve(76,248,81,250,87,254,92,255,86,252,84,250,83,245),0xfddd92,0xffedac,0);
            Stroke(g,Curve(74,247,79,250,86,254,92,255,88,252,82,249,81,246),0x743127,1.35f);
            Stroke(g,Curve(88,263,95,246,114,250,128,250,141,244,152,244,165,250),0xe08782,3.5f);
            Stroke(g,Curve(114,247,122,247,128,251,133,248,138,246,141,246,143,246),Ink,2);
        }

        private static void Summer(Graphics g)
        {
            Underlay(g);
            // A short strip of the ruffled neckline shows behind her cheek.
            Paint(g,Curve(118,268, 141,257,171,254,199,245,
                208,243,217,241,223,242, 229,249,233,263,230,277,
                206,284,127,286,118,268),0xfffffc,0xf0dce2);
            Paint(g,Curve(190,247, 193,242,197,240,201,244,
                203,239,208,238,211,241, 214,236,218,236,221,240,
                226,238,229,242,227,245, 217,252,201,255,190,254),0xfffdfd,0xebd5e1,1.65f);
            Stroke(g,Curve(198,249, 204,246,215,245,221,242),0xcdaabe,1.4f);
            // The far palm folds into the near elbow, leaving the wrist unbroken.
            Paint(g,Curve(113,246, 97,245,84,260,84,272,
                84,289,114,287,139,282, 151,285,168,283,175,269,
                180,255,167,244,156,244, 148,244,142,247,138,252,
                128,252,117,254,110,255, 117,249,118,247,113,246),0xfff8f3,0xffdfd5);
            Paint(g,Curve(85.5f,272, 90,286,121,281,137,278,
                142,280,156,282,163,278, 156,283,145,282,139,281,
                117,284,90,289,85.5f,272),0xffddd1,0xf6b3a2,0);
            Stroke(g,Curve(104,258, 107,256,110,255,114,254),Fold,1.45f);
            Stroke(g,Curve(133,263, 135,257,136,255,139,251),0xd88479,1.4f);
            Stroke(g,Curve(161,253, 165,253,168,255,169,257),0xd87f74,1.3f);

            // One continuous arc from the front shoulder through the elbow
            // to the heel of the hand. A small inner crease describes the bend.
            Paint(g,Curve(222,233, 231,228,241,233,248,241,
                255,249,262,262,260,271, 257,289,224,286,199,282,
                189,283,162,287,159,279, 156,271,166,256,178,251,
                187,247,196,250,201,255, 210,255,217,255,225,256,
                222,250,214,238,222,233),0xfff7f2,0xffe0d6);
            Paint(g,Curve(160,276, 168,284,192,279,201,277, 229,280,254,279,259,267,
                258,288,225,284,199,281, 177,284,160,286,160,276),0xffdfd1,0xf5b7a5,0);
            Paint(g,Curve(219,239, 224,243,228,250,230,256,
                228,256,227,256,226,255, 223,249,219,245,219,239),0xffddd0,0xf7b8a7,0);
            Stroke(g,Curve(224,256, 228,256,233,257,237,259),Fold,1.5f);
            Stroke(g,Curve(200,255, 202,257,204,259,205,262),0xe5988c,1.2f);
            Stroke(g,Curve(166,263, 170,263,173,264,175,266),0xde8d80,1.3f);
            Stroke(g,Curve(162,270, 166,269,169,270,171,272),0xde8d80,1.3f);
        }


        private static void Sleeves(Graphics g,Bitmap original,bool holiday)
        {
            // The shoulder sits behind the original sleeping hand and cheek.
            int light=holiday?0xe53545:0xfffdfa;
            int dark=holiday?0x8b0b24:0xf2e1e6;
            int shadow=holiday?0x891026:0xe4c5d0;
            int seam=holiday?0x710e22:0xb47e8d;
            Paint(g,Curve(78,261,76,254,84,244,94,239,101,243,107,245,116,247,
                132,249,145,253,150,263,128,276,84,273,78,261),light,dark);
            Paint(g,Curve(195,246,209,247,228,226,241,225,248,226,261,239,265,246,
                258,253,242,262,195,259),light,dark);
            Stroke(g,Curve(210,248,223,238,250,239,261,246),seam,1.4f);
            if(holiday)
            {
                Paint(g,Curve(198,244,198,240,204,239,206,240,
                    207,236,211,235,214,235,217,230,221,229,225,229,
                    227,225,232,224,234,225,239,221,244,223,245,227,
                    251,226,255,233,251,236,254,242,247,246,243,243,
                    240,247,234,247,231,245,226,251,220,249,219,249,
                    217,253,213,253,210,252,203,254,197,250,198,244),0xfff8f1,0xf7dfe6,1.95f);
                Stroke(g,Curve(223,236,224,238,226,239,228,239),0x8f4454,1.4f);
                Stroke(g,Curve(239,230,240,230,241,231,242,233),0x8f4454,1.55f);
                Stroke(g,Curve(245,237,246,238,248,238,248,238),0xac7781,1.1f);
            }
            else
            {
                // Shirt collar, red tie and the creases where the sleeves compress.
                Paint(g,Curve(183,248,190,244,196,244,202,241,
                    212,243,222,248,220,256,196,260,183,257,183,248),0xa70d30,0xec3b44,1.55f);
                Paint(g,Curve(202,241,207,238,211,237,214,235,221,237,224,243,227,245,
                    216,252,211,254,210,254,207,250,206,245,202,241),0xffffff,0xf2dce3,1.8f);
                Stroke(g,Curve(231,237,241,236,254,241,260,246),seam,1.3f);
            }

            Paint(g,Curve(70,271,72,261,91,251,111,248,
                121,247,131,247,143,250,153,263,148,280,136,288,
                126,292,106,288,96,288,82,288,70,282,70,271),light,dark);
            Paint(g,Curve(82,276,83,268,104,253,120,251,97,264,96,281,82,276),
                dark,shadow,0);
            Paint(g,Curve(78,282,98,289,119,283,130,268,
                133,274,126,287,112,287,102,286,90,288,78,282),light,dark,0);
            if(holiday)
            {
                Stroke(g,Curve(76,276,82,283,100,286,113,281),0xffce69,2.2f);
                Paint(g,Curve(115,256,112,253,118,247,122,248,
                    126,244,131,247,133,248,139,245,145,249,146,254,
                    149,263,154,276,146,280,146,286,141,287,137,287,
                    134,292,128,291,125,288,121,291,115,286,116,283,
                    112,281,111,276,114,273,109,269,110,264,113,263,
                    111,261,111,258,115,256),0xfffcf7,0xf4d3db,2);
                Stroke(g,Curve(117,266,118,269,119,269,120,270),0x662133,1.55f);
                Stroke(g,Curve(126,253,127,254,127,254,127,256),0x813448,1.45f);
                Stroke(g,Curve(121,282,122,283,124,283,125,283),0x9e6876,1.4f);
            }
            else
            {
                Paint(g,Curve(139,248,132,251,123,264,120,279,
                    123,285,134,289,141,287,149,285,157,280,162,260,
                    160,250,151,246,139,248),0xfff9f9,0xf0d1dc,1.65f,Fold);
                Stroke(g,Curve(121,276,118,272,117,266,117,263),0xd0a4ae,1.4f);
                Stroke(g,Curve(112,282,107,282,102,281,97,280),0xd7acb7,1.4f);
            }

            using(var hand=Curve(130,267,132,254,141,242,156,243,171,243,177,255,176,267,
                175,283,155,287,141,285,132,283,129,274,130,267))
            using(var texture=new TextureBrush(original,WrapMode.Clamp))
                g.FillPath(texture,hand);

            Paint(g,Curve(159,277,160,261,183,241,204,244,
                226,246,256,245,274,266,282,279,266,289,244,289,
                229,290,217,289,205,286,191,288,155,294,159,277),light,dark);
            Paint(g,Curve(220,249,231,250,257,257,262,275,
                256,280,252,263,220,249),dark,shadow,0);
            Paint(g,Curve(211,256,214,265,228,273,244,282,
                228,279,208,280,211,256),shadow,dark,0);
            if(holiday)
            {
                Stroke(g,Curve(217,280,233,286,264,285,270,274),0xffcc62,2.2f);
                Paint(g,Curve(157,277,156,274,158,269,161,268,
                    159,264,164,259,167,259,168,254,174,252,177,252,
                    177,248,183,246,187,246,191,242,196,242,202,245,
                    206,243,212,246,212,249,217,249,222,254,222,258,
                    229,260,232,266,229,270,236,273,232,281,228,282,
                    226,288,219,287,215,285,211,290,203,289,199,287,
                    196,291,187,291,184,289,179,291,174,289,172,288,
                    166,291,160,288,160,284,156,283,154,280,157,277),
                    0xfffcf7,0xf4d5df,2.25f);
                Paint(g,Curve(165,283,168,287,176,282,178,285,184,288,188,284,193,285,
                    199,280,204,287,212,282,215,281,219,285,224,279,223,285,216,283,214,284,
                    210,288,203,287,199,286,195,289,188,290,185,287,179,291,172,287,165,283),
                    0xf3d7de,0xe6c1ce,0);
                Stroke(g,Curve(169,271,170,274,171,275,173,276),0x692531,1.8f);
                Stroke(g,Curve(194,252,193,254,195,255,196,256),0x793043,1.6f);
                Stroke(g,Curve(212,271,215,271,216,273,217,274),0x652438,1.75f);
                Stroke(g,Curve(186,283,188,283,189,282,190,281),0x95616f,1.35f);
            }
            else
            {
                Paint(g,Curve(159,276,160,264,176,248,189,246,
                    202,245,222,266,229,279,213,285,182,289,166,287,
                    160,286,158,282,159,276),0xfffefd,0xf7e4e7,1.85f);
                Stroke(g,Curve(192,247,201,251,221,272,222,280),0xd3adb7,1.35f);
                Paint(g,Curve(208,271,209,268,214,269,214,272,
                    216,277,209,279,208,274,207,273,207,272,208,271),
                    0xfffefa,0xf1ccd2,1.45f,Fold);
                Stroke(g,Curve(210,272,211,273,211,273,212,274),0x965562,1.2f);
            }
        }

        internal static void Draw(Graphics g,Bitmap original,Bitmap uniform,int outfit)
        {
            var state=g.Save();
            g.SmoothingMode=SmoothingMode.AntiAlias;
            if(outfit==1) Summer(g);
            else if(outfit==2 || outfit==4) Sleeves(g,original,outfit==4);
            g.Restore(state);
        }
    }
}
