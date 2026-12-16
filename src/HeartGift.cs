using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace ShinkuPet
{
    // All four poses share the original, tilted smile and both hands.
    // Dress the body behind the gift, in the daily sprite's coordinate space.
    internal static class HeartGift
    {
        private static readonly Color Ink=Color.FromArgb(66,15,29);
        private static readonly Color Cream=Color.FromArgb(255,251,250);

        private static GraphicsPath Curve(float x,float y,params float[] c)
        {
            var p=new GraphicsPath();
            for(int i=0;i<c.Length;i+=6)
            {
                p.AddBezier(x,y,c[i],c[i+1],c[i+2],c[i+3],c[i+4],c[i+5]);
                x=c[i+4]; y=c[i+5];
            }
            return p;
        }

        private static void Paint(Graphics g,GraphicsPath p,Color a,Color b,float line=2.3f)
        {
            using(p)
            using(var fill=new LinearGradientBrush(p.GetBounds(),a,b,88))
            using(var pen=new Pen(Ink,line){LineJoin=LineJoin.Round})
            {
                g.FillPath(fill,p);
                if(line>0) g.DrawPath(pen,p);
            }
        }

        // The hand silhouettes are part of this layer, including the fingertips.
        private static GraphicsPath Gift()
        {
            return Curve(87,278, 61,225,121,196,147,244, 164,235,187,245,190,266,
                204,269,211,292,195,300, 186,304,178,300,173,298,
                158,310,130,316,113,306, 101,311,81,304,87,278);
        }

        // On the sleeveless dress the outside of the palm continues into
        // the forearm. The front fold turns inward just below the elbow.
        private static void DressArms(Graphics g)
        {
            Color light=Color.FromArgb(255,240,233);
            Color skin=Color.FromArgb(255,222,210);
            Color rose=Color.FromArgb(249,182,166);
            // Far elbow peeking from behind the heart.
            Paint(g,Curve(56,289, 62,286,66,284,72,292,
                72,295,73,299,74,303, 64,302,58,297,56,289),
                Color.FromArgb(255,224,166),Color.FromArgb(255,228,172),0);
            using(var lockLine=new Pen(Ink,2.15f){StartCap=LineCap.Round,EndCap=LineCap.Round})
            {
                g.DrawBezier(lockLine,60,277,61,284,64,288,69,291);
                g.DrawBezier(lockLine,54,299,62,302,68,302,74,303);
            }
            Paint(g,Curve(90,260, 78,268,67,280,68,292,
                69,306,81,310,101,302, 101,290,96,274,90,260),
                light,skin,2.1f);
            Paint(g,Curve(70,293, 74,302,86,304,98,298, 89,304,73,309,70,293),
                skin,rose,0);

            // The hair curves behind the arm and returns to the outer
            // sticker edge. Cover the old sleeve's white point here.
            Paint(g,Curve(223,287, 227,288,245,279,258,290,
                252,303,233,310,220,305, 214,301,220,293,223,287),
                Color.FromArgb(227,134,132),Color.FromArgb(226,132,132),0);
            using(var hair=new Pen(Ink,2.2f){StartCap=LineCap.Round,EndCap=LineCap.Round})
                g.DrawBezier(hair,219,305,235,310,256,299,261,286);

            // Her left shoulder, inner elbow and wrist form one silhouette.
            Paint(g,Curve(199,211, 211,207,218,215,222,225,
                227,237,237,263,237,278, 237,294,226,300,208,297,
                201,296,197,295,192,297, 185,297,184,276,194,271,
                199,272,204,270,211,269, 211,257,203,242,203,231,
                203,223,196,219,199,211),light,skin,2.15f);
            Paint(g,Curve(204,224, 207,239,219,258,217,269,
                216,271,213,270,212,270, 211,253,201,234,205,224),skin,rose,0);
            // Last ruffle folds over the seam at the top of the armhole.
            Paint(g,Curve(192,213, 190,208,194,205,198,207,
                200,203,206,204,207,209, 203,210,201,211,200,217,
                197,216,195,214,192,216),Cream,Color.FromArgb(236,218,222),1.35f);
            using(var fold=new Pen(Color.FromArgb(168,126,141),1.1f))
                g.DrawBezier(fold,198,207,197,209,196,211,197,214);
            Paint(g,Curve(194,289, 212,296,230,296,235,279,
                234,297,221,299,195,294),skin,rose,0);
            using(var crease=new Pen(Color.FromArgb(142,67,63),1.45f){StartCap=LineCap.Round,EndCap=LineCap.Round})
                g.DrawBezier(crease,211,269,216,267,221,268,225,271);
        }

        private static void DressWrists(Graphics g)
        {
            // Keep the atlas fingers and knuckles against the heart. Cover
            // only the old cuff seams, which otherwise close off both palms.
            Color light=Color.FromArgb(255,237,230), skin=Color.FromArgb(255,221,209);
            Paint(g,Curve(187,268, 193,267,196,269,200,272,
                205,272,208,270,213,271, 214,280,211,288,209,294,
                202,293,198,293,194,296, 189,299,184,299,180,299,
                192,291,195,279,187,268),light,skin,0);
            Paint(g,Curve(76,283, 81,281,86,279,91,274, 98,276,98,291,97,301,
                91,300,84,304,78,301, 76,298,75,290,76,283),light,skin,0);
            Paint(g,Curve(79,300, 87,302,94,297,102,302, 101,305,96,304,92,303,
                88,302,81,304,79,300),skin,Color.FromArgb(248,184,167),0);
            using(var pen=new Pen(Ink,2.05f){StartCap=LineCap.Round,EndCap=LineCap.Round})
            {
                g.DrawBezier(pen,80,281,89,278,90,273,95,272);
                g.DrawBezier(pen,82,305,88,305,91,301,97,303);
                g.DrawBezier(pen,97,303,101,305,105,305,110,303);
                g.DrawBezier(pen,183,267,190,266,194,268,199,272);
                g.DrawBezier(pen,199,272,203,271,208,269,212,269);
                g.DrawBezier(pen,180,298.5f,193,303,194,293,205,295);
            }
        }

        private static void Clothes(Graphics g, Bitmap uniform,int id)
        {
            bool festive=id==Art.Christmas, dress=id==1;
            Color red=Color.FromArgb(191,26,53),wine=Color.FromArgb(109,9,38);
            Color shade=Color.FromArgb(224,202,216),skin=Color.FromArgb(255,231,220);
            Color inner=Color.FromArgb(219,128,132);
            // Inner hair behind the sleeves and the white sticker edge at the base.
            Paint(g,Curve(64,273, 75,244,99,237,111,225, 149,215,182,207,229,206,
                250,209,281,267,253,294, 246,302,230,304,199,304, 121,309,68,316,64,273),
                inner,Color.FromArgb(228,136,132),0);
            Paint(g,Curve(118,248, 134,222,137,213,165,211, 179,211,190,207,197,206,
                dress?212:224,212,dress?212:226,215,dress?216:236,249, 193,270,162,271,118,248),dress?Color.FromArgb(255,183,171):festive?red:shade,dress?skin:festive?wine:Cream);
            using(var rim=new Pen(Color.White,12){LineJoin=LineJoin.Round,StartCap=LineCap.Round,EndCap=LineCap.Round})
                g.DrawBezier(rim,67,300,91,314,219,315,dress?231:248,299);
            Paint(g,Curve(84,303, 108,263,143,250,152,220, 164,238,189,226,207,216,
                dress?208:221,239,dress?212:230,277,dress?226:245,299, 216,311,121,315,84,303),
                festive?red:Cream,festive?wine:shade);
            if(!festive)
            {
                Paint(g,Curve(111,272, 130,266,182,252,224,258, 224,261,225,264,225,266,
                    187,260,132,279,109,284, 109,281,110,276,111,272),red,wine,1.4f);
                if(dress)
                {
                    Paint(g,Curve(166,260, 174,249,187,249,181,266, 175,274,163,264,166,260),red,wine,1.5f);
                    Paint(g,Curve(166,260, 154,255,146,258,149,271, 154,276,165,264,166,260),red,wine,1.5f);
                }
            }
            if(festive) Cape(g,red,wine);
            else if(!dress)
            {
                Paint(g,Curve(133,218, 136,214,139,211,144,211,
                    149,211,151,212,157,212, 150,218,139,221,133,218),inner,inner,0);
                Stitch(g,Ink,1.95f,Curve(129,227,137,219,147,215,157,212));
                Paint(g,Curve(130,232, 137,218,148,215,162,213, 179,211,195,206,203,208,
                    219,210,231,230,236,250, 214,258,201,268,177,266, 148,263,132,247,130,232),
                    Color.FromArgb(254,247,248),Cream,0);
                Paint(g,Curve(175,227, 175,238,177,249,174,263, 181,265,191,264,195,263,
                    190,250,186,240,185,225, 182,225,178,225,175,227),red,wine,1.65f);
            }
            // Lay the actual ruffled neckline, tie or holly over the new shoulders.
            var saved=g.Save();
            g.TranslateTransform(179,209);
            g.RotateTransform(-8);
            g.TranslateTransform(-170,-230);
            using(var collar=festive ? Curve(100,240, 100,233,106,232,113,229, 146,235,198,230,216,222,
                230,216,242,256,226,262, 208,267,191,261,181,245, 172,243,163,245,159,251,
                148,269,100,266,98,240) :
                dress ? Curve(137,234, 137,231,152,229,170,230, 189,229,206,231,203,236,
                194,244,202,249,200,255, 183,248,172,240,140,254, 141,249,144,244,137,234) :
                Curve(145,238, 146,232,149,230,161,230, 175,231,190,226,195,236,
                194,242,191,251,183,252, 173,253,170,254,163,252, 150,254,145,244,145,238))
            {
                g.SetClip(collar);
                g.DrawImage(uniform,0,0,320,320);
            }
            g.Restore(saved);
            if(dress) { DressArms(g); return; }
            if(festive) WinterSleeves(g);
            else ShirtSleeves(g,shade);
        }

        private static void Stitch(Graphics g,Color color,float width,GraphicsPath line)
        {
            using(line)
            using(var pen=new Pen(color,width){StartCap=LineCap.Round,EndCap=LineCap.Round,LineJoin=LineJoin.Round})
                g.DrawPath(pen,line);
        }

        // Draw the sleeve in front of the back lock. The shoulder starts
        // under the stole, and the elbow turns in front of the blonde ends.
        private static void WinterArm(Graphics g,Color gold)
        {
            Color crimson=Color.FromArgb(202,26,52);
            Color shadow=Color.FromArgb(115,8,37);
            // Only the underside of the elbow borders the transparent desktop.
            Stitch(g,Color.White,11,Curve(207,308, 240,311,257,308,268,298));
            using(var sleeve=Curve(214,226,
                225,221,245,209,254,221,
                262,231,266,243,268,253,
                277,258,282,270,278,283,
                275,299,262,305,246,308,
                230,311,210,310,200,307,
                198,293,199,271,208,257,
                214,250,220,241,214,226))
            {
                using(var velvet=new LinearGradientBrush(new Point(240,222),new Point(240,310),crimson,shadow))
                    g.FillPath(velvet,sleeve);
                // The folded forearm lies over the upper arm. Keep the
                // velvet highlights and both gold threads inside its outline.
                var clipped=g.Save();
                g.SetClip(sleeve,CombineMode.Intersect);
                Paint(g,Curve(211,261, 220,246,244,233,268,253,
                    250,245,231,248,215,265),Color.FromArgb(137,10,36),shadow,0);
                Paint(g,Curve(206,264, 221,252,243,237,268,253,
                    277,258,284,270,279,285, 272,309,238,312,205,309,
                    213,296,216,279,206,264),
                    Color.FromArgb(200,22,51),Color.FromArgb(123,9,38),0);
                Paint(g,Curve(219,259, 234,248,252,243,265,255,
                    253,250,239,257,229,269, 225,263,223,262,219,259),
                    Color.FromArgb(236,53,70),Color.FromArgb(196,19,47),0);
                Paint(g,Curve(229,299, 250,297,272,283,278,270,
                    274,296,260,309,220,308),Color.FromArgb(149,10,39),shadow,0);
                Stitch(g,Color.FromArgb(101,9,30),1.85f,
                    Curve(211,259,224,249,246,238,268,253));
                Stitch(g,Color.FromArgb(146,12,39),1.55f,
                    Curve(232,259,243,255,254,257,261,264));
                Stitch(g,gold,3.25f,Curve(222,294,244,293,269,280,278,263));
                Stitch(g,gold,1.8f,Curve(236,291,249,286,257,274,250,270,
                    244,267,240,274,245,275));
                Stitch(g,Color.FromArgb(255,173,86),1.7f,
                    Curve(221,300,246,299,268,287,280,270));
                g.Restore(clipped);
                using(var outline=new Pen(Ink,2.4f){LineJoin=LineJoin.Round})
                    g.DrawPath(outline,sleeve);
            }
        }

        private static void Cape(Graphics g,Color red,Color wine)
        {
            Color gold=Color.FromArgb(255,212,112);
            // A single panel under the fur and clasp keeps the chest continuous.
            Paint(g,Curve(125,240, 136,224,172,215,215,212,
                230,213,248,241,255,269, 269,305,243,310,195,309,
                143,309,123,268,125,240),red,wine,0);
            WinterArm(g,gold);
            // Finish both ends of the stole under the atlas holly and ribbon.
            Paint(g,Curve(225,204, 232,202,238,197,244,194,
                248,194,251,197,251,200, 257,201,260,207,258,211,
                261,217,258,222,254,223, 254,227,249,230,244,229,
                241,234,233,233,228,231, 225,224,222,211,225,204),
                Cream,Color.FromArgb(238,205,216),2.05f);
            Stitch(g,Color.FromArgb(105,27,47),2.3f,Curve(248,207,249,208,250,209,250,211));
            Paint(g,Curve(112,220, 113,213,120,213,124,214,
                129,210,136,212,139,213, 141,223,138,232,131,231, 122,230,116,225,112,220),
                Cream,Color.FromArgb(238,205,216),1.9f);
            Paint(g,Curve(85,261, 74,268,61,281,62,296, 64,307,77,309,106,308,
                112,287,98,265,85,261),red,wine);
            Stitch(g,gold,2.6f,Curve(65,285,67,295,77,301,91,302));
            Stitch(g,gold,1.6f,Curve(69,292,65,282,73,278,73,284));
        }

        private static void WinterSleeves(Graphics g)
        {
            Color shade=Color.FromArgb(239,206,217);
            Color fleck=Color.FromArgb(116,40,54);
            // Mask the crop below the berries with the shadow of the ribbon.
            Stitch(g,Ink,2.0f,Curve(192,222, 199,229,206,236,220,236));
            Stitch(g,Color.FromArgb(135,55,16),1.35f,Curve(170,221,168,228,162,234,156,237));
            // Rebuild the tips below the tilted clasp, outside the atlas crop.
            Paint(g,Curve(155,238, 159,233,165,228,171,224,
                172,228,172,231,169,235, 165,238,162,239,155,238),
                Color.FromArgb(255,244,147),Color.FromArgb(238,149,36),1.45f);
            var star=new GraphicsPath();
            star.AddPolygon(new[]{new Point(230,216),new Point(234,223),new Point(243,226),
                new Point(237,231),new Point(236,240),new Point(228,235),
                new Point(219,237),new Point(221,228),new Point(216,221),new Point(225,222)});
            Paint(g,star,Color.FromArgb(255,242,140),Color.FromArgb(234,130,26),1.8f);
            Stitch(g,Color.FromArgb(255,255,205),1.65f,Curve(222,224,228,225,229,222,230,220));
            Paint(g,Curve(169,230, 167,215,192,212,194,228,
                195,245,170,247,169,230),
                Color.FromArgb(255,241,143),Color.FromArgb(234,141,33),1.9f);
            Stitch(g,Color.FromArgb(156,73,21),1.6f,Curve(170,229,177,231,188,230,193,227));
            Stitch(g,Color.FromArgb(255,254,218),2.6f,Curve(173,226,174,224,176,222,178,222));

            // Scallops sit behind the palm. The little tufts follow the wrist.
            Paint(g,Curve(182,270, 183,264,187,259,194,260,
                196,255,203,253,208,257, 213,256,220,259,220,264,
                226,265,229,270,228,274, 234,278,233,286,230,289,
                231,295,226,300,221,300, 217,306,212,306,208,305,
                200,309,195,307,192,304, 186,305,180,301,180,296,
                177,288,177,277,182,270),Cream,shade,1.95f);
            Stitch(g,Color.FromArgb(185,133,151),1.3f,Curve(200,271,207,275,209,289,204,294));
            Stitch(g,fleck,2.2f,Curve(217,270,219,271,220,272,220,274));
            Stitch(g,fleck,2.2f,Curve(210,297,212,296,213,295,214,294));
            Paint(g,Curve(82,274, 83,269,86,266,90,267,
                95,263,101,266,101,274, 105,281,119,299,113,304,
                110,310,104,311,100,308, 96,312,88,311,85,308,
                80,309,76,305,77,301, 73,298,73,291,76,287,
                73,282,77,275,82,274),Cream,shade,1.95f);
            Stitch(g,fleck,2.15f,Curve(80,290,80,291,81,292,82,293));
            Stitch(g,fleck,2.15f,Curve(87,302,88,303,89,303,90,303));
            Stitch(g,Ink,1.9f,Curve(82,257,83,266,86,272,89,276));
        }

        private static void ShirtSleeves(Graphics g,Color shade)
        {
            Color fold=Color.FromArgb(179,126,145);
            Paint(g,Curve(206,258, 208,244,204,224,219,218,
                233,224,245,255,248,273, 255,303,232,309,200,307,
                185,305,181,271,206,258),Cream,shade,2.05f);
            Stitch(g,fold,1.3f,Curve(207,258,219,255,231,255,239,262));
            Paint(g,Curve(211,262,224,254,233,265,242,274,
                231,269,222,267,213,267, 212,266,211,264,211,262),shade,Cream,0);
            Paint(g,Curve(184,267, 193,262,203,257,211,256,
                224,260,232,275,230,292, 225,298,211,305,197,305,
                187,305,181,300,181,292, 180,285,182,275,184,267),Cream,shade,1.9f);
            Paint(g,Curve(181,271, 187,264,196,262,202,268, 213,279,210,294,199,301,
                194,304,187,300,180,295, 176,285,178,277,181,271),shade,Color.FromArgb(192,151,166),1.4f);
            Stitch(g,fold,1.2f,Curve(206,263,215,266,223,282,220,289));
            Paint(g,Curve(86,263, 71,270,61,292,66,300,
                71,309,94,311,109,308, 112,294,95,263,86,263),Cream,shade,2.1f);
            Paint(g,Curve(85,268, 75,276,73,292,78,301,
                84,306,102,312,111,307, 117,297,101,264,85,268),Cream,shade,1.8f);
            Paint(g,Curve(91,272, 84,276,82,291,88,300,
                95,307,106,308,111,305, 110,290,100,269,91,272),shade,Color.FromArgb(192,151,166),1.3f);
            foreach(Point p in new[]{new Point(224,289),new Point(81,296)})
            {
                using(var btn=new SolidBrush(Color.FromArgb(143,40,64)))
                    g.FillEllipse(btn,p.X-2,p.Y-2,4,4);
            }
        }

        internal static Bitmap Create(Bitmap original,Bitmap uniform,int outfit)
        {
            int pad=outfit==2?CasualFrames.Padding:0;
            var result=new Bitmap(320+pad,320+pad,PixelFormat.Format32bppArgb);
            using(var g=Graphics.FromImage(result))
            {
                g.SmoothingMode=SmoothingMode.AntiAlias;
                g.TranslateTransform(pad/2,pad);
                g.DrawImage(original,0,0,320,320);
                Clothes(g,uniform,outfit);
                using(var mask=Gift())
                {
                    var state=g.Save();
                    g.SetClip(mask);
                    g.CompositingMode=CompositingMode.SourceCopy;
                    g.DrawImage(original,0,0,320,320);
                    g.Restore(state);
                }
                if(outfit==1) DressWrists(g);
                if(outfit==2) CasualFrames.Accessories(g,uniform,"love");
            }
            return result;
        }
    }
}
