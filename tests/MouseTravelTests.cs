using System;
using System.IO;

namespace ShinkuPet
{
    internal static class MouseTravelTests
    {
        private static void Check(bool pass,string label)
        {
            if(!pass) throw new Exception("Virtual mouse: "+label);
        }

        public static void Run()
        {
            var board=new GameInput();
            var game=new GameProfile("Test","test",new[]{"W"});
            int revision=board.Revision;
            board.Move(150,-50);
            board.Advance(1);
            Check(!board.Animating && board.Revision==revision && board.PadX==0 && board.PadY==0,
                "desktop movement leaves the game idle");
            board.Set(game);
            for(int i=0;i<90;i++) board.Move(2,-1);
            Check(board.Animating,"pending raw movement");
            board.Advance(10);
            Check(board.PadX>0 && board.PadX<.5f && board.PadY<0,"smooth first frame");
            revision=board.Revision;
            board.Advance(26);
            Check(board.Revision!=revision,"redraw during settling");
            board.Advance(300);
            Check(board.PadX==.5f && board.PadY==-.25f && !board.Animating,"persistent position after settling");
            revision=board.Revision;
            board.Advance(3000);
            Check(board.Revision==revision,"no idle drift");

            board.Move(Int32.MaxValue,Int32.MinValue);
            board.Advance(3016);
            Check(board.PadX==1 && board.PadY==-1,"corners clamp independently");
            revision=board.Revision;
            board.Move(1200,-1200);
            board.Advance(3020);
            Check(!board.Animating && board.Revision==revision,"no redraw against a clamped edge");
            board.Move(1200,-1200);
            board.Move(-12,15);
            board.Advance(3032);
            Check(board.PadX<1 && board.PadY>-1,"instant reversal past an edge");
            board.Change("x1",true,true,3033);
            board.Advance(3300);
            Check(board.Lit("x1") && !board.Animating,"held side button while stationary");
            board.Move(25,16);
            board.Set(game);
            board.Advance(3301);
            Check(board.PadX==0 && board.PadY==0 && !board.Animating && !board.Lit("x1"),"focus reset");
            board.Move(-180,90);
            board.Advance(3330);
            board.Set(null);
            Check(board.PadX==0 && board.PadY==0 && !board.Animating,"leaving game clears motion");

            string path=Path.Combine(Path.GetTempPath(),Guid.NewGuid()+".ini");
            try
            {
                File.WriteAllLines(path,new[]{"Keyboard=1","MouseMotion=0","Headset=0"});
                var prefs=Preferences.Load(path);
                Check(prefs.GameMouseMotion && !prefs.MouseMotion,"independent default on upgrade");
                prefs.MouseMotion=true;
                prefs.GameMouseMotion=false;
                prefs.Save(path);
                prefs=Preferences.Load(path);
                Check(!prefs.GameMouseMotion && prefs.MouseMotion && !prefs.Headset,"independent settings");
            }
            finally { if(File.Exists(path)) File.Delete(path); }
        }
    }
}
