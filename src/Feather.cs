using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace ShinkuPet
{
    // The base of the quill ends on the raised fingertip. All coordinates are
    // local to the 320-unit body, independent of beret and Santa hat padding.
    internal static class Feather
    {
        public const int Duration=5400;
        public const float Reach=.55f;
        public static PointF Tip(float u,int outfit)
        {
            float v=QuietMotion.Ease(u/.715f),w=1-v;
            float drift=(float)Math.Sin(v*3.8*Math.PI)*27f*(float)Math.Sin(Math.PI*v);
            float y=outfit==1 ? 207 : outfit==2 ? 211 : outfit==4 ? 204 : 203;
            return new PointF(110-67*w+drift, y-(y+6)*w);
        }

        public static void Paint(Graphics g,float u,int outfit)
        {
            float opacity=QuietMotion.Ease(u/.08f)*QuietMotion.Ease((1-u)/.1f);
            if(opacity<=0) return;
            PointF tip=Tip(u,outfit);
            float fall=1-QuietMotion.Ease(u/.72f);
            float turn=fall*(float)Math.Sin(u*17+1)*40;
            float settle=u<.715f ? 0 : (float)(Math.Sin((u-.715)*31)*Math.Exp(-12*(u-.715))*11);
            int a=(int)(255*opacity);
            var saved=g.Save();
            g.TranslateTransform(tip.X,tip.Y);
            g.RotateTransform(-13+turn+settle);
            using(var path=new GraphicsPath())
            using(var down=new LinearGradientBrush(new PointF(-32,-30),new PointF(-15,-10),
                Color.FromArgb(a,255,255,255),Color.FromArgb(a,203,207,252)))
            using(var border=new Pen(Color.FromArgb(a,115,92,137),1.35f){LineJoin=LineJoin.Round})
            using(var shaft=new Pen(Color.FromArgb(a,255,253,251),2){EndCap=LineCap.Round})
            {
                path.AddBezier(-5,-5,-13,-5,-18,-5,-25,-9);
                path.AddLine(-25,-9,-19,-10);
                path.AddBezier(-19,-10,-29,-10,-39,-20,-41,-39);
                path.AddBezier(-41,-39,-35,-30,-29,-33,-19,-26);
                path.AddLine(-19,-26,-17,-21);
                path.AddLine(-17,-21,-17,-25);
                path.AddBezier(-17,-25,-10,-21,-8,-15,-7,-10);
                path.AddBezier(-7,-10,-6,-12,-6,-12,-6,-15);
                path.AddBezier(-6,-15,-3,-12,-4,-8,-5,-5);
                g.FillPath(down,path);
                g.DrawPath(border,path);
                g.DrawBezier(border,-37,-34,-28,-16,-12,-16,1,0);
                g.DrawBezier(shaft,-37,-34,-28,-17,-12,-17,0,-1);
            }
            g.Restore(saved);
        }
    }
}
