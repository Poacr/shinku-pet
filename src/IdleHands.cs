using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace ShinkuPet
{
    // Small moving regions use the same 320px coordinates as the rest atlas.
    internal static class IdleHands
    {
        private const int Ink=0x451520, Fold=0x864256;
        private static Color C(int c) { return Color.FromArgb(c | (255<<24)); }
        private static GraphicsPath Path(float x,float y,params float[] c)
        {
            var p=new GraphicsPath();
            for(int i=0;i<c.Length;i+=6)
            {
                p.AddBezier(x,y,c[i],c[i+1],c[i+2],c[i+3],c[i+4],c[i+5]);
                x=c[i+4]; y=c[i+5];
            }
            return p;
        }

        private static Pen Edge(int color,float width)
        {
            return new Pen(C(color),width){StartCap=LineCap.Round,EndCap=LineCap.Round,LineJoin=LineJoin.Round};
        }

        private static void Paint(Graphics g,GraphicsPath path,int top,int bottom,float width=0,int edge=Ink)
        {
            using(path)
            using(var fill=new LinearGradientBrush(path.GetBounds(),C(top),C(bottom),86))
            {
                path.CloseFigure();
                g.FillPath(fill,path);
                if(width>0) using(var pen=Edge(edge,width)) g.DrawPath(pen,path);
            }
        }

        private static void Line(Graphics g,int color,float width,float x,float y,params float[] curve)
        {
            using(var path=Path(x,y,curve))
            using(var pen=Edge(color,width)) g.DrawPath(pen,path);
        }

        private static float Ease(float p,float from,float to)
        {
            float t=Math.Max(0,Math.Min(1,(p-from)/(to-from)));
            return t*t*(3-2*t);
        }

        // Oversample just the hand. The outlines have one width throughout the
        // swing, independent of how close the pencil is to a pixel boundary.
        internal static void Draw(Graphics g,string pose,float progress)
        {
            bool think=pose=="think";
            var box=think?new Rectangle(130,192,68,77):new Rectangle(56,150,110,156);
            const int scale=3;
            using(var layer=new Bitmap(box.Width*scale,box.Height*scale,PixelFormat.Format32bppPArgb))
            {
                using(var q=Graphics.FromImage(layer))
                {
                    q.SmoothingMode=SmoothingMode.AntiAlias;
                    q.PixelOffsetMode=PixelOffsetMode.HighQuality;
                    q.ScaleTransform(scale,scale);
                    q.TranslateTransform(-box.X,-box.Y);
                    if(think) Think(q,progress);
                    else Pencil(q,progress);
                }
                var save=g.Save();
                g.PixelOffsetMode=PixelOffsetMode.Half;
                g.InterpolationMode=InterpolationMode.HighQualityBilinear;
                g.DrawImage(layer,box,0,0,layer.Width,layer.Height,GraphicsUnit.Pixel);
                g.Restore(save);
            }
        }

        private static void Think(Graphics g,float p)
        {
            // Anchor the wrist against the existing cuff. Only the extended
            // finger flexes, keeping the folded fingers in front of the collar.
            float bend=1-Ease(p,0,.19f)+.48f*(Ease(p,.35f,.48f)-Ease(p,.48f,.64f));
            float x=-5.8f*bend, y=1.7f*bend;
            Paint(g,Path(154,222,158,211,163,203,179,204,184,205,185,217,183,221,
                172,224,161,224,154,222),0xfbe5db,0xfbe6dd);
            Line(g,Ink,2.85f,154,222,161,223,172,223,183,220);
            Paint(g,Path(157,225,166,223,175,223,179,222,177,228,176,233,167,236,
                163,233,159,231,157,225),0xfbf1f9,0xfbf7fb);
            // Index, curled middle, ring and little finger, then the palm.
            Paint(g,Path(145.8f,244.7f,
                146,238,150,229,155+x*.48f,223,
                159+x,218,169+x,208+y,174+x,210+y,
                181+x,213+y,176+x,218+y,168+x*.74f,225.6f,
                173,224.3f,177,226,178,229.6f,
                180,230.2f,181.7f,232.1f,181.6f,235.1f,
                185.3f,239.2f,182.8f,244.5f,178.5f,244.4f,
                176,251.9f,168,253,162,258.9f,
                158,253,151,248.5f,145.8f,244.7f),0xfff7f0,0xffded2,1.9f);
            Paint(g,Path(148,244.6f,152,247,158,251,166,251,173,250,175,247,177,244,
                175,251,167,252,162,257.3f,158,252,152,247,148,244.6f),0xffdace,0xeea497);
            Line(g,0xfff9f5,1.6f,155+x*.43f,227,158+x,221,166+x,213+y,171+x,212.8f+y);
            Line(g,0xca736b,1.4f,168+x*.74f,225.6f,166+x*.69f,226,163+x*.56f,227,161+x*.4f,228.1f);
            Line(g,Fold,1.55f,178,229.6f,175,228.3f,171,228.7f,167.3f,231);
            Line(g,0xa95353,1.5f,181.6f,235.1f,179.6f,233.4f,175.2f,233.8f,171.1f,236.3f);
            Line(g,0xc66c66,1.4f,178.5f,244.4f,180,241.4f,178.3f,239.3f,174.7f,240.2f);
            Line(g,0xf7b1a6,1.2f,151,246.6f,154,249,158,250.4f,161,250.3f);
        }

        private static void Pencil(Graphics g,float p)
        {
            // Reconstruct the occluded hair and coat once per drawing, so the
            // original nib and finger edges never show through a new angle.
            Paint(g,Path(76,169,90,175,96,195,109,203,115,218,122,222,131,228,
                127,239,102,252,92,240,89,223,75,201,76,169),0xe98f8c,0xd98284);
            Paint(g,Path(66,165,73,165,83,165,89,169,95,185,106,198,117,203,
                103,207,90,202,81,194,83,205,85,218,90,226,
                78,219,67,194,66,165),0xfcdf9a,0xffe7a2);
            Line(g,0x864225,1.45f,89,169,95,185,106,198,117,203,103,207,90,202,81,194);
            Line(g,0x974f30,1.35f,80,191,82,201,83,214,90,226);
            Line(g,Ink,2.75f,109,204,111,211,118,218,128,220);
            Paint(g,Path(89,243,89,231,108,219,124,222,131,226,136,239,137,248,
                134,262,120,270,103,272,99,258,91,248,89,243),0xdd8685,0xe88e88);
            Paint(g,Path(96,252,104,239,119,240,131,243,142,255,151,278,149,288,
                142,295,135,301,130,302,124,289,110,274,96,252),0xfffbff,0xeaddec);
            Paint(g,Path(107,270,118,251,133,251,143,267,149,283,139,294,131,299,
                128,294,113,275,107,270),0xb787aa,0xd8bed7);
            Line(g,0x774260,1.5f,131,299,134,291,145,287,144,279);
            float turn=-4.5f+7.8f*Ease(p,0,.18f)-5.6f*Ease(p,.18f,.35f)
                +4.3f*Ease(p,.35f,.47f)-2*Ease(p,.47f,.65f);
            var wrist=g.Save();
            g.TranslateTransform(111,278);
            g.RotateTransform(turn);
            g.TranslateTransform(-111,-278);
            // The shaft, lacquer highlights and ferrule all rotate as one
            // rigid object. Do not scale the nib or the outline.
            var pen=g.Save();
            g.TranslateTransform(81.5f,173);
            g.RotateTransform(-28); g.ScaleTransform(.74f,1);
            Paint(g,Path(0,0, -1,0,-9,24,-9,25, -9,53,-9,87,-9,119,
                -9,132,9,132,9,119, 9,87,9,48,9,25, 8,21,1,0,0,0),
                0xffdf41,0xffb50b,2.2f);
            Paint(g,Path(-8,24,-7,25,-5,24,-4,23, -4,46,-4,98,-4,116,
                 -6,117,-7,117,-8,118,-8,93,-8,55,-8,24),0xde8725,0xbc601a);
            Line(g,0xc66a1d,1.5f,4.3f,24,4,52,4,86,4,116);
            Line(g,0xffe774,1.45f,6.3f,25,6,60,6,75,6,116);
            Paint(g,Path(0,1,-3,10,-6,18,-8,25,-5,23,-3,24,-2,25,
                2,22,4,23,8,25,6,18,2,7,0,1),0xffebce,0xfff9ed);
            Paint(g,Path(0,0,-1,3,-2,6,-3.6f,10, -1,9,2,9,3.7f,10,
                2,5,1,2,0,0),0x30111b,0x581827,1.15f);
            Line(g,0x8f3e26,1.2f,-8,25,-5,23,-3,24,-2,25,2,22,4,23,8,25);
            Paint(g,Path(-8.7f,116,-4,114,3,114,8.7f,116,11,130,-10,132,-8.7f,116),
                0xffce91,0xc36f40,1.65f);
            Line(g,0xfff7f2,3,-1,116.5f,-1,119,-1,121,-1,123);
            g.Restore(pen);
            Paint(g,Path(111,284,103,272,95,261,95,245,94,232,109,221,121,223,
                127,224,130,228,129,233,135,235,136,240,135,245,
                141,249,141,256,136,260,125,264,121,275,111,284),
                0xfff9f3,0xffdfd4,1.95f);
            Paint(g,Path(101,264,109,272,120,270,128,263,123,270,116,278,111,282,
                108,277,104,270,101,264),0xffd4c7,0xf3a697);
            Line(g,Fold,1.65f,129,233,124,230.8f,117,232,111.7f,236);
            Line(g,Fold,1.55f,135,245,130,242,124,244,119,248);
            Line(g,0xc57368,1.4f,136,260,138,255,134,252,127,255.6f);
            Line(g,0xfff8f0,1.6f,99,242,99,238,103,233,107,231);
            g.Restore(wrist);
            // Foreground lip of the white cuff stays over the wrist.
            Paint(g,Path(91,250,99,261,104,272,111,284,115,290,116,294,118,298,
                107,296,101,282,91,250),0xfdf9fd,0xf4eaf5);
            Line(g,0x5e2841,1.65f,91,250,99,261,104,272,111,284);
            Line(g,0xd1b7d3,1.25f,111,285,114,290,116,295,117,298);
        }
    }
}
