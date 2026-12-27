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
        // Left, right, point, cheer for each outfit. Each eye is given by
        // centre X/Y and horizontal/vertical clearance inside the lash line
        // in the unpadded 320px cell. A closed eye has no moving region.
        private static readonly int[,] Eyes={
            {131,161,21,18, 206,153,21,18},
            {131,162,21,17, 205,159,21,18},
            {120,176,20,16, 194,150,21,18},
            {130,176,21,16,   0,  0, 0, 0},

            {131,166,21,18, 208,158,21,19},
            {132,167,22,17, 206,165,22,18},
            {120,170,20,16, 194,145,21,18},
            {128,173,21,16,   0,  0, 0, 0},

            {133,172,21,16, 205,165,21,16},
            {133,175,20,15, 205,171,21,16},
            {123,185,19,15, 192,161,19,16},
            {132,186,19,15,   0,  0, 0, 0},

            {132,167,21,18, 208,159,21,19},
            {132,168,21,17, 207,166,21,18},
            {118,175,20,16, 193,149,21,18},
            {129,177,21,16,   0,  0, 0, 0}
        };

        private readonly Eye left,right;
        private readonly float scale;
        internal readonly float CenterX,CenterY;

        internal static ReactionGaze TryCreate(Bitmap art,int outfit,string pose)
        {
            if(outfit==3 || outfit<0 || outfit>4) return null;
            int col=pose=="left"?0:pose=="right"?1:pose=="point"?2:pose=="cheer"?3:-1;
            if(col<0) return null;
            return new ReactionGaze(art,(outfit==4?3:outfit)*4+col,outfit==2);
        }

        private ReactionGaze(Bitmap art,int row,bool glasses)
        {
            int pad=art.Width-320;
            int x=Eyes[row,0]+pad/2,y=Eyes[row,1]+pad;
            int u=Eyes[row,4]+pad/2,v=Eyes[row,5]+pad;
            left=new Eye(art,x,y,Eyes[row,2],Eyes[row,3]);
            if(Eyes[row,6]>0) right=new Eye(art,u,v,Eyes[row,6],Eyes[row,7]);
            CenterX=right==null?x+36:(x+u)*.5f;
            CenterY=right==null?y-12:(y+v)*.5f;
            // Gaze.Aim already limits travel more tightly behind glasses.
            scale=glasses?.78f:.60f;
        }

        internal void Paint(Graphics g,float dx,float dy)
        {
            if(dx==0 && dy==0) return;
            g.InterpolationMode=InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode=PixelOffsetMode.Half;
            left.Paint(g,dx*scale,dy*scale);
            if(right!=null) right.Paint(g,dx*scale,dy*scale);
        }

        public void Dispose()
        {
            left.Dispose();
            if(right!=null) right.Dispose();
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
