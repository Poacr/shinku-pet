using System;

namespace ShinkuPet
{
    // Only actual window travel adds momentum, including at the screen edge.
    internal sealed class DragMotion
    {
        private int position;
        private long sampled;
        private float angle;
        private bool released;
        public void Reset(long t)
        {
            sampled=t;
            angle=0;
            position=0;
            released=false;
        }

        public void Sample(int x,long t)
        {
            int delta=x-position;
            if(delta==0) return;
            double ms=Math.Max(1,t-sampled);
            // Decay an old sample even if Windows coalesced several mouse moves.
            double weight=1-Math.Exp(-Math.Min(45,ms)/54);
            double target=5.0*Math.Tanh(delta*1.1/Math.Min(65,ms));
            angle=(float)(Angle(t)*(1-weight)+target*weight);
            position=x;
            sampled=t;
        }

        public void Release(long t)
        {
            angle=Angle(t);
            sampled=t;
            released=true;
        }

        public float Angle(long t)
        {
            double age=Math.Max(0,t-sampled);
            if(released)
            {
                double x=age/40;
                return age>=280 ? 0 : (float)(angle*(1+x)*Math.Exp(-x));
            }
            return age>=320 ? 0 : (float)(angle*Math.Exp(-Math.Max(0,age-24)/64));
        }
    }
}
