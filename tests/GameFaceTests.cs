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
            Check(board.FocusAmount(1000)==0,"a short combo must keep the resting smile");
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
                if(frame==8) return t;
            }
            throw new Exception("No automatic game blink");
        }

        private static void Compare(Art art,int outfit,bool headset,bool blink)
        {
            var board=new GameInput();
            board.Set(Game);
            if(!blink) {
                for(int i=0;i<40;i++){
                    board.Change("W",true,false,i*200);
                    board.Change("W",false,false,i*200+40);
                }
                board.Advance(8500);
            }
            long t=blink ? Closed(board):8500;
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
                for(int y=0;y<320;y++)
                for(int x=0;x<320;x++)
                {
                    if(rest.GetPixel(x,y)==shown.GetPixel(x,y))continue;
                    Check(x>=83 && x<204 && y>=79 && y<185,"only the face changes");
                    if(y>=119 && y<164){
                        if(x<127)left++;else right++;
                    }
                }
                if(outfit==2){
                    // The bottom half of both red rims stays visible in the
                    // side view, including when the eyelashes are closed.
                    foreach(var img in new[]{rest,shown}){
                        int far=0,near=0;
                        for(int y=158;y<=169;y++) for(int x=102;x<171;x++){
                            Color c=img.GetPixel(x,y);
                            if(c.R>145 && c.R>c.G+75 && c.R>c.B+55){
                                if(x<126)far++;else near++;
                            }
                        }
                        Check(far>=5 && near>=8,"casual half rims");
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
