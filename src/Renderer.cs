using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;

namespace ShinkuPet
{
    // All movement is anchored at the bottom center, so changing poses never
    // moves the desktop window. Sizes are in physical pixels.
    internal sealed class Renderer : IDisposable
    {
        private readonly Art art;
        private readonly Motion motion;
        private readonly Font font;
        public readonly int Size;
        public readonly Bitmap Frame;
        public readonly Bitmap Labels;
        public readonly GameDisplay Panel;
        private readonly Gaze gaze=new Gaze();
        public bool EyesMoving { get { return gaze.Moving; } }
        private readonly int unit;
        private string cached;
        private int lastIdleY = int.MinValue;
        private int cachedOutfit;
        private Bitmap sprite, work;
        private long lastStep=-1;
        public bool AnimatingPose { get; private set; }
        public bool Returning { get; private set; }

        public Renderer(Art art, Motion motion, int size)
        {
            this.art = art;
            this.motion = motion;
            Panel=new GameDisplay();
            Size = size;
            unit = Math.Max(22, (int)(size * .142));
            Frame = new Bitmap(size + size/4, size + size/4, PixelFormat.Format32bppPArgb);
            Labels = new Bitmap(Math.Max(220,Frame.Width), unit * 3 + 16, PixelFormat.Format32bppPArgb);
            font = new Font("Microsoft YaHei UI", unit * .55f, FontStyle.Bold, GraphicsUnit.Pixel);
        }

        internal static GraphicsPath Pill(RectangleF r)
        {
            return Pill(r.X,r.Y,r.Width,r.Height,r.Height/2);
        }

        internal static GraphicsPath Pill(float x,float y,float width,float height,float radius)
        {
            float h = radius*2;
            var path = new GraphicsPath();
            path.AddArc(x,y,h,h,180,90);
            path.AddArc(x+width-h,y,h,h,270,90);
            path.AddArc(x+width-h,y+height-h,h,h,0,90);
            path.AddArc(x,y+height-h,h,h,90,90);
            path.CloseFigure();
            return path;
        }

        public void DrawLabels(long t)
        {
            using (Graphics g = Graphics.FromImage(Labels))
            using (var sf = new StringFormat {Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center,FormatFlags=StringFormatFlags.NoWrap})
            {
                g.Clear(Color.Transparent);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                int i=0;
                foreach (var b in motion.Bubbles)
                {
                    double age = Math.Max(0, t - b.Born);
                    int alpha = (int)(255*Math.Min(1, Math.Max(0, (Motion.Lifetime-age)/470)));
                    float w = Math.Min(Labels.Width - 6, Math.Max(unit*1.1f, g.MeasureString(b.Text,font).Width+unit*.6f));
                    float space = Labels.Width-w-5;
                    float x = 2 + space * (b.Lane==0 ? .49f : b.Lane==1 ? .12f : .91f);
                    // Newest bubble sits closest to the head; separate rows prevent
                    // long key names from obscuring one another while typing quickly.
                    float y = Labels.Height - (motion.Bubbles.Count-i++) * (unit+3) - 1 - (float)Math.Min(5, age / 260);
                    var rect = new RectangleF(x,y,w,unit);
                    using (var path = Pill(rect))
                    using (var paper = new SolidBrush(Color.FromArgb(alpha,255,243,218)))
                    using (var border = new Pen(Color.FromArgb(alpha,211,145,106),Math.Max(1.25f,unit*.051f)))
                    using (var ink = new SolidBrush(Color.FromArgb(alpha,102,50,54)))
                    {
                        g.FillPath(paper,path);
                        g.DrawPath(border,path);
                        g.DrawString(b.Text,font,ink,rect,sf);
                    }
                }
            }
        }

        private static void Spark(Graphics g, float x, float y, float r, Color c)
        {
            PointF[] pts = new PointF[8];
            for (int i=0;i<8;i++)
            {
                double theta = Math.PI*i/4;
                double d = i%2==0 ? r : .34*r;
                pts[i] = new PointF(x+(float)(Math.Cos(theta)*d), y+(float)(Math.Sin(theta)*d*1.14));
            }
            using (var fill = new SolidBrush(c))
            using (var pen = new Pen(Color.White, Math.Max(1,r*.3f)))
            {
                pen.LineJoin = LineJoin.Round;
                g.DrawPolygon(pen,pts);
                g.FillPolygon(fill,pts);
            }
        }

        private static void Heart(Graphics g, float x, float y, float r)
        {
            using(var heart = new GraphicsPath())
            using(var fill = new SolidBrush(Color.FromArgb(248,90,124)))
            using(var pen = new Pen(Color.White, Math.Max(1,r*.22f)))
            {
                heart.AddBezier(x,y+r,x-2.2f*r,y-.38f*r,x-.65f*r,y-1.40f*r,x,y-.62f*r);
                heart.AddBezier(x,y-.62f*r,x+.65f*r,y-1.40f*r,x+2.2f*r,y-.38f*r,x,y+r);
                g.DrawPath(pen,heart);
                g.FillPath(fill,heart);
            }
        }

        private Bitmap Animate(Bitmap original,int outfit,string pose,float progress,bool lowering,float finish)
        {
            Bitmap basis=finish>=RestReturn.Close ? art.Get(outfit,"blink") :
                pose=="sip" ? art.Get(0,"tea") : original;
            if(work==null || work.Size!=basis.Size)
            {
                if(work!=null) work.Dispose();
                work=new Bitmap(basis.Width,basis.Height,PixelFormat.Format32bppPArgb);
            }
            using(var g=Graphics.FromImage(work))
            {
                g.Clear(Color.Transparent);
                g.DrawImage(basis,0,0,basis.Width,basis.Height);
                if(finish>=RestReturn.Close)
                    RestReturn.Draw(g,art,original,outfit,pose,finish);
                else if(pose=="love") HeartGift.Lift(g,original,outfit,progress);
                else if(pose=="study" || pose=="pout")
                    ReadingActions.Draw(g,original,pose,progress);
                else if(pose!="read")
                    IdleHands.Draw(g,basis,pose,progress,lowering);
            }
            return work;
        }

        private void Cache(string pose,int outfit,float progress,bool lowering,float finish,long step)
        {
            bool same=cached==pose && cachedOutfit==outfit;
            if (same && step==lastStep) return;
            Bitmap original = art.Get(outfit,pose);
            if(!same) gaze.Pose(original,outfit,pose);
            if(step>=0) original=Animate(original,outfit,pose,progress,lowering,finish);
            double scale = Size/(double)Math.Max(original.Width,original.Height);
            int w = Math.Max(1,(int)Math.Round(original.Width*scale));
            int h = Math.Max(1,(int)Math.Round(original.Height*scale));
            if(sprite==null || sprite.Width!=w || sprite.Height!=h)
            {
                if(sprite!=null) sprite.Dispose();
                sprite = new Bitmap(w,h,PixelFormat.Format32bppPArgb);
            }
            using(var g=Graphics.FromImage(sprite))
            using(var attr=new ImageAttributes())
            {
                g.Clear(Color.Transparent);
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                attr.SetWrapMode(WrapMode.TileFlipXY);
                g.DrawImage(original,new Rectangle(0,0,w,h),0,0,original.Width,original.Height,GraphicsUnit.Pixel,attr);
            }
            cached=pose;
            cachedOutfit=outfit;
            lastStep=step;
        }

        public bool Draw(int outfit,long t,bool labels=true,bool headset=true,Point? pointer=null)
        {
            if(motion.Board.Active)
            {
                AnimatingPose=false;
                Returning=false;
                gaze.Reset();
                lastIdleY=int.MinValue;
                return Panel.Draw(Frame,art,outfit,motion.Board,t,labels,headset);
            }
            Panel.Reset();
            float progress,finish;
            bool lowering;
            string pose=motion.Resolve(t,outfit,out progress,out lowering,out finish);
            if(pose=="mail") outfit=0;
            bool active = t<motion.Until && pose==motion.ActionName;
            string key = active ? motion.Direction : "";
            float s=Size;
            float lift = (float)(.008*s*(1-Math.Cos(t*.0022)));
            float shift=0, tilt=0;
            float p = active ? (float)(t-motion.Activity)/Math.Max(1,motion.Until-motion.Activity) : 0;
            if(active && pose=="love")
            {
                progress=p;
                if(outfit!=3) finish=Math.Max(0,(p-.64f)/.36f);
            }
            // The hands follow slightly behind the head. Reopen the eyes only
            // after the sleeves have settled, with gaze bound to the new pose.
            if(finish>0)
            {
                RestReturn.Settle(pose,finish,s,ref lift,ref tilt);
                if(finish>=RestReturn.Open) pose="idle";
            }
            bool moving=progress>=0 && (pose=="love" && outfit!=3 ||
                outfit==0 && (pose=="think" || pose=="pencil" || pose=="study" ||
                pose=="pout" || (pose=="tea" || pose=="sip") && IdleHands.CupMoving(pose,progress,lowering)));
            Returning=finish>0;
            AnimatingPose=moving || Returning;
            // Reuse the same artwork between gesture frames, even during rapid input.
            long step=finish>=RestReturn.Close && finish<RestReturn.Open ? t/20 :
                moving ? t/40 : -1;
            bool same=cached==pose && cachedOutfit==outfit && lastStep==step;
            Cache(pose,outfit,progress,lowering,finish,step);
            if(progress>=0 && outfit==0 && pose=="sleep")
                lift=.007f*s*(1-(float)Math.Cos(progress*Math.PI*2));
            if(progress>=0 && pose=="love" && outfit!=3)
                lift+=s*.022f*(float)Math.Sin(Math.PI*Math.Min(1,progress*2.2f));
            float arc = (float)Math.Sin(Math.PI*p);
            if (active)
            {
                if (pose=="jump") lift += s*(key=="Y"?.085f:.155f)*4*p*(1-p);
                if (pose=="type" || pose=="pad") lift += .021f*s*(1-(float)Math.Cos(p*Math.PI*4))*.5f;
                if (pose=="wheel") tilt=5*(float)Math.Sin(p*2*Math.PI);
                if (pose=="left") {shift-=s*.04f*arc;tilt=-4*arc;}
                if (pose=="right") {shift+=s*.025f*arc;tilt=3*arc;}
                if (pose=="surprise" || pose=="focus") shift+=s*.012f*(float)Math.Sin(p*5*Math.PI);
                int side = key.EndsWith("←") || key=="LT" || key=="LB" || key=="LS" ? -1 :
                           key.EndsWith("→") || key=="RT" || key=="RB" || key=="RS" ? 1 : 0;
                if (side!=0) {shift+=side*s*.042f*arc;tilt=side*(key.Contains("摇杆")?9:5)*arc;}
                if (key.EndsWith("↑")) lift+=.057f*s*arc;
                if (key.EndsWith("↓")) tilt-=4*arc;
            }
            if (motion.Dragging) tilt = (float)(Math.Sin(t*.012)*4);
            int x=(int)Math.Round((Frame.Width-sprite.Width)*.5+shift);
            int y=(int)Math.Round(Frame.Height-sprite.Height-lift-.026*s);
            bool look=gaze.Aim(finish>=RestReturn.Close && finish<RestReturn.Open ? null : pointer,x,y,Size,t);
            bool quiet=finish==0 && !active && !motion.Dragging && motion.TouchStart<0 && pose!="love";
            if(quiet && same && lastIdleY==y && !look) return false;
            lastIdleY=quiet ? y : int.MinValue;
            using(Graphics g=Graphics.FromImage(Frame))
            {
                g.Clear(Color.Transparent);
                g.SmoothingMode=SmoothingMode.AntiAlias;
                var state=g.Save();
                if (Math.Abs(tilt)<.1)
                {
                    g.DrawImageUnscaled(sprite,x,y);
                    g.TranslateTransform(x,y);
                }
                else
                {
                    g.TranslateTransform(x+sprite.Width/2f,y+sprite.Height/2f);
                    g.RotateTransform(tilt);
                    g.InterpolationMode=InterpolationMode.HighQualityBicubic;
                    g.DrawImage(sprite,-sprite.Width/2,-sprite.Height/2,sprite.Width,sprite.Height);
                    g.TranslateTransform(-sprite.Width/2,-sprite.Height/2);
                }
                if(outfit==0 && pose=="wheel" && key=="wheel")
                    CatHeadset.DrawHeadband(g,art.Get(0,"wheel"),Size);
                gaze.Paint(g,Size);
                g.Restore(state);

                float center=Frame.Width*.5f;
                float baseY=Frame.Height-s-lift-.026f*s;
                if (motion.TouchStart>=0 && t-motion.TouchStart>230 && !motion.Dragging || pose=="love")
                {
                    float phase=(float)(t%950)/950;
                    float pulse=RestReturn.Ease(Math.Min(phase,1-phase)/.16f);
                    float scale=s*pulse*(1-RestReturn.Ease(finish/RestReturn.Close));
                    if(scale>1)
                    {
                        Heart(g,center+s*.38f,baseY+s*(.19f-.26f*phase),scale*(.06f-.022f*phase));
                        Heart(g,center-s*.35f,baseY+s*(.045f+.12f*phase),scale*(.032f+.028f*phase));
                    }
                }
                if (active && (pose=="wink"||pose=="peek"||pose=="jump"||pose=="left"||pose=="focus"))
                    Spark(g,center+(pose=="focus"?.45f:-.44f)*s,baseY+s*(.65f-.13f*p),s*(.032f+.04f*arc),Color.FromArgb(255,86,117));
                if (active && (pose=="type"||pose=="wheel"||pose=="jump"||key=="RT"||key=="LT"))
                {
                    for(int side=-1;side<=1;side+=2)
                    using(var edge=new Pen(Color.White,.035f*s))
                    using(var line=new Pen(Color.FromArgb(255,153,54),.018f*s))
                    {
                        line.StartCap=line.EndCap=edge.StartCap=edge.EndCap=LineCap.Round;
                        float xx=center+side*s*.33f, yy=baseY+s*(.77f-.04f*arc);
                        for (int i=0;i<2;i++)
                        {
                            float a=xx+side*i*.052f*s, b=yy+i*.047f*s;
                            foreach(var pen in new[]{edge,line})
                                g.DrawLine(pen,a,b,a+side*(.022f+.022f*i)*s,b-(.052f-.02f*i)*s);
                        }
                    }
                }
            }
            return true;
        }

        public void Dispose()
        {
            Panel.Dispose();
            gaze.Dispose();
            if(sprite!=null) sprite.Dispose();
            if(work!=null) work.Dispose();
            Frame.Dispose();
            Labels.Dispose();
            font.Dispose();
        }
    }
}
