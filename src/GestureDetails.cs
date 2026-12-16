using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace ShinkuPet
{
    internal static class GestureDetails
    {
        private static float Ease(float t,float from,float to)
        {
            float f=Math.Max(0,Math.Min(1,(t-from)/(to-from)));
            return f*f*(3-2*f);
        }

        private enum Part { Glasses, Sleeves, Gift }

        // The last sample is also the permanent drawing for the rest of the slot.
        public static float End(string pose)
        {
            switch(pose)
            {
                case "think": return .64f;
                case "pencil": return .65f;
                case "study": return .30f;
                case "pout": return .25f;
                case "love": return .24f;
                default: return 0;
            }
        }

        internal static void Draw(Graphics g,Bitmap source,string pose,float progress)
        {
            var saved=g.Save();
            try
            {
                g.SmoothingMode=SmoothingMode.AntiAlias;
                if(pose=="think" || pose=="pencil") IdleHands.Draw(g,pose,progress);
                else if(pose=="love")
                {
                    // Move the whole grip, including the outline and both wrists, together.
                    float lift=Ease(progress,0,End(pose));
                    if(lift>0) Move(g,source,new Rectangle(51,193,190,127),lift,Part.Gift);
                }
                else if(pose=="study")
                {
                    float push=Ease(progress,.01f,.18f);
                    if(push>0)
                    {
                        Move(g,source,new Rectangle(35,126,207,148),push,Part.Glasses);
                        Reflection(g,push,Ease(progress,.06f,End(pose)));
                    }
                }
                else if(pose=="pout")
                {
                    float squeeze=Ease(progress,.01f,End(pose));
                    if(squeeze>0) Move(g,source,new Rectangle(79,249,187,70),squeeze,Part.Sleeves);
                }
            }
            finally { g.Restore(saved); }
        }

        // Reuse the large scratch buffer while the renderer is active.
        [ThreadStatic] private static int[] pixels;

        // Smoothly pin the edges of the patch to the untouched hair and collar.
        // The fingertip and rim share a lift, the wrist follows, and the cuff stays put.
        // For folded arms the elbows instead tuck in towards the crossing sleeves.
        private static void Move(Graphics g,Bitmap source,Rectangle box,float amount,Part part)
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
                            if(part==Part.Glasses)
                            {
                                float lift=amount*Ease(x,39,73)*Ease(x,237,209)*Ease(y,130,174);
                                lift*=Ease(y,230+40*Ease(x,123,86),201);
                                dx=lift;
                                dy=-lift*(3+Ease(x,180,80));
                            }
                            else if(part==Part.Gift)
                            {
                                dx=0;
                                dy=-4*amount*Ease(i,0,32)*Ease(i,w-2,w-38)*Ease(j,0,27)*Ease(j,h-2,h-15);
                            }
                            else
                            {
                                float tuck=amount*Ease(x,85,126)*Ease(x,260,219)*Ease(y,251,268)*Ease(y,318,309);
                                dx=(174-x)*.054f*tuck;
                                dy=-tuck*(3+Ease(x,225,130));
                            }
                            int sx=(int)((i-dx)*256+.5f),sy=(int)((j-dy)*256+.5f);
                            int a=(sy>>8)*w+(sx>>8);
                            row[i]=((sx|sy)&255)==0 ? pixels[a] :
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
            var white=Color.FromArgb((int)(92*Math.Sin(Math.PI*sweep)),Color.White);
            using(var lens=new GraphicsPath())
            using(var bright=new Pen(white,5))
            using(var thin=new Pen(white,1.7f))
            {
                lens.AddEllipse(155+push,162-3*push,52,34);
                g.SetClip(lens,CombineMode.Intersect);
                float x=177+32*sweep;
                g.DrawLine(bright,x,149,x-24,204);
                g.DrawLine(thin,x+7,149,x-17,204);
            }
        }
    }
}
