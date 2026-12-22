using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace ShinkuPet
{
    // These contact points belong to the built-in typing artwork. The
    // visible fingertip meets the top row in the jacket, the next row in
    // the other outfits. The key bed and both sleeves stay in place.
    internal static class DesktopTyping
    {
        // Each hand owns six bits in the cache key. OR both frame values
        // to let one hand rebound while its partner is already pressing.
        // Eight units equal one pixel; zero means the unmodified drawing.
        internal static int Frame(long ageMs,bool right)
        {
            if(ageMs<=0 || ageMs>=164) return 0;
            float depth=ageMs<=44 ? QuietMotion.Ease(ageMs/44f)
                : ageMs<=54 ? 1
                : ageMs<=118 ? 1-1.2f*QuietMotion.Ease((ageMs-54)/64f)
                : -.2f*(1-QuietMotion.Ease((ageMs-118)/46f));
            int travel=(int)Math.Round(28*depth);
            return travel==0 ? 0 : (8+travel) << (right ? 6 : 0);
        }

        private const int Width=50,Height=54;
        [ThreadStatic] private static int[] source;
        [ThreadStatic] private static int[] dest;

        private static int Blend(int a,int b,int portion)
        {
            int rb=((a&0xff00ff)*(256-portion)+(b&0xff00ff)*portion+0x800080)>>8;
            int green=((a&0xff00)*(256-portion)+(b&0xff00)*portion+0x8000)>>8;
            return (a&unchecked((int)0xff000000)) | (rb&0xff00ff) | (green&0xff00);
        }

        internal static void Draw(Bitmap work,int outfit,int step)
        {
            if(step<=0 || outfit==3) return;
            int left=step&63,right=(step>>6)&63;
            if(left!=0) Press(work,outfit,false,(left-8)/8f);
            if(right!=0) Press(work,outfit,true,(right-8)/8f);
        }

        private static void Press(Bitmap work,int outfit,bool right,float shift)
        {
            int pad=work.Width-400;
            int x=right ? (outfit==0 ? 210 : outfit==1 ? 207 : outfit==2 ? 205 : 204) : 124;
            int y=outfit==0 ? 284 : 280;
            var clip=new Rectangle((int)Math.Round(x*1.25)+pad/2-Width/2,(int)Math.Round(y*1.25)+pad-36,Width,Height);
            if(source==null)
            {
                source=new int[Width*Height];
                dest=new int[Width];
            }
            var bits=work.LockBits(clip,ImageLockMode.ReadWrite,PixelFormat.Format32bppPArgb);
            try
            {
                for(int row=0;row<Height;row++)
                    Marshal.Copy(IntPtr.Add(bits.Scan0,bits.Stride*row),source,row*Width,Width);

                // Move the fingertip and its outline together, taking the
                // slack up in the palm. The key face follows the fingertip
                // until its front lip is flush with the neighbouring caps.
                for(int row=1;row<Height-1;row++)
                {
                    float h=(row-36)/1.25f;
                    float rise=QuietMotion.Ease((h+22)/12f);
                    float fall=QuietMotion.Ease((9-h)/6f);
                    float travel=shift*rise*fall*1.25f;
                    if(travel==0) continue;
                    for(int col=0;col<Width;col++)
                    {
                        float d=Math.Abs(col-Width/2)/1.25f;
                        float weight=QuietMotion.Ease((19-d)/11f);
                        float sample=row-travel*weight;
                        int pos=(int)sample;
                        int offset=pos*Width+col;
                        int pixel=Blend(source[offset],source[offset+Width],(int)((sample-pos)*256));
                        if(h>=2 && h<9 && d<8 && shift>0)
                        {
                            float shade=QuietMotion.Ease((h-shift)*.45f)*QuietMotion.Ease((9-h)*.5f);
                            float paper=QuietMotion.Ease(((pixel>>16&255)-115)/80f);
                            pixel=Blend(pixel,0xA04D3F,(int)(24*shift*paper*shade*QuietMotion.Ease((8-d)*.5f)));
                        }
                        dest[col]=pixel;
                    }
                    Marshal.Copy(dest,0,IntPtr.Add(bits.Scan0,row*bits.Stride),Width);
                }
            }
            finally { work.UnlockBits(bits); }
        }
    }
}
