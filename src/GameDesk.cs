using System.Drawing;
using System.Drawing.Drawing2D;

namespace ShinkuPet
{
    internal sealed partial class GameDisplay
    {
        private void Desk(Graphics g)
        {
            // A single table edge joins the keyboard to the stitched mouse mat.
            using(var top=new GraphicsPath())
            {
                top.AddBezier(14,237,15,229,18,226,29,226);
                top.AddLine(29,226,291,226);
                top.AddBezier(291,226,302,226,305,229,306,237);
                top.AddLine(306,237,315,292);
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
                    Surface(g,top,Color.FromArgb(224,161,163),Color.FromArgb(177,93,119),1.85f);
                    g.Restore(s);
                    g.DrawPath(stroke,top);Surface(g,top,Color.FromArgb(255,232,207),Color.FromArgb(250,192,176),1.85f);
                }
                g.Restore(paper);
            }
            var mat=g.Save();g.TranslateTransform(PadOffset,0);
            Box(g,new RectangleF(191,230,83,72),10,Color.FromArgb(79,57,89),Ink);
            using(var stitching=Renderer.Pill(194,233,77,66,8))
            using(var pen=new Pen(Color.FromArgb(186,139,167),1.1f))
            {
                pen.DashPattern=new[]{3f,3f};
                g.DrawPath(pen,stitching);
            }
            using(var thread=new SolidBrush(Color.FromArgb(151,115,151)))
            {
                Star(g,thread,265,239,5);
                Star(g,thread,260,245,2.5f);
                Star(g,thread,201,291,4);
            }
            g.Restore(mat);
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
            g.TranslateTransform(MouseCenter.X+PadOffset,MouseCenter.Y);g.ScaleTransform(.97f,.91f);
            using(var shade=new SolidBrush(Color.FromArgb(104,34,15,46)))
                g.FillEllipse(shade,-22,-21,46,51);
            // The front faces the viewer so the button faces are visible
            // below the fingertips, including on a long click-and-drag.
            Box(g,new RectangleF(-20,-25,40,55),18,Color.FromArgb(186,116,152),Ink);
            using(var shape=Renderer.Pill(-20,-27,40,53,18))
            {
                var body=g.Save();
                g.SetClip(shape);
                using(var fill=new SolidBrush(Color.FromArgb(248,194,204)))
                {
                    g.FillRectangle(fill,-20,-27,40,53);
                    fill.Color=b.Lit("left")?Hot:Ivory;
                    g.FillRectangle(fill,-20,0,20,27);
                    fill.Color=b.Lit("right")?Hot:Ivory;
                    g.FillRectangle(fill,0,0,20,27);
                }
                g.Restore(body);
                using(var pen=new Pen(Ink,1.8f))
                {
                    g.DrawPath(pen,shape);
                    g.DrawLine(pen,0,4,0,26);
                }
            }
            int wheel=b.Lit("wheelUp")?-3:b.Lit("wheelDown")?3:0;
            int tilt=b.Lit("wheelLeft")?-2:b.Lit("wheelRight")?2:0;
            Box(g,new RectangleF(-4+tilt,8+wheel,8,13),4,
                b.Lit("middle")?Hot:wheel!=0 || tilt!=0?Gold:Color.FromArgb(244,170,182),Ink);
            using(var line=new Pen(Ink,1.2f))
                g.DrawLine(line,-2+tilt,14+wheel,2+tilt,14+wheel);
            // Two individual thumb buttons stay attached to the moving mouse.
            Key(g,new RectangleF(-31,-12,12,14),"2",b.Lit("x2"));
            Key(g,new RectangleF(-31,4,12,14),"1",b.Lit("x1"));
            g.Restore(save);
        }

    }
}
