using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace ShinkuPet
{
    // Keep the idle silhouette in body coordinates. Expressions, clothes and
    // hands are independent foreground layers. No scaling to a pose's bounds.
    internal static class ClickLayers
    {
        private static byte[] Pixels(Bitmap b)
        {
            var bytes=new byte[4*b.Width*b.Height];
            var bits=b.LockBits(new Rectangle(Point.Empty,b.Size),ImageLockMode.ReadOnly,PixelFormat.Format32bppArgb);
            try
            {
                for(int y=0;y<b.Height;y++)
                    Marshal.Copy(IntPtr.Add(bits.Scan0,y*bits.Stride),bytes,y*4*b.Width,4*b.Width);
            }
            finally { b.UnlockBits(bits); }
            return bytes;
        }

        // Cubic tracing of the portion of each gesture in front of the hair
        // and cheek. The remainder is hidden in the opaque torso layer.
        private static readonly int[][] Hands={
            new[]{113,380, 104,360,111,352,117,343, 119,337,124,328,132,326,
                134,321,138,319,144,318, 134,287,163,276,176,304,
                183,312,178,314,189,323, 207,338,211,370,207,383,
                192,406,131,410,113,380},
            new[]{110,364, 97,354,85,342,91,330, 97,320,107,322,116,333,
                95,295,126,284,137,316, 130,280,163,275,166,312,
                171,284,205,290,194,326, 193,332,191,339,190,341,
                207,332,228,349,210,365, 195,397,162,411,136,395, 113,385,116,368,110,364},
            new[]{218,344, 182,333,137,315,111,298, 88,288,60,270,51,270,
                39,270,35,288,55,301, 58,303,60,304,63,305,
                58,311,57,318,58,325, 57,331,59,338,63,341,
                61,355,77,358,93,353, 100,355,105,353,112,349,
                145,365,181,377,210,392, 222,379,221,357,218,344},
            new[]{274,343, 325,333,373,299,410,281, 434,258,446,286,425,301,
                423,302,420,304,416,305, 425,310,423,317,425,323,
                425,334,425,338,420,344, 415,357,400,358,391,352,
                384,353,381,350,375,351, 348,369,319,378,287,392},
            new[]{116,394, 108,381,111,364,121,352, 130,338,136,330,151,329,
                146,300,170,290,181,314, 188,324,182,328,193,338,
                206,350,212,370,208,397, 196,427,127,422,116,394},
            new[]{94,366, 75,345,88,321,111,342, 93,304,119,293,132,317,
                127,290,156,283,161,316, 164,290,201,301,185,341,
                185,344,182,348,182,351, 203,338,221,362,200,381,
                178,408,122,425,94,366},
            new[]{203,346, 176,337,152,321,133,318, 126,300,114,304,102,298,
                80,286,52,266,41,269, 29,272,32,287,53,297,
                48,302,47,310,48,318, 41,329,45,335,49,340,
                51,347,58,349,67,349, 75,368,94,375,110,370,
                132,380,159,391,184,411},
            new[]{290,344, 321,350,327,331,356,314, 363,292,378,289,392,292,
                419,279,446,258,454,275, 459,281,443,292,429,298,
                440,304,436,316,439,323, 439,335,434,345,422,347,
                414,365,398,372,378,370, 360,386,345,396,315,411}
        };

        private static byte[] Coverage(int index,int size)
        {
            int[] curve=Hands[index];
            using(var mask=new Bitmap(size,size))
            using(var path=new GraphicsPath())
            {
                for(int i=2;i<curve.Length;i+=6)
                    path.AddBezier(curve[i-2],curve[i-1],curve[i],curve[i+1],
                        curve[i+2],curve[i+3],curve[i+4],curve[i+5]);
                path.CloseFigure();
                using(var g=Graphics.FromImage(mask))
                {
                    g.SmoothingMode=SmoothingMode.AntiAlias;
                    g.PixelOffsetMode=PixelOffsetMode.Half;
                    g.ScaleTransform(size/480f,size/480f);
                    g.FillPath(Brushes.White,path);
                    using(var pen=new Pen(Color.White,1.45f))
                    {
                        pen.LineJoin=LineJoin.Round;
                        g.DrawPath(pen,path);
                    }
                }
                return Pixels(mask);
            }
        }

        private static float Ramp(float value,float low,float high)
        {
            return QuietMotion.Ease((value-low)/(high-low));
        }

        private static byte[] Head(Bitmap idle,int size)
        {
            if(size==idle.Width) return Pixels(idle);
            using(var layer=new Bitmap(size,size))
            {
                using(var g=Graphics.FromImage(layer))
                {
                    g.PixelOffsetMode=PixelOffsetMode.Half;
                    g.InterpolationMode=InterpolationMode.HighQualityBicubic;
                    g.DrawImage(idle,new Rectangle(0,0,size,size),0,0,idle.Width,idle.Height,GraphicsUnit.Pixel);
                }
                return Pixels(layer);
            }
        }

        // Shift the centre of the collar under the chin, fading the offset
        // out over the shoulder. The fingertips and hair stay in place.
        private static float Neck(float x,float y,int id)
        {
            float offset=id==0?20:id==1?4-3*Ramp(y,359,399):21-7*Ramp(y,380,413);
            float t=Ramp(y,id==0?326:325,id==0?332:340);
            return offset*t*Ramp(x,118,213)*(1-Ramp(x,295,392));
        }

        internal static void Align(Bitmap pose,Bitmap idle,int id,int column)
        {
            int size=pose.Width;
            bool winter=id==Art.Christmas;
            var original=Pixels(pose);
            var output=id==0 ? (byte[])original.Clone() : Head(idle,size);
            var hand=id==0 ? null : Coverage((winter?4:0)+column,size);
            float scale=size/480f;
            for(int j=(int)(255*scale);j<size;j++)
            for(int i=0;i<size;i++)
            {
                float x=(i+.5f)/scale,y=(j+.5f)/scale;
                int pos=(j*size+i)*4;
                float sample=i,weight=1;
                if(id!=0)
                {
                    float chin=(winter?341:346)-.0022f*(x-250)*(x-250);
                    float edge=Math.Min(x,480-x);
                    float top=Math.Max(winter?322:337,chin);
                    float fringe=Ramp(191-edge,11,48);
                    if(winter)
                    {
                        // Keep the tips of the two short locks in front of the fur.
                        if(x>=170 && x<190) top=Math.Max(top,353-1.2f*(x-170));
                        if(x<170)
                        {
                            float d=170-x;
                            top=Math.Max(top,353-.16f*d-.0055f*d*d);
                            if(x<126) top=Math.Max(top,336+16*Ramp(126-x,0,20));
                        }
                        if(x>308)
                        {
                            float d=x-334;
                            top=Math.Max(top,d<0?344+1.21f*d:344-.24f*d-.007f*d*d);
                            if(x>366) top=Math.Max(top,330+7*Ramp(x,366,386));
                        }
                    }
                    else top+=21*fringe;
                    float lower=Ramp(y,top-1,top+1+fringe*(winter?2:8));
                    if(winter)
                    {
                        float border=x<240?85:88;
                        lower*=Ramp(edge,border,border+8);
                    }
                    else
                    {
                        // The idle forearm occupies the space behind the new
                        // elbow. Continue the pink lock across that narrow gap.
                        if(x>333 && x<356 && y>401 && y<450)
                        {
                            float cover=Ramp(x,333,339)*(1-Ramp(x,348,352))*
                                Ramp(y,401,411)*(1-Ramp(y,442,449));
                            int hair=((int)(400*scale)*size+(int)(354*scale))*4;
                            for(int k=0;k<3;k++)
                                output[pos+k]=(byte)(output[pos+k]+(output[hair+k]-output[pos+k])*cover+.5f);
                        }
                        float border=x<240?136:128+13*Ramp(y,412,431);
                        lower*=Ramp(edge,border,border+3);
                    }
                    weight=Math.Max(hand[pos+3]/255f,lower);
                    if(y<330 && x>215 && x<301)
                    {
                        // Transfer the original mouth, including the subtle
                        // closed lip on right click. Blend only in bare skin.
                        float u=(x-259)/34f,v=(y-(winter?298:302))/29f;
                        weight=1-Ramp(u*u+v*v,.56f,1f);
                        sample-=scale*(winter && column==3?19:winter && column==0?1:4);
                    }
                }
                if(weight<=0) continue;
                if(column==3 && y>=319) sample-=scale*Neck(x,y,id);
                int left=(int)sample;
                float phase=sample-left;
                float row=j;
                if(id==1 && y>=429)
                    row-=scale*(x<240?4:2)*Ramp(y,429,452)*(1-Ramp(Math.Min(x,480-x),142,163));
                if(winter && y>=398)
                {
                    float depth=(x<240 ? (column<2?10:1) : (column<2?8:column==2?5:1));
                    row-=scale*depth*Ramp(y,398,442)*(1-Ramp(Math.Min(x,480-x),91,123));
                }
                int p=((int)row*size+left)*4;
                for(int k=0;k<4;k++)
                {
                    float value=original[p+k];
                    if(phase!=0) value+=(original[p+k+4]-value)*phase;
                    if(row!=(int)row)
                    {
                        int q=p+size*4;
                        float next=original[q+k];
                        if(phase!=0) next+=(original[q+k+4]-next)*phase;
                        value+=(next-value)*(row-(int)row);
                    }
                    output[pos+k]=(byte)(output[pos+k]+(value-output[pos+k])*weight+.5f);
                }
            }
            var bits=pose.LockBits(new Rectangle(Point.Empty,pose.Size),ImageLockMode.WriteOnly,PixelFormat.Format32bppArgb);
            try
            {
                for(int y=0;y<size;y++)
                    Marshal.Copy(output,y*size*4,IntPtr.Add(bits.Scan0,y*bits.Stride),size*4);
            }
            finally { pose.UnlockBits(bits); }
        }
    }
}
