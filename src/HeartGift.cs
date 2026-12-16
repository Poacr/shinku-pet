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
                224,212,226,215,236,249, 193,270,162,271,118,248),dress?Color.FromArgb(255,183,171):festive?red:shade,dress?skin:festive?wine:Cream);
            using(var rim=new Pen(Color.White,12){LineJoin=LineJoin.Round,StartCap=LineCap.Round,EndCap=LineCap.Round})
                g.DrawBezier(rim,67,300,91,314,219,315,248,299);
            Paint(g,Curve(84,303, 108,263,143,250,152,220, 164,238,189,226,207,216,
                221,239,230,277,245,299, 216,311,121,315,84,303),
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
                else
                    Paint(g,Curve(175,230, 177,241,177,251,175,266, 185,265,191,264,195,263,
                        187,249,185,241,185,227, 182,227,178,228,175,230),red,wine,1.5f);
            }
            // Lay the actual ruffled neckline, tie or holly over the new shoulders.
            var saved=g.Save();
            g.TranslateTransform(179,209);
            g.RotateTransform(-8);
            g.TranslateTransform(-170,-230);
            using(var collar=festive ? Curve(86,246, 83,230,105,230,115,224, 141,236,198,233,216,224,
                252,218,260,256,232,260, 206,272,171,235,150,255, 116,266,100,264,86,246) :
                dress ? Curve(137,234, 137,231,152,229,170,230, 189,229,206,231,203,236,
                194,244,202,249,200,255, 183,248,172,240,140,254, 141,249,144,244,137,234) :
                Curve(136,244, 143,230,148,230,161,230, 177,231,185,224,201,239,
                209,259,187,251,180,251, 174,254,170,254,165,251, 145,254,135,259,136,244))
            {
                g.SetClip(collar);
                g.DrawImage(uniform,0,0,320,320);
            }
            g.Restore(saved);
            if(festive)
            {
                Paint(g,Curve(143,241, 170,245,203,240,225,244, 224,254,217,275,213,283, 194,258,164,271,143,241),red,wine,0);
                Paint(g,Curve(205,246, 212,241,232,238,236,244, 249,256,255,275,256,290,
                    258,308,215,312,181,308, 167,302,182,263,205,242),red,wine);
                using(var gold=new Pen(Color.FromArgb(255,205,106),3))
                    g.DrawBezier(gold,208,288,232,286,249,277,250,267);
                // The fur cuffs are part of the winter outfit, in front of the cape.
                using(var path=Curve(181,283, 180,262,194,258,206,261, 219,262,229,274,227,287, 226,304,195,312,184,302, 182,297,180,288,181,283))
                {
                    var s=g.Save();
                    g.SetClip(path);
                    g.DrawImage(uniform,new Rectangle(175,254,60,58),171,257,60,58,GraphicsUnit.Pixel);
                    g.Restore(s);
                    using(var cuff=new Pen(Ink,2.2f)) g.DrawPath(cuff,path);
                }
            }
            else
            {
                Paint(g,Curve(201,266, 211,253,200,223,220,218, 231,215,242,249,247,270,
                    254,299,230,308,195,303, 185,297,184,276,201,266),
                    dress?skin:Cream,dress?Color.FromArgb(254,193,172):shade);
                Paint(g,Curve(195,270, 216,252,231,257,239,270, 231,263,220,266,202,282,
                    197,282,195,276,195,270),dress?Color.FromArgb(250,186,172):shade,dress?skin:Cream,0);
                if(!dress)
                    Paint(g,Curve(181,269, 189,255,207,253,215,263, 230,280,216,306,198,305,
                        180,303,175,286,181,269),Cream,shade,1.6f);
            }
            Paint(g,Curve(65,295, 71,281,77,267,90,264, 101,263,116,293,112,307,
                103,312,58,311,65,295),dress?skin:Cream,dress?Color.FromArgb(255,187,170):shade);
        }

        private static void Accessories(Graphics g,Bitmap uniform)
        {
            var state=g.Save();
            g.TranslateTransform(142,15);
            g.RotateTransform(-10);
            g.TranslateTransform(-160,-40);
            using(var hat=Curve(58,64, 39,11,173,-31,209,0, 247,23,275,58,246,69,
                230,80,187,37,164,45, 158,46,154,52,152,55, 137,32,101,67,58,64))
            {
                g.SetClip(hat);
                g.DrawImage(uniform,0,0,320,320);
            }
            g.Restore(state);
            state=g.Save();
            // Keep the rims clear of the raised lashes and the open smile.
            g.TranslateTransform(173.5f,149);
            g.RotateTransform(-17.5f);
            using(var pen=new Pen(Ink,2.3f){StartCap=LineCap.Round,EndCap=LineCap.Round})
            using(var lens=Curve(14,0, 14,-15,26,-21,44,-21, 62,-21,75,-15,75,-2,
                75,12,64,19,45,19, 24,19,14,13,14,0))
            {
                lens.CloseFigure();
                g.DrawBezier(pen,-14,4,-9,1,9,1,14,4);
                for(int side=-1;side<=1;side+=2)
                {
                    var eye=g.Save();
                    g.ScaleTransform(side,1);
                    g.DrawPath(pen,lens);
                    g.DrawLine(pen,75,-4,80,-8);
                    g.Restore(eye);
                }
            }
            g.Restore(state);
        }

        // A short upward offering. Keep the face and elbows fixed while
        // lifting the original heart and the two hands as one piece.
        internal static void Lift(Graphics g,Bitmap source,int outfit,float p)
        {
            float lift=(float)Math.Sin(Math.PI*Math.Min(1,p*2.2f));
            if(lift<.01f) return;
            int pad=source.Width-320;
            var state=g.Save();
            g.TranslateTransform(pad/2,pad);
            g.SmoothingMode=SmoothingMode.AntiAlias;
            using(var gift=Gift())
            using(var brush=new TextureBrush(source,WrapMode.Clamp))
            {
                // Expose the cuffs below each wrist as the gift moves up.
                Color fabric=outfit==1 ? Color.FromArgb(255,207,191) : Color.FromArgb(229,205,221);
                Paint(g,Curve(88,285, 86,303,95,308,115,306, 124,305,124,288,116,281,
                    110,274,89,275,88,285),Cream,fabric,0);
                Paint(g,Curve(166,281, 168,300,190,307,200,299, 208,294,205,277,200,275,
                    193,265,169,267,166,281),Cream,fabric,0);
                Color cloth=outfit==1 ? Cream : Color.FromArgb(173,27,51);
                Paint(g,Curve(113,303, 132,314,148,305,183,307, 177,292,149,287,122,294,
                    115,295,112,298,113,303),fabric,cloth,0);
                brush.TranslateTransform(-pad/2,-pad);
                g.TranslateTransform(0,-6f*lift);
                g.FillPath(brush,gift);
            }
            g.Restore(state);
        }

        // Once the hands close, only the heart leaves them. Do not carry
        // the old fingers along on top of the new sleeves.
        internal static void Release(Graphics g,float f)
        {
            if(f>=1) return;
            var state=g.Save();
            g.TranslateTransform(135-18*f,266-44*f);
            g.RotateTransform(14*f);
            g.ScaleTransform(1-f,1-f);
            g.TranslateTransform(-135,-266);
            using(var heart=Curve(147,245, 127,196,55,228,91,284, 104,309,137,316,169,299,
                213,268,178,230,147,245))
            using(var fill=new LinearGradientBrush(new Point(137,220),new Point(137,304),
                Color.FromArgb(254,98,109),Color.FromArgb(236,59,80)))
            using(var rim=new Pen(Ink,2.8f){LineJoin=LineJoin.Round})
            {
                g.FillPath(fill,heart);
                using(var shadow=new SolidBrush(Color.FromArgb(193,38,62)))
                using(var shade=Curve(83,265, 113,308,164,292,189,260, 186,306,107,337,83,265))
                {
                    g.SetClip(heart);
                    g.FillPath(shadow,shade);
                    g.ResetClip();
                }
                g.DrawPath(rim,heart);
                using(var glint=new SolidBrush(Color.FromArgb(255,192,191)))
                {
                    g.TranslateTransform(109,236);
                    g.RotateTransform(-30);
                    g.FillEllipse(glint,-11,-7,22,14);
                    g.FillEllipse(glint,-16,6,8,8);
                }
            }
            g.Restore(state);
        }

        internal static Bitmap Create(Bitmap original,Bitmap uniform,int outfit)
        {
            int pad=outfit==2?36:0;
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
                if(outfit==2) Accessories(g,uniform);
            }
            return result;
        }
    }
}
