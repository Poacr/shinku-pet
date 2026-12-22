using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace ShinkuPet
{
    // Both game sheets have the same daily uniform in the top-left cell.
    // Shade it once when decoding. Expressions only replace the face.
    internal static class GameUniform
    {
        private static float Unit(float t) { return Math.Min(1f,Math.Max(0,t)); }
        private static byte Mix(int original,float tint,float weight)
        {
            return (byte)(original+(tint-original)*weight+.5f);
        }

        internal static void Apply(Bitmap gameSheet)
        {
            // The crop stops below the chin, before the next outfit.
            var cloth=new Rectangle(222,387,202,215);
            var bits=gameSheet.LockBits(cloth,ImageLockMode.ReadWrite,PixelFormat.Format32bppArgb);
            try
            {
                var row=new byte[cloth.Width*4];
                for(int j=0;j<cloth.Height;j++)
                {
                    IntPtr address=IntPtr.Add(bits.Scan0,j*bits.Stride);
                    Marshal.Copy(address,row,0,row.Length);
                    int y=cloth.Y+j;
                    for(int i=0;i<row.Length;i+=4)
                    {
                        if(row[i+3]<230) continue;
                        int x=cloth.X+i/4, b=row[i], g=row[i+1], r=row[i+2];
                        int blue=b-Math.Max(r,g);
                        if(x<=372 && y>=444 && blue>7 && b>53)
                        {
                            // Periwinkle vest with violet shadows under the lapels.
                            float light=Unit((g-48)/19f);
                            float strength=Unit((blue-7)/14f)*Unit((b-53)/36f);
                            row[i]=Mix(b,182+45*light,strength);
                            row[i+1]=Mix(g,35+93*light,strength);
                            row[i+2]=Mix(r,100+17*light,strength);
                        }
                        else if(r-g>50 && b>g && r>82 && g<120 && y<=560)
                        {
                            // Crimson piping and a folded rose bow. Soft masks
                            // preserve the warm skin, collar cutout and outlines.
                            bool piping=y<469;
                            float light=Unit((r-128)/116f);
                            float strength=Unit((r-82)/66f)*Unit((b-g)/11f)*Unit((120-g)/38f);
                            row[i]=Mix(b,piping?90+5*light:111-12*light,strength);
                            row[i+1]=Mix(g,piping?15+16*light:21+46*light,strength);
                            row[i+2]=Mix(r,piping?119+75*light:151+87*light,strength);
                        }
                        else if(y<470 && b>g && b>=144 && r-g<=39 && b>=r-12)
                        {
                            float shade=Unit((b-g)/7f)*Unit((b-144)/48f)*Unit((b-r+12)/11f);
                            float light=Unit((g-163)/87f);
                            row[i]=Mix(b,233+22*light,shade);
                            row[i+1]=Mix(g,159+95*light,shade);
                            row[i+2]=Mix(r,194+61*light,shade);
                        }
                    }
                    Marshal.Copy(row,0,address,row.Length);
                }
            }
            finally {gameSheet.UnlockBits(bits);}
        }
    }
}
