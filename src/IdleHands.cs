using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace ShinkuPet
{
    // Wrist joints, cuffs and the cup share the 320 px coordinates of the pose atlas.
    internal static class IdleHands
    {
        private const int Ink=0x481427, Sleeve=0xfefafe, Lilac=0xd7c1dc, Pink=0xd88082;
        private static Color Rgb(int rgb) { return Color.FromArgb(rgb | (255<<24)); }

        private static GraphicsPath Curve(float x,float y,params float[] c)
        {
            var path=new GraphicsPath();
            for(int i=0;i<c.Length;i+=6)
            {
                path.AddBezier(x,y,c[i],c[i+1],c[i+2],c[i+3],c[i+4],c[i+5]);
                x=c[i+4]; y=c[i+5];
            }
            return path;
        }

        private static void Fill(Graphics g,int color,GraphicsPath path)
        {
            using(path)
            using(var brush=new SolidBrush(Rgb(color))) g.FillPath(brush,path);
        }

        private static void Line(Graphics g,int color,float width,GraphicsPath path)
        {
            using(path)
            using(var pen=new Pen(Rgb(color),width){StartCap=LineCap.Round,EndCap=LineCap.Round})
                g.DrawPath(pen,path);
        }

        private static float Ease(float t)
        {
            t=Math.Max(0,Math.Min(1,t));
            return t*t*(3-2*t);
        }

        private static float Pulse(float t,float center,float duration)
        {
            return Ease(1-Math.Abs(t-center)/duration);
        }

        // Each 3.3 s hold only needs one second of arm movement.
        private static float CupLift(float p,bool lowering)
        {
            return Ease(1-(lowering?p:1-p)*3.3f);
        }

        internal static bool CupMoving(string pose,float p,bool lowering)
        {
            return pose=="sip" || CupLift(p,lowering)>0;
        }

        public static void Draw(Graphics g,Bitmap source,string pose,float progress,bool lowering)
        {
            var state=g.Save();
            g.SmoothingMode=SmoothingMode.AntiAlias;
            g.InterpolationMode=InterpolationMode.HighQualityBilinear;
            g.PixelOffsetMode=PixelOffsetMode.Half;
            using(var ink=new TextureBrush(source,WrapMode.Clamp))
            {
                if(pose=="think") Think(g,ink,progress);
                if(pose=="pencil") Pencil(g,ink,progress);
                if(pose=="tea" || pose=="sip")
                {
                    bool sip=pose=="sip";
                    float arm=sip?1:CupLift(progress,lowering);
                    float tip=sip?Pulse(progress,.49f,.34f):0;
                    float rise=arm*49+(sip?Ease(Math.Min(progress,1-progress)/.23f)*8:0)+3*tip;
                    Tea(g,source,ink,rise,tip);
                }
            }
            g.Restore(state);
        }

        private static void Think(Graphics g,Brush ink,float p)
        {
            float away=1-Ease(p/.21f)+.55f*Pulse(p,.53f,.16f)+Ease((p-.83f)/.17f);
            if(away<.01f) return;
            // The cheek, jaw and shirt underneath the lifted index finger.
            using(var cheek=new LinearGradientBrush(new Point(157,207),new Point(157,223),Rgb(0xffe4db),Rgb(0xfff0e9)))
                g.FillRectangle(cheek,158,207,23,16);
            Fill(g,0xfaf3fc,Curve(158,223, 173,221,181,217,185,244, 179,246,172,249,160,257));
            Line(g,Ink,2.7f,Curve(153,223, 166,223,177,222,185,220));
            Line(g,0xd92a46,2,Curve(171,228, 176,232,182,236,187,240));
            Fill(g,0xcd2446,Curve(169,247, 174,244,180,241,186,246, 184,250,175,255,171,255));
            Line(g,Ink,1.8f,Curve(170,250, 173,245,176,243,183,245));
            g.TranslateTransform(160,258);
            g.RotateTransform(-14*away);
            g.TranslateTransform(-160,-258);
            using(var hand=Curve(146,244, 146,237,151,229,156,223, 160,218,174,202,179,213,
                181,217,175,221,172,226, 185,227,186,247,180,249, 173,255,168,256,161,260,
                156,254,151,248,146,244))
                g.FillPath(ink,hand);
        }

        private static void Pencil(Graphics g,Brush ink,float p)
        {
            float swing=Pulse(p,.23f,.19f)+.72f*Pulse(p,.5f,.19f);
            if(swing<.01f) return;
            // Restore the lock of hair and sleeve under the pencil before pivoting the grasp.
            Fill(g,0xffefaa,Curve(67,170, 78,170,88,189,102,200, 110,207,113,225,103,234,
                84,228,73,211,67,170));
            Fill(g,Pink,Curve(76,200, 84,204,103,207,116,221, 128,226,135,232,136,246,
                115,257,97,249,91,244, 89,227,81,215,76,200));
            Fill(g,Pink,Curve(89,239, 95,218,101,218,108,238, 105,250,96,253,89,239));
            Fill(g,Pink,Curve(89,234, 99,228,111,251,109,273, 101,266,91,249,89,234));
            Fill(g,Sleeve,Curve(91,251, 101,249,110,268,110,282, 101,270,95,256,91,251));
            Fill(g,0xffeda5,Curve(73,186, 83,192,98,198,111,203, 106,208,81,206,73,186));
            Line(g,0x8f4932,1.1f,Curve(74,197, 77,206,82,222,86,226));
            Line(g,0x7c3e28,1.4f,Curve(73,186, 81,201,94,205,110,203));
            Fill(g,Lilac,Curve(113,272, 123,252,140,246,148,279, 151,293,136,297,131,290));
            Line(g,0x7e5879,1.6f,Curve(123,299, 129,292,135,285,130,266));
            g.TranslateTransform(111,285);
            g.RotateTransform(7*swing);
            g.TranslateTransform(-111,-285);
            using(var hand=Curve(67,171, 70,167,101,205,113,222, 120,221,127,226,128,234,
                131,236,134,241,134,245, 138,248,139,256,135,260, 143,273,156,284,142,291,
                133,295,126,280,121,274, 118,279,114,283,111,285, 99,267,82,247,94,234,
                88,224,68,191,67,171))
                g.FillPath(ink,hand);
        }

        private static void Tea(Graphics g,Bitmap source,Brush ink,float rise,float tip)
        {
            if(rise<=0) return;
            float lift=rise/60;
            float dy=-rise;
            // Only the two moving arm openings expose the hidden ribbon ends.
            using(var vest=new LinearGradientBrush(new Point(142,265),new Point(142,297),Rgb(0x4b48ad),Rgb(0x37257e)))
                g.FillRectangle(vest,133,265,64,32);
            Line(g,0xf4ebfb,2.5f,Curve(165,272, 165,286,165,294,165,300));
            for(int side=-1;side<=1;side+=2)
            {
                var restored=g.Save();
                g.TranslateTransform(165,0);g.ScaleTransform(side,1);
                Fill(g,0xaa1439,Curve(0,261, 8,263,15,266,21,268, 20,277,16,284,15,288,
                    8,286,7,285,3,281, 2,276,0,266,0,261));
                Fill(g,0xec3550,Curve(2,266, 8,270,15,275,20,274, 19,276,17,281,15,284,
                    8,280,6,276,2,266));
                Line(g,Ink,1.6f,Curve(3,281, 7,285,8,286,15,288, 16,284,20,277,21,268));
                Line(g,0x711433,1.4f,Curve(0,262, 6,266,12,271,21,270));
                // Draw the inner shadow of each sleeve, the wrist and its contact line.
                Fill(g,Lilac,Curve(19,273+dy, 47,265+dy,48,278,42,302, 23,303,19,293,19,273+dy));
                Fill(g,0xb18cb3,Curve(26,281+dy, 31,276+dy,44,274+dy,42,301,
                    38,293,34,288+dy,26,281+dy));
                Fill(g,0xffc5b5,Curve(22,283+dy, 36,281+dy,40,282+dy,43,296+dy*.51f,
                    37,297+dy*.45f,27,294+dy,22,283+dy));
                Line(g,Ink,2,Curve(21,286+dy, 25,292+dy,30,294+dy,43,297+dy*.51f));
                Line(g,Ink,2,Curve(20,288+dy, 23,292,21,301,27,305));
                Fill(g,Sleeve,Curve(43,302, 47,287+dy,44,271+dy,37,270+dy,
                    48,267+dy,63,278,66,299, 61,303,54,305,43,302));
                Line(g,0x653049,2,Curve(43,302, 48,287+dy,43,271+dy,37,270+dy,
                    48,267+dy,63,278,66,299));
                Line(g,0xd1b6d8,2,Curve(60,302, 59,293,54,281+dy,43,274+dy));
                // Follow the outer wrist edge as the cup tilts and exposes the cuff.
                float y=289+dy+2*lift-side*3*tip;
                float x=42+5*lift;
                Fill(g,0xffc6b9,Curve(40,y-4, x,y-8,x+2,y-5,x,y, x-2,y+4,42,y+5,42,y+12,
                    40,y+11,40,y+4,40,y-4));
                Line(g,Ink,1.9f,Curve(x,y-4, x,y+1,43,y+3,43,y+9));
                g.Restore(restored);
            }
            // Ease the seam where each sleeve opens as her wrists start lifting.
            if(rise<3)
            {
                var alpha=new ColorMatrix { Matrix33=1-Ease(rise/3) };
                using(var attr=new ImageAttributes())
                {
                    attr.SetColorMatrix(alpha);
                    g.DrawImage(source,new Rectangle(96,253,138,54),96,253,138,54,GraphicsUnit.Pixel,attr);
                }
            }
            g.TranslateTransform(165,282+dy);
            g.RotateTransform(-4*tip);
            g.ScaleTransform(1+.12f*lift,1+.15f*lift);
            g.TranslateTransform(-165,-282);
            using(var cup=Curve(122,296, 118,290,119,267,136,268, 138,268,141,269,143,270,
                151,262,177,261,186,270, 201,262,213,277,208,296, 191,292,187,293,185,286,
                182,286,181,287,175,290, 188,301,146,303,155,290, 151,290,146,285,144,286,
                141,292,125,296,122,296))
                g.FillPath(ink,cup);
            if(lift>.25f)
            {
                Line(g,Ink,1.8f,Curve(209,285, 209,291,208,293,203,295));
                Line(g,Ink,1.8f,Curve(121,285, 121,291,122,293,127,295));
            }
        }
    }
}
