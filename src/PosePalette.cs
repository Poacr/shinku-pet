using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace ShinkuPet
{
    // Measured against each outfit's own idle cel. The small deltas are in
    // encoded sRGB. Keep the fully composited pose, alpha and highlights intact.
    internal static class PosePalette
    {
        private struct Shift
        {
            internal readonly int R,G,B;
            internal Shift(int r,int g,int b) {R=r;G=g;B=b;}
        }

        private sealed class Profile
        {
            internal Shift Gold,Face,Ink,Band,Shade,Eye,Cloth;
            internal Profile(Shift gold,Shift face,Shift ink,Shift band,
                Shift shade=default(Shift),Shift eye=default(Shift),Shift cloth=default(Shift))
            {
                Gold=gold; Face=face; Ink=ink; Band=band;
                Shade=shade; Eye=eye; Cloth=cloth;
            }
        }

        private static Shift D(int r,int g,int b) {return new Shift(r,g,b);}
        // The four reaction rows were drawn separately. The fourth is
        // the unpadded winter pose, before the moving hat is attached.
        private static readonly Profile[] Clicks={
            new Profile(D(1,11,7),D(1,9,7),D(9,-1,3),D(-5,-4,6),D(4,0,6),D(0,-9,-2),D(1,3,6)),
            new Profile(D(1,6,7),D(0,5,8),D(7,1,8),D(-7,-5,4),D(9,7,12),D(-7,-13,-3),D(6,5,5)),
            new Profile(D(1,7,1),D(2,10,10),D(12,0,5),D(-1,2,12),D(-2,-2,2),D(0,6,12),D(12,17,15)),
            new Profile(D(2,10,-1),D(3,10,8),D(13,1,5),D(-8,-7,3),D(-13,-9,-13),D(-7,-19,-7),D(3,4,5))
        };
        private static readonly Profile[] Pad={
            new Profile(D(0,5,1),D(0,4,2),D(14,1,3),D(0,0,2)),
            new Profile(D(-1,6,1),D(0,4,3),D(14,2,7),D(-4,2,5),D(6,9,9)),
            new Profile(D(-1,4,0),D(1,4,4),D(10,3,5),D(1,7,7)),
            new Profile(D(1,0,-2),D(1,3,3),D(6,2,3),D(1,1,1))
        };
        // Rest poses share a base drawing across outfits. Preserve their
        // props, sleeve linings, glasses, and the red heart at the collar.
        private static readonly Profile[] Rest={
            new Profile(D(1,-2,-4),D(0,-1,-1),D(-3,-1,-5),D(-5,3,0)),
            new Profile(D(1,-1,-5),D(0,-1,-1),D(3,0,4),D(-10,-2,1)),
            new Profile(D(1,-3,-6),D(0,-1,-1),D(-1,0,-2),D(-7,5,6)),
            new Profile(D(1,-3,-8),D(1,0,-1),D(1,1,-2),D(-7,-3,-7))
        };

        private static Profile ForPose(int row,string pose)
        {
            switch(pose)
            {
                case "type":
                    return new Profile(row==0?D(2,2,1):row==1?D(1,0,1):row==2?D(0,0,1):D(1,0,-2),
                        D(0,0,0),D(0,0,0),D(0,0,0));
                case "left": case "right": case "point": case "cheer": return Clicks[row];
                case "wink": case "focus": case "surprise": return Pad[row];
                case "love": case "mail": case "tea": case "flower": case "cocoa": return Rest[row];
                case "pout": case "study":
                    return new Profile(D(0,0,-1),D(0,0,0),D(1,-1,-1),D(6,0,4),
                        D(0,0,0),D(0,0,0),D(1,3,7));
                case "pencil": case "think":
                    return new Profile(D(0,0,pose=="think"?6:8),D(0,0,0),D(-11,-4,-10),D(10,8,4),D(3,5,5));
                case "punch": case "cat": case "wave":
                    return new Profile(D(1,5,3),pose=="cat"?D(0,0,0):pose=="punch"?D(0,6,6):D(0,4,4),D(27,0,3),D(3,-3,4),
                        D(0,-2,5),D(0,0,0),D(4,4,8));
                case "sleep": case "read":
                    return new Profile(D(0,0,row==0?2:row==3?-2:0),D(0,0,0),
                        row==0?D(-9,-5,-8):D(-4,-3,-3),D(row==0?9:4,-3,4));
                default:return null;
            }
        }

        private static float Ramp(float value,float start,float end)
        {
            float u=(value-start)/(end-start);
            return u<=0?0:u>=1?1:u*u*(3-2*u);
        }

        private static byte Adjust(int c,float delta)
        {
            int n=(int)(c+delta+.5f);
            return n<=0?(byte)0:n>=255?(byte)255:(byte)n;
        }

        internal static void Match(Bitmap image,int id,string pose)
        {
            int row=id==Art.Christmas?3:id;
            Profile p=ForPose(row,pose);
            if(p==null) return;
            bool click=p==Clicks[row];
            bool rest=p==Rest[row] || pose=="read" || pose=="sleep";
            var area=new Rectangle(0,0,image.Width,image.Height);
            var bits=image.LockBits(area,ImageLockMode.ReadWrite,PixelFormat.Format32bppArgb);
            try
            {
                // The same colour masks apply to the full-resolution desktop
                // pose and the 320 px theme export. Ignore accessory padding.
                int body=(click || pose=="type") ? image.Width : 320;
                int pad=image.Height-body;
                var line=new byte[image.Width*4];
                for(int j=0;j<image.Height;j++)
                {
                    int y=(j-pad)*320/body;
                    if(rest && y>241) continue;
                    IntPtr ptr=IntPtr.Add(bits.Scan0,j*bits.Stride);
                    Marshal.Copy(ptr,line,0,line.Length);
                    for(int i=0;i<line.Length;i+=4)
                    {
                        if(line[i+3]<32) continue;
                        int x=(i/4-pad/2)*320/body;
                        int r=line[i+2],g=line[i+1],b=line[i];
                        int max=Math.Max(r,Math.Max(g,b)),min=Math.Min(r,Math.Min(g,b));
                        if(min>=253) continue;
                        float gain=rest ? 1-Ramp(y,204,241) : 1;
                        if(row==2 && !click && y<45) gain*=Ramp(y,21,45);
                        if(gain<=0) continue;
                        float ink=1-Ramp(max,55,145);
                        float bright=Ramp(r,143,227);
                        float gold=Ramp(g-b,14,43)*Ramp(g,114,178)*bright;
                        float neutral=1-Ramp(max-min,9,26);
                        float skin=bright*Ramp(g,134,192)*(1-gold)*(1-neutral);
                        float shade=Ramp(r,126,194)*Ramp(g,74,119)*(1-Ramp(g,126,185))*(1-gold);
                        float red=Ramp(r,91,185)*Ramp(r-g,62,103)*(1-Ramp(g,79,125));
                        // The collar and bell already come from the idle sheet.
                        if(y>200)
                        {
                            red*=1-Ramp(y,200,221);
                            if(row==0 && y>=219 && x>135 && x<197 && (r-g>100 || b-r>26)) continue;
                            if(row==3 && x>126 && x<211 && y>=220 && y<267 && g-b>28) continue;
                        }
                        float eye=Ramp(y,108,137)*(1-Ramp(y,176,204))*Ramp(x,77,105)*(1-Ramp(x,219,244));
                        float iris=red*eye;
                        red-=iris;
                        // Only brighten soft white fabric. Roll the lift off as
                        // it approaches white so creases retain their contrast.
                        float cloth=Ramp(y,174,208)*Ramp(min,102,192)*
                            Math.Max(neutral,Ramp(b-r,-9,1)*(1-Ramp(b-r,26,56)));
                        if(row==2 && click) cloth*=1.035f;
                        float lift=1-Ramp(min,227,255);
                        if(click && row==2)
                        {
                            // Bring the grey cotton back toward the idle shirt,
                            // retaining white fold highlights and deep shadows.
                            lift=Math.Min(1f,(255-min)/26f);
                        }
                        cloth*=lift;
                        float dr=p.Gold.R*gold+p.Face.R*skin+p.Ink.R*ink+p.Shade.R*shade+p.Band.R*red+p.Eye.R*iris+p.Cloth.R*cloth;
                        float dg=p.Gold.G*gold+p.Face.G*skin+p.Ink.G*ink+p.Shade.G*shade+p.Band.G*red+p.Eye.G*iris+p.Cloth.G*cloth;
                        float db=p.Gold.B*gold+p.Face.B*skin+p.Ink.B*ink+p.Shade.B*shade+p.Band.B*red+p.Eye.B*iris+p.Cloth.B*cloth;
                        if(click)
                        {
                            // Near-black contours on the hand use the same
                            // burgundy ink as the line work on the standing pose.
                            float hand=Ramp(y,163,208)*(1-Ramp(max,14,45));
                            dr+=hand*(row==1?6:16);
                            dg+=hand*1.5f;
                            db+=hand*3;
                            if(row==3)
                            {
                                float velvet=Ramp(y,210,245)*Ramp(r,77,141)*
                                    (1-Ramp(r,175,223))*(1-Ramp(g,40,75));
                                dg-=velvet*9;
                                db-=velvet*4;
                            }
                        }
                        line[i+2]=Adjust(r,gain*dr);
                        line[i+1]=Adjust(g,gain*dg);
                        line[i]=Adjust(b,gain*db);
                    }
                    Marshal.Copy(line,0,ptr,line.Length);
                }
            }
            finally { image.UnlockBits(bits); }
        }
    }
}
