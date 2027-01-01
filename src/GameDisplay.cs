using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Collections.Generic;

namespace ShinkuPet
{
    // The character, articulated arms, keyboard and mouse share one drawing space.
    internal sealed partial class GameDisplay : IDisposable
    {
        private static readonly Color Hot=Color.FromArgb(218,40,84);
        private static readonly Color Gold=Color.FromArgb(255,213,134);
        private static readonly Color Ink=Color.FromArgb(57,34,68);
        private static readonly Color Ivory=Color.FromArgb(255,251,245);

        private static void Box(Graphics g,RectangleF r,float radius,Color fill,Color stroke)
        {
            using(var shape=Renderer.Pill(r.X,r.Y,r.Width,r.Height,radius))
            using(var b=new SolidBrush(fill))
            {
                g.FillPath(b,shape);
                if(stroke.A>0) using(var p=new Pen(stroke,1.45f)) g.DrawPath(p,shape);
            }
        }

        private static string ShortName(string key)
        {
            switch(key) {
                case "Backspace": return "Bksp";
                case "Caps Lock": return "Caps";
                case "Delete": return "Del";
                case "Insert": return "Ins";
                case "Num Enter": return "N↵";
                case "Space": return "空格";
                case "Enter": return "回车";
                case "NumLock": return "Num";
                default: return key.StartsWith("Num ",StringComparison.Ordinal)?"N"+key.Substring(4):key;
            }
        }

        private static float Weight(string key)
        {
            if (key=="Space" || key=="Enter") return 36;
            return Math.Min(44, Math.Max(30, ShortName(key).Length*7+10));
        }

        internal sealed class Hand
        {
            internal PointF Position;
            internal string KeyName;
            private PointF start, end;
            private long began;
            private int duration,strike;
            private bool press;
            public void Reset(PointF rest)
            {
                start=end=Position=rest;
                KeyName=null;
                duration=strike=0;
            }
            public bool Reach(string key, PointF goal, long t,int serial,float depth)
            {
                if(key!=KeyName || end!=goal || strike!=serial)
                {
                    start=Position; end=goal; began=t; KeyName=key; strike=serial;
                    press=key!=null && depth<1;
                    duration=key==null ? 112 : Switch.Landing;
                }
                if(duration==0 || t-began>=duration) { Position=end; return false; }
                float u=QuietMotion.Ease((float)(t-began)/(press?52:duration));
                float arc=key==null ? 3.2f : Math.Min(5,3+Math.Abs(end.X-start.X)*.026f);
                float surface=press ? end.Y-Switch.Travel*(1-depth) : end.Y;
                Position=new PointF(start.X+(end.X-start.X)*u,
                    start.Y+(surface-start.Y)*u-arc*4*u*(1-u));
                return true;
            }
        }

        private PointF Home { get { return new PointF(KeyboardRight?122:101,258); } }
        internal readonly Hand Left=new Hand();
        internal PointF MouseCenter { get; private set; }
        internal readonly Dictionary<string,RectangleF> Caps=new Dictionary<string,RectangleF>();
        private int revision=-1, generation=-1, costume=-1;
        internal bool FaceRight { get; set; }
        internal bool ReverseDevices { get; set; }
        private bool lastRight,lastReverse,noGlasses,noBeret;
        private bool KeyboardRight {get {return ReverseDevices!=FaceRight;}}
        private float KeyboardOffset {get {return KeyboardRight?87:0;}}
        private float PadOffset {get {return KeyboardRight?-150:0;}}
        private float Dir {get {return FaceRight?-1:1;}}
        private bool show,wearing,handMoving,faceMoving;
        private int lastFace;
        private float lastLift;
        public bool Moving { get { return handMoving || keyMoving || faceMoving; } }

        public void Reset() { generation=-1; handMoving=keyMoving=faceMoving=false; }

        private void Row(string[] keys,int start,int end,float top,float height)
        {
            float total=0;
            for(int i=start;i<end;i++) total+=Weight(keys[i]);
            float inset=top<256?3:0;
            float x=45+inset,avail=137-inset*2-2.85f*(end-start-1);
            for(int i=start;i<end;i++)
            {
                float w=avail*Weight(keys[i])/total;
                Caps[keys[i]]=new RectangleF(x,top,w,height);
                x+=w+2.85f;
            }
        }

        private void Layout(GameInput board)
        {
            Caps.Clear();
            var keys=board.Profile.Keys;
            if(keys.Length<=4) Row(keys,0,keys.Length,249,39);
            else
            {
                int split=(keys.Length+1)/2;
                Row(keys,0,split,246,22);
                Row(keys,split,keys.Length,272,22);
            }
            switches.Clear();
            foreach(string name in keys) switches.Add(name,new Switch());
            Left.Reset(Home);
            mouseSink=fromSink=toSink=PointF.Empty;
        }

        internal PointF Target(string key)
        {
            RectangleF r=Caps[key];
            return new PointF(r.X+r.Width/2+(113-(r.X+r.Width/2))*.075f,r.Y+7.5f);
        }

        private PointF mouseSink,fromSink,toSink;
        private long sinkTime;
        private void PumpMouse(GameInput b,long t)
        {
            // Project the grip to the same side as the lit switch. A two-button
            // chord should press straight down instead of favoring either cap.
            float u=b.Lit("x1")||b.Lit("x2")?3:(b.Lit("left")?2:0)-(b.Lit("right")?2:0);
            float v=b.Lit("wheelUp")?-2:b.Lit("x2")?-1:b.Lit("x1")?4:MouseActive(b)?3.6f:0;
            var desired=new PointF(u,v);
            if(desired!=toSink){fromSink=mouseSink;toSink=desired;sinkTime=t;}
            float k=QuietMotion.Ease((t-sinkTime)/(toSink==PointF.Empty?76f:43f));
            mouseSink=k>=1?toSink:new PointF(fromSink.X+(toSink.X-fromSink.X)*k,fromSink.Y+(toSink.Y-fromSink.Y)*k);
            handMoving|=mouseSink!=toSink;
        }
        private void MoveHands(GameInput board,long t)
        {
            // The keyboard hand takes the most recent press and falls back to
            // the last held key. Chords stay illuminated independently.
            string key=board.Recent(0);
            handMoving=Left.Reach(key,key==null ? Home:Target(key),t,board.Strike(key),key==null ? 0 : KeyDepth(key));
            // Keep the palm in contact with the moving mouse.
            PumpMouse(board,t);
            // Keep both thumb buttons inside the pad, even at full travel.
            MouseCenter=new PointF(231+board.PadX*9,263+board.PadY*6);
        }

        private static void Surface(Graphics g,GraphicsPath path,Color light,Color shade,float line)
        {
            RectangleF bounds=path.GetBounds();
            using(var fill=new LinearGradientBrush(bounds,light,shade,90f))
            using(var pen=new Pen(Color.FromArgb(65,23,36),line))
            {
                pen.LineJoin=LineJoin.Round;
                g.FillPath(fill,path); g.DrawPath(pen,path);
            }
        }


        // Only decode sheets actually used by the current session.
        private static readonly Lazy<Bitmap> atlas=new Lazy<Bitmap>(()=>ReadSide("game-focused.png"));
        private static readonly Lazy<Bitmap> relaxed=new Lazy<Bitmap>(()=>ReadSide("game-calm.png"));
        private static readonly Lazy<Bitmap> bare=new Lazy<Bitmap>(()=>ReadSide("game-bare.png"));
        // Resolve the same expression and headset state with either crown.
        private static readonly Lazy<Bitmap> hairHeadset=new Lazy<Bitmap>(()=>Crown(relaxed.Value,true));
        private static readonly Lazy<Bitmap> hairFree=new Lazy<Bitmap>(()=>Crown(bare.Value,false));
        private static Bitmap Crown(Bitmap original,bool headset){
            var copy=(Bitmap)original.Clone();
            WithoutBeret(copy,headset);
            return copy;
        }
        private static void WithoutBeret(Bitmap sheet,bool headset)
        {
            const int top=638, left=83, width=504;
            using(var donor=sheet.Clone(new Rectangle(left,0,width,156),System.Drawing.Imaging.PixelFormat.Format32bppArgb))
            using(var fill=Graphics.FromImage(sheet))
            {
                fill.CompositingMode=CompositingMode.SourceCopy;
                fill.FillRectangle(Brushes.Transparent,left,top-18,width,18);
                fill.DrawImageUnscaled(donor,left,top);
            }
            for(int y=156;y<=244;y++)
            for(int x=left;x<left+width;x++)
            {
                float mid=QuietMotion.Ease((x-263)/68f);
                float outer=QuietMotion.Ease((x-449)/29f);
                float end=184+mid*30+outer*24;
                float gain=QuietMotion.Ease((end+4-y)/8);
                if(gain==0) continue;
                // Follow the actual hinge, not the cap margin behind the band.
                // Align both sides before meeting the earpiece. The red loop
                // is carried intact down to the straight part of the ribbon.
                float dx=2*QuietMotion.Ease((x-152)/31f)+mid*2;
                if(headset) dx+=-13*QuietMotion.Ease((x-344)/65f)+3*QuietMotion.Ease((x-423)/31f);
                else dx+=3*QuietMotion.Ease((x-344)/41f)-13*QuietMotion.Ease((x-389)/48f);
                dx+=2*QuietMotion.Ease((x-490)/28f);
                dx*=1-QuietMotion.Ease((x-557)/24f);
                float offset=dx*QuietMotion.Ease((y-156)/(24+mid*29+outer*24));
                int first=x+(int)Math.Floor(offset);
                float t=offset-(float)Math.Floor(offset);
                Color c=sheet.GetPixel(first,y);
                if(t!=0) c=Blend(c,sheet.GetPixel(first+1,y),t);
                if(gain<1) c=Blend(sheet.GetPixel(x,top+y),c,gain);
                sheet.SetPixel(x,top+y,c);
            }
        }
        private static Color Blend(Color a,Color b,float t)
        {
            float k=a.A*(1-t),j=b.A*t,sum=k+j;
            if(sum<.5f) return Color.Transparent;
            return Color.FromArgb((int)(sum+.5f),(int)((a.R*k+b.R*j)/sum+.5f),
                (int)((a.G*k+b.G*j)/sum+.5f),(int)((a.B*k+b.B*j)/sum+.5f));
        }

        private static Bitmap ReadSide(string name){
            using(var file=System.Reflection.Assembly.GetExecutingAssembly().GetManifestResourceStream(name))
            using(var image=new Bitmap(file))
            {
                var sheet=new Bitmap(image);
                if(name=="game-bare.png" || name=="game-calm.png") GameUniform.Apply(sheet);
                return sheet;
            }
        }
        private static readonly Lazy<Bitmap> asleep=new Lazy<Bitmap>(()=>ReadSide("game-blink.png"));

        // Reuse one torso and one headset in every expression. Soften only
        // the borders in the fringe and cheeks when registering the old eyes.
        private const int UnframedSlot=5;
        private static readonly Bitmap[] serious=new Bitmap[UnframedSlot+3];
        private static readonly Bitmap[] blinking=new Bitmap[UnframedSlot+3];
        private Bitmap SeriousLayer(int outfit,bool partial,int ox,int oy) {
            var cache=partial?blinking:serious;
            int slot=noBeret ? (noGlasses?7:6) : noGlasses?UnframedSlot:outfit;
            if(cache[slot]!=null)return cache[slot];
            int x=outfit==1||outfit==4?617:0;
            int y=outfit==4?641:outfit==2?638:0;
            var patch=atlas.Value.Clone(new Rectangle(x+132,y+164,249,224),System.Drawing.Imaging.PixelFormat.Format32bppArgb);
            if(noGlasses)
            {
                using(var fill=Graphics.FromImage(patch))
                {
                    fill.TranslateTransform(-132,-164);
                    ClearRims(fill,clearFocus.Value);
                }
            }
            var bits=patch.LockBits(new Rectangle(0,0,patch.Width,patch.Height),
                System.Drawing.Imaging.ImageLockMode.ReadWrite,System.Drawing.Imaging.PixelFormat.Format32bppArgb);
            try{
                var data=new byte[bits.Stride*patch.Height];
                System.Runtime.InteropServices.Marshal.Copy(bits.Scan0,data,0,data.Length);
                for(int row=0;row<patch.Height;row++){
                    float v=164+row;
                    for(int col=0;col<patch.Width;col++){
                        float u=132+col;
                        float width=QuietMotion.Ease((u-139)/20)*QuietMotion.Ease((373-u)/14);
                        float height=QuietMotion.Ease((v-167)/45)*QuietMotion.Ease((360-v)/12);
                        if(noBeret) height*=QuietMotion.Ease((v-215)/30);
                        float mouth=QuietMotion.Ease((v-339)/14)*QuietMotion.Ease((383-v)/8)*QuietMotion.Ease((45-Math.Abs(u-242))/19);
                        if(partial)
                        {
                            // Keep the exposed irises in focus. Fade into the
                            // stationary cheek and fringe before the lid passes.
                            float screenX=u+ox,screenY=row+oy;
                            float py=(screenY-312)/35f;
                            float px=(screenX-199)/25f;
                            float far=QuietMotion.Ease((1-px*px-py*py)*2.3f);
                            py=(screenY-299)/42f;
                            px=(screenX-287)/49f;
                            float near=QuietMotion.Ease((1-px*px-py*py)*2.3f);
                            width*=Math.Max(far,near);
                        }
                        int addr=row*bits.Stride+col*4+3;
                        data[addr]=(byte)Math.Round(data[addr]*Math.Max(mouth,width*height));
                    }
                }
                System.Runtime.InteropServices.Marshal.Copy(data,0,bits.Scan0,data.Length);
            }finally{patch.UnlockBits(bits);}
            cache[slot]=patch;
            return patch;
        }

        private void FocusedFace(Graphics g,int outfit,int blink)
        {
            // Register the beret outfit by the bridge and the red rims.
            int ox=outfit==1?-5:outfit==4?-3:2;
            int oy=outfit==2?161:163;
            var state=g.Save();
            if(blink>=6)
                g.SetClip(new RectangleF(216,352,58,33),CombineMode.Intersect);
            g.DrawImage(SeriousLayer(outfit,blink>=2 && blink<6,ox,oy),
                new Rectangle(132+ox,oy,249,224),0,0,249,224,GraphicsUnit.Pixel);
            g.Restore(state);
        }

        // The calm and closed cels share an identical fringe. Index them
        // together. The serious expression switches only beneath shut lashes.
        private void Expression(Graphics g,int face,int u,int v) {
            float blink=(face/8)*.125f;
            if(blink<.18f)return;
            bool focus=face%8!=0;
            int x=u,y=v;
            var state=g.Save();
            using(var patch=new GraphicsPath()){
                patch.AddBezier(149,268,175,268,205,278,229,286);
                patch.AddBezier(229,286,268,247,319,247,365,245);
                patch.AddBezier(365,245,366,275,366,294,357,309);
                patch.AddBezier(357,309,336,346,287,354,238,352);
                patch.AddBezier(238,352,178,357,150,328,149,268);
                g.SetClip(patch,CombineMode.Intersect);
                if(blink>.71f)FaceLayer(g,x,y);
                else {
                    // Sweep over the open eyes, stopping the cel just below
                    // the new lash. A single contour hides the cut on each eye.
                    float z=1-blink;
                    using(var upper=new GraphicsPath())
                    using(var cover=new GraphicsPath())
                    using(var ink=new Pen(Color.FromArgb(62,9,21),7.8f){StartCap=LineCap.Round,EndCap=LineCap.Round}){
                        upper.AddBezier(254,315-(focus?16:30)*z,279,324-(focus?54:71)*z,
                            313,326-(focus?59:73)*z,345,302-(focus?34:16)*z);
                        cover.AddPath(upper,false);
                        cover.AddLine(363,302-(focus?42:21)*z,380,302-(focus?42:21)*z);
                        cover.AddLine(380,302-(focus?42:21)*z,380,207);cover.AddLine(380,207,144,207);
                        cover.AddLine(144,207,144,299-24*z);
                        cover.AddLine(144,299-24*z,179,320-34*z);
                        cover.AddBezier(179,320-34*z,190,331-45*z,204,333-34*z,218,323-10*z);
                        cover.CloseFigure();
                        upper.StartFigure();
                        upper.AddBezier(179,320-34*z,190,331-45*z,204,333-34*z,218,323-10*z);
                        var s=g.Save();g.SetClip(cover,CombineMode.Intersect);
                        FaceLayer(g,x,y);g.Restore(s);
                        g.DrawPath(ink,upper);
                    }
                }
            }
            g.Restore(state);
        }
        private void FaceLayer(Graphics g,int x,int y){
            g.DrawImage(asleep.Value,new Rectangle(140,178,236,209),new Rectangle(140+x,178+y,236,209),GraphicsUnit.Pixel);
            if(noGlasses) ClearRims(g,clearBlink.Value);
        }
        // Keep both clear rims attached to the red half-frames already in
        // the side view. Perspective shortens only the farther lens.
        private static void GameGlass(Graphics g)
        {
            var saved=g.Save();
            g.TranslateTransform(173,352);
            g.ScaleTransform(.96f,1.45f);
            CasualFrames.Lens(g,0,-16,49,-21,0,false);
            g.Restore(saved);

            saved=g.Save();
            g.TranslateTransform(247,345);
            g.ScaleTransform(1.48f,1.45f);
            CasualFrames.Lens(g,0,-16,48,-19,0,false);
            g.Restore(saved);
        }
        // The red half-rims are inked into all four beret cels. The daily
        // sheet has the same camera angle without the frames. Reuse only
        // the unobstructed eye area, leaving the cap, headset and jaw alone.
        private static readonly Lazy<Bitmap> clearEyes=new Lazy<Bitmap>(()=>Unframed(relaxed.Value));
        private static readonly Lazy<Bitmap> clearBareEyes=new Lazy<Bitmap>(()=>Unframed(bare.Value));
        private static readonly Lazy<Bitmap> clearBlink=new Lazy<Bitmap>(()=>Unframed(asleep.Value));
        private static readonly Lazy<Bitmap> clearFocus=new Lazy<Bitmap>(()=>Unframed(atlas.Value));
        private static void ClearRims(Graphics g,Bitmap eyes)
        {
            g.DrawImage(eyes,new Rectangle(158,293,eyes.Width,eyes.Height),
                0,0,eyes.Width,eyes.Height,GraphicsUnit.Pixel);
        }
        private static Bitmap Unframed(Bitmap sheet)
        {
            var eyes=sheet.Clone(new Rectangle(158,292,181,71),
                System.Drawing.Imaging.PixelFormat.Format32bppArgb);
            for(int y=0;y<eyes.Height;y++)
            for(int x=0;x<eyes.Width;x++)
            {
                float opacity=QuietMotion.Ease(x/11f)*QuietMotion.Ease((180-x)/15f)*
                    QuietMotion.Ease(y/17f)*QuietMotion.Ease((70-y)/8f);
                if(opacity<1)
                {
                    Color c=eyes.GetPixel(x,y);
                    eyes.SetPixel(x,y,Color.FromArgb((int)(c.A*opacity+.5f),c));
                }
            }
            return eyes;
        }

        private void Body(Graphics g,int outfit,float lift,GameInput input,int face) {
            var saved=g.Save();
            if(FaceRight){g.TranslateTransform(320,0);g.ScaleTransform(-1,1);}
            int u=outfit==1||outfit==4?617:0;
            int v=outfit==4?641:outfit==2?638:0;
            g.TranslateTransform(27,9+lift);
            g.ScaleTransform(.445f,.445f);
            bool focused=face%8!=0;
            if(outfit==1)u=616;
            var source=new Rectangle(83+u,v-((v==0)?0:18),504,572);
            var body=noBeret ? (wearing?hairHeadset.Value:hairFree.Value) : (wearing?relaxed.Value:bare.Value);
            g.DrawImage(body,new Rectangle(83,v==0?0:-18,504,572),source,GraphicsUnit.Pixel);
            if(noGlasses) ClearRims(g,wearing ? clearEyes.Value : clearBareEyes.Value);
            if(focused) FocusedFace(g,outfit,face/8);
            Expression(g,face,u,v);
            if(outfit==2 && !noGlasses) GameGlass(g);
            if(wearing && (MouseActive(input)||Left.KeyName!=null)){
                using(var light=new SolidBrush(Color.FromArgb(65+(face%8)*8,255,177,180)))g.FillEllipse(light,409,242,66,70);
            }
            g.Restore(saved);
        }
        public bool Draw(Bitmap frame,Art art,int outfit,GameInput input,long t,bool labels,bool headset,float tap)
        {
            if(outfit==3)outfit=0; // Imported themes have no side-view rig.
            bool layout=generation!=input.Generation;
            // A quieter, subpixel breath during play. The desk stays grounded.
            float lift=(float)Math.Round(2.8*Math.Sin(t*.0019))*.25f+tap;
            int blink=input.Face.Frame(t);
            float focus=input.FocusAmount(t);
            // Change the upper lash and mouth while the eyes are shut.
            float close=QuietMotion.Ease((.33f-Math.Abs(focus-.5f))/.23f);
            int face=8*Math.Max(blink,(int)Math.Round(close*8))+(focus>=.5f?6:0);
            faceMoving=input.Face.Animating||input.FocusAnimating;
            bool unframed=outfit==2 && !art.CasualGlasses;
            bool uncovered=outfit==2 && !art.CasualBeret;
            if(!layout && FaceRight==lastRight && ReverseDevices==lastReverse && show==labels && costume==outfit && wearing==headset && !handMoving && !keyMoving && input.Revision==revision &&
               lift==lastLift && lastFace==face && noGlasses==unframed && noBeret==uncovered) return false;
            noBeret=uncovered;
            noGlasses=unframed;
            bool orientationChanged=lastRight!=FaceRight || lastReverse!=ReverseDevices;
            lastRight=FaceRight;lastReverse=ReverseDevices;wearing=headset;
            if(layout) Layout(input);
            else if(Left.KeyName==null && input.Recent(0)==null && orientationChanged) Left.Reset(Home);
            revision=input.Revision; generation=input.Generation; show=labels; costume=outfit;
            lastLift=lift; lastFace=face;
            AdvanceKeys(input,t);
            MoveHands(input,t);

            using(var g=Graphics.FromImage(frame))
            {
                g.Clear(Color.Transparent);
                g.InterpolationMode=InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode=PixelOffsetMode.Half;
                g.SmoothingMode=SmoothingMode.AntiAlias;
                g.ScaleTransform(frame.Width/320f,frame.Height/320f);
                Body(g,outfit,lift,input,face);
                PaintDesk(g,frame.Width,input,outfit,lift);
            }
            return true;
        }
        public void Dispose(){
            family.Dispose();
            if(table!=null)table.Dispose();
            foreach(var shape in legends.Values)shape.Dispose();
        }
    }
}
