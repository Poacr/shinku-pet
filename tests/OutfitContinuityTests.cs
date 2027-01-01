using System;
using System.Drawing;

namespace ShinkuPet
{
    internal static class OutfitContinuityTests
    {
        // Work in the 320px body space. The Christmas still includes hat
        // padding, while the native desktop reaction is an unpadded cel.
        private static int Edge(Bitmap image,int body,int y,bool fromRight)
        {
            int pad=image.Width-body;
            int row=pad+(2*y+1)*body/640;
            for(int i=0;i<body;i++)
            {
                int x=fromRight ? body-1-i : i;
                if(image.GetPixel(x+pad/2,row).A>=128) return i;
            }
            throw new Exception("Empty reaction scan line at "+y);
        }

        // Average the same patch of hair, ribbon or eye at either resolution
        // (2x2 export pixels cover 3x3 desktop pixels). Global medians alone
        // would miss a displaced face with an otherwise identical palette.
        private static Color Patch(Bitmap image,int body,int x,int y)
        {
            int pad=image.Width-body;
            int sx=pad/2+x*body/320,sy=pad+y*body/320;
            int n=body/160,r=0,g=0,b=0;
            for(int j=0;j<n;j++)
            for(int i=0;i<n;i++)
            {
                Color c=image.GetPixel(sx+i,sy+j);
                if(c.A<245) return Color.Transparent;
                r+=c.R; g+=c.G; b+=c.B;
            }
            return Color.FromArgb(r/(n*n),g/(n*n),b/(n*n));
        }

        private static void Check(Bitmap idle,Bitmap pose,int body,string name,bool raisedFinger)
        {
            if(pose==null || pose.Width!=pose.Height ||
                pose.Width!=(body==320 ? idle.Width : body))
                throw new Exception("Missing or incorrectly padded reaction "+name);

            // Compare both sides independently. The outer ribbon and hair
            // should neither narrow nor move sideways when the hand rises.
            foreach(int y in new[]{100,110,120,134,146,156,162})
            foreach(bool right in new[]{false,true})
            {
                // The casual outfit points higher. Only its fingertip
                // crosses the right ribbon from y=140.
                if(raisedFinger && right && y>=140) continue;
                int expected=Edge(idle,320,y,right);
                double actual=Edge(pose,body,y,right)*320.0/body;
                if(Math.Abs(actual-expected)>1.5)
                    throw new Exception("Head outline changed on "+name+" at y="+y+
                        (right?" right":" left")+" margin "+expected+" to "+actual);
            }

            // Below the moving hat and above the hand and mouth.
            int error=0,count=0;
            for(int y=100;y<166;y+=4)
            for(int x=16;x<304;x+=4)
            {
                // Registered fingertip tapers from x=296 at y=140 to
                // x=262 at y=165. Account for the 2px sampling footprint.
                if(raisedFinger && y>=136 && x>=288-(y-136)*6/5) continue;
                Color a=Patch(idle,320,x,y),b=Patch(pose,body,x,y);
                if(a.A==0 || b.A==0) continue;
                error+=Math.Abs(a.R-b.R)+Math.Abs(a.G-b.G)+Math.Abs(a.B-b.B);
                count++;
            }
            double mean=error/(3.0*Math.Max(count,1));
            // The casual export is sampled from the 480px desktop cel, so
            // its antialiased edges pick up the same extra resampling step.
            double limit=body!=320 ? 4.0 : name.StartsWith("2/") ? 2.1 : 1.0;
            if(count<1000 || mean>limit)
                throw new Exception("Idle face or colour changed on "+name+
                    " across "+count+" patches, mean RGB error "+mean);
        }

        // Compare the centre of the red knot (or gold bell) independently
        // of arm direction. A right gesture must keep it below the chin.
        private static void Neck(Art art,int id)
        {
            Bitmap left=art.DesktopReaction(id,"point"),right=art.DesktopReaction(id,"cheer");
            int start=id==0?340:id==1?365:349;
            int best=0,error=int.MaxValue;
            // Match the central patch, excluding both hands. A simple colour
            // centroid is biased by the opposite hand covering a bow tail.
            for(int shift=-24;shift<=24;shift++)
            {
                int d=0;
                for(int x=238;x<276;x+=2)
                for(int y=start;y<start+35;y+=2)
                {
                    Color a=left.GetPixel(x,y),b=right.GetPixel(x+shift,y);
                    d+=Math.Abs(a.R-b.R)+Math.Abs(a.G-b.G)+Math.Abs(a.B-b.B);
                }
                if(d<error) { best=shift;error=d; }
            }
            if(Math.Abs(best)>3)
                throw new Exception("Neck moved "+best+" px on outfit "+id);
        }

        internal static void Run(Art art)
        {
            foreach(int id in new[]{0,1,Art.Christmas}) Neck(art,id);
            foreach(int id in new[]{0,1,2,Art.Christmas})
            {
                var idle=art.Get(id,"idle");
                foreach(string key in new[]{"left","right","point","cheer"})
                {
                    string name=id+"/"+key;
                    bool raisedFinger=id==2 && key=="cheer";
                    Check(idle,art.Get(id,key),320,name+" export",raisedFinger);
                    Check(idle,art.DesktopReaction(id,key),Art.ReactionSize,name+" desktop",raisedFinger);
                }
            }
        }
    }
}
