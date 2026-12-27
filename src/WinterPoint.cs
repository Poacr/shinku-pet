using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace ShinkuPet
{
    // Both raised arms are already in the sticker. Work in its local 320px
    // coordinates and keep the original fingers in front of the fur trim.
    internal static class WinterPoint
    {
        private const int Ink=0x40101d,Red=0xc11534,Wine=0x790723,Gold=0xffda75;
        private const int Cream=0xfffbf9,Pink=0xecd0da,Fleck=0x762434;

        private static Color C(int value) { return Color.FromArgb(value | (255<<24)); }

        private static void Paint(Graphics g,int a,int b,float width,GraphicsPath p)
        {
            using(p)
            using(var brush=new LinearGradientBrush(p.GetBounds(),C(a),C(b),90))
            {
                p.CloseFigure();
                g.FillPath(brush,p);
                if(width>0)
                    using(var pen=new Pen(C(Ink),width){LineJoin=LineJoin.Round})g.DrawPath(pen,p);
            }
        }

        private static void Stitch(Graphics g,int color,float width,GraphicsPath p)
        {
            using(p)
            using(var pen=new Pen(C(color),width){StartCap=LineCap.Round,EndCap=LineCap.Round})
                g.DrawPath(pen,p);
        }

        private static void Coat(Graphics g,bool point)
        {
            Paint(g,Red,Wine,2.3f,point ?
                PointArt.Curve(103,293,104,271,117,243,138,234,157,236,184,236,206,227,
                    232,222,251,240,263,259,265,271,256,291,240,299,
                    198,304,121,301,103,293) :
                PointArt.Curve(97,277,99,254,128,244,143,239,160,240,180,239,205,225,
                    230,226,246,253,259,293,239,308,122,308,97,277));
            if(!point)
            {
                Paint(g,0x730522,0x930b28,0,PointArt.Curve(206,265,217,262,238,267,250,277,
                    233,276,221,285,207,283,213,280,218,277,206,265));
                Stitch(g,Gold,2.6f,PointArt.Curve(221,283,230,293,242,294,255,288));
                Stitch(g,Gold,1.6f,PointArt.Curve(234,291,227,286,232,281,234,286));
            }
            var saved=g.Save();
            g.TranslateTransform(point?185:183,point?234:238);
            for(int dir=-1;dir<=1;dir+=2)
            {
                var trim=g.Save();
                g.ScaleTransform(dir,1);
                Stitch(g,Gold,2.8f,PointArt.Curve(10,24,11,38,12,54,17,65));
                Stitch(g,0x63031c,2,PointArt.Curve(13,25,14,39,16,56,20,64));
                g.Restore(trim);
            }
            Paint(g,0xffef8b,0xe49123,1.6f,PointArt.Curve(-5,56,-5,49,5,49,5,56,5,63,-5,63,-5,56));
            Stitch(g,0xfffadb,1.6f,PointArt.Curve(-3,55,-2,54,-2,54,-1,54));
            g.Restore(saved);
        }

        private static void Collar(Graphics g,Bitmap uniform,bool point)
        {
            Paint(g,Cream,Pink,2.1f,point ?
                PointArt.Curve(117,235,118,231,125,229,130,230,140,234,153,234,166,234,
                    183,233,192,230,201,226,210,221,222,220,228,225,
                    240,223,245,228,246,233,254,235,257,245,252,250,
                    250,257,243,259,237,258,221,266,200,261,187,257,
                    166,268,153,270,136,266,110,263,106,243,117,235) :
                PointArt.Curve(105,245,109,239,117,239,121,238,123,231,131,233,135,235,
                    148,239,159,239,168,237,191,235,206,225,218,213,
                    224,214,234,225,232,235,234,251,222,259,205,262,
                    176,265,158,271,138,267,117,269,96,258,105,245));
            var s=g.Save();
            g.TranslateTransform(point?185:183,point?234:238);
            Stitch(g,Fleck,2.25f,PointArt.Curve(-40,11,-38,11,-37,12,-36,13));
            Stitch(g,Fleck,2.25f,PointArt.Curve(-54,20,-52,21,-51,22,-50,22));
            if(point)Stitch(g,Fleck,2.25f,PointArt.Curve(58,6,59,7,60,8,60,9));
            // Reuse the actual satin ribbon and berries. The standing hands
            // cover its bell, so finish that part in front of the coat.
            var bow=g.Save();
            g.TranslateTransform(-170,-226);
            using(var trim=PointArt.Curve(136,231,137,227,144,224,155,226,
                167,227,175,227,186,225,197,224,200,229,202,230,
                206,229,211,222,217,230,222,233,229,231,232,234,
                236,241,225,264,212,261,210,258,198,257,193,258,
                184,257,182,248,170,247,161,248,158,256,152,259,
                143,258,136,247,136,231))
            using(var fabric=new TextureBrush(uniform,WrapMode.Clamp))g.FillPath(fabric,trim);
            g.Restore(bow);
            Paint(g,0xffeb85,0xee8e1c,1.6f,PointArt.Curve(-12,37,-12,16,12,16,12,37,11,47,-11,47,-12,37));
            Paint(g,0x803112,0xab4b19,1.6f,PointArt.Curve(-12,38,-10,33,10,33,12,38,11,46,-11,46,-12,38));
            Paint(g,Gold,0xdd7812,1.3f,PointArt.Curve(-3,40,-3,35,3,35,3,40,3,45,-3,45,-3,40));
            Stitch(g,0xfffdda,2.4f,PointArt.Curve(-7,32,-7,30,-6,28,-4,27));
            g.Restore(s);
            // The lifted cuff and the other fist can obscure the holly.
            // Pin its small sprig to the exposed end of the ribbon.
            s=g.Save();
            g.TranslateTransform(point?149:204,point?250:245);
            if(point)g.ScaleTransform(-1,1);
            Paint(g,0x7d9b4e,0x30411d,1.5f,PointArt.Curve(-3,3,1,-2,0,-5,3,-10,
                5,-8,6,-8,9,-9,8,-6,10,-5,13,-5,
                7,-1,9,5,-3,3));
            Paint(g,0xff4c50,0x9f052a,1.15f,PointArt.Curve(-4,4,-9,0,-3,-7,1,-3,6,2,0,7,-4,4));
            Paint(g,0xf8323f,0x940422,1.15f,PointArt.Curve(-3,5,0,0,7,2,6,7,5,12,-4,11,-3,5));
            Stitch(g,0xffb8a6,1.45f,PointArt.Curve(-3,-1,-3,-2,-2,-2,-2,-2));
            var star=new GraphicsPath();
            star.AddPolygon(new[]{new Point(10,0),new Point(12,5),new Point(17,7),
                new Point(12,10),new Point(11,15),new Point(7,11),
                new Point(2,12),new Point(4,7),new Point(1,3),new Point(6,4)});
            Paint(g,0xfff6a2,0xe3871c,1.2f,star);
            g.Restore(s);
        }

        private static void Raised(Graphics g,bool point)
        {
            Paint(g,Red,Wine,2.6f,point ?
                PointArt.Curve(57,224,69,204,85,206,98,216,117,227,130,236,140,258,
                    131,277,120,293,98,294,79,299,67,305,60,295,
                    43,280,49,252,57,224) :
                PointArt.Curve(221,224,227,200,238,185,252,178,269,173,278,211,280,229,
                    286,251,275,276,249,280,230,279,218,263,205,265,209,248,216,235,221,224));
            if(point)
            {
                Paint(g,0xe93545,0x9c0923,0,PointArt.Curve(56,240,
                    55,251,52,277,69,293,56,273,65,253,71,241,65,241,60,240,56,240));
                Stitch(g,0x690727,2,PointArt.Curve(94,238,106,245,112,263,119,268));
                Stitch(g,Gold,3.1f,PointArt.Curve(56,281,79,299,98,279,98,252));
                Stitch(g,Gold,1.7f,PointArt.Curve(87,283,99,264,84,261,89,269));
                Stitch(g,Gold,1.7f,PointArt.Curve(64,291,76,296,88,292,98,280));
            }
            else
            {
                Paint(g,0xe93545,0x9c0923,0,PointArt.Curve(274,210,281,233,280,257,265,269,
                    273,249,272,227,266,218,265,215,269,211,274,210));
                Stitch(g,0x690727,2,PointArt.Curve(239,204,226,217,227,233,221,240));
                Stitch(g,Gold,3.1f,PointArt.Curve(271,260,248,275,236,238,238,220));
                Stitch(g,Gold,1.7f,PointArt.Curve(248,256,237,240,249,237,245,244));
                Stitch(g,Gold,1.7f,PointArt.Curve(264,269,252,273,241,257,237,245));
            }
        }

        private static void Resting(Graphics g,bool point)
        {
            Paint(g,Red,Wine,2.3f,point ?
                PointArt.Curve(220,267,230,237,246,244,257,258,262,267,274,283,270,296,
                    258,306,225,301,211,298,207,286,211,272,220,267) :
                PointArt.Curve(139,251,115,247,82,271,83,294,87,307,124,306,146,301,157,298,162,269,139,251));
            var s=g.Save();
            g.TranslateTransform(point?226:143,point?257:262);
            if(!point)g.ScaleTransform(-1,1);
            Stitch(g,Gold,2.8f,PointArt.Curve(22,7,32,24,38,29,point?42:54,27));
            Stitch(g,Gold,1.6f,PointArt.Curve(32,20,40,28,41,17,37,19));
            Paint(g,Cream,Pink,2.15f,PointArt.Curve(-15,4,-11,-5,10,-12,19,-6,
                24,-6,28,-1,28,5,34,8,34,14,31,17,
                34,23,32,29,29,31,29,37,25,40,20,39,
                17,44,10,46,5,43,0,47,-6,44,-8,42,
                -15,44,-19,39,-19,35,-25,32,-26,26,-23,22,-27,14,-20,8,-15,4));
            Stitch(g,0xb67984,1.5f,PointArt.Curve(-13,12,-11,29,8,30,15,12));
            Stitch(g,Fleck,2.4f,PointArt.Curve(22,10,23,11,23,13,22,14));
            Stitch(g,Fleck,2.4f,PointArt.Curve(11,34,12,33,14,32,15,30));
            Stitch(g,Fleck,2.2f,PointArt.Curve(-14,28,-13,29,-12,30,-10,30));
            g.Restore(s);
        }

        private static void Cuff(Graphics g,bool point)
        {
            var s=g.Save();
            g.TranslateTransform(point?76:255,point?225:196);
            if(!point)g.ScaleTransform(-1,1);
            Paint(g,Cream,Pink,2.2f,PointArt.Curve(-27,0,-27,-10,-11,-22,2,-23,
                6,-28,13,-26,16,-23,23,-25,28,-21,28,-15,
                35,-13,36,-5,33,-2,38,4,34,11,30,12,
                31,17,26,23,21,22,20,29,13,32,8,29,
                4,34,-2,34,-6,30,-10,35,-19,32,-20,27,
                -27,29,-32,23,-30,17,-36,13,-34,4,-27,0));
            Stitch(g,0xc7919f,1.7f,PointArt.Curve(-11,8,0,12,8,5,9,-4));
            Stitch(g,Fleck,2.4f,PointArt.Curve(-20,17,-19,18,-18,20,-16,20));
            Stitch(g,Fleck,2.6f,PointArt.Curve(6,19,8,18,10,16,10,15));
            Stitch(g,Fleck,2.3f,PointArt.Curve(23,-6,23,-4,23,-3,22,-2));
            g.Restore(s);
        }

        public static Bitmap Create(Bitmap original,Bitmap uniform,string pose)
        {
            bool point=pose=="point";
            var result=original.Clone(new Rectangle(0,0,320,320),PixelFormat.Format32bppArgb);
            using(var g=Graphics.FromImage(result))
            {
                g.SmoothingMode=SmoothingMode.AntiAlias;
                Coat(g,point);
                Collar(g,uniform,point);
                Raised(g,point);
                Resting(g,point);
                Cuff(g,point);
                PointArt.Hands(g,original,point);
            }
            return result;
        }
    }
}
