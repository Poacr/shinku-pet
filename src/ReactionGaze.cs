using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace ShinkuPet
{
    // Mouse cels have their own head angles, lash lines and lens reflections.
    // Move the painted pupil and catchlights together inside each open eye.
    internal sealed class ReactionGaze : IDisposable
    {
        // Left, right, point, cheer for the daily and casual outfits. Each eye is given by
        // centre X/Y and horizontal/vertical clearance inside the lash line
        // in the unpadded 320px cell.
        private static readonly int[,] Eyes={
            {132,160,21,17,204,152,21,17},
            {131,160,21,17,203,152,21,17},
            {131,160,21,17,202,152,21,17},
            {130,160,21,17,201,152,21,17},
            {132,167,20,15,204,159,20,15},
            {131,167,20,15,203,164,20,15},
            {131,167,20,15,203,164,20,15},
            {129,167,20,15,203,164,20,15}
        };

        private readonly Eye left,right;
        private readonly float scale;
        internal readonly float CenterX,CenterY;

        internal static int Column(string pose)
        {
            return pose=="left"?0:pose=="right"?1:pose=="point"?2:pose=="cheer"?3:-1;
        }

        internal static ReactionGaze TryCreate(Bitmap art,int outfit,string pose)
        {
            if(outfit!=0 && outfit!=2) return null;
            int col=Column(pose);
            if(col<0) return null;
            return new ReactionGaze(art,(outfit==2?4:0)+col,outfit==2);
        }

        private readonly float ratio;
        private ReactionGaze(Bitmap art,int row,bool glasses)
        {
            int x=Eyes[row,0],y=Eyes[row,1],u=Eyes[row,4],v=Eyes[row,5];
            ratio=art.Width/320f;
            left=new Eye(art,Map(x),Map(y),Map(Eyes[row,2]),Map(Eyes[row,3]));
            right=new Eye(art,Map(u),Map(v),Map(Eyes[row,6]),Map(Eyes[row,7]));
            CenterX=(x+u)*.5f;
            CenterY=(y+v)*.5f;
            // Gaze.Aim already limits travel more tightly behind glasses.
            scale=ratio*(glasses?.78f:.60f);
        }

        private int Map(int value) { return (int)Math.Round(value*ratio); }

        internal void Paint(Graphics g,float dx,float dy)
        {
            if(dx==0 && dy==0) return;
            g.ScaleTransform(1/ratio,1/ratio);
            g.InterpolationMode=InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode=PixelOffsetMode.Half;
            left.Paint(g,dx*scale,dy*scale);
            right.Paint(g,dx*scale,dy*scale);
        }

        public void Dispose()
        {
            left.Dispose();
            right.Dispose();
        }

        private sealed class Eye : IDisposable
        {
            private readonly Bitmap layer;
            private readonly Rectangle area;
            private readonly int[] source,output;
            private readonly PointF[] motion;
            private readonly int width,height;
            private float lastX,lastY;

            internal Eye(Bitmap art,int cx,int cy,int rx,int ry)
            {
                width=2*rx+2; height=2*ry+2;
                area=new Rectangle(cx-rx-1,cy-ry-1,width,height);
                source=new int[width*height];
                output=new int[source.Length];
                motion=new PointF[source.Length];
                var bits=art.LockBits(area,ImageLockMode.ReadOnly,PixelFormat.Format32bppPArgb);
                try
                {
                    for(int y=0;y<height;y++)
                        Marshal.Copy(IntPtr.Add(bits.Scan0,y*bits.Stride),source,y*width,width);
                }
                finally { art.UnlockBits(bits); }
                layer=new Bitmap(width,height,PixelFormat.Format32bppPArgb);

                // A rigid centre keeps the pupil circular. Taper displacement
                // to zero before the fixed rim, leaving lashes and glasses in
                // the original cel. Always sample that cel, never a prior gaze.
                for(int y=1;y<height-1;y++)
                for(int x=1;x<width-1;x++)
                {
                    float u=(x-rx-.5f)/rx,v=(y-ry-.5f)/ry;
                    if(u*u+v*v>=1) continue;
                    // Clearance along each axis keeps a horizontal glance
                    // from compressing the upper reflection against the lid.
                    float h=(float)Math.Sqrt(1-v*v)-Math.Abs(u);
                    float vGap=(float)Math.Sqrt(1-u*u)-Math.Abs(v);
                    motion[y*width+x]=new PointF(Falloff(h),Falloff(vGap));
                }
            }

            private static float Falloff(float clearance)
            {
                float q=Math.Min(1,clearance/.60f);
                return q*q*(3-2*q);
            }

            private static int Mix(int a,int b,int f)
            {
                unchecked
                {
                    int rb=((a&0xff00ff)*(256-f)+(b&0xff00ff)*f+0x800080)>>8;
                    int green=((a&0xff00)*(256-f)+(b&0xff00)*f+0x8000)>>8;
                    return (int)0xff000000|(rb&0xff00ff)|(green&0xff00);
                }
            }

            private void Sample(float dx,float dy)
            {
                // Shorter openings (notably a tilted face behind the clear
                // rim) have less room. Limit travel to a quarter radius even
                // if the caller supplies a larger attention offset.
                float room=(Math.Min(width,height)-2)*.125f;
                float distance=(float)Math.Sqrt(dx*dx+dy*dy);
                float factor=distance>room ? room/distance : 1f;
                for(int y=1;y<height-1;y++)
                for(int x=1;x<width-1;x++)
                {
                    int i=y*width+x;
                    var q=motion[i];
                    if(q.X==0 && q.Y==0) continue;
                    float sx=x-q.X*factor*dx,sy=y-q.Y*factor*dy;
                    int ix=(int)sx,iy=(int)sy,j=iy*width+ix;
                    int fx=(int)((sx-ix)*256),fy=(int)((sy-iy)*256);
                    int a=Mix(source[j],source[j+1],fx);
                    int b=Mix(source[j+width],source[j+width+1],fx);
                    output[i]=Mix(a,b,fy);
                }
                var bits=layer.LockBits(new Rectangle(0,0,width,height),ImageLockMode.WriteOnly,
                    PixelFormat.Format32bppPArgb);
                try { Marshal.Copy(output,0,bits.Scan0,output.Length); }
                finally { layer.UnlockBits(bits); }
                lastX=dx;lastY=dy;
            }

            internal void Paint(Graphics g,float dx,float dy)
            {
                if(dx!=lastX || dy!=lastY) Sample(dx,dy);
                g.DrawImage(layer,area,0,0,width,height,GraphicsUnit.Pixel);
            }

            public void Dispose() { layer.Dispose(); }
        }
    }
}
