using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace ShinkuPet
{
    // A blink bridges the change in expression. The upper body straightens
    // first and the hands follow through, still holding their original prop.
    internal static class RestReturn
    {
        internal const float Close=.36f, Open=.76f;

        internal static float Ease(float t)
        {
            t=Math.Min(1,Math.Max(0,t));
            return t*t*(3-2*t);
        }

        internal static void Settle(string pose,float t,float size,ref float lift,ref float tilt)
        {
            float dip=Ease(t/.51f)-Ease((t-.51f)/.43f);
            float straighten=pose=="think"?5:pose=="study"?3:pose=="love" || pose=="pout"?4:
                pose=="pencil"?3:0;
            // Match the angle of the departing face to the neutral closed eyes.
            tilt=straighten*(t<Close ? Ease(t/Close) : -.38f*(1-Ease((t-Close)/.53f)));
            lift-=size*(.013f*dip-.003f*(float)Math.Sin(t*Math.PI*2));
        }

        // Outline in source coordinates, pivot at the cuff or the bottom of the object.
        private static void Lower(Graphics g,Bitmap art,float f,int x,int y,int dx,int dy,
            float turn,params int[] xy)
        {
            var points=new Point[xy.Length/2];
            for(int i=0;i<points.Length;i++) points[i]=new Point(xy[2*i],xy[2*i+1]);
            using(var ink=new TextureBrush(art,WrapMode.Clamp))
            {
                int pad=art.Width-320;
                ink.TranslateTransform(-pad/2,-pad);
                var state=g.Save();
                g.TranslateTransform(x+dx*f,y+dy*f);
                g.RotateTransform(turn*f);
                g.TranslateTransform(-x,-y);
                g.FillPolygon(ink,points);
                g.Restore(state);
            }
        }

        internal static void Draw(Graphics g,Art art,Bitmap original,int outfit,string pose,float t)
        {
            int pad=art.Get(outfit,"blink").Width-320;
            g.TranslateTransform(pad/2,pad);
            float f=Ease((t-Close)/.36f);
            if(f>=1) return;
            g.SmoothingMode=SmoothingMode.AntiAlias;
            g.PixelOffsetMode=PixelOffsetMode.Half;
            if(pose=="love")
            {
                HeartGift.Release(g,f);
                return;
            }
            // The neutral atlas has clasped hands. Reconstruct the bow behind
            // the outgoing arm before drawing its new position. The right
            // hand can stay at her chest for a one-handed gesture.
            bool oneHand=pose=="study" || pose=="think" || pose=="pencil";
            float release=Ease((f-.57f)/.33f);
            if(release<1)
            {
                using(var cloth=new TextureBrush(art.Get(0,"study"),WrapMode.Clamp))
                using(var patch=new GraphicsPath())
                {
                    cloth.TranslateTransform(1,-13);
                    patch.AddPolygon(new[]{
                        new Point(159,260),new Point(181,260),new Point(187,274),new Point(194,298),
                        new Point(169,291),new Point(145,298),new Point(152,274)});
                    var state=g.Save();
                    g.SetClip(new RectangleF(141,254,(oneHand?30:56)*(1-release),50));
                    g.FillPath(cloth,patch);
                    g.Restore(state);
                }
            }
            // The forearms disappear behind the lower edge of the sticker.
            using(var edge=new GraphicsPath())
            {
                edge.AddRectangle(new Rectangle(0,0,320,284));
                edge.AddEllipse(35,257,250,53);
                edge.FillMode=FillMode.Winding;
                g.SetClip(edge);
            }
            switch(pose)
            {
                case "think":
                    Lower(g,original,f,139,277,12,44,18,
                        105,299,109,270,133,245,143,242,149,231,176,209,182,214,173,226,
                        184,231,184,247,164,261,176,290,162,307,120,309);
                    break;
                case "tea":
                    Lower(g,original,f,165,295,3,48,0,
                        81,298,100,266,124,266,138,267,158,263,183,264,193,267,209,269,
                        221,257,249,295,237,303,201,308,110,308);
                    break;
                case "study":
                    Lower(g,original,f,81,284,60,79,14,
                        33,273,54,243,57,215,86,185,94,191,78,208,95,210,96,235,
                        87,251,105,275,128,299,86,303,52,297);
                    break;
                case "read":
                    Lower(g,original,f,166,295,3,120,0,
                        75,270,85,244,75,210,80,207,90,196,117,196,147,204,168,216,
                        190,202,229,195,244,197,254,209,248,249,256,257,266,298,
                        239,309,183,307,168,310,130,305,92,308,70,301);
                    break;
                case "pencil":
                    Lower(g,original,f,119,280,42,112,-23,
                        66,171,74,170,112,221,128,230,138,254,151,285,142,293,122,276,
                        113,281,111,302,77,301,77,264,90,250,96,232,74,196);
                    break;
                case "pout":
                    Lower(g,original,f,170,291,0,49,0,
                        99,298,114,268,133,260,169,264,214,257,243,284,242,301,190,309,118,308);
                    break;
            }
        }
    }
}
