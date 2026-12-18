using System;
using System.Drawing;

namespace ShinkuPet
{
    internal static class GameFaceTests
    {
        private static readonly GameProfile Game=new GameProfile("Test","test",new[]{"W","A","S","D","R"});

        private static void Check(bool ok,string message)
        {
            if(!ok) throw new Exception("Game face: "+message);
        }

        private static void Burst(GameInput board)
        {
            for(int i=0;i<5;i++)
            {
                bool mouse=i%2==0;
                string key=mouse ? "left":"W";
                board.Change(key,true,mouse,i*180);
                board.Change(key,false,mouse,i*180+20);
            }
            board.Advance(1000);
        }

        private static void Timing()
        {
            var board=new GameInput();
            board.Set(Game);
            foreach(string key in Game.Keys) board.Change(key,true,false,0);
            for(int t=10;t<2000;t+=10)
            {
                board.Move(10,15);
                board.Change("W",true,false,t);
                board.Change("filtered",true,false,t);
                board.Advance(t);
                Check(board.Face.Frame(t)==0,"chords, pointer motion, filtered keys and repeats");
            }
            board.Set(Game);
            Burst(board);
            int entering=board.Face.Frame(835);
            Check(entering>0 && entering<6 && board.Face.Animating,"ease into focus");
            Check(board.Face.Frame(1000)==6 && !board.Face.Animating,"hold focus");
            int leaving=board.Face.Frame(1770);
            Check(leaving>0 && leaving<6 && board.Face.Animating,"ease out of focus");
            Check(board.Face.Frame(2070)==0 && !board.Face.Animating,"settle back");
            board.Set(Game);
            Burst(board);
            board.Set(Game);
            Check(board.Face.Frame(1000)==0,"profile change clears focus");
        }

        private static long Closed(GameInput board)
        {
            for(int t=0;t<7000;t+=10)
            {
                int frame=board.Face.Frame(t);
                if(t<3450) Check(frame==0,"do not blink on entry");
                if(frame==64) return t;
            }
            throw new Exception("No automatic game blink");
        }

        private static void Compare(Art art,int outfit,bool headset,bool blink)
        {
            var board=new GameInput();
            board.Set(Game);
            if(!blink) Burst(board);
            long t=blink ? Closed(board):1000;
            var reference=new GameInput();
            reference.Set(Game);
            using(var a=new GameDisplay())
            using(var b=new GameDisplay())
            using(var rest=new Bitmap(320,320))
            using(var shown=new Bitmap(320,320))
            {
                a.Draw(rest,art,outfit,reference,t,true,headset,0);
                b.Draw(shown,art,outfit,board,t,true,headset,0);
                Check(!b.Draw(shown,art,outfit,board,t,true,headset,0),"held face uses frame cache");
                int left=0,right=0;
                float scale=headset ? 251f/342 : 251f/320;
                float top=3+(float)Math.Round(2.8*Math.Sin(t*.0019))*.25f+(headset?22*scale:0);
                for(int y=0;y<320;y++)
                for(int x=0;x<320;x++)
                {
                    if(rest.GetPixel(x,y)==shown.GetPixel(x,y)) continue;
                    Check(x>=84 && x<231 && y>=88 && y<193,"only the eyes and brows change");
                    if(x<156) left++; else right++;
                    if(outfit==2)
                    {
                        // Measure in the original art to allow for different
                        // headset insets and the subpixel breathing phase.
                        float u=(x+.5f-28-(251-320*scale)/2)/scale, v=(y+.5f-top)/scale;
                        Check(v<190.5f,"fixed red lower rims");
                        if(v>176) Check((u>104 && u<150) || (u>180 && u<225),
                            "fixed bridge and temples");
                    }
                }
                Check(left>20 && right>20,"both eyes respond");
                Check(b.Moving==blink,"refresh only during transition");
                if(blink) Check(board.Face.Frame(t+210)==0 && !board.Face.Animating,"eyes reopen");
            }
        }

        internal static void Run()
        {
            Timing();
            using(var art=new Art())
            foreach(int outfit in new[]{0,1,2,Art.Christmas})
            foreach(bool headset in new[]{false,true})
            foreach(bool blink in new[]{false,true})
                Compare(art,outfit,headset,blink);
        }
    }
}
