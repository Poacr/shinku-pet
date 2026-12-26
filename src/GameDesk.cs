using System.Drawing;
using System.Drawing.Drawing2D;

namespace ShinkuPet
{
    internal sealed partial class GameDisplay
    {
        private void Desk(Graphics g)
        {
            using(var top=new GraphicsPath())
            {
                top.AddBezier(14,241,15,233,18,230,29,230);
                top.AddLine(29,230,291,230);
                top.AddBezier(291,230,302,230,305,233,306,241);
                top.AddLine(306,241,315,292);
                top.AddBezier(315,292,317,306,311,311,301,311);
                top.AddLine(301,311,19,311);
                top.AddBezier(19,311,8,311,3,306,5,292);
                top.CloseFigure();
                var paper=g.Save();
                g.TranslateTransform(22,0);
                g.ScaleTransform(.86f,.985f);
                g.TranslateTransform(0,3.4f);
                using(var stroke=new Pen(Ivory,5){LineJoin=LineJoin.Round})
                {
                    var s=g.Save();g.TranslateTransform(0,5);g.DrawPath(stroke,top);
                    Surface(g,top,Color.FromArgb(210,146,175),Color.FromArgb(123,75,120),1.85f);
                    g.Restore(s);
                    g.DrawPath(stroke,top);
                    Surface(g,top,Color.FromArgb(255,251,241),Color.FromArgb(248,215,219),1.85f);
                }
                g.Restore(paper);
            }
            MouseMat(g);
        }

        private void MouseMat(Graphics g)
        {
            var save=g.Save();
            g.TranslateTransform(PadOffset,0);
            Box(g,new RectangleF(191,235,83,69),9,Color.FromArgb(122,89,143),Ink);
            using(var mat=Renderer.Pill(191,233,83,69,9))
            using(var sky=new LinearGradientBrush(new PointF(226,233),new PointF(235,300),
                Color.FromArgb(58,55,110),Color.FromArgb(216,131,158)))
            using(var edge=new Pen(Ink,1.45f))
            {
                sky.InterpolationColors=new ColorBlend {
                    Positions=new[]{0f,.54f,1f},
                    Colors=new[]{Color.FromArgb(68,60,121),Color.FromArgb(106,98,175),Color.FromArgb(218,141,171)}
                };
                g.FillPath(sky,mat);
                g.DrawPath(edge,mat);
                var clip=g.Save();
                g.SetClip(mat,CombineMode.Intersect);
                using(var light=new Pen(Color.FromArgb(145,255,230,203),1.25f))
                {
                    g.DrawBezier(light,190,284,215,305,250,292,271,260);
                    light.Width=.82f;
                    g.DrawBezier(light,238,301,251,298,271,282,279,265);
                }
                g.Restore(clip);
            }
            using(var stitching=Renderer.Pill(194,236,77,63,6))
            using(var pen=new Pen(Color.FromArgb(186,255,233,217),.95f))
            {
                pen.DashPattern=new[]{3.1f,2.3f};
                g.DrawPath(pen,stitching);
            }
            // Keep the feather in the free margin opposite the thumb buttons.
            // Mirror the decoration only, never the desk perspective or legends.
            g.TranslateTransform(465,0);
            g.ScaleTransform(-1,1);
            using(var silk=new SolidBrush(Ivory))
            {
                Star(g,silk,202,244,4.2f);
                Star(g,silk,208,241,1.8f);
                Star(g,silk,203,290,3.6f);
                Star(g,silk,264,284,3.7f);
                Star(g,silk,259,289,1.9f);
            }
            using(var feather=new GraphicsPath())
            using(var white=new SolidBrush(Ivory))
            using(var quill=new Pen(Color.FromArgb(171,145,200),1.05f))
            {
                feather.AddBezier(255,271,251,263,256,254,262,248);
                feather.AddLine(262,248,261,253);
                feather.AddBezier(261,253,263,249,266,246,266,240);
                feather.AddBezier(266,240,271,250,268,257,264,260);
                feather.AddLine(264,260,268,258);
                feather.AddBezier(268,258,266,264,261,269,255,271);
                g.FillPath(white,feather);
                g.DrawBezier(quill,255,271,259,265,264,258,265,250);
                quill.Color=Ivory;quill.Width=1.5f;quill.EndCap=LineCap.Round;
                g.DrawBezier(quill,255,270,254,272,252,275,249,278);
            }
            g.Restore(save);
        }

        private static void Star(Graphics g,Brush color,float x,float y,float r)
        {
            float q=r*.28f;
            g.FillPolygon(color,new[]{
                new PointF(x,y-r),new PointF(x+q,y-q),new PointF(x+r,y),new PointF(x+q,y+q),
                new PointF(x,y+r),new PointF(x-q,y+q),new PointF(x-r,y),new PointF(x-q,y-q)});
        }

        private static bool MouseActive(GameInput b)
        {
            return b.Lit("left") || b.Lit("right") || b.Lit("middle") || b.Lit("x1") || b.Lit("x2")
                || b.Lit("wheelUp") || b.Lit("wheelDown") || b.Lit("wheelLeft") || b.Lit("wheelRight");
        }

        private void Mouse(Graphics g,GameInput b)
        {
            var save=g.Save();
            g.TranslateTransform(MouseCenter.X+PadOffset,MouseCenter.Y);
            g.ScaleTransform(.97f,.91f);
            using(var shade=new SolidBrush(Color.FromArgb(87,44,23,68)))
                g.FillEllipse(shade,-22,-17,46,50);

            // Join the thumb switches to the frame under the pearl shell.
            Box(g,new RectangleF(12,-10,18,32),6,Color.FromArgb(105,80,132),Ink);
            // The near edge is wider than the palm rest. Both buttons share
            // a single contour, even when one or both are held.
            using(var shell=new GraphicsPath())
            using(var edge=new Pen(Ink,1.65f){LineJoin=LineJoin.Round})
            {
                shell.AddBezier(0,-25,-13,-25,-18,-17,-18,-7);
                shell.AddBezier(-18,-7,-18,3,-24,10,-18,19);
                shell.AddBezier(-18,19,-12,29,12,29,18,19);
                shell.AddBezier(18,19,24,10,18,3,18,-7);
                shell.AddBezier(18,-7,18,-17,13,-25,0,-25);
                shell.CloseFigure();
                var baseLayer=g.Save();
                g.TranslateTransform(0,3.4f);
                Surface(g,shell,Color.FromArgb(143,121,197),Color.FromArgb(91,66,126),1.55f);
                g.Restore(baseLayer);
                var face=g.Save();
                g.SetClip(shell,CombineMode.Intersect);
                using(var enamel=new LinearGradientBrush(new Point(0,-22),new Point(0,26),
                          Color.FromArgb(213,210,252),Color.FromArgb(255,250,241)))
                    g.FillRectangle(enamel,-22,-26,44,54);
                for(int i=0;i<2;i++)
                {
                    var side=g.Save();
                    // The front of the mouse points toward the viewer. Shinku's
                    // left is screen-right in both poses, even after a desk swap.
                    if(i==1) g.ScaleTransform(-1,1);
                    bool down=b.Lit(i==0?"left":"right");
                    using(var cap=new GraphicsPath())
                    using(var fill=new LinearGradientBrush(new Point(0,3),new Point(0,27),
                        down?Color.FromArgb(255,107,124):Color.White,
                        down?Color.FromArgb(194,30,78):Color.FromArgb(231,220,247)))
                    using(var trim=new Pen(down?Gold:Color.FromArgb(190,44,92),1.8f))
                    {
                        cap.AddBezier(0,9,6,9,12,1,23,-1);
                        cap.AddLine(23,-1,23,28);cap.AddLine(23,28,0,28);cap.CloseFigure();
                        g.FillPath(fill,cap);
                        g.DrawBezier(trim,0,9,6,9,12,1,23,-1);
                        trim.Color=down?Ivory:Color.FromArgb(217,146,180);
                        trim.Width=1.05f;
                        g.DrawBezier(trim,0,12,6,12,12,4,23,2);
                        trim.Color=Color.FromArgb(176,255,255,255);
                        trim.Width=1.65f;trim.StartCap=trim.EndCap=LineCap.Round;
                        g.DrawBezier(trim,16,9,18,14,15,20,10,21);
                    }
                    g.Restore(side);
                }
                g.Restore(face);
                g.DrawPath(edge,shell);
                g.DrawLine(edge,0,8,0,26);
            }
            Wheel(g,b);
            // The rear switch leans out from under the wrist.
            g.TranslateTransform(.8f,0);
            ThumbKey(g,-10,"2",b.Lit("x2"));
            g.TranslateTransform(-.8f,0);
            ThumbKey(g,6,"1",b.Lit("x1"));
            g.Restore(save);
        }

        private static void Wheel(Graphics g,GameInput b)
        {
            int scroll=b.Lit("wheelUp")?-1:b.Lit("wheelDown")?1:0;
            int tilt=b.Lit("wheelLeft")?-1:b.Lit("wheelRight")?1:0;
            bool pressed=b.Lit("middle");
            Box(g,new RectangleF(-4.5f,8,9,16),4.5f,Ink,Color.Transparent);
            var seat=g.Save();
            g.TranslateTransform(tilt*1.5f,16+scroll*1.8f);
            g.RotateTransform(-tilt*11f);
            Color fill=pressed?Hot:scroll!=0 || tilt!=0?Gold:Color.FromArgb(244,143,170);
            Box(g,new RectangleF(-3.25f,-6,6.5f,12),3.25f,fill,pressed?Gold:Ink);
            using(var grip=new Pen(pressed?Ivory:Color.FromArgb(150,52,78),1.1f))
            {
                g.DrawLine(grip,-2,-1.65f+scroll,2,-1.65f+scroll);
                g.DrawLine(grip,-2,1.65f+scroll,2,1.65f+scroll);
            }
            g.Restore(seat);
        }
    }
}
