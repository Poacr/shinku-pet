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
        private readonly LifeScenes life=new LifeScenes();
        private StudyGlasses study;
        private bool settledStudy;
        private bool cachedBeret;
        internal bool NextFeatherRight {get; set;}
        private long previousPress=-1;
        private bool repeating;
        private string lastAction;
        private long lastDraw=-1000, arrival=-1000;
        private float lastShift,lastTilt,lastLift,holdX,holdA,holdY;

        // Retain the outgoing pose's transform only. The next gesture owns
        // its hands from frame one, including on immediate button repeats.
        private void Join(string pose,long t,ref float shift,ref float tilt,ref float lift)
        {
            long press=(pose=="wheel" || Art.ReactionColumn(pose)>=0) ? motion.Activity : -1;
            if(t<lastDraw || t-lastDraw>180 || pose!=lastAction || press!=previousPress)
            {
                bool join=lastAction!=null && t>=lastDraw && t-lastDraw<=180 &&
                    (pose=="type" || pose=="wheel" || Art.ReactionColumn(pose)>=0 ||
                     lastAction=="type" || lastAction=="wheel" || Art.ReactionColumn(lastAction)>=0);
                repeating=join && pose==lastAction && previousPress!=press;
                previousPress=press;
                arrival=t;
                holdX=join?lastShift-shift:0;
                holdA=join?lastTilt-tilt:0;
                holdY=join?lastLift-lift:0;
                if(repeating) {holdX=lastShift;holdA=lastTilt;holdY=lastLift;}
                lastAction=pose;
            }
            float tail=1-QuietMotion.Ease((t-arrival)/168f);
            // Repeated restarts must stay within the range of a single
            // press even at very high click rates.
            if(repeating) { shift*=1-tail;tilt*=1-tail;lift*=1-tail; }
            shift+=tail*holdX;
            tilt+=tail*holdA;
            lift+=tail*holdY;
            if(tail>0 && (holdX!=0 || holdA!=0 || holdY!=0)) AnimatingPose=true;
            lastShift=shift;lastTilt=tilt;lastLift=lift;lastDraw=t;
        }
        private readonly Font font;
        public readonly int Size;
        public readonly Bitmap Frame;
        public readonly Bitmap Labels;
        public readonly GameDisplay Panel;
        private readonly Gaze gaze=new Gaze();
        private readonly Feather plume=new Feather();
        public bool EyesMoving { get { return gaze.Moving; } }
        private readonly int unit;
        private string cached;
        private int lastIdleY = int.MinValue;
        private int cachedOutfit;
        private bool cachedGlasses;
        private Bitmap sprite, work, native;
        private int drawWidth, drawHeight;
        // Render each breathing offset from the original. Re-filtering an
        // already scaled sprite softens eyelashes and makes ink widths pulse.
        private const int Phases=4;
        private readonly Bitmap[] offsets=new Bitmap[Phases];
        private int validOffsets;
        private long lastStep=-1;
        private int lastBend,lastFlex;
        public bool AnimatingPose { get; private set; }
        public bool FloatingHearts { get; private set; }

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

        private Bitmap Animate(Bitmap original,int outfit,string pose,float progress,int bend,int flex,int step)
        {
            bool winterNative=outfit==Art.Christmas && (pose=="type" || original.Width==Art.ReactionSize);
            int dim=winterNative ? SantaHat.CanvasWidth(original.Width) : original.Width;
            int height=winterNative ? dim : original.Height;
            if(work==null || work.Width!=dim || work.Height!=height)
            {
                if(work!=null) work.Dispose();
                work=new Bitmap(dim,height,PixelFormat.Format32bppPArgb);
            }
            if(winterNative)
                SantaHat.Dress(work,original,pose,bend/32f);
            else if(outfit==Art.Christmas)
                art.DrawWinter(work,pose,bend/32f);
            else using(var g=Graphics.FromImage(work))
            {
                g.Clear(Color.Transparent);
                g.DrawImage(original,0,0,original.Width,original.Height);
                if(outfit==0 && GestureDetails.End(pose)>0)
                    GestureDetails.Draw(g,original,pose,progress);
            }
            if(pose=="type" && outfit!=3) DesktopTyping.Draw(work,outfit,step);
            if(flex!=0)
            {
                if(pose=="left" || pose=="right" || pose=="point" || pose=="cheer")
                    QuietMotion.ClickAccessories(work,outfit,flex);
                else QuietMotion.Accessories(work,outfit,flex,pose=="sleep");
            }
            return work;
        }

        // Scale and tilt in one pass. Native borrows an Art texture or work,
        // never a pre-scaled breathing frame.
        private void DrawNative(Graphics g)
        {
            using(var attr=new ImageAttributes())
            {
                g.InterpolationMode=InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode=PixelOffsetMode.Half;
                attr.SetWrapMode(WrapMode.TileFlipXY);
                g.DrawImage(native,new Rectangle(0,0,drawWidth,drawHeight),
                    0,0,native.Width,native.Height,GraphicsUnit.Pixel,attr);
            }
        }

        // The controller and rest sheets were registered on different
        // canvases. Balance standing height with the span of the side locks.
        // Apply one uniform scale to all layers, including gaze and props.
        // A sleeping face is lower by design. Never fit it to standing height.
        internal static double PoseScale(int outfit,string pose)
        {
            if(outfit==2) outfit=0; // The casual artwork shares the daily head and canvas.
            if(outfit==0 || outfit==1)
            {
                int width=outfit==0 ? 303 : 312;
                if(pose=="focus" || pose=="wink" || pose=="surprise")
                {
                    int span=outfit==0 ? (pose=="wink"?297:298)
                        : pose=="focus"?306:pose=="wink"?308:309;
                    return Math.Sqrt(width/(double)span);
                }
                if(outfit==0 && (pose=="tea" || pose=="read" ||
                    pose=="love" || pose=="pout" || pose=="cat"))
                    return Math.Sqrt(width/(pose=="love"?310.0:312.0));
            }
            return 1;
        }

        private void Cache(string pose,int outfit,float progress,long step,int phase,int bend,int flex,bool direct)
        {
            bool same=cached==pose && cachedOutfit==outfit;
            if(!same || step!=lastStep || bend!=lastBend || flex!=lastFlex)
            {
                validOffsets=0;
                bool typing=pose=="type" && outfit!=3 && step>=0;
                Bitmap click=outfit==2 ? null : art.DesktopReaction(outfit,pose);
                Bitmap source=outfit==2 ? art.Casual.Source(art,pose) :
                    click ?? (typing ? art.DesktopBody(outfit) : art.Get(outfit,pose));
                if(!same) gaze.Pose(art.EyeSource(outfit,pose),outfit==2?0:outfit,pose,art.CasualGlasses);
                native=step>=0 || bend!=0 || flex!=0 || (outfit==Art.Christmas && (click!=null || pose=="wheel"))
                    ? Animate(source,outfit,pose,progress,bend,flex,(int)step) : source;
                // The cap extends into the transparent margin, never into
                // the scale denominator of a full-height body.
                int bodyWidth=click!=null || typing ? source.Width :
                    outfit==Art.Christmas ? 320 : Math.Max(source.Width,source.Height);
                double scale=Size*PoseScale(outfit,pose)/bodyWidth;
                drawWidth=Math.Max(1,(int)Math.Round(native.Width*scale));
                drawHeight=Math.Max(1,(int)Math.Round(native.Height*scale));
                cached=pose;
                cachedOutfit=outfit;
                lastStep=step;
                lastBend=bend;
                lastFlex=flex;
            }
            if(direct) return;
            int bit=1<<phase;
            sprite=offsets[phase];
            if((validOffsets&bit)!=0) return;
            if(sprite==null || sprite.Width!=drawWidth || sprite.Height!=drawHeight)
            {
                if(sprite!=null) sprite.Dispose();
                sprite=offsets[phase]=new Bitmap(drawWidth,drawHeight,PixelFormat.Format32bppPArgb);
            }
            using(var g=Graphics.FromImage(sprite))
            {
                g.Clear(Color.Transparent);
                if(phase!=0) g.TranslateTransform(0,phase/(float)Phases);
                DrawNative(g);
            }
            validOffsets|=bit;
        }

        public bool Draw(int outfit,long t,bool labels=true,bool headset=true,Point? pointer=null)
        {
            if(outfit==2 && (cachedGlasses!=art.CasualGlasses || cachedBeret!=art.CasualBeret))
            {
                cachedGlasses=art.CasualGlasses;
                cachedBeret=art.CasualBeret;
                cached=null;
            }
            if(motion.Board.Active && !motion.Sleeping(t))
            {
                settledStudy=false;
                AnimatingPose=FloatingHearts=false;
                lastAction=null;
                gaze.Reset();
                lastIdleY=int.MinValue;
                float tap=0;
                if(outfit==Art.Christmas && t<motion.Until && motion.ActionName=="type")
                {
                    double tapTime=(t-motion.Activity)/(double)(motion.Until-motion.Activity);
                    tap=(float)Math.Pow(Math.Sin(Math.PI*tapTime),2)*.42f;
                }
                return Panel.Draw(Frame,art,outfit,motion.Board,t,labels,headset,tap);
            }
            Panel.Reset();
            float progress;
            string pose=motion.Resolve(t,outfit,out progress);
            if(pose=="mail" && outfit==3) outfit=0;
            if(pose=="adjust" && outfit==2 && !art.CasualGlasses) pose="idle";
            bool active = t<motion.Until && pose==motion.ActionName;
            // Third-party themes have no pointing cells. Keep the theme's
            // own two mouse poses rather than showing a different outfit.
            bool pointing=pose=="point" || pose=="cheer";
            if(pointing && outfit==3) pose=pose=="point" ? "left" : "right";
            string key = active ? motion.Direction : "";
            float s=Size;
            float lift = s*QuietMotion.Lift(t,pose);
            float shift=0, tilt=0;
            float p = active ? (float)(t-motion.Activity)/Math.Max(1,motion.Until-motion.Activity) : 0;
            // Direct cut to the standing pose. Never stretch the hands or
            // reverse a gesture to get out of it.
            float u=active ? p : progress;
            bool holdStudy=outfit==0 && pose=="study" && u>=.30f;
            if(holdStudy && settledStudy) return false;
            settledStudy=holdStudy;
            if(LifeScenes.IsScene(outfit,pose) || (outfit==0 && pose=="study"))
            {
                cached=lastAction=null;
                lastIdleY=int.MinValue;
                gaze.Reset();
                AnimatingPose=true;
                FloatingHearts=false;
                if(pose=="study")
                {
                    if(study==null) study=new StudyGlasses(art.Get(0,"study"));
                    using(var surface=Graphics.FromImage(Frame))
                    {
                        surface.Clear(Color.Transparent);
                        study.Render(surface,new Rectangle((Frame.Width-Size)/2,Frame.Height-Size-(int)Math.Round(.035f*Size),Size,Size),u);
                    }
                    AnimatingPose=u<.30f;
                }
                else life.Draw(Frame,Size,art,outfit,pose,u,lift);
                return true;
            }
            bool feather=pose=="feather";
            if(feather && lastAction!=pose)
            {
                plume.Right=NextFeatherRight;
                NextFeatherRight=!NextFeatherRight;
            }
            if(pose=="adjust") lift=s*QuietMotion.Lift(1000,"idle");
            string drawing=feather ? "idle" : pose;
            PointF? attention=null;
            float lid=0;
            if(pose=="read" && outfit!=3)
                attention=QuietMotion.Read(u,out lid);
            else if(feather)
            {
                attention=Feather.Look(u,outfit==2?0:outfit,plume.Right);
            }
            FloatingHearts=pose=="love";
            float end=progress>=0 && outfit==0 ? GestureDetails.End(pose) :
                pose=="adjust" ? .30f : 0;
            AnimatingPose=(end>0 && u<end) || lid>0 || feather;
            const int steps=240;
            long step=end==0 || pose=="adjust" ? -1 : AnimatingPose ? (int)(progress*steps) : steps;
            bool typing=pose=="type" && active && outfit!=3;
            if(typing)
            {
                step=DesktopTyping.Frame(t-motion.LeftTap,false) | DesktopTyping.Frame(t-motion.RightTap,true);
                lift*=.42f;
            }
            int bend=outfit==Art.Christmas && active ? (int)Math.Round(SantaHat.Flex(pose,p)*32) : 0;
            float arc = (float)Math.Sin(Math.PI*p);
            if (active)
            {
                if (pose=="jump")
                {
                    float height=key=="Y"?.085f:(outfit==2?.126f:.155f);
                    if(outfit==Art.Christmas) height=key=="Y"?.022f:.030f;
                    lift+=s*height*4*p*(1-p);
                }
                if ((pose=="type" && !typing) || pose=="pad") lift += .021f*s*(1-(float)Math.Cos(p*Math.PI*4))*.5f;
                if (pose=="wheel") tilt=5*(float)Math.Sin(p*2*Math.PI);
                if (pose=="left") {shift-=s*.04f*arc;tilt=-4*arc;}
                if (pose=="right") {shift+=s*.025f*arc;tilt=3*arc;}
                if (pointing && outfit!=3)
                {
                    // Lean into the point a little early, then ease back to
                    // rest. Move the entire pose, including the fingers.
                    float reach=arc*arc*(1.45f-.9f*p);
                    float lean=pose=="point" ? -reach : reach;
                    shift+=s*.023f*lean;
                    tilt=2.3f*lean;
                    lift+=s*.009f*reach;
                }
                if (pose=="surprise" || pose=="focus") shift+=s*.012f*(float)Math.Sin(p*5*Math.PI);
                int side = key.EndsWith("←") || key=="LT" || key=="LB" || key=="LS" ? -1 :
                           key.EndsWith("→") || key=="RT" || key=="RB" || key=="RS" ? 1 : 0;
                if (side!=0) {shift+=side*s*.042f*arc;tilt=side*(key.Contains("摇杆")?9:5)*arc;}
                // Leave room for the pompom when the pad bounce and stick
                // movement overlap, including at the smallest desktop sizes.
                if (key.EndsWith("↑")) lift+=(outfit==Art.Christmas?.040f:.057f)*s*arc;
                if (key.EndsWith("↓")) tilt-=4*arc;
            }
            if(pose=="adjust")lastAction=null;
            Join(pose,t,ref shift,ref tilt,ref lift);
            float drag=motion.Drag.Angle(t);
            if (motion.Dragging || Math.Abs(drag)>.1f) tilt+=drag;
            if(!motion.Dragging && Math.Abs(drag)>.1f) AnimatingPose=true;
            // Accessory anchors use the original 320px sprite coordinates.
            // A typing gesture during the drag release must keep its keys fixed.
            int flex=pose=="adjust" || outfit==3 || typing ? 0 : QuietMotion.Flex(t,pose,p,drag,active && pose!="read" && pose!="tea" && !feather);
            bool same=cached==drawing && cachedOutfit==outfit && lastStep==step && lastBend==bend && lastFlex==flex;
            float baseline=Frame.Height-lift-.026f*s;
            int baselineQ=(!active || feather) && !motion.Dragging && outfit!=3
                ? (int)Math.Round(baseline*Phases) : (int)Math.Round(baseline)*Phases;
            int phaseY=baselineQ%Phases;
            bool click=outfit!=3 && ((active && (pointing || pose=="left" || pose=="right")) ||
                Math.Abs(shift)>.01f || Math.Abs(tilt)>.01f || typing);
            Cache(drawing,outfit,step==steps ? end : progress,step,phaseY,bend,flex,click || Math.Abs(tilt)>=.1);
            int x=(int)Math.Round((Frame.Width-drawWidth)*.5+shift);
            int y=baselineQ/Phases-drawHeight;
            bool look=gaze.Aim(pointer,x,y,drawWidth,t,attention);
            bool quiet=!active && !motion.Dragging && motion.TouchStart<0 && !FloatingHearts &&
                !AnimatingPose && pose!="cocoa";
            if(quiet && same && lastIdleY==baselineQ && !look) return false;
            lastIdleY=quiet ? baselineQ : int.MinValue;
            using(Graphics g=Graphics.FromImage(Frame))
            {
                g.Clear(Color.Transparent);
                g.SmoothingMode=SmoothingMode.AntiAlias;
                var state=g.Save();
                if(click)
                {
                    // Keep fractional travel through the entire click. Rounding
                    // here used to stall the shorter gestures at small sizes.
                    g.TranslateTransform(Frame.Width*.5f+shift,baseline-drawHeight*.5f);
                    g.RotateTransform(tilt);
                    g.TranslateTransform(-drawWidth*.5f,-drawHeight*.5f);
                    DrawNative(g);
                }
                else if (Math.Abs(tilt)<.1)
                {
                    g.DrawImageUnscaled(sprite,x,y);
                    g.TranslateTransform(x,y+phaseY/(float)Phases);
                }
                else
                {
                    g.TranslateTransform(x+drawWidth/2f,y+drawHeight/2f);
                    g.RotateTransform(tilt);
                    g.TranslateTransform(-drawWidth/2f,-drawHeight/2f);
                    DrawNative(g);
                }
                if((outfit==0 || (outfit==2 && !art.CasualBeret)) && pose=="wheel" && key=="wheel")
                    CatHeadset.DrawHeadband(g,art.Get(0,"wheel"),Size);
                gaze.Paint(g,drawWidth);
                if(outfit==2 && feather) CasualCostume.Wear(g,art,drawing,u,drawWidth,flex);
                if(feather || pose=="cocoa" || lid>0)
                {
                    var effect=g.Save();
                    int canvas=art.Get(outfit==2?0:outfit,drawing).Width;
                    float scale=drawWidth/(float)canvas;
                    g.ScaleTransform(scale,scale);
                    g.TranslateTransform((canvas-320)/2,canvas-320);
                    if(feather) plume.Paint(g,u,outfit==2?0:outfit,scale);
                    else if(pose=="cocoa") QuietMotion.Steam(g,u);
                    else QuietMotion.ReadLids(g,outfit,lid,false);
                    g.Restore(effect);
                }
                if(outfit==2 && !feather) CasualCostume.Wear(g,art,drawing,u,drawWidth,flex);
                g.Restore(state);

                float center=Frame.Width*.5f;
                float baseY=Frame.Height-s-lift-.026f*s;
                if (motion.TouchStart>=0 && t-motion.TouchStart>230 && !motion.Dragging || pose=="love")
                {
                    // Keep the accents on continuous paths across a held pat and its release.
                    float phase=(float)(t%1900)*(float)Math.PI/950;
                    float a=.5f-.5f*(float)Math.Cos(phase);
                    float b=.5f-.5f*(float)Math.Cos(phase+1.05);
                    float fade=1;
                    if(pose=="love" && (active || progress>=0))
                    {
                        float f=Math.Min(1,Math.Max(0,Math.Min(active ? 1 : u*10,(1-u)*9)));
                        fade=f*f*(3-2*f);
                    }
                    if(fade>.01f)
                    {
                        // Let both hearts clear the full-size brim and pompom.
                        float right=outfit==Art.Christmas ? .50f : .38f;
                        float left=outfit==Art.Christmas ? .465f : .35f;
                        float height=outfit==Art.Christmas ? .13f : .19f;
                        Heart(g,center+s*right,baseY+s*(height-.25f*a),s*(.06f-.022f*a)*fade);
                        Heart(g,center-s*left,baseY+s*(.045f+.12f*b),s*(.032f+.028f*b)*fade);
                    }
                }
                if (active && (pose=="wink"||pose=="peek"||pose=="jump"||pose=="left"||pose=="focus"))
                    Spark(g,center+(pose=="focus"?.45f:-.44f)*s,baseY+s*(.65f-.13f*p),s*(.032f+.04f*arc),Color.FromArgb(255,86,117));
                if (active && !typing && (pose=="type"||pose=="wheel"||pose=="jump"||key=="RT"||key=="LT"))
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
            life.Dispose();
            if(study!=null)study.Dispose();
            Panel.Dispose();
            gaze.Dispose();
            plume.Dispose();
            foreach(var image in offsets) if(image!=null) image.Dispose();
            if(work!=null) work.Dispose();
            Frame.Dispose();
            Labels.Dispose();
            font.Dispose();
        }
    }
}
