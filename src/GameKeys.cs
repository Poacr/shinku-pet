using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Collections.Generic;
namespace ShinkuPet
{
    internal sealed partial class GameDisplay
    {
        // A switch has its own travel even when the hand moves to a later key.
        internal sealed class Switch
        {
            internal const int Landing=78;
            internal const float Travel=3.6f;
            private int serial;
            private long changed;
            private float initial;
            private bool held;
            internal float Depth {get;private set;}

            internal bool Step(int strike,long now)
            {
                if(strike!=serial)
                {
                    serial=strike;
                    initial=Depth;
                    held=strike!=0;
                    changed=now;
                }
                long age=Math.Max(0,now-changed);
                if(held)
                {
                    // On a second physical press, first let the cap return.
                    Depth=initial*(1-QuietMotion.Ease(age/43f))+
                        QuietMotion.Ease((age-52)/26f);
                    return age<Landing;
                }
                if(initial==0 || age>=88) { Depth=0;return false; }
                Depth=initial*(age<58 ? 1-1.08f*QuietMotion.Ease(age/58f)
                                      : -.08f*(1-QuietMotion.Ease((age-58)/30f)));
                return true;
            }
        }
        private readonly Dictionary<string,Switch> switches=new Dictionary<string,Switch>();
        private readonly Dictionary<string,GraphicsPath> legends=new Dictionary<string,GraphicsPath>();
        private readonly FontFamily family=new FontFamily("Microsoft YaHei UI");
        private bool keyMoving;
        private Bitmap table;
        internal float KeyDepth(string key){return switches[key].Depth;}

        private void AdvanceKeys(GameInput board,long t)
        {
            keyMoving=false;
            foreach(var item in switches) keyMoving |= item.Value.Step(board.Strike(item.Key),t);
        }

        private GraphicsPath Glyph(string text)
        {
            GraphicsPath path;
            if(!legends.TryGetValue(text,out path))
            {
                path=new GraphicsPath();
                path.AddString(text,family,(int)FontStyle.Bold,32,PointF.Empty,StringFormat.GenericTypographic);
                legends.Add(text,path);
            }
            return path;
        }

        private void Key(Graphics g,RectangleF r,string text,bool on)
        {
            Box(g,new RectangleF(r.X,r.Y+2,r.Width,r.Height),6,Color.FromArgb(194,127,146),Color.Transparent);
            if(on)r.Y+=1.6f;
            Box(g,r,6,on?Hot:Ivory,on?Gold:Color.FromArgb(255,214,210));
            var p=Glyph(text);var b=p.GetBounds();
            var save=g.Save();
            g.TranslateTransform(r.X+6,r.Y+7);
            g.ScaleTransform(.37f,.37f);
            g.TranslateTransform(-b.X-b.Width/2,-b.Y-b.Height/2);
            using(var fill=new SolidBrush(on?Color.White:Ink)) g.FillPath(fill,p);
            g.Restore(save);
        }

        private void DrawCap(Graphics g,RectangleF slot,string name,float depth,bool lit,float viewScale)
        {
            float x=slot.X, y=slot.Y-1.5f, w=slot.Width, h=slot.Height-1.7f;
            float radius=Math.Min(5.5f,w*.24f);
            // The socket and the foot of the cap stay on the desk.
            Box(g,new RectangleF(x-.45f,y+1.0f,w+.9f,h+3.6f),radius+.5f,Color.FromArgb(61,30,54),Color.Transparent);
            Box(g,new RectangleF(x,y+3.75f,w,h),radius,lit ? Color.FromArgb(151,40,74):Color.FromArgb(186,120,139),Color.Transparent);
            float top=y+depth*Switch.Travel;
            using(var face=Renderer.Pill(x,top,w,h,radius))
            using(var fill=new LinearGradientBrush(new RectangleF(x,top-1,w,h+2),
                  lit?Color.FromArgb(243,76,105):Color.FromArgb(255,254,245),
                  lit?Color.FromArgb(196,29,77):Color.FromArgb(255,231,220),90f))
            using(var pen=new Pen(lit ? Color.FromArgb(255,196,117):Color.FromArgb(255,216,206),1.25f))
            {
                g.FillPath(fill,face);
                g.DrawPath(pen,face);
                pen.Color=lit?Color.FromArgb(184,255,197,167):Color.FromArgb(252,255,255,255);
                pen.Width=1.1f;
                pen.StartCap=pen.EndCap=LineCap.Round;
                g.DrawLine(pen,x+radius,top+1.5f,x+w-radius,top+1.5f);
            }
            if(!show) return;
            var text=ShortName(name);
            GraphicsPath label=Glyph(text);
            var box=label.GetBounds();
            if(box.IsEmpty)return;
            float target=text.Length==1?11.0f : text[0]>255?10.6f:9.8f;
            target=Math.Min(13.1f,Math.Max(target,6.8f/viewScale));
            float sy=target/box.Height, sx=Math.Min(sy,(w-4.2f)/box.Width);
            if(text=="-" || text=="_" || text=="." || text=="," || text=="=" || text=="~" || text=="`" || text=="'")
                sy=sx=Math.Min(sx,.53f);
            var saved=g.Save();
            g.TranslateTransform(x+w*.5f,top+h*.51f+.55f);
            using(var upright=new Matrix(1,0,Dir*.27f,1,0,0))g.MultiplyTransform(upright);
            g.ScaleTransform(sx,sy);
            g.TranslateTransform(-box.X-box.Width*.5f,-box.Y-box.Height*.5f);
            using(var ink=new SolidBrush(lit ? Color.White:Color.FromArgb(77,38,62)))g.FillPath(ink,label);
            g.Restore(saved);
        }

        private void Keyboard(Graphics g,GameInput input,float viewScale)
        {
            Box(g,new RectangleF(39,243,149,60),9,Color.FromArgb(170,94,117),Ink);
            Box(g,new RectangleF(39,239,149,60),9,Color.FromArgb(98,55,78),Ink);
            foreach(var item in Caps)
                DrawCap(g,item.Value,item.Key,KeyDepth(item.Key),show && input.Lit(item.Key),viewScale);
            if(Left.KeyName!=null)
            {
                var pt=Left.Position;
                float near=QuietMotion.Ease((pt.Y-237)/15f);
                using(var shade=new SolidBrush(Color.FromArgb((int)(65*near),67,26,53)))
                    g.FillEllipse(shade,pt.X-13,pt.Y-4,25,5);
            }
        }

        // Draw thin contours and the legends above native resolution, then
        // filter just the lower half once. The character uses the original art.
        private PointF OnTable(PointF p) {
            return new PointF(160+.95f*(p.X-160)-Dir*.465f*(p.Y-262),259+Dir*.058f*(p.X-160)+.84f*(p.Y-262));
        }
        internal PointF KeyContact {get {return OnTable(new PointF(Left.Position.X+KeyboardOffset,Left.Position.Y));}}
        internal PointF MouseContact {get {return OnTable(new PointF(MouseCenter.X+PadOffset+mouseSink.X,MouseCenter.Y+6+mouseSink.Y));}}
        private void PaintDesk(Graphics canvas,int width,GameInput input,int outfit,float lift)
        {
            float scale=width/320f;
            int offset=width/2, ss=width<=200 ? 3 : 2;
            int w=width*ss, h=(width-offset)*ss;
            if(table==null || table.Width!=w || table.Height!=h)
            {
                if(table!=null)table.Dispose();
                table=new Bitmap(w,h,System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
            }
            using(var g=Graphics.FromImage(table))
            {
                g.Clear(Color.Transparent);
                g.SmoothingMode=SmoothingMode.AntiAlias;
                g.PixelOffsetMode=PixelOffsetMode.Half;
                g.ScaleTransform(ss*scale,ss*scale);
                g.TranslateTransform(0,-offset/scale);
                var floor=g.Save();
                var origin=OnTable(PointF.Empty);
                using(var oblique=new Matrix(.95f,Dir*.058f,-Dir*.465f,.84f,origin.X,origin.Y))g.MultiplyTransform(oblique);
                Desk(g);
                var keyboard=g.Save();g.TranslateTransform(KeyboardOffset,0);
                Keyboard(g,input,scale);g.Restore(keyboard);
                Mouse(g,input);
                g.Restore(floor);
                if(FaceRight){g.TranslateTransform(320,0);g.ScaleTransform(-1,1);}
                PointF far=ReverseDevices?MouseContact:KeyContact,near=ReverseDevices?KeyContact:MouseContact;
                if(FaceRight){far.X=320-far.X;near.X=320-near.X;}
                ReachOverDesk(g,outfit,far,true,lift);
                ReachOverDesk(g,outfit,near,false,lift);
            }
            var state=canvas.Save();
            canvas.ResetTransform();
            canvas.PixelOffsetMode=PixelOffsetMode.Half;
            if(ss==2)canvas.InterpolationMode=InterpolationMode.Bilinear;
            using(var attr=new System.Drawing.Imaging.ImageAttributes())
            {
                attr.SetWrapMode(WrapMode.TileFlipXY);
                canvas.DrawImage(table,new Rectangle(0,offset,width,width-offset),0,0,w,h,GraphicsUnit.Pixel,attr);
            }
            canvas.Restore(state);
        }
    }
}
