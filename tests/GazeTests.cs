using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace ShinkuPet
{
    internal static class GazeTests
    {
        private static int[] Pixels(Bitmap frame)
        {
            var data=frame.LockBits(new Rectangle(Point.Empty,frame.Size),ImageLockMode.ReadOnly,PixelFormat.Format32bppPArgb);
            var pixels=new int[frame.Width*frame.Height];
            try { Marshal.Copy(data.Scan0,pixels,0,pixels.Length); }
            finally { frame.UnlockBits(data); }
            return pixels;
        }

        // Compare at the same instant so the ordinary breathing animation cancels out.
        private static void CheckPose(Art art,int outfit,int size,long time,bool follows)
        {
            string context="outfit "+outfit+", "+size+"px at "+time+"ms";
            using(var original=new Renderer(art,new Motion(123),size))
            {
                original.Draw(outfit,time);
                int[] neutral=Pixels(original.Frame);
                int w=original.Frame.Width;
                // Bounds of the open eyes in the 400px reference frame, including
                // the lower position of the glasses in the casual outfit.
                var eyes=new[]{Rectangle.FromLTRB(131,196,202,269),Rectangle.FromLTRB(213,188,282,264)};
                var targets=new[]{new Point(-1200,w*58/100),new Point(1200,w*58/100),
                    new Point(w/2,-1200),new Point(w/2,1200)};
                var centers=new PointF[2,4];
                for(int d=0;d<(follows?4:1);d++)
                using(var r=new Renderer(art,new Motion(123),size))
                {
                    r.Draw(outfit,time-256,pointer:targets[d]);
                    r.Draw(outfit,time,pointer:targets[d]);
                    var frame=Pixels(r.Frame);
                    for(int i=0;i<frame.Length;i++)
                    {
                        if(frame[i]==neutral[i]) continue;
                        int x=(i%w)*400/w, y=(i/w)*400/w;
                        if(!follows || (!eyes[0].Contains(x,y) && !eyes[1].Contains(x,y)))
                            throw new Exception("Gaze changed a protected pixel at "+x+","+y+" for "+context);
                    }
                    if(!follows) continue;
                    for(int eye=0;eye<2;eye++) centers[eye,d]=Iris(frame,w,eyes[eye]);
                    r.Draw(outfit,time);
                    if(!System.Linq.Enumerable.SequenceEqual(neutral,Pixels(r.Frame)))
                        throw new Exception("Disabling gaze failed to restore "+context);
                }
                if(follows)
                    for(int eye=0;eye<2;eye++)
                        if(centers[eye,0].X>=centers[eye,1].X || centers[eye,2].Y>=centers[eye,3].Y)
                            throw new Exception("Wrong gaze direction for eye "+eye+", "+context);
            }
        }

        // Red chroma follows the iris without counting highlights or the white of the eye.
        private static PointF Iris(int[] pixels,int w,Rectangle eye)
        {
            double xSum=0,ySum=0,total=0;
            for(int y=eye.Top*w/400;y<eye.Bottom*w/400;y++)
            for(int x=eye.Left*w/400;x<eye.Right*w/400;x++)
            {
                int color=pixels[y*w+x];
                int red=(color>>16)&255, green=(color>>8)&255, blue=color&255;
                int weight=Math.Max(0,red-Math.Max(green,blue)-50);
                xSum+=x*weight; ySum+=y*weight; total+=weight;
            }
            if(total==0) throw new Exception("Cannot locate iris in gaze test");
            return new PointF((float)(xSum/total),(float)(ySum/total));
        }

        internal static void CheckFeather(Bitmap idle,Bitmap watching,int outfit,bool above)
        {
            int[] reference=Pixels(idle), frame=Pixels(watching);
            // Include the lower eye position under the Christmas hat.
            var eyes=new[]{Rectangle.FromLTRB(131,196,202,292),Rectangle.FromLTRB(213,188,282,286)};
            foreach(var eye in eyes)
            {
                var a=Iris(reference,idle.Width,eye);
                var b=Iris(frame,watching.Width,eye);
                if(b.X>=a.X || (above ? b.Y>=a.Y : b.Y<=a.Y))
                    throw new Exception("Feather gaze should point "+(above?"up":"down")+" and left for outfit "+outfit);
            }
        }

        private static void Settling(Art art)
        {
            var m=new Motion();
            using(var r=new Renderer(art,m,256))
            {
                var a=new Point(-900,170);
                var b=new Point(900,170);
                r.Draw(0,1,pointer:a);
                if(!r.Draw(0,17,pointer:b) || !r.EyesMoving)
                    throw new Exception("Gaze failed to ease after reversal");
                r.Draw(0,300,pointer:b);
                if(r.EyesMoving || r.Draw(0,300,pointer:b))
                    throw new Exception("Stationary gaze should use the cached frame");
                m.SwitchGame(GameProfile.Defaults()[0],301);
                r.Draw(0,301,pointer:b);
                if(r.Draw(0,301,pointer:a) || r.EyesMoving)
                    throw new Exception("Game mode must ignore desktop gaze");
                m.SwitchGame(null,302);
                if(!r.Draw(0,302,pointer:a)) throw new Exception("Gaze did not resume after game");
            }
        }

        public static void Run()
        {
            using(var art=new Art())
            {
                Settling(art);
                for(int outfit=0;outfit<3;outfit++)
                {
                    foreach(int size in Preferences.Sizes) CheckPose(art,outfit,size,400,true);
                    var timer=new Motion(123);
                    long blink=3000;
                    while(blink<7002 && timer.Pose(blink,outfit)!="blink") blink++;
                    CheckPose(art,outfit,256,blink+50,false);
                    CheckPose(art,outfit,256,91000,false);
                }
                art.SetCustom(new Dictionary<string,Bitmap>{{"idle",(Bitmap)art.Get(0,"idle").Clone()}});
                CheckPose(art,3,256,400,false);
            }
        }
    }
}
