using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace ShinkuPet
{
    // A short window of anonymous press times, independent of raw mouse polling,
    // key repeats and rendering speed. Discard it on every game/profile change.
    internal sealed class GameFace
    {
        private readonly long[] taps=new long[5];
        private readonly Random random=new Random();
        private int next;
        private long lastPress, began, holdUntil, blinkAt;
        private float initial;
        public bool Animating { get; private set; }

        internal GameFace() { Reset(); }

        internal void Reset()
        {
            next=0;
            lastPress=began=holdUntil=-2000;
            for(int i=0;i<taps.Length;i++) taps[i]=lastPress;
            initial=0;
            blinkAt=-1;
            Animating=false;
        }

        internal void Press(long t)
        {
            // A chord, or one fast flick of a free-spinning wheel, counts once.
            if(t-lastPress<85) return;
            taps[next]=lastPress=t;
            next=(next+1)%taps.Length;
            if(t-taps[next]>1100) return;
            if(t>holdUntil)
            {
                initial=Strength(t);
                began=t;
            }
            holdUntil=t+750;
        }

        private static float Ease(float u)
        {
            u=Math.Max(0,Math.Min(1,u));
            return u*u*(3-2*u);
        }

        private float Strength(long t)
        {
            if(t>holdUntil) return 1-Ease((t-holdUntil)/600f);
            return initial+(1-initial)*Ease((t-began)/230f);
        }

        // Six steps of focus, eight steps of eyelid travel. Cache the held
        // expression just like a normal frame, including between blinks.
        internal int Frame(long t)
        {
            if(blinkAt<0 || t>=blinkAt+190) blinkAt=t+random.Next(3450,6751);
            long dt=t-blinkAt;
            float shut=dt<0 ? 0 : dt<70 ? Ease(dt/70f) : Ease((190-dt)/87f);
            Animating=dt>=0 || (t>=began && t<began+230) || (t>holdUntil && t<holdUntil+600);
            return (int)Math.Round(Strength(t)*6)+8*(int)Math.Round(shut*8);
        }

        internal static void Draw(Graphics g,int outfit,bool headset,float x,float y,int frame)
        {
            float focus=(frame%8)/6f, blink=(frame/8)/8f;
            bool winter=outfit==Art.Christmas, casual=outfit==2;
            float scale=headset ? 251f/(320+CatHeadset.Padding) : (winter ? 235 : 251)/320f;
            var saved=g.Save();
            g.TranslateTransform(x+(251-320*scale)/2,
                y+(winter ? (headset?27:43) : 0)+(headset ? CatHeadset.Padding*scale : 0));
            g.ScaleTransform(scale,scale);
            // Work inside the real game lenses. Keep both temple pieces, the
            // bridge and the red half-rims intact throughout the blink.
            if(casual && blink>0)
            {
                using(var area=new GraphicsPath())
                {
                    area.AddLines(new[]{new PointF(78,111),new PointF(253,111),
                        new PointF(253,174),new PointF(223,174)});
                    area.AddBezier(223,174,223,194,182,194,182,174);
                    area.AddLine(182,174,148,174);
                    area.AddBezier(148,174,148,194,106,194,106,174);
                    area.AddLine(106,174,78,174);
                    g.SetClip(area,CombineMode.Intersect);
                }
            }
            // Artwork registration in the original typing atlas. The beret
            // lowers both eyes and the Christmas sprite has a narrower fringe.
            for(int side=0;side<2;side++)
            {
                var eye=g.Save();
                bool right=side==1;
                g.TranslateTransform(right ? (casual?328:330) : (winter?-1:0),
                    casual ? (right?4:5) : winter ? (right?2.5f:3.6f) : (right?-1:0));
                if(right) g.ScaleTransform(-1,1);
                Lid(g,blink,focus,right,casual,winter);
                g.Restore(eye);
            }
            // The clear upper rim and coating go over the closing lids.
            if(casual && blink>0)
            {
                g.SetClip(new RectangleF(100,148,131,35),CombineMode.Intersect);
                CasualFrames.Glass(g,"game");
            }
            g.Restore(saved);
        }

        private static void Lid(Graphics g,float b,float f,bool right,bool casual,bool winter)
        {
            if(f>0)
            {
                float browY=winter && right ? 116 : 118;
                using(var brow=new Pen(Color.FromArgb((int)(180*f),108,31,43),1.5f))
                {
                    brow.EndCap=LineCap.Round;
                    g.DrawBezier(brow,113,browY,124,browY,131,browY+5+f,138+4*f,browY+11+7*f);
                }
            }
            if(b==0)
            {
                // Ease the inner edge of the upper lash down over the iris,
                // leaving the pupil, highlights and frame in their original place.
                using(var shadow=new SolidBrush(Color.FromArgb((int)(80*f),78,26,54)))
                using(var lash=new SolidBrush(Color.FromArgb((int)(255*Math.Min(1,3*f)),42,5,17)))
                using(var lid=new GraphicsPath())
                {
                    lid.AddBezier(100,151,111,144,138,149,149,160+6*f);
                    lid.AddBezier(149,160+6*f,137,151+7*f,116,147+f,100,154);
                    g.TranslateTransform(0,2);
                    g.FillPath(shadow,lid);
                    g.TranslateTransform(0,-2);
                    g.FillPath(lash,lid);
                }
                return;
            }

            // Bezier control points follow the lash from the open top edge
            // to a relaxed arc. The pupil stays still beneath the upper lid.
            float outer=148+19*b, c1=142+37*b, c2=147+32*b, inner=160+8*b;
            using(var skin=new LinearGradientBrush(new PointF(118,140),new PointF(118,188),
                Color.FromArgb(255,215,212),Color.FromArgb(253,225,224)))
            using(var lid=new GraphicsPath())
            {
                lid.AddBezier(88,144,97,144,103,137,117,141);
                lid.AddBezier(117,141,133,143,147,151,151,160);
                lid.AddLine(151,160,149,inner+1);
                lid.AddBezier(149,inner+1,138,c2+4,111,c1+4,96,outer+3);
                lid.AddLine(96,outer+3,88,145);
                g.FillPath(skin,lid);
                // The lower edge rises only slightly as the lashes meet.
                lid.Reset();
                lid.AddBezier(101,166,109,188-18*b,129,195-20*b,148,184-17*b);
                lid.AddBezier(148,184-17*b,153,197,107,194,101,166);
                g.FillPath(skin,lid);
            }
            using(var lockOfHair=new SolidBrush(Color.FromArgb(255,219,164)))
            using(var edge=new Pen(Color.FromArgb(68,19,29),1.6f))
            using(var path=new GraphicsPath())
            {
                float edgeX=right ? (casual ? 94 : winter?93:91) : (casual ? 90:89);
                path.AddBezier(80,144,84,145,85,143,edgeX,143);
                path.AddBezier(edgeX,143,edgeX+2,158,97,173,103,181);
                path.AddBezier(103,181,96,172,91,166,88,153);
                path.AddLine(88,153,80,147);
                g.FillPath(lockOfHair,path);
                g.DrawBezier(edge,edgeX,142,edgeX+2,158,97,173,103,181);
                path.Reset();
                // Continue the two ends of the bangs that sit above the open lashes.
                float strand=right ? (casual ? 100:98) : 100;
                path.AddBezier(strand,139,strand+1,142,strand+4,145,strand+6,146);
                path.AddBezier(strand+6,146,strand+5,144,strand+6,140,strand+6,138);
                path.StartFigure();
                path.AddBezier(120,139,121,142,122,144,124,145);
                path.AddBezier(124,145,124,142,124,140,124,139);
                g.FillPath(lockOfHair,path);
                edge.Width=1.18f;
                edge.Color=Color.FromArgb(166,105,45,47);
                g.DrawPath(edge,path);
                edge.Color=Color.FromArgb((int)(115*b),188,99,94);
                g.DrawBezier(edge,118,148+10*b,126,147+15*b,137,148+13*b,144,155+3*b);
            }
            using(var ink=new LinearGradientBrush(new PointF(87,160),new PointF(149,160),
                Color.FromArgb(74,4,17),Color.FromArgb(30,3,14)))
            using(var lash=new GraphicsPath())
            {
                lash.AddBezier(84+4*b,outer-3,101,c1-1,129,c2-5,149,inner);
                lash.AddBezier(149,inner,140,c2+4,114,c1+8,98,outer+8);
                lash.AddLine(98,outer+8,96,outer+12);
                lash.AddBezier(96,outer+12,96,outer+4,90,outer+2,84+4*b,outer-3);
                g.FillPath(ink,lash);
            }
        }
    }
}
