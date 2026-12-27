using System.Drawing;
using System.Drawing.Drawing2D;

namespace ShinkuPet
{
    internal static class PointArt
    {
        internal static GraphicsPath Curve(float x,float y,params float[] c)
        {
            var path=new GraphicsPath();
            for(int i=0;i<c.Length;i+=6)
            {
                path.AddBezier(x,y,c[i],c[i+1],c[i+2],c[i+3],c[i+4],c[i+5]);
                x=c[i+4];y=c[i+5];
            }
            return path;
        }

        // Draw the same hand contours over the shirt and fur cuffs at
        // native scale. The sleeveless dress uses a continuous bare wrist.
        internal static void Hands(Graphics g,Bitmap original,bool point)
        {
            using(var fingers=point?
                Curve(27,177,30,169,42,176,75,196,84,203,84,223,73,230,
                    60,238,39,233,34,225,30,219,31,204,42,197,30,189,26,183,27,177) :
                Curve(255,189,252,173,279,147,289,142,302,139,302,149,290,158,
                    307,171,286,203,266,201,261,200,255,196,255,189))
            using(var fist=point?
                Curve(212,249,215,235,237,231,242,249,247,262,238,280,227,278,
                    215,277,209,268,212,249) :
                Curve(127,256,128,242,147,242,154,251,161,261,163,282,146,285,133,288,124,276,127,256))
            using(var cel=new TextureBrush(original,WrapMode.Clamp))
            {
                g.FillPath(cel,fingers);
                g.FillPath(cel,fist);
            }
        }
    }
}
