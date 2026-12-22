using System;

namespace ShinkuPet
{
    // Keep blinking independent of the density of keyboard and mouse presses.
    internal sealed class GameFace
    {
        private readonly Random random=new Random();
        private long blinkAt=-1;
        public bool Animating { get; private set; }

        internal void Reset()
        {
            blinkAt=-1;
            Animating=false;
        }

        internal int Frame(long t)
        {
            if(blinkAt<0 || t>=blinkAt+190) blinkAt=t+random.Next(3450,6751);
            long dt=t-blinkAt;
            Animating=dt>=0;
            if(!Animating)return 0;
            float shut=QuietMotion.Ease(dt<70 ? dt/70f : (190-dt)/87f);
            return (int)Math.Round(shut*8);
        }
    }
}
