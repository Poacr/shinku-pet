using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Reflection;

namespace ShinkuPet
{
    // Dress the already assembled poses, in the original 320px art co-ordinates.
    internal static class SummerFit
    {
        static readonly Color Ink=Color.FromArgb(63,15,25);
        static readonly Color Edge=Color.FromArgb(80,29,46);
        static readonly Color Rose=Color.FromArgb(224,130,131);
        static readonly Color Skin=Color.FromArgb(255,237,231);
        static readonly Color Blush=Color.FromArgb(255,201,187);

        static Bitmap Sample()
        {
            using(var s=Assembly.GetExecutingAssembly().GetManifestResourceStream("dress-ruffle.png"))
            using(var atlas=new Bitmap(s))
                return new Bitmap(atlas);
        }
        static readonly Bitmap fabric=Sample();

        static GraphicsPath Path(float x,float y,params float[] c)
        {
            var p=new GraphicsPath();
            for(int i=0;i<c.Length;i+=6)
            {
                p.AddBezier(x,y,c[i],c[i+1],c[i+2],c[i+3],c[i+4],c[i+5]);
                x=c[i+4]; y=c[i+5];
            }
            return p;
        }
        static void Clip(Graphics g,GraphicsPath p)
        {
            using(p) g.SetClip(p,CombineMode.Intersect);
        }
        static void Paint(Graphics g,Color c,GraphicsPath p)
        {
            using(p) using(var b=new SolidBrush(c)) g.FillPath(b,p);
        }
        static void Stroke(Graphics g,Color c,float width,GraphicsPath p)
        {
            using(p) using(var pen=new Pen(c,width))
            {
                pen.EndCap=pen.StartCap=LineCap.Round;
                pen.LineJoin=LineJoin.Round;
                g.DrawPath(pen,p);
            }
        }

        // Use the straps, clavicle shadows, lower ruffle and pleats from
        // the dress reaction. Keep the raised hands outside this sample.
        static void Bodice(Graphics g,float center,float top,float width,float depth,float bottom)
        {
            var before=g.Save();
            g.SetClip(new RectangleF(center-width,top-2,width*2,depth+2),CombineMode.Intersect);
            Transfer(g,center,top,width,depth);
            g.Restore(before);
            before=g.Save();
            g.SetClip(new RectangleF(center-width,top+depth,width*2,bottom-top-depth),CombineMode.Intersect);
            Transfer(g,center,top+depth-18,width,18);
            g.Restore(before);
        }
        static void Transfer(Graphics g,float center,float top,float width,float depth)
        {
            var state=g.Save();
            g.TranslateTransform(center,top);
            g.ScaleTransform(width/60f,depth/19f);
            g.TranslateTransform(-173.5f,-230);
            using(var tex=new TextureBrush(fabric))
            using(var p=Path(144,230.3f,158,229.7f,185,228.9f,199.5f,231.5f,
                202,234,202.5f,243,202,248,205,249,206,253,203,256,
                201,257,200,261,196,264,179,265,156,265,144,264,
                144,260,144,258,144,256,141,252,143,249,145,248,145,243,144,236,144,230.3f))
            {
                tex.TranslateTransform(140,228);
                g.FillPath(tex,p);
            }
            g.Restore(state);
        }

        static void Standard(Graphics g,float center,float y,float hem,float span,float drop,float radius,float asymmetry=0)
        {
            var state=g.Save();
            g.TranslateTransform(center,y);
            var w=span/2;
            var d=drop;
            // Restore the background at the former raised collar and
            // continue the original arm contours up to the straps.
            for(int side=-1;side<=1;side+=2)
            {
                var mirror=g.Save();
                g.ScaleTransform(side,1);
                bool wide=radius>48;
                float end=radius+side*asymmetry;
                float under=wide ? 18 : 15;
                using(var hair=new SolidBrush(Rose)) g.FillRectangle(hair,0,-6,end+4,under+6);
                using(var skin=new LinearGradientBrush(new PointF(0,-6),new PointF(0,d),
                    Blush,Skin))
                using(var arm=Path(0,-6,3,-6,8,-6,11,-5,11,-2,11,1,12,2,
                    16,3,22,3,26,4,wide?38:32,5,end-(wide?6:4),wide?11:9,end,under))
                {
                    var body=(GraphicsPath)arm.Clone();
                    skin.WrapMode=WrapMode.TileFlipXY;
                    body.AddLine(end,under,end-5,hem);
                    body.AddLine(end-5,hem,-1,hem);
                    body.AddLine(-1,hem,-1,-6);
                    using(body) g.FillPath(skin,body);
                    Stroke(g,Ink,2.5f,(GraphicsPath)arm.Clone());
                }
                // Smooth shading on the inside of the upper arm.
                Paint(g,Color.FromArgb(248,185,171),Path(w-3,5,w+2,10,w+4,d,w+2,hem,
                    w,hem,w-1,hem,w-4,hem));
                Paint(g,Color.FromArgb(253,249,251),Path(0,d,w-8,d,w-2,d,w,d+4,
                    w,hem-2,w,hem-2,w,hem,10,hem,2,hem,-2,hem));
                g.Restore(mirror);
            }
            Bodice(g,0,3,span,d-3,hem);
            for(int side=-1;side<=1;side+=2)
            {
                var mirror=g.Save();
                g.ScaleTransform(side,1);
                Stroke(g,Edge,1.7f,Path(w-.3f,d+2,w-.3f,d+5,w+.3f,hem-2,w+.3f,hem));
                g.Restore(mirror);
            }
            g.Restore(state);
        }

        internal static void Apply(Bitmap image,string pose)
        {
            // The raised controller and open book cover the whole neckline.
            if(pose=="left"||pose=="right"||pose=="point"||pose=="cheer"||pose=="jump"||pose=="read") return;
            using(var layer=new Bitmap(560,300,PixelFormat.Format32bppPArgb))
            {
                using(var g=Graphics.FromImage(layer))
                {
                    g.ScaleTransform(4,4);
                    g.TranslateTransform(-96,-196);
                    g.SmoothingMode=SmoothingMode.AntiAlias;
                    g.InterpolationMode=InterpolationMode.HighQualityBicubic;
                    g.PixelOffsetMode=PixelOffsetMode.Half;
                    Dress(g,pose);
                }
                using(var output=Graphics.FromImage(image))
                {
                    float ratio=image.Width/320f;
                    output.InterpolationMode=InterpolationMode.HighQualityBilinear;
                    output.PixelOffsetMode=PixelOffsetMode.Half;
                    output.DrawImage(layer,new RectangleF(96*ratio,196*ratio,140*ratio,75*ratio),new RectangleF(0,0,560,300),GraphicsUnit.Pixel);
                }
            }
        }
        static void Dress(Graphics g,string pose)
        {
            switch(pose)
            {
                case "idle": case "blink": case "peek":
                case "tea": case "mail": case "flower":
                    bool closed=pose=="blink"||pose=="peek";
                    float x=pose=="idle"?175:closed?170.5f:pose=="mail"?172:165;
                    g.TranslateTransform(x,0);
                    Clip(g,Path(-36,230,-25,230,-17,231,-6,230,
                        12,230,21,229,36,228,41,233,45,242,46,245,
                        35,245,33,245,33,259,-5,259,-25,259,-33,259,
                        -33,245,-35,245,-46,245,-43,239,-40,235,-36,230));
                    if(pose=="idle"||closed)
                        Clip(g,Path(-49,262,-28,262,-23,264,-21,263,
                            -15,254,-8,247,0,248.5f,8,247,15,254,21,263,
                            29,263,37,265,49,264,49,240,49,235,49,215,
                            0,215,0,215,-49,215));
                    if(pose=="flower")
                        Clip(g,Path(14.5f,228,12,234,21,238,15.5f,245,
                            22,243,25,244,30,244,31,245,33,248,33,256,
                            51,251,53,240,50,225));
                    Standard(g,0,230,29,59,17,pose=="idle"?39.6f:closed?40.25f:42,pose=="idle"?-.3f:closed?.5f:0);
                    break;
                case "wheel":
                    Clip(g,Path(155,229,165,229,177,229,185,229,
                        182,239,186,245,198,251,198,253,198,255,198,256,
                        180,256,170,256,142,256,142,254,142,252,142,251,
                        154,245,158,237,155,229));
                    Standard(g,170,228,28,59,15,40);
                    break;
                case "type":
                    Clip(g,Path(127,225,144,225,153,227,166,227,
                        177,227,193,226,207,225,212,232,216,239,220,249,
                        212,248,201,250,198,252,188,249,150,249,138,252,
                        131,249,123,248,115,249,110,242,125,231,127,225));
                    Standard(g,167.5f,227,26,63,13,52.2f);
                    break;
                case "pad":
                    Clip(g,Path(114,230,140,230,141,232,160,232,
                        181,232,197,230,216,230,217,239,220,242,220,248,
                        214,248,211,247,207,248,204,242,199,242,188,242,
                        184,242,184,244,181,246,164,246,162,246,149,246,
                        147,241,145,242,140,242,132,242,125,242,122,248,
                        117,247,115,247,110,248));
                    Standard(g,164.5f,232,19,62,10,56);
                    break;
                case "wink": case "focus": case "surprise":
                    g.TranslateTransform(pose=="focus"?-1.5f:0,0);
                    Clip(g,Path(119,223,126,224,142,228.5f,165,228.5f,
                        183,228.5f,200,224,212,223,212,232,218,232,219,245,
                        212,243,207,245,205,246,201,243,194,242,187,242,
                        182,242,182,246,178,249,165,249,160,249,151,249,
                        147,247,147,243,143,243,138,242,127,243,123,246,
                        118,244,115,244,110,245,112,237,118,231,119,223));
                    Standard(g,165,228.3f,22,64,13,54);
                    break;
                case "love":
                    Clip(g,Path(126,213,149,215,176,213.5f,201,204.5f,
                        207,202,215,205,215,212,202,207,197,214,201,224,
                        202,232,203,235,204,242,198,244,190,244,173,242,
                        159,239,153,242,148,243,144,231,134,224,126,222));
                    Paint(g,Rose,Path(116,196,155,195,190,188,230,188,230,220,231,229,230,236,170,239,120,239,114,239));
                    using(var skin=new LinearGradientBrush(new Point(170,205),new Point(174,235),Blush,Skin))
                    using(var body=Path(130,228,141,210,152,218,158,209,161,204,173,201,179,206,
                        182,211,197,206,208,211,209,219,225,222,221,249,181,257,163,257,135,245))
                    {
                        skin.WrapMode=WrapMode.TileFlipXY;
                        g.FillPath(skin,body);
                        Stroke(g,Ink,2.2f,(GraphicsPath)body.Clone());
                    }
                    Paint(g,Color.FromArgb(255,249,251),Path(144,244,147,239,149,234,150,231,167,230,188,226,203,224,206,231,212,248,212,251));
                    Stroke(g,Edge,2,Path(150,231,149,235,147,237,144,241));
                    var state=g.Save();
                    g.TranslateTransform(172,212.6f);
                    g.RotateTransform(-9);
                    Bodice(g,0,1,57,15.5f,34);
                    g.Restore(state);
                    Stroke(g,Edge,1.8f,Path(201,224,198,216,199,210,206,210));
                    Stroke(g,Ink,1.6f,Path(134,212.5f,152,214.5f,176,213.3f,194,207));
                    break;
                case "sleep":
                    Clip(g,Path(188,246,196,242,211,233,219,235,
                        217,239,220,249,224,255,210,255,202,254,199,254,
                        194,250,190,250,188,249));
                    g.TranslateTransform(187,244);
                    g.RotateTransform(-17);
                    Standard(g,0,0,24,57,12,39);
                    break;
            }
        }
    }
}
