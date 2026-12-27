using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace ShinkuPet
{
    internal static class CasualPoint
    {
        private const int Ink=0x430f20, White=0xfffdfc, Shade=0xe6d1d8;
        private static Color ColorOf(int value) { return Color.FromArgb(value>>16,value>>8&255,value&255); }

        private static void Fill(Graphics g,GraphicsPath path,int top,int bottom,float border=0)
        {
            using(path)
            using(var brush=new LinearGradientBrush(path.GetBounds(),ColorOf(top),ColorOf(bottom),85))
            {
                path.CloseFigure();
                g.FillPath(brush,path);
                if(border>0) using(var line=new Pen(ColorOf(Ink),border){LineJoin=LineJoin.Round})
                    g.DrawPath(line,path);
            }
        }

        private static void Shirt(Graphics g,Bitmap uniform,bool wink)
        {
            Fill(g,wink?
                PointArt.Curve(112,256,130,248,135,241,147,239, 167,240,184,236,202,227,
                    219,225,229,233,242,258, 252,283,242,291,221,300,
                    197,304,142,304,109,292, 106,283,103,268,112,256):
                PointArt.Curve(107,232,127,230,150,239,188,231, 208,223,232,229,246,253,
                    260,271,245,292,224,297, 194,306,146,299,114,294,
                    96,279,94,244,107,232),White,Shade,2.1f);
            int x=wink?182:185,y=wink?236:232;
            var state=g.Save();
            g.TranslateTransform(x,y);
            Fill(g,PointArt.Curve(-16,58,-11,42,-9,24,-7,17, -4,14,1,14,5,17,
                7,31,9,46,12,58, 1,62,-10,60,-16,58),0xcf2748,0x981331,1.8f);
            using(var collar=PointArt.Curve(-26,6,-23,0,-18,-2,-10,-1, -6,0,6,-2,14,-4,
                19,-5,24,-1,24,4, 24,12,14,22,7,21,
                6,28,-9,28,-8,20, -17,20,-26,10,-26,6))
            {
                g.SetClip(collar);
                g.DrawImage(uniform,-169,-230,320,320);
            }
            g.Restore(state);
            Fill(g,PointArt.Curve(x-7,y+17,x-5,y+13,x+5,y+13,x+7,y+17,
                x+7,y+25,x-7,y+25,x-7,y+17),0xdd2f51,0x981331,1.5f);
            int dy=wink?3:0;
            state=g.Save();
            g.TranslateTransform(0,dy);
            Fill(g,PointArt.Curve(104,292,131,279,202,278,245,268, 248,275,255,282,259,290,
                242,304,148,306,104,292),0xc62246,0x921131,2.15f);
            using(var pleat=new Pen(ColorOf(0x74112b),1.45f))
                for(int i=-2;i<=3;i++)g.DrawLine(pleat,183+i*16,288,182+i*19,i==3?295:299);
            Fill(g,PointArt.Curve(114,280,145,285,213,282,246,274, 247,277,250,282,250,286,
                193,296,145,296,114,290, 113,288,113,283,114,280),0xbe2444,0x981632,1.6f);
            g.Restore(state);
        }

        private static void Sleeves(Graphics g,bool wink)
        {
            // One sleeve curves out from the shoulder into the raised cuff.
            // Keep the same hand positions in both cels.
            Fill(g,wink?
                PointArt.Curve(202,228,210,227,223,212,230,195, 240,167,265,172,275,196,
                    284,222,288,265,255,279, 230,286,192,254,202,228):
                PointArt.Curve(147,236,126,235,111,227,96,212, 83,197,56,209,52,239,
                    43,269,58,305,80,299, 100,291,143,290,150,259,
                    151,250,148,243,147,236),White,Shade,2.4f);
            Fill(g,wink?
                PointArt.Curve(218,246,235,252,241,263,251,263, 264,264,269,249,275,236,
                    275,267,263,282,249,276, 242,273,226,262,218,246):
                PointArt.Curve(58,258,67,274,76,286,88,285, 111,282,116,265,136,266,
                    123,283,109,286,88,294, 70,301,60,284,58,258),0xf6eced,0xd6bcc9);
            Fill(g,wink?
                PointArt.Curve(148,247,139,242,125,246,112,251, 91,257,77,288,88,297,
                    104,309,149,306,156,289, 161,276,162,252,148,247):
                PointArt.Curve(217,244,223,231,250,235,263,262, 270,276,276,290,262,296,
                    237,306,207,300,204,277, 203,262,207,249,217,244),White,Shade,2.35f);
            Fill(g,wink?
                PointArt.Curve(229,224,218,234,239,255,252,260,239,246,232,235,229,224):
                PointArt.Curve(102,234,117,243,124,261,111,281,111,262,114,253,102,234),0xd9bec9,0xf8edef);
            Fill(g,wink?
                PointArt.Curve(233,231,237,236,242,239,254,241,242,242,237,239,233,231):
                PointArt.Curve(120,249,125,253,132,256,137,261,127,260,122,256,120,249),0xe6cfd9,0xd3afbf);
            Cuff(g,wink?256:77,wink?197:226,wink?38:-45,27);
            Cuff(g,wink?137:232,wink?274:267,wink?20:-19,23);
        }

        private static void Cuff(Graphics g,int x,int y,int angle,int r)
        {
            var saved=g.Save();
            g.TranslateTransform(x,y);g.RotateTransform(angle);
            Fill(g,PointArt.Curve(-r,0,-r,-21,r,-21,r,0, r,14,r-7,24,0,24,
                -r+7,24,-r,14,-r,0),White,0xecdde2,1.7f);
            using(var seam=new Pen(ColorOf(0xbc879b),1.15f))
                g.DrawBezier(seam,-r+2,8,-r+8,26,r-8,26,r-2,8);
            using(var button=new SolidBrush(ColorOf(0xb02a4b)))g.FillEllipse(button,r-10,8,3.5f,3.5f);
            g.Restore(saved);
        }

        internal static Bitmap Create(Bitmap original,Bitmap uniform,string pose)
        {
            int pad=CasualFrames.Padding;
            var result=new Bitmap(320+pad,320+pad,PixelFormat.Format32bppArgb);
            bool wink=pose=="cheer";
            using(var g=Graphics.FromImage(result))
            {
                g.TranslateTransform(pad/2,pad);
                g.DrawImage(original,0,0,320,320);
                g.SmoothingMode=SmoothingMode.AntiAlias;
                Shirt(g,uniform,wink);
                Sleeves(g,wink);
                PointArt.Hands(g,original,!wink);
                CasualFrames.Accessories(g,uniform,pose);
            }
            return result;
        }
    }
}
