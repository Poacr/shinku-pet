using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace ShinkuPet
{
    internal static class ReadingActions
    {
        private static float Ease(float t,float from,float to)
        {
            float f=Math.Max(0,Math.Min(1,(t-from)/(to-from)));
            return f*f*(3-2*f);
        }

        internal static void Draw(Graphics g,Bitmap source,string pose,float progress)
        {
            var saved=g.Save();
            try
            {
                g.SmoothingMode=SmoothingMode.AntiAlias;
                if(pose=="read")
                    TurnPage(g,Ease(progress,.27f,.63f));
                else if(pose=="study")
                {
                    float push=Ease(progress,.12f,.30f)-Ease(progress,.48f,.84f);
                    if(push>0)
                    {
                        Move(g,source,new Rectangle(35,126,207,148),push,true);
                        Reflection(g,push,Ease(progress,.17f,.54f));
                    }
                }
                else if(pose=="pout")
                {
                    float squeeze=Ease(progress,.06f,.30f)-Ease(progress,.53f,.92f);
                    if(squeeze>0) Move(g,source,new Rectangle(79,249,187,70),squeeze,false);
                }
            }
            finally { g.Restore(saved); }
        }

        // Reuse the large scratch buffer while the renderer is active.
        [ThreadStatic] private static int[] pixels;

        // Smoothly pin the edges of the patch to the untouched hair and collar.
        // The fingertip and rim share a lift, the wrist follows, and the cuff stays put.
        // For folded arms the elbows instead tuck in towards the crossing sleeves.
        private static void Move(Graphics g,Bitmap source,Rectangle box,float amount,bool glasses)
        {
            int w=box.Width,h=box.Height;
            if(pixels==null || pixels.Length<w*h) pixels=new int[w*h];
            int[] row=new int[w];
            var data=source.LockBits(box,ImageLockMode.ReadOnly,PixelFormat.Format32bppPArgb);
            try
            {
                for(int i=0;i<h;i++)
                    Marshal.Copy(IntPtr.Add(data.Scan0,i*data.Stride),pixels,i*w,w);
            }
            finally { source.UnlockBits(data); }

            using(var layer=new Bitmap(w,h,PixelFormat.Format32bppPArgb))
            {
                data=layer.LockBits(new Rectangle(0,0,w,h),ImageLockMode.WriteOnly,layer.PixelFormat);
                try
                {
                    for(int j=0;j<h;j++)
                    {
                        int y=j+box.Y;
                        for(int i=0;i<w;i++)
                        {
                            int x=i+box.X;
                            float dx,dy;
                            if(glasses)
                            {
                                float lift=amount*Ease(x,39,73)*Ease(x,237,209)*Ease(y,130,174);
                                lift*=Ease(y,230+40*Ease(x,123,86),201);
                                dx=2*lift;
                                dy=-lift*(4+2*Ease(x,180,80));
                            }
                            else
                            {
                                float tuck=amount*Ease(x,85,126)*Ease(x,260,219)*Ease(y,251,268)*Ease(y,318,309);
                                dx=(174-x)*.074f*tuck;
                                dy=-tuck*(5+2*Ease(x,225,130));
                            }
                            int sx=(int)((i-dx)*256+.5f),sy=(int)((j-dy)*256+.5f);
                            int a=(sy>>8)*w+(sx>>8);
                            row[i]=dx==0 && dy==0 ? pixels[a] :
                                Mix(Mix(pixels[a],pixels[a+1],sx&255),
                                    Mix(pixels[a+w],pixels[a+w+1],sx&255),sy&255);
                        }
                        Marshal.Copy(row,0,IntPtr.Add(data.Scan0,j*data.Stride),w);
                    }
                }
                finally { layer.UnlockBits(data); }
                var state=g.Save();
                g.CompositingMode=CompositingMode.SourceCopy;
                using(var attr=new ImageAttributes())
                {
                    attr.SetWrapMode(WrapMode.TileFlipXY);
                    g.DrawImage(layer,box,0,0,w,h,GraphicsUnit.Pixel,attr);
                }
                g.Restore(state);
            }
        }

        // Interpolate premultiplied colours, including the white outline over transparency.
        private static int Mix(int a,int b,int weight)
        {
            const int mask=0x00ff00ff;
            int rb=(((a&mask)*(256-weight)+(b&mask)*weight+0x800080)>>8)&mask;
            int ga=(((a>>8)&mask)*(256-weight)+((b>>8)&mask)*weight+0x800080)&(mask<<8);
            return rb|ga;
        }

        private static void Reflection(Graphics g,float push,float sweep)
        {
            if(sweep<=0 || sweep>=1) return;
            var white=Color.FromArgb((int)(124*Math.Sin(Math.PI*sweep)),Color.White);
            using(var lens=new GraphicsPath())
            using(var bright=new Pen(white,5))
            using(var thin=new Pen(white,1.7f))
            {
                lens.AddEllipse(155,163-4*push,52,34);
                g.SetClip(lens,CombineMode.Intersect);
                float x=177+32*sweep;
                g.DrawLine(bright,x,149,x-24,204);
                g.DrawLine(thin,x+7,149,x-17,204);
            }
        }

        // Only the part of the turning leaf above the two stacks is visible.
        private static void TurnPage(Graphics g,float t)
        {
            if(t<=0 || t>=1) return;
            float curve=(float)Math.Sin(Math.PI*t);
            float x=168-76*(float)Math.Cos(Math.PI*t)+7*curve;
            float y=197-29*curve;
            using(var leaf=new GraphicsPath())
            {
                leaf.AddBezier(168,218,168+(x-168)*.26f-17*curve,201-8*curve,
                               x+(168-x)*.35f-16*curve,y-3,x,y);
                leaf.AddBezier(x,y,x+4*curve,y+14,x+3*curve,211,x,225);
                leaf.AddLine(x,225,168,225);
                leaf.CloseFigure();
                using(var exposed=new GraphicsPath())
                {
                    exposed.AddBezier(91,197,119,196,155,204,168,218);
                    exposed.AddBezier(168,218,183,202,218,195,245,196);
                    exposed.AddLine(245,196,253,147);
                    exposed.AddLine(253,147,82,147);
                    exposed.CloseFigure();
                    g.SetClip(exposed,CombineMode.Intersect);
                }
                using(var paper=new LinearGradientBrush(new PointF(168,y-5),new PointF(168,219),
                                                        Color.White,Color.FromArgb(201,180,200)))
                using(var edge=new Pen(Color.FromArgb(58,23,31),1.8f){LineJoin=LineJoin.Round})
                {
                    g.FillPath(paper,leaf);
                    g.DrawPath(edge,leaf);
                }
            }
        }
    }
}
