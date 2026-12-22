using System;
namespace ShinkuPet
{
    internal static class FocusTests
    {
        private static readonly GameProfile profile=GameProfile.Defaults()[0];
        private static GameInput Board()
        {
            var b=new GameInput();
            b.Set(profile);
            return b;
        }
        private static void Check(bool ok,string reason)
        {
            if(!ok)throw new InvalidOperationException(reason);
        }
        private static void Tap(GameInput b,long t,string name="W",bool mouse=false)
        {
            Check(b.Change(name,true,mouse,t),"down "+name);
            if(!name.StartsWith("wheel"))
                Check(b.Change(name,false,mouse,t),"up "+name);
            b.Advance(t);
        }
        private static void Run(GameInput b,long origin=0)
        {
            for(int i=0;i<35;i++) Tap(b,origin+250*i);
            Check(b.FocusAmount(origin+8500)==1,"4/s for 8.5s");
        }
        private static void NormalPlay()
        {
            var b=Board();
            for(int t=0;t<=15000;t+=15)
            {
                b.Move(t%29-14,4);
                b.Change("W",true,false,t);
                b.Change("left",true,true,t);
                Check(!b.Change("Z",true,false,t),"ignored key");
                b.Advance(t);
                Check(b.FocusAmount(t)==0,"movement, held keys and repeated downs");
            }
            b=Board();
            for(int t=0;t<30000;t+=330)
            {
                Tap(b,t);
                Check(b.FocusAmount(t)==0,"3/s");
            }
            b=Board();
            for(int t=0;t<20000;t+=8)
            {
                if(t%5000<1600) Tap(b,t,"wheelUp",true);
                if(t%5000==0) Tap(b,t,"W");
                Check(b.FocusAmount(t)==0,"isolated burst");
            }
            b=Board();
            for(int i=0;i<12;i++)
            {
                for(int j=0;j<40;j++) Tap(b,i*1000+j,"wheelDown",true);
                Check(b.FocusAmount(i*1000+900)==0,"wheel packet throttling");
            }
            b=Board();
            for(int t=0;t<7999;t+=66)
            {
                Tap(b,t);
                Check(b.FocusAmount(t)==0,"premature focus");
            }
        }
        private static void Transitions()
        {
            var b=Board();
            for(int i=0;i<32;i++) Tap(b,250*i,i%2==0?"A":"x1",i%2==1);
            Check(b.FocusAmount(7999)==0,"early transition");
            Check(b.FocusAmount(8000)==0 && b.FocusAnimating,"start easing");
            Check(Math.Abs(b.FocusAmount(8220)-.5f)<.001f,"half rise");
            Check(b.FocusAmount(8440)==1 && !b.FocusAnimating,"completed rise");
            Check(b.FocusAmount(9600)==1 && b.FocusAnimating,"hold after input");
            Check(Math.Abs(b.FocusAmount(9920)-.5f)<.001f,"half fall");
            Check(b.FocusAmount(10240)==0 && !b.FocusAnimating,"completed fall");
            for(int i=0;i<=10;i++) Tap(b,10240+i*150);
            Check(b.FocusAmount(11740)==0,"fresh run required");
            b=Board();
            Run(b);
            for(int i=0;i<3;i++) Tap(b,9000+1000*i);
            Check(b.FocusAmount(11700)==0,"slowdown");
            b=Board();
            for(int i=0;i<60;i++) Tap(b,200*i,"wheelUp",true);
            Check(b.FocusAmount(11800)==1,"sustained wheel");
            b=Board();
            for(int i=0;i<60;i++) Tap(b,200*i,"left",true);
            Check(b.FocusAmount(11800)==1,"sustained clicks");
        }
        private static void Boundaries()
        {
            var b=Board();
            Run(b);
            Check(b.FocusAmount(8498)==1,"nested timer skew");
            b.Set(profile);
            Check(b.FocusAmount(8500)==0 && !b.FocusAnimating,"same-profile reset");
            Run(b,9000);
            b.Set(null);
            Check(b.FocusAmount(17500)==0 && !b.Change("left",true,true,17500),"inactive");
            b.Set(profile);
            Run(b,20000);
            Check(b.FocusAmount(0)==0,"time origin changed");
            Run(b);
            Check(b.FocusAmount(1000000000000L)==0,"long suspension");
            Run(b,1000000000000L);

            var smooth=Board();
            var sparse=Board();
            for(int t=0;t<=21000;t+=10)
            {
                if(t%200==0 && (t<9400 || t>=11800))
                {
                    Tap(smooth,t);
                    Tap(sparse,t);
                }
                float x=smooth.FocusAmount(t);
                if(t%730==0)Check(x==sparse.FocusAmount(t),"render-rate dependence");
            }
        }
        internal static void Run()
        {
            NormalPlay();
            Transitions();
            Boundaries();
        }
    }
}
