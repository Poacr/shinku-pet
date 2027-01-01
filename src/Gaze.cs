using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace ShinkuPet
{
    // A pair of stationary eye openings, in the original 320px sprite space.
    // Only the irises and reflections inside them move. Each pose owns the
    // shape of its upper lid, including the one open eye of a wink.
    internal sealed class Gaze : IDisposable
    {
        private sealed class Eye : IDisposable
        {
            private readonly GraphicsPath opening=new GraphicsPath();
            private readonly TextureBrush iris;
            private readonly LinearGradientBrush white;
            private readonly int x,y;

            public Eye(Bitmap art,int cx,int top,bool right,bool narrow,bool casual)
            {
                x=cx-36; y=top-10;
                // Allow the irises room inside the casual lenses without shifting
                // the lashes, bridge or the thin frames underneath.
                if(casual && !narrow)
                {
                    opening.AddBezier(-26,17,-23,5,-8,-2,4,1);
                    opening.AddBezier(4,1,14,2,21,9,21,18);
                    opening.AddBezier(21,18,21,31,12,40,2,40);
                    opening.AddBezier(2,40,-13,40,-26,32,-26,17);
                }
                else if(narrow)
                {
                    opening.AddBezier(-28,5,-22,-3,-1,-2,14,7);
                    float bottom=casual ? 35 : 34;
                    opening.AddBezier(14,7,24,23,12,bottom,2,bottom);
                    opening.AddBezier(2,bottom,-15,bottom,-28,25,-28,5);
                }
                else
                {
                    opening.AddBezier(-27,17,-22,4,-8,-3,4,1);
                    opening.AddBezier(4,1,13,2,17,7,18,15);
                    opening.AddBezier(18,15,21,30,12,39,2,39);
                    opening.AddBezier(2,39,-14,39,-28,32,-27,17);
                }
                opening.CloseFigure();
                using(var matrix=new Matrix(right?-1:1,0,0,1,cx,top))
                    opening.Transform(matrix);

                // Keep the shadow stationary beneath the lid. Continue the
                // dark upper edge of the iris for downward glances.
                white=new LinearGradientBrush(new Point(0,top-2),new Point(0,top+43),
                    Color.FromArgb(195,175,196),Color.White);
                white.InterpolationColors=new ColorBlend {
                    Colors=new[]{Color.FromArgb(195,175,196),Color.White,Color.White},
                    Positions=new[]{0f,.49f,1f}
                };
                using(var layer=new Bitmap(72,64,PixelFormat.Format32bppPArgb))
                {
                    using(var g=Graphics.FromImage(layer))
                    {
                        g.TranslateTransform(-x,-y);
                        g.SmoothingMode=SmoothingMode.AntiAlias;
                        using(var outline=new GraphicsPath())
                        using(var red=new SolidBrush(Color.FromArgb(99,20,39)))
                        using(var original=new TextureBrush(art))
                        {
                            outline.AddEllipse(cx-17.5f,top-(narrow?8:6),35,narrow?42:44);
                            g.FillPath(red,outline);
                            g.SetClip(outline);
                            g.FillPath(original,opening);
                        }
                    }
                    iris=new TextureBrush(layer,WrapMode.Clamp);
                }
            }

            public void Reflect(Graphics g,TextureBrush sheen) { g.FillPath(sheen,opening); }

            public void Paint(Graphics g,float dx,float dy)
            {
                iris.ResetTransform();
                iris.TranslateTransform(x+dx,y+dy);
                g.FillPath(white,opening);
                g.FillPath(iris,opening);
            }

            public void Dispose() { white.Dispose(); iris.Dispose(); opening.Dispose(); }
        }

        // Horizontal centre and upper edge of each iris. Coordinates are
        // specific to the artwork, not the window size or display DPI.
        private static readonly int[,] Positions={
            // idle               peek           typing             wheel
            {132,143,205,134,  130,146,0,0,  130,152,202,151,  130,140,205,133},
            {132,150,207,141,  129,152,0,0,  129,156,202,154,  129,149,206,142},
            {132,154,205,145,  130,156,0,0,  131,159,201,157,  131,151,206,145},
            {131,148,206,139,  129,151,0,0,  128,156,202,154,  129,148,206,141}
        };

        private Eye left,right;
        private bool casual,reflect;
        private TextureBrush sheen;
        private int canvas;
        private float centerX,centerY;
        private float gazeX,gazeY;
        private int dx,dy;
        private long lastTime=-1;
        private Point? restingAt;
        private long stillSince;
        private long nextGlance;
        private bool glance;
        private readonly Random timing=new Random(Guid.NewGuid().GetHashCode());
        private bool reading;
        public bool Moving {get; private set;}

        public void Pose(Bitmap art,int outfit,string pose,bool glasses=true)
        {
            FreeEyes();
            casual=outfit==2;
            reflect=casual && glasses;
            reading=pose=="read";
            if(outfit==3) return;
            canvas=art.Width;
            if(Art.ReactionColumn(pose)>=0) pose="idle";
            if(pose=="read")
            {
                Open(art,131,166,205,162,true,pose);
                return;
            }
            int n;
            switch(pose)
            {
                case "idle": n=0;break;
                case "peek": n=4;break;
                case "type": n=8;break;
                case "wheel": n=12;break;
                default: return;
            }
            int row=outfit==Art.Christmas ? 3 : outfit;
            Open(art,Positions[row,n],Positions[row,n+1],Positions[row,n+2],Positions[row,n+3],pose=="type",pose);
        }

        private void Open(Bitmap art,int x1,int y1,int x2,int y2,bool narrow,string pose)
        {
            if(reflect)
            {
                // Clip the stationary lens layer to the two moving eye openings.
                using(var layer=new Bitmap(canvas,canvas,PixelFormat.Format32bppPArgb))
                {
                    using(var surface=Graphics.FromImage(layer))
                    {
                        int margin=canvas-320;
                        surface.TranslateTransform(margin/2,margin);
                        CasualFrames.Glass(surface,pose);
                    }
                    sheen=new TextureBrush(layer,WrapMode.Clamp);
                }
            }
            // The beret and Christmas hat need headroom above the original art.
            int pad=canvas-320;
            x1+=pad/2; y1+=pad;
            if(x2!=0) { x2+=pad/2; y2+=pad; }
            left=new Eye(art,x1,y1,false,narrow,casual);
            if(x2!=0) right=new Eye(art,x2,y2,true,narrow,casual);
            centerX=x2==0 ? x1+36 : (x1+x2)*.5f;
            centerY=y2==0 ? y1+16 : (y1+y2)*.5f+18;
        }

        public void Reset()
        {
            lastTime=-1; gazeX=gazeY=dx=dy=0; Moving=false;
        }

        public bool Aim(Point? pointer,int originX,int originY,int size,long t,PointF? attention=null)
        {
            bool wasActive=lastTime>=0;
            int oldX=dx,oldY=dy;
            // Measure stillness in window coordinates. Breathing must never
            // count as cursor travel, and a blink must not restart the wait.
            bool pointerMoved=pointer!=restingAt;
            if(pointerMoved)
            {
                restingAt=pointer;
                // Arm the occasional glance on a new stop. Avoid re-rolling
                // while the mouse is moving and while the pet is blinking.
                stillSince=t;
                glance=pointer.HasValue && t>=nextGlance;

            }
            if((!pointer.HasValue && !attention.HasValue) || left==null) Reset();
            else
            {
                Point pt=pointer.GetValueOrDefault();
                double vx=(pt.X-originX)*(double)canvas/size-centerX;
                double vy=(pt.Y-originY)*(double)canvas/size-centerY;
                // Continuous near the face, bounded even on a second monitor.
                double length=Math.Sqrt(vx*vx+vy*vy+180*180);
                float still=t-stillSince;
                float follow=1-QuietMotion.Ease((still-3250)/1130f);
                if(glance && !attention.HasValue && still>=5360)
                {
                    if(nextGlance<=t) nextGlance=t+timing.Next(20000,46000);
                    follow+=.65f*QuietMotion.Ease((still-5360)/290f)*(1-QuietMotion.Ease((still-6040)/550f));
                    if(still>=6590) glance=false;
                }
                float targetX=attention.HasValue ? attention.Value.X : follow*(float)(vx*(casual?4.45:6.8)/length);
                float targetY=attention.HasValue ? attention.Value.Y : follow*(float)(vy*(casual?2.95:4.5)/length);
                // Repaint a changed accessory without advancing the gaze twice.
                // A new mouse sample can still arrive in the same millisecond.
                long elapsed=pointerMoved ? Math.Max(1,t-lastTime) : t-lastTime;
                float blend=lastTime<0 || t<lastTime || t-lastTime>150 ? 1 :
                    (float)(1-Math.Exp(-elapsed/(attention.HasValue?36.0:66.0)));
                lastTime=t;
                gazeX+=(targetX-gazeX)*blend;
                gazeY+=(targetY-gazeY)*blend;
                Moving=Math.Abs(gazeX-targetX)+Math.Abs(gazeY-targetY)>.055f;
                if(!Moving) { gazeX=targetX; gazeY=targetY; }
                dx=(int)Math.Round(gazeX*8); dy=(int)Math.Round(gazeY*8);
            }
            return wasActive!=(lastTime>=0) || dx!=oldX || dy!=oldY;
        }

        public void Paint(Graphics g,int size)
        {
            if(left==null || lastTime<0) return;
            var save=g.Save();
            g.ScaleTransform(size/(float)canvas,size/(float)canvas);
            if(reading)
            {
                // The top edges of the open book sit in front of the irises.
                int pad=canvas-320;
                using(var area=new GraphicsPath())
                {
                    area.AddLine(70+pad/2,120+pad,70+pad/2,198+pad);
                    area.AddBezier(70+pad/2,198+pad,110+pad/2,195+pad,143+pad/2,199+pad,166+pad/2,214+pad);
                    area.AddBezier(166+pad/2,214+pad,189+pad/2,197+pad,217+pad/2,195+pad,255+pad/2,196+pad);
                    area.AddLine(255+pad/2,196+pad,255+pad/2,120+pad);
                    g.SetClip(area,CombineMode.Intersect);
                }
            }
            g.InterpolationMode=InterpolationMode.HighQualityBicubic;
            left.Paint(g,dx/8f,dy/8f);
            if(right!=null) right.Paint(g,dx/8f,dy/8f);
            if(sheen!=null)
            {
                left.Reflect(g,sheen);
                if(right!=null) right.Reflect(g,sheen);
            }
            g.Restore(save);
        }

        private void FreeEyes()
        {
            if(left!=null) left.Dispose();
            if(right!=null) right.Dispose();
            left=right=null;
            if(sheen!=null) sheen.Dispose();
            sheen=null;
        }

        public void Dispose() { FreeEyes(); }
    }
}
