using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace ShinkuPet
{
    internal static class ReactionGazeTests
    {
        private static int[] Pixels(Bitmap bitmap)
        {
            var bits=bitmap.LockBits(new Rectangle(Point.Empty,bitmap.Size),
                ImageLockMode.ReadOnly,PixelFormat.Format32bppPArgb);
            var data=new int[bitmap.Width*bitmap.Height];
            try { Marshal.Copy(bits.Scan0,data,0,data.Length); }
            finally { bitmap.UnlockBits(bits); }
            return data;
        }

        private static void Check(Art art,Gaze gaze,int id,string pose)
        {
            var original=art.Get(id,pose);
            var before=Pixels(original);
            int size=original.Width,pad=size-320;
            // The shared idle head has a wider right eye opening. Its outer
            // corner reaches x=235, while the independent poses stop at 231.
            int eyeEnd=(id==1 || id==Art.Christmas) ? 236 : 232;
            using(var swing=(Bitmap)original.Clone())
            {
                QuietMotion.ClickAccessories(swing,id,5);
                var changed=Pixels(swing);
                int countChanged=0;
                for(int i=0;i<changed.Length;i++)
                {
                    if(before[i]==changed[i]) continue;
                    int x=i%size-pad/2,y=i/size-pad;
                    countChanged++;
                    if((y>=148 && y<244) || (x>=42 && x<278 && y>=244))
                        throw new Exception("Hair crossed hand or cuff "+id+" "+pose);
                }
                if(countChanged<50) throw new Exception("Missing hair response "+id+" "+pose);
            }
            gaze.Pose(art.EyeSource(id,pose),id,pose);
            var targets=new Point?[]{new Point(-3000,160),new Point(3000,160),
                new Point(160,-3000),new Point(160,3000),null};
            const int count=2;
            var center=new double[count,4];
            for(int d=0;d<targets.Length;d++)
            using(var frame=(Bitmap)original.Clone())
            {
                gaze.Aim(targets[d],0,0,size,1000+d*250);
                using(var g=Graphics.FromImage(frame)) gaze.Paint(g,size);
                var after=Pixels(frame);
                for(int i=0;i<after.Length;i++)
                {
                    if(before[i]==after[i]) continue;
                    int x=i%size-pad/2,y=i/size-pad;
                    if(!targets[d].HasValue || y<120 || y>=205 ||
                       !((x>=94 && x<157) || (x>=168 && x<eyeEnd)))
                        throw new Exception("Mouse gaze changed protected pixel "+id+" "+pose+" "+x+","+y);
                }
                if(!targets[d].HasValue) continue;
                // Measure the red irises independently of the placement data.
                // A moving white glint alone can move this measure backwards.
                for(int eye=0;eye<count;eye++)
                {
                    double mass=0,moment=0;
                    for(int y=120;y<205;y++)
                    for(int x=eye==0?94:168;x<(eye==0?157:eyeEnd);x++)
                    {
                        int c=after[(y+pad)*size+x+pad/2];
                        int red=Math.Max(0,((c>>16)&255)-Math.Max((c>>8)&255,c&255)-50);
                        mass+=red;
                        moment+=red*(d<2?x:y);
                    }
                    if(mass==0) throw new Exception("No iris in "+id+" "+pose);
                    center[eye,d]=moment/mass;
                }
            }
            for(int e=0;e<count;e++)
                if(center[e,1]-center[e,0]<.5 || center[e,3]-center[e,2]<.3)
                    throw new Exception("Mouse gaze direction "+id+" "+pose+" eye "+e);
        }

        public static void Run()
        {
            using(var art=new Art())
            using(var gaze=new Gaze())
                foreach(int id in new[]{0,1,2,Art.Christmas})
                    foreach(string pose in new[]{"left","right","point","cheer"})
                        Check(art,gaze,id,pose);
        }
    }
}
