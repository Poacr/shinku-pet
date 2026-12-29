using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace ShinkuPet
{
    internal static class QuietMotion
    {
        internal static float Ease(float x)
        {
            x=Math.Max(0,Math.Min(1,x));
            return x*x*(3-2*x);
        }

        public static float Lift(long t,string pose)
        {
            if(pose=="sleep") return .0027f*(1-(float)Math.Cos(t*.00103));
            return .008f*(1-(float)Math.Cos(t*.0022));
        }

        // A slow sway while resting, with a small, damped flick at the ends
        // of the twin tails. Stationary poses need no extra animation timer.
        internal static int Flex(long t,string pose,float progress,float tilt,bool active)
        {
            if(pose=="sleep")
            {
                double age=(t%23700)/1000d;
                double flick=age<1.3 ? Math.Sin(age*7)*Math.Sin(age*2.4)*1.05 : 0;
                return (int)Math.Round(5*(Math.Sin(t*.00103-.5)+flick));
            }
            double spring=0;
            if(active)
            {
                double p=progress*Math.PI;
                int sign=pose=="left" || pose=="point" ? -1 : 1;
                spring=sign*Math.Sin(2*p)*Math.Sin(p);
            }
            return (int)Math.Round(7*(spring+tilt*.12));
        }

        // Small secondary movements at anchored accessory tips. The eyes,
        // face, hands, book, neckline and middle of each bow stay untouched.
        // Work from the unmodified drawing every time, in premultiplied color.
        private static int Mix(int a,int b,int fraction)
        {
            int inv=256-fraction;
            int rb=((a&0x00ff00ff)*inv+(b&0x00ff00ff)*fraction+0x00800080);
            int ag=(((a>>8)&0x00ff00ff)*inv+((b>>8)&0x00ff00ff)*fraction+0x00800080);
            return ((rb>>8)&0x00ff00ff)|(ag&unchecked((int)0xff00ff00));
        }

        [ThreadStatic] private static int[] buffer;
        [ThreadStatic] private static int[] output;
        private static void Swing(Bitmap image,int x,int y,int width,int height,float dx,bool top,bool ribbon=false,float ratio=1)
        {
            if(Math.Abs(dx)<.04f) return;
            var clip=new Rectangle(x,y,width,height);
            var d=image.LockBits(clip,ImageLockMode.ReadWrite,PixelFormat.Format32bppPArgb);
            try
            {
                if(buffer==null || buffer.Length<width)
                {
                    buffer=new int[width];
                    output=new int[width];
                }
                for(int i=0;i<height;i++)
                {
                    float travel=Ease((top ? height-1-i : i)/(height-1f))*dx;
                    if(ribbon) travel*=Ease((height-1-i)/(16f*ratio));
                    if(Math.Abs(travel)<.025f) continue;
                    var address=IntPtr.Add(d.Scan0,d.Stride*i);
                    Marshal.Copy(address,buffer,0,width);
                    for(int j=0;j<width;j++)
                    {
                        float weight=Ease(Math.Min(j,width-1-j)/(width*.31f));
                        float sample=j-travel*weight;
                        int k=(int)sample;
                        output[j]=k>=width-1 ? buffer[j] : Mix(buffer[k],buffer[k+1],(int)((sample-k)*256));
                    }
                    Marshal.Copy(output,0,address,width);
                }
            }
            finally { image.UnlockBits(d); }
        }

        // The pointing fingers cross the side locks. Separate ribbon tips
        // from the lower locks, leaving a still band around both hands.
        internal static void ClickAccessories(Bitmap image,int outfit,int phase)
        {
            int body=image.Width>=Art.ReactionSize?Art.ReactionSize:320;
            int y=image.Width-body, x=y/2;
            float ratio=body/320f,dx=phase/4f*ratio;
            Swing(image,x,y+244*body/320,42*body/320,70*body/320,dx,false,true,ratio);
            Swing(image,x+278*body/320,y+244*body/320,42*body/320,70*body/320,dx*.88f,false,true,ratio);
            Swing(image,x+2*body/320,y+68*body/320,50*body/320,80*body/320,dx*.72f,false,true,ratio);
            Swing(image,x+268*body/320,y+68*body/320,50*body/320,80*body/320,dx*.72f,false,true,ratio);
            if(outfit==2) Swing(image,x+40*body/320,y,240*body/320,60*body/320,dx*.68f,true);
        }

        internal static void Accessories(Bitmap image,int outfit,int phase,bool sleeping)
        {
            int pad=image.Width-320;
            float dx=phase/5f;
            int x=pad/2,y=pad;
            int edge=outfit==Art.Christmas ? 40 : sleeping ? 55 : 68;
            Swing(image,x,y+172,edge,sleeping?130:133,dx,false);
            Swing(image,x+320-edge,y+172,edge,sleeping?130:133,dx*.88f,false);
            if(sleeping) return;
            // Ribbon tails respond sooner than the longer locks underneath.
            int ribbon=outfit==Art.Christmas ? 38 : 52;
            Swing(image,x+2,y+88,ribbon,84,dx*.72f,false,true);
            Swing(image,x+318-ribbon,y+88,ribbon,84,dx*.72f,false,true);
            if(outfit==2) Swing(image,x+40,0,240,68,dx*.96f,true);
        }

        // Read four lines. Pause briefly on a word, then move quickly back
        // to the margin. A blink during a line break never moves the book.
        internal static PointF Read(float progress,out float blink)
        {
            float time=progress*15;
            int row=time<3.6f ? 0 : time<7.8f ? 1 : time<11.2f ? 2 : 3;
            float at=time-(row==0 ? 0 : row==1 ? 3.6f : row==2 ? 7.8f : 11.2f);
            float span=row==0 ? 3.6f : row==1 ? 4.2f : row==2 ? 3.4f : 3.8f;
            float x=at/(span-.32f);
            float line=Ease(x)*.68f+.16f*Ease((x-.14f)*9)+.16f*Ease((x-.65f)*10);
            float reset=Ease((at-span+.32f)/.32f);
            float dt=Math.Min(Math.Abs(time-3.46f),Math.Abs(time-11.06f));
            blink=1-Ease((dt-.024f)/.079f);
            return new PointF(-3.6f+7.2f*line*(1-reset),1.0f+(row+reset)*.49f);
        }

        internal static void Steam(Graphics g,float u)
        {
            for(int i=0;i<2;i++)
            {
                float a=(u*4.6f+i*.5f)%1;
                float pulse=(float)Math.Sin(a*Math.PI)*Ease(u*10)*Ease((1-u)*8);
                float x=165+i*13+(float)Math.Sin(a*6+i)*3;
                float y=251-a*38;
                using(var pen=new Pen(Color.FromArgb((int)(174*pulse),255,246,226),2.1f+pulse*.6f))
                {
                    pen.StartCap=pen.EndCap=LineCap.Round;
                    g.DrawBezier(pen,x,y,x-8,y-7,x+6,y-12,x+1,y-18);
                }
            }
        }

        internal static void ReadLids(Graphics g,int outfit,float amount,bool glasses=true)
        {
            if(amount<=0) return;
            var saved=g.Save();
            for(int side=0;side<2;side++)
            {
                var state=g.Save();
                if(side==1)
                {
                    g.TranslateTransform(336,-4);
                    g.ScaleTransform(-1,1);
                }
                float y=164+19*amount;
                using(var lid=new GraphicsPath())
                using(var skin=new LinearGradientBrush(new Point(110,156),new Point(110,200),
                    Color.FromArgb(255,234,226),Color.FromArgb(255,220,213)))
                using(var lash=new SolidBrush(Color.FromArgb(54,13,24)))
                {
                    if(side==0)
                    {
                        lid.AddBezier(94,168,102,158,119,156,132,160);
                        lid.AddBezier(132,160,143,163,146,174,151,177);
                    }
                    else
                    {
                        lid.AddBezier(99,164,107,156,120,152,131,156);
                        lid.AddBezier(131,156,145,159,152,169,155,176);
                    }
                    float sweep=(side==0?103:101);
                    lid.AddLine(side==0 ? 151 : 155,176,150,y+5);
                    lid.AddBezier(150,y+5,134,y-2+amount*11,115,y-7+amount*15,sweep,y+2);
                    lid.AddLine(sweep,y+2,side==0?94:99,side==0?168:164);
                    g.FillPath(skin,lid);
                    // Meet the lower lid without covering the book or leaving
                    // fragments of the original iris below the closed lash.
                    if(amount>.30f)
                    {
                        float low=201-18*Ease((amount-.30f)/.48f);
                        using(var under=new GraphicsPath())
                        {
                            under.AddBezier(99,178,103,189,109,195,117,197);
                            under.AddBezier(117,197,126,198,141,203,148,203);
                            under.AddBezier(148,203,155,198,158,184,151,175);
                            var patch=g.Save();
                            g.SetClip(new RectangleF(98,low,59,205-low),CombineMode.Intersect);
                            g.FillPath(skin,under);
                            g.Restore(patch);
                        }
                    }
                    using(var hair=new SolidBrush(Color.FromArgb(255,221,164)))
                    using(var contour=new Pen(Color.FromArgb(79,22,32),1.45f))
                    using(var rim=new GraphicsPath())
                    {
                        if(side==0)
                        {
                            rim.AddBezier(83,168,91,169,92,168,95,166);
                            rim.AddBezier(95,166,95,176,101,189,104,194);
                            rim.AddBezier(104,194,101,185,87,177,83,168);
                            g.FillPath(hair,rim);
                            g.DrawBezier(contour,94,163,95,176,101,189,104,194);
                            using(var corner=new SolidBrush(Color.FromArgb(255,229,220)))
                                g.FillPolygon(corner,new[]{new PointF(96,168),new PointF(105,y+2),new PointF(106,190),new PointF(99,179)});
                        }
                        else
                        {
                            rim.AddBezier(89,161,96,161,97,161,99,161);
                            rim.AddBezier(99,161,99,172,98,178,104,186);
                            rim.AddBezier(104,186,97,179,94,171,89,161);
                            g.FillPath(hair,rim);
                            g.DrawBezier(contour,99,161,99,172,98,178,104,186);
                        }
                    }
                    using(var crease=new Pen(Color.FromArgb(147,209,121,114),1.1f))
                        g.DrawBezier(crease,111,165,120,161,132,162,140,168);
                    using(var line=new GraphicsPath())
                    {
                        line.AddBezier(98,y,116,y-11+amount*16,138,y-6+amount*14,151,y+7-amount*10);
                        line.AddBezier(151,y+7-amount*10,141,y+1+amount*14,116,y-3+amount*15,99,y+5);
                        line.AddLine(99,y+5,91,y-3);
                        line.AddLine(91,y-3,98,y);
                        g.FillPath(lash,line);
                    }
                }
                g.Restore(state);
            }
            if(outfit==2 && glasses)
            {
                using(var area=new Region(new RectangleF(99,157,56,41)))
                {
                    area.Union(new RectangleF(180,152,56,40));
                    g.SetClip(area,CombineMode.Intersect);
                    CasualFrames.Glass(g,"read");
                }
            }
            g.Restore(saved);
        }
    }
}
