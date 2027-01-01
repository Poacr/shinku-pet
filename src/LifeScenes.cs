using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace ShinkuPet
{
    // The five approved drawings occupy cells 0..4. Cell 5 holds the two
    // hands, pencil, butterfly and its observer's irises. All motion is in
    // source pixels, around fixed pivots. No head or clothing is rescaled.
    internal sealed class LifeScenes : IDisposable
    {
        private const int Width=560,Height=624;
        private readonly Gaze gaze=new Gaze();
        private int looking=-1;
        private Bitmap sheet;

        internal static bool IsScene(int outfit,string pose)
        {
            if(pose=="horizon") return outfit==0 || outfit==1 || outfit==Art.Christmas;
            return (outfit==0 && (pose=="rub" || pose=="yawn" || pose=="diary")) ||
                (outfit==1 && pose=="butterfly") || (outfit==Art.Christmas && pose=="gift");
        }

        private void LoadSheet()
        {
            using(var input=typeof(LifeScenes).Assembly.GetManifestResourceStream("living.png"))
            using(var source=new Bitmap(input))
            {
                if(source.Width!=Width*3 || source.Height!=Height*2)
                    throw new System.IO.InvalidDataException("Invalid idle scene atlas");
                sheet=source.Clone(new Rectangle(0,0,source.Width,source.Height),PixelFormat.Format32bppPArgb);
            }
        }

        private static float Ease(float t) { return QuietMotion.Ease(t); }
        private static float Wave(float t) { return (float)Math.Sin(2*Math.PI*t); }
        private static float Hold(float t,float start,float stop,float ramp)
        {
            return Ease((t-start)/ramp)*Ease((stop-t)/ramp);
        }

        // The horizon gesture is deliberately the idle drawing itself.
        private void Horizon(Graphics g,int size,Art art,int outfit,float p)
        {
            Bitmap idle=art.Get(outfit,"idle");
            if(looking!=outfit)
            {
                gaze.Pose(idle,outfit,"idle");
                looking=outfit;
            }
            int side=(int)Math.Round(size*idle.Width/320.0);
            g.TranslateTransform(-side*.5f,-side);
            g.DrawImage(idle,0,0,side,side);
            float amount=Hold(p,.06f,.94f,.17f);
            gaze.Reset();
            gaze.Aim(null,0,0,side,0,new PointF(5.5f*amount,-4.1f*amount));
            gaze.Paint(g,side);
        }

        internal void Draw(Bitmap frame,int size,Art art,int outfit,string pose,float p,float lift)
        {
            p=Math.Max(0,Math.Min(1,p));
            using(var g=Graphics.FromImage(frame))
            {
                g.Clear(Color.Transparent);
                g.InterpolationMode=InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode=PixelOffsetMode.Half;
                g.SmoothingMode=SmoothingMode.AntiAlias;
                g.TranslateTransform(frame.Width*.5f,frame.Height-size*.026f-lift);
                if(pose=="horizon")
                {
                    Horizon(g,size,art,outfit,p);
                    return;
                }
                if(sheet==null) LoadSheet();
                float scale=size/320f;
                g.ScaleTransform(scale,scale);
                // All five poses use the alpha span of their own outfit's
                // standing hair. The Santa cap is already in the gift layer.
                switch(pose)
                {
                    case "rub":
                        Body(g,0,530,541,303);
                        float rub=Hold(p,.08f,.88f,.17f);
                        g.TranslateTransform(172,362);
                        g.RotateTransform(rub*(1.4f+4.5f*Wave((p-.09f)*3.1f)));
                        Part(g,112,0,84,84,-37,-66);
                        break;
                    case "yawn":
                        Body(g,1,541,557,303);
                        float cover=Hold(p,.04f,.96f,.33f);
                        g.TranslateTransform(247,403-2.6f*cover);
                        g.RotateTransform(4.7f*cover);
                        Part(g,210,0,95,100,-38,-80);
                        break;
                    case "diary":
                        Body(g,2,532,556,303);
                        float notes=Hold(p,.10f,.41f,.05f)+Hold(p,.49f,.89f,.06f);
                        g.TranslateTransform(218,427);
                        g.RotateTransform(notes*(4.1f*Wave(p*10)+2.3f*Wave(p*3)));
                        Part(g,311,0,80,68,-37,-54);
                        break;
                    case "butterfly":
                        Body(g,3,532,547,312);
                        Butterfly(g,p);
                        break;
                    case "gift":
                        Body(g,4,526,602,312);
                        Ribbon(g,p);
                        break;
                }
            }
        }

        private void Body(Graphics g,int cell,int width,int height,int span)
        {
            g.TranslateTransform(-span*.5f,-4);
            float scale=span/(float)width;
            g.ScaleTransform(scale,scale);
            g.TranslateTransform(-8,-8-height);
            g.DrawImage(sheet,new Rectangle(0,0,Width,Height),cell%3*Width,cell/3*Height,
                Width,Height,GraphicsUnit.Pixel);
        }

        private void Part(Graphics g,int sx,int sy,int w,int h,float x,float y)
        {
            var state=g.Save();
            g.TranslateTransform(x,y);
            g.DrawImage(sheet,new Rectangle(0,0,w,h),Width*2+sx,Height+sy,w,h,GraphicsUnit.Pixel);
            g.Restore(state);
        }

        private void Butterfly(Graphics g,float p)
        {
            // The butterfly does not cross a ribbon or disappear behind the
            // hair. Its bob and horizontal drift drive the two irises together.
            float x=Wave(.98f*p+.32f),y=Wave(2.18f*p-.07f);
            float follow=Hold(p,0,1,.13f);
            float dx=4.2f*(1-follow)+follow*(3.8f*x-1.1f);
            float dy=4.5f*(1-follow)+follow*(2.8f*y+.85f);
            Part(g,0,128,77,83,164+dx,225+dy);
            Part(g,96,128,78,84,293+dx,205+dy);
            g.TranslateTransform(30+22*x,66+23*y-15*x);
            g.RotateTransform(8*x-6*Wave(p*2.18f+.18f));
            // Foreshortening around the base of the wings.
            float beat=Wave(15*p);
            g.ScaleTransform(.86f+.14f*beat,1);
            Part(g,0,0,96,96,-55,-49);
        }

        private static void Ribbon(Graphics g,float p)
        {
            // A single soft reflection following the fold of the gift bow.
            float sweep=Ease((p-.19f)/.54f);
            int alpha=(int)(126*Hold(p,.19f,.73f,.14f));
            if(alpha<=0) return;
            float x=245+74*sweep;
            float y=501+7*Wave(sweep-.25f);
            using(var glint=new SolidBrush(Color.FromArgb(alpha,255,253,217)))
                g.FillEllipse(glint,x-4,y-2,8,4);
        }

        public void Dispose()
        {
            gaze.Dispose();
            if(sheet!=null) sheet.Dispose();
        }
    }
}
