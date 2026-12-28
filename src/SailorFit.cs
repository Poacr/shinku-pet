using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace ShinkuPet
{
    // All measurements use the unpadded 320px characters. A single ribbon
    // follows the knot on each neckline. Hands and props stay in front.
    internal static class SailorFit
    {
        private const int Ink=0x401125;
        private static Color C(int rgb) {return Color.FromArgb(255,Color.FromArgb(rgb));}
        private static GraphicsPath Path(float x,float y,params float[] curves)
        {
            var p=new GraphicsPath();
            for(int i=0;i<curves.Length;i+=6)
            {
                p.AddBezier(x,y,curves[i],curves[i+1],curves[i+2],curves[i+3],curves[i+4],curves[i+5]);
                x=curves[i+4];y=curves[i+5];
            }
            return p;
        }

        private static void Fabric(Graphics g,GraphicsPath p,int top,int bottom,float width=0,int ink=Ink)
        {
            using(p)
            using(var cloth=new LinearGradientBrush(p.GetBounds(),C(top),C(bottom),86f))
            {
                p.CloseFigure();
                g.FillPath(cloth,p);
                if(width>0)
                    using(var edge=new Pen(C(ink),width){LineJoin=LineJoin.Round})g.DrawPath(edge,p);
            }
        }

        private static void Stitch(Graphics g,GraphicsPath p,int ink,float width)
        {
            using(p)
            using(var w=new Pen(C(ink),width){StartCap=LineCap.Round,EndCap=LineCap.Round,LineJoin=LineJoin.Round})
                g.DrawPath(w,p);
        }

        private static void Ribbon(Graphics g)
        {
            for(int side=-1;side<=1;side+=2)
            {
                var saved=g.Save();
                g.ScaleTransform(side,1);
                // The tail folds under the loop and fans out to a bias cut.
                Fabric(g,Path(2,1, 12,4,20,7,26.6f,18.7f,
                    23,24,16,29.3f,10.5f,33.2f, 6,24.5f,2.8f,13.4f,2,1),
                    0x9e122c,0xf5334b,1.75f);
                Fabric(g,Path(4,4, 14,6,20,10,24.4f,17.5f,
                    18,15.1f,9,11.2f,4,4),0x680d26,0xbb192e);
                Fabric(g,Path(4.3f,6.5f, 7,13.6f,9.6f,19.6f,10.6f,24,
                    8.3f,20.2f,6.1f,14.6f,4.3f,6.5f),0xb21531,0xe32940);
                // Rounded outside edge, narrowing where the ribbon is tied.
                Fabric(g,Path(1,-2, 10,-7.8f,22,-11.5f,26.6f,-8,
                    29.7f,-5.6f,25.4f,7.3f,22.2f,12.7f,
                    20.6f,15.4f,9.1f,7.4f,1,3),0xe83248,0xd9233a,1.8f);
                Fabric(g,Path(2,-1, 6.8f,-3.4f,12.6f,-2,17.3f,1.1f,
                    12.3f,.2f,10.5f,3.6f,4.3f,2.8f, 3.4f,2.1f,2.7f,.3f,2,-1),
                    0xb41b33,0xd1263d);
                Fabric(g,Path(4,-1.5f, 8,-2.2f,10,-1.8f,14,.2f,
                    10.6f,-.5f,8.5f,1.6f,4,1),0x961529,0xbb1c31);
                Fabric(g,Path(4.8f,-3.1f, 12.3f,-6.8f,22.5f,-10.4f,25,-7.3f,
                    19,-7.8f,13,-5.1f,4.8f,-3.1f),0xff6470,0xe9384a);
                g.Restore(saved);
            }
            Fabric(g,Path(-3.7f,-3.8f, -2.5f,-4.9f,2.6f,-4.6f,3.8f,-3.6f,
                4.2f,-1.5f,4,1.7f,3.3f,4, 1.2f,4.8f,-1.7f,4.9f,-3.2f,4,
                -4,2,-4.1f,-1.3f,-3.7f,-3.8f),0xf03b50,0xb61933,1.55f);
            Stitch(g,Path(-2.6f,-2.7f,-1.3f,-3.3f,1.1f,-3.1f,2.5f,-2.6f),0xff646e,.85f);
        }

        internal static void Apply(Bitmap image,string pose)
        {
            float x,y;
            switch(pose)
            {
                case "idle": case "blink": case "peek": x=172;y=249.5f;break;
                case "wheel": x=171.5f;y=246;break;
                case "type": x=168.5f;y=251;break;
                case "pad": x=165;y=249;break;
                case "jump": x=168.5f;y=241.5f;break;
                case "wink": x=167.5f;y=248;break;
                case "focus": x=165.5f;y=248.5f;break;
                case "surprise": x=164.5f;y=248.5f;break;
                case "tea": x=165.6f;y=258;break;
                case "mail": x=177.5f;y=261;break;
                case "love": x=178.4f;y=241;break;
                case "pout": x=176.5f;y=257;break;
                case "study": x=170.5f;y=262;break;
                case "wave": x=183.5f;y=259;break;
                case "cat": x=183.5f;y=258;break;
                case "think": x=196;y=253.5f;break;
                case "pencil": x=181.5f;y=249.5f;break;
                case "punch": x=175.5f;y=252;break;
                default:return;
            }
            // Supersample the curved occlusion edges so the sleeve outline
            // stays smooth at typing resolution as well as at desktop size.
            int left=(int)x-36,top=(int)y-36;
            const int box=76,scale=4;
            using(var layer=new Bitmap(box*scale,box*scale,PixelFormat.Format32bppPArgb))
            {
                using(var g=Graphics.FromImage(layer))
                {
                    g.ScaleTransform(scale,scale);
                    g.TranslateTransform(-left,-top);
                    g.SmoothingMode=SmoothingMode.AntiAlias;
                    Protect(g,pose);
                    g.TranslateTransform(x,y);
                    Ribbon(g);
                }
                using(var output=Graphics.FromImage(image))
                {
                    float k=image.Width/320f;
                    output.PixelOffsetMode=PixelOffsetMode.Half;
                    output.InterpolationMode=InterpolationMode.HighQualityBilinear;
                    output.DrawImage(layer,new RectangleF(k*left,k*top,k*box,k*box),new RectangleF(0,0,box*scale,box*scale),GraphicsUnit.Pixel);
                }
            }
        }

        private static void Front(Graphics g,GraphicsPath part)
        {
            using(part)g.SetClip(part,CombineMode.Exclude);
        }
        private static void Protect(Graphics g,string pose)
        {
            switch(pose)
            {
                case "idle": case "blink": case "peek":
                    Front(g,Path(132,247, 139,257,141,265,148,274,
                        151,274,154,274,157.6f,274, 164,263,168,262,172,262,
                        179,262,183,267,187.4f,274, 190,274,193,274,195,274,
                        200,263,206,246,211,239, 212,264,205,293,205,301,
                        174,301,163,300,137,301));
                    break;
                case "wheel":
                    Front(g,Path(126,214, 153,209,161,239,143,237, 146,250,154,267,151,280, 128,296,124,298,116,297));
                    Front(g,Path(224,209, 182,205,173,240,198,240, 195,248,187,266,193,282, 208,287,209,293,230,296));
                    break;
                case "type":
                    Front(g,Path(132,237, 138,253,144,258,146,265, 147,268,148,273,146.5f,278,
                        161,278,179,278,192.5f,278, 191,271,193,264,194,259,
                        195,252,195,248,198,241, 218,253,219,278,214,297, 181,297,145,299,123,297));
                    break;
                case "jump": g.IntersectClip(new Rectangle(0,0,320,252));break;
                case "pad":
                    Front(g,Path(110,262, 122,262,134,262,144,262, 145,262,146,265,147,265,
                        161,265,170,265,182,265, 184,263,185,262,186,262, 195,262,203,262,210,262,
                        215,278,218,298,222,300, 195,302,151,304,113,304));
                    break;
                case "surprise": case "focus": case "wink":
                    Front(g,Path(116,257, 128,257,138,257,146,257,
                        148,259,151,262,153,264, 162,264,169,264,179,264,
                        181,261,182,258,184,257, 194,257,202,257,215,257,
                        215,275,210,298,213,300, 184,305,148,304,112,301));
                    break;
                case "tea":
                    Front(g,Path(125,268, 135,267,139,267,143,268, 151,262,180,261,185,268, 192,264,202,267,210,269,
                        214,283,211,302,212,306, 190,305,139,306,124,304));
                    break;
                case "mail": g.IntersectClip(new Rectangle(0,0,320,272));break;
                case "love":
                    Front(g,Path(119,195, 138,219,143,237,147,244,
                        168,234,187,245,188.7f,266, 192,260,202,253,212,248,
                        217,275,215,298,218,307, 191,308,130,309,110,308));
                    break;
                case "pout":
                    Front(g,Path(119,248, 135,249,148,258,158,264, 171,260,183,258,194,263, 203,256,213,248,234,245,
                        236,267,235,286,232,301, 195,308,142,308,115,307));
                    break;
                case "study":
                    Front(g,Path(110,231, 136,239,146,264,147,273, 139,293,131,303,105,313));
                    Front(g,Path(215,236, 203,249,196,262,194,272, 202,295,225,309,238,312));
                    break;
                case "wave":
                    Front(g,Path(115,205, 145,235,158,248,164,269, 166,281,162,302,150,308, 128,309,117,308,114,306));
                    Front(g,Path(238,228, 209,233,203,249,198,253, 197,260,201,267,198,270,
                        203,276,205,289,207,301, 215,300,232,296,237,297));
                    break;
                case "cat":
                    Front(g,Path(124,209, 156,213,160,237,155,248, 160,255,166,267,166,274, 161,295,151,304,125,308));
                    Front(g,Path(228,207, 200,210,203,230,208,243, 208,255,201,265,201,272, 203,293,216,308,232,309));
                    break;
                case "think":
                    Front(g,Path(132,190, 184,186,185,235,182,245, 180,249,175,252,172,254,
                        178,270,176,289,171,303, 158,304,145,306,139,308));
                    Front(g,Path(225,227, 220,233,223,250,227,258, 223,270,215,287,219,298, 237,306,249,305,249,303));
                    break;
                case "pencil":
                    Front(g,Path(240,225, 195,226,197,237,196,244, 192,249,194,250,191,253,
                        189,257,190,266,196,270, 199,275,194,292,199,307, 220,308,232,305,248,304));
                    break;
                case "punch":
                    Front(g,Path(218,184, 207,212,192,235,195,272, 199,285,206,297,206,301,
                        232,303,245,300,248,298));
                    break;
            }
        }
    }
}
