using System;
using System.Drawing;
using System.Drawing.Drawing2D;
namespace ShinkuPet
{
    internal sealed partial class GameDisplay
    {
        private static readonly Color Contour=Color.FromArgb(65,19,32);
        // Local palm coordinates are shared by the silhouette and its folds.
        private struct Palm {
            public float X,Y,C,S;
            public PointF P(float x,float y) {return new PointF(X+C*x+S*y,Y+C*y-S*x);}
            public void Curve(GraphicsPath p,float x,float y,float u,float v,float a,float b) {
                p.AddBezier(p.GetLastPoint(),P(x,y),P(u,v),P(a,b));
            }
        }
        // Coordinates stay in the artwork's 320 px space. The first point
        // follows the outer shoulder line. The other sits inside the armhole.
        private struct Seam {
            public float OuterX,OuterY,InnerX,InnerY;
            internal Seam(float a,float b,float c,float d) {OuterX=a; OuterY=b; InnerX=c; InnerY=d;}
        }
        private static Seam SleeveAt(int outfit,bool far){
            if(far) {
                if(outfit==1)return new Seam(137.6f,204.4f,138.6f,215.1f);
                if(outfit==2)return new Seam(138.4f,202.45f,138.6f,216.9f);
                if(outfit==Art.Christmas)return new Seam(130.9f,214.1f,135.7f,222.5f);
                return new Seam(132.1f,207.1f,137.6f,215.1f);
            }
            if(outfit==1)return new Seam(212.8f,212,185.3f,217.2f);
            if(outfit==2)return new Seam(211.2f,211,180.4f,223.8f);
            if(outfit==Art.Christmas)return new Seam(209.7f,214.2f,183.8f,221.5f);
            return new Seam(211.9f,211.1f,183.9f,218.5f);
        }
        private static void Trim(Graphics g,Palm t,float radius,bool fur) {
            var s=g.Save();g.TranslateTransform(t.X,t.Y);
            g.RotateTransform(-(float)Math.Atan2(t.S,t.C)*57.29578f);
            g.ScaleTransform(radius/17.5f,1);
            using(var border=new Pen(Contour,1.38f){LineJoin=LineJoin.Round})
            using(var band=new GraphicsPath())
            using(var cream=new LinearGradientBrush(new Point(0,-19),new Point(0,-1),
               fur?Color.FromArgb(255,250,235):Color.FromArgb(255,252,255),
               fur?Color.FromArgb(255,216,215):Color.FromArgb(231,209,227))) {
                if(fur){
                    band.AddBezier(-17.5f,-3,-19,-9,-16,-13,-12,-12);
                    band.AddBezier(-12,-12,-11,-16,-7,-17,-4,-15);
                    band.AddBezier(-4,-15,-2,-20,4,-19,6,-15);
                    band.AddBezier(6,-15,10,-17,13,-14,13,-12);
                    band.AddBezier(13,-12,17,-12,19,-8,17.5f,-3);
                } else band.AddBezier(-17.5f,-3,-18,-17.5f,18,-17.5f,17.5f,-3);
                band.AddBezier(17.5f,-3,11,-10,-11,-10,-17.5f,-3);
                band.CloseFigure();g.FillPath(cream,band);g.DrawPath(border,band);
                if(!fur) {
                    using(var button=new SolidBrush(Color.FromArgb(164,69,97))) g.FillEllipse(button,9,-10.6f,2.25f,2.25f);
                }
            }
            g.Restore(s);
        }
        private static float Limit(float a,float min,float max){return Math.Max(min,Math.Min(max,a));}
        private static PointF Mix(PointF a,PointF b,float k) {
            return new PointF(a.X+(b.X-a.X)*k,a.Y+(b.Y-a.Y)*k);
        }
        private static PointF Along(PointF join, PointF previous, float length){
            float x=join.X-previous.X,y=join.Y-previous.Y;
            float n=Math.Max(.1f,(float)Math.Sqrt(x*x+y*y));
            return new PointF(join.X+length*x/n,join.Y+length*y/n);
        }
        private void ReachOverDesk(Graphics g,int outfit,PointF target,bool far,float lift)
        {
            bool winter=outfit==Art.Christmas,shirt=outfit==2,cloth=shirt||winter;
            Seam joint=SleeveAt(outfit,far);
            float sign=far?-1:1;
            float sx=joint.OuterX,sy=joint.OuterY+lift;
            float d=sign*(target.X-sx),h=target.Y-sy;
            float nx=(joint.InnerX-sx)*sign,ny=joint.InnerY-joint.OuterY;
            var saved=g.Save();g.TranslateTransform(sx,sy);g.ScaleTransform(sign,1);
            float across=QuietMotion.Ease((-(d+(far?0:14))+5)/38);
            float outwards=QuietMotion.Ease((d+(far?0:14)-4)/42);
            float radius=far?11.65f:12.8f;
            float cuff=cloth?(far?16:17.5f):radius-.8f;
            float direction=(float)Math.Atan2(d+(far?-10:8),Math.Max(h-22,14));
            float skew=Limit(direction*.59f,-.49f,.49f);
            float sn=(float)Math.Sin(skew),cs=(float)Math.Cos(skew);
            Palm palm=new Palm{X=d-4*sn,Y=h-10.65f,C=cs,S=sn};
            var a=palm.P(cuff,-3);var b=palm.P(-cuff,-3);
            float span=(float)Math.Sqrt((a.X*a.X)+(a.Y*a.Y));
            float upper=Limit(span*.38f,9,far?15:21);
            float u=far?1:.13f+outwards*.15f;
            float v=far?.08f:.94f;
            float turn=direction*.83f;
            float dx=(float)Math.Sin(turn),dy=(float)Math.Cos(turn);
            float ext=Limit(span*.38f,7,31);
            float arc=across*(far?8:12);
            var p0=new PointF(0,0);
            var p1=new PointF(u*upper, v*upper+arc);
            var p2=new PointF(a.X-dx*ext+cs*(1+across*5),a.Y-dy*ext-sn*(1+across*4)+arc*.41f);
            if(far){
                p2.Y+=5.2f*outwards;
                p2.X-=4*outwards;
            }
            float innerLen=(float)Math.Sqrt((b.X-nx)*(b.X-nx)+(b.Y-ny)*(b.Y-ny));
            float inner=Limit(innerLen*.36f,2.5f,24);
            var q1=new PointF(b.X-dx*inner-cs*.4f,b.Y-dy*inner+sn*.4f+2.7f*outwards);
            var q2=new PointF(nx+(far?2:-.75f)+outwards*1.8f,ny+inner*(1-across*.84f));
            // When the far hand crosses the chest, let the elbow lead the
            // wrist. Maintain the width through the bend at the inner keys.
            if(far && across>0)
            {
                p1.X+=3*across;
                p1.Y+=4*across;
                p2.Y+=2*across;
                q1.Y-=2*across;
                q2.X-=5*across;
                q2.Y-=2*across;
            }
            var q3=new PointF(nx,ny);
            // The far deltoid rounds forward under the collar. Shorten the
            // curved section as the elbow straightens on the outside keys.
            using(var silhouette=new GraphicsPath())
            using(var insideLine=new GraphicsPath()){
                if(far){
                    float reach=QuietMotion.Ease((d+8)/38);
                    var one=Mix(p0,p1,.34f);var two=Mix(p1,p2,.34f);var three=Mix(p2,a,.34f);
                    var start=Mix(one,two,.34f);var end=Mix(two,three,.34f);
                    var jointPoint=Mix(start,end,.34f);
                    float bend=reach*(1-.35f*QuietMotion.Ease((d-48)/25));
                    jointPoint.X-=1.15f*bend; jointPoint.Y+=2.3f*bend;
                    start.X-=1.05f*bend;start.Y+=.55f*bend;
                    end.X-=1.35f*bend;end.Y+=5.7f*bend;
                    one.Y-=.45f*bend;
                    silhouette.AddBezier(p0,one,start,jointPoint);
                    silhouette.AddBezier(jointPoint,end,three,a);
                    q1.Y+=1.55f*bend;q2.Y+=1.1f*bend;
                    if(!cloth){q1.X-=.7f*bend;q2.X-=.9f*bend;}
                }else silhouette.AddBezier(p0,p1,p2,a);
                if(cloth){
                    palm.Curve(silhouette,cuff-1,-3,radius,-4,radius,-3);
                    palm.Curve(silhouette,radius+.95f,4.5f,radius-3.7f,10.8f,.35f,10.8f);
                    palm.Curve(silhouette,-radius+4,10.8f,-radius-.65f,5,-radius,-3);
                    palm.Curve(silhouette,-radius,-4,-cuff+1,-3,-cuff,-3);
                }else{
                    // Continue both wrist tangents through the rounded palm,
                    // including a folded elbow when reaching across the chest.
                    var tip=palm.P(0,10.8f);
                    var ta=Along(a,p2,7.7f);var tb=Along(b,q1,7.2f);
                    silhouette.AddBezier(a,ta,palm.P(radius*.61f,10.8f),tip);
                    silhouette.AddBezier(tip,palm.P(-radius*.61f,10.8f),tb,b);
                }
                insideLine.AddBezier(b,q1,q2,q3);
                silhouette.AddPath(insideLine,true);
                using(var shape=(GraphicsPath)silhouette.Clone()){
                    if(!far && !winter)shape.AddBezier(nx,ny,nx+3,ny-4,-3,-2,0,0);
                    shape.CloseFigure();
                    var shadow=g.Save();
                    g.SetClip(new RectangleF(-130,Math.Max(14,h-29),260,70),CombineMode.Intersect);
                    using(var contact=new SolidBrush(Color.FromArgb((int)(24+17*QuietMotion.Ease((h-38)/18)),54,13,42))){
                        g.TranslateTransform(-.35f,2.1f);
                        g.FillPath(contact,shape);
                    }
                    g.Restore(shadow);
                    var skinTop=Color.FromArgb(253,222,212);
                    var top=shirt?Color.FromArgb(244,231,240):winter?Color.FromArgb(193,31,55):skinTop;
                    var mid=shirt?Color.FromArgb(248,238,246):winter?Color.FromArgb(198,34,59):Color.FromArgb(255,239,232);
                    var end=shirt?Color.FromArgb(229,204,223):winter?Color.FromArgb(149,9,44):Color.FromArgb(255,221,209);
                    using(var fill=new LinearGradientBrush(new PointF(0,-5),new PointF(0,h+2),top,end)){
                        fill.WrapMode=WrapMode.TileFlipXY;
                        fill.InterpolationColors=new ColorBlend{Positions=new[]{0f,.20f,.68f,1f},Colors=new[]{top,top,mid,end}};
                        g.FillPath(fill,shape);
                    }
                    var clip=g.Save();g.SetClip(shape,CombineMode.Intersect);
                    using(var shade=new Pen(winter?Color.FromArgb(108,95,5,37):shirt?Color.FromArgb(82,161,118,157):Color.FromArgb(90,242,154,137),4.4f){
                       StartCap=LineCap.Round,EndCap=LineCap.Round})g.DrawPath(shade,insideLine);
                    // Short shadows just under the armholes, soft ridges on fabric
                    // and a tapered inner crease on the two sleeveless outfits.
                    using(var fold=new GraphicsPath())
                    using(var shade=new SolidBrush(winter?Color.FromArgb(118,103,6,37):shirt?
                         Color.FromArgb(116,192,142,171):Color.FromArgb(97,240,139,128))) {
                        if(far){
                            fold.AddBezier(-7,-1,-2,-2,2,0,5,1);
                            fold.AddBezier(5,1,1,3,1,7,nx+1,ny+4);
                            fold.AddLine(nx+1,ny+4,-10,10);
                        }else{
                            fold.AddBezier(nx-.7f,ny-3,nx+2,ny-1,nx+3,ny-1,nx+4,ny-4);
                            fold.AddBezier(nx+4,ny-4,nx+2,ny+1,nx+1,ny+2,nx,ny+4);
                            fold.AddBezier(nx,ny+4,nx+.05f,ny+1,nx-.9f,ny,nx-.7f,ny-3);
                        }
                        g.FillPath(shade,fold);
                        if(cloth){
                            float mx=(a.X+3*p2.X+3*p1.X)/8, my=(a.Y+3*p2.Y+3*p1.Y)/8;
                            fold.Reset();
                            fold.AddBezier(mx+1,my-1,mx-3,my+1,mx-5,my+3,mx-10,my+2);
                            fold.AddBezier(mx-10,my+2,mx-5,my+5,mx-3,my+4,mx+1,my+4);
                            g.FillPath(shade,fold);
                        }
                    }
                    if(cloth) {
                        using(var hand=new GraphicsPath())
                        using(var flesh=new LinearGradientBrush(palm.P(0,-8),palm.P(0,12),Color.FromArgb(255,224,213),Color.FromArgb(255,242,232))) {
                            hand.AddBezier(palm.P(-cuff,-3),palm.P(-11,-11),palm.P(11,-11),palm.P(cuff,-3));
                            hand.AddLine(palm.P(cuff,-3),palm.P(28,18));hand.AddLine(palm.P(28,18),palm.P(-28,18));hand.CloseFigure();
                            g.FillPath(flesh,hand);
                        }
                        using(var fold=new Pen(winter?Color.FromArgb(95,107,12,32):Color.FromArgb(100,187,137,175),1.2f){
                            StartCap=LineCap.Round,EndCap=LineCap.Round}) {
                            g.DrawBezier(fold,palm.P(-12,-8),palm.P(-12,-14),palm.P(-10,-15),palm.P(-9,-18));
                            g.DrawBezier(fold,palm.P(12,-8),palm.P(11,-11),palm.P(10,-13),palm.P(8,-14));
                        }
                    }
                    using(var light=new SolidBrush(Color.FromArgb(151,255,255,255)))g.FillEllipse(light,palm.X+2,palm.Y+1,4.4f,2.3f);
                    g.Restore(clip);
                    using(var outline=new Pen(Contour,1.52f){LineJoin=LineJoin.Round,StartCap=LineCap.Round,EndCap=LineCap.Round})
                        g.DrawPath(outline,silhouette);
                    if(shirt && far){
                        using(var stitch=new Pen(Color.FromArgb(179,126,154),.85f))
                            g.DrawBezier(stitch,5.2f,1.2f,.3f,4,0,9,nx+1,ny+1.4f);
                    }
                    if(cloth)Trim(g,palm,cuff,winter);
                }
            }
            g.Restore(saved);
        }
    }
}
