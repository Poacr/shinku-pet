using System.Drawing;
using System.Drawing.Drawing2D;

namespace ShinkuPet
{
    internal sealed partial class GameDisplay
    {
        private static void Desk(Graphics g)
        {
            // A single table edge joins the keyboard to the stitched mouse mat.
            Box(g,new RectangleF(2,226,316,92),14,Ivory,Ivory);
            Box(g,new RectangleF(4,229,312,87),12,Color.FromArgb(190,109,113),Ink);
            Box(g,new RectangleF(4,227,312,84),12,Color.FromArgb(255,217,186),Ink);
            Box(g,new RectangleF(204,229,108,79),10,Color.FromArgb(79,57,89),Ink);
            using(var stitching=Renderer.Pill(207,232,102,73,8))
            using(var pen=new Pen(Color.FromArgb(186,139,167),1.1f))
            {
                pen.DashPattern=new[]{3f,3f};
                g.DrawPath(pen,stitching);
            }
            using(var thread=new SolidBrush(Color.FromArgb(151,115,151)))
            {
                Star(g,thread,299,242,5);
                Star(g,thread,291,248,2.5f);
                Star(g,thread,217,295,4);
            }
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
            g.TranslateTransform(MouseCenter.X,MouseCenter.Y);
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
            Key(g,new RectangleF(-27,-12,12,14),"2",b.Lit("x2"));
            Key(g,new RectangleF(-27,4,12,14),"1",b.Lit("x1"));
            g.Restore(save);
        }

        private void Grip(Graphics g,GameInput b)
        {
            var save=g.Save();
            g.TranslateTransform(MouseCenter.X,MouseCenter.Y-5);
            float l=b.Lit("left")?6:0;
            float r=b.Lit("right")?6:0;
            float thumb=b.Lit("x1")?6:b.Lit("x2")?-2:0;
            using(var hand=new GraphicsPath())
            {
                hand.AddBezier(-15,-7,-14,-27,12,-26,16,-11);
                hand.AddBezier(16,-11,23,1,18,8,14,4);
                hand.AddBezier(14,4,14,12+r,4,12+r,4,5+r);
                hand.AddBezier(4,5+r,2,6,0,6,0,3);
                hand.AddBezier(0,3,-1,5,-3,6,-4,6+l);
                hand.AddBezier(-4,6+l,-6,13+l,-14,10+l,-13,2);
                hand.AddBezier(-13,2,-16,5+thumb,-21,thumb,-15,-7);
                hand.CloseFigure();
                Surface(g,hand,Color.FromArgb(255,249,233),Color.FromArgb(255,207,190),1.9f);
            }
            using(var crease=new Pen(Color.FromArgb(137,67,71),1.25f))
            {
                crease.StartCap=crease.EndCap=LineCap.Round;
                g.DrawLine(crease,-13,2,-12,-4);
                g.DrawLine(crease,0,3,0,-5);
                g.DrawLine(crease,14,4,13,-3);
            }
            g.Restore(save);
        }
    }
}
