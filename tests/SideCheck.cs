using System;

namespace ShinkuPet
{
    internal static class SideCheck
    {
        private static void Check(bool condition,string message)
        {
            if(!condition)throw new Exception("Game desk: "+message);
        }

        internal static void Run()
        {
            var motion=new Motion(23);
            int count=0;
            using(var art=new Art())
            foreach(int size in new[]{112,256,400,480})
            using(var renderer=new Renderer(art,motion,size))
            foreach(int outfit in new[]{0,1,2,Art.Christmas})
            foreach(bool reverse in new[]{false,true})
            {
                motion.SwitchGame(GameProfile.Defaults()[0],0);
                var panel=renderer.Panel;
                panel.ReverseDevices=reverse;
                int t=0;
                foreach(string key in motion.Board.Profile.Keys)
                {
                    motion.GameEvent(key,true,false,t);
                    motion.Prune(t);
                    renderer.Draw(outfit,t);
                    t+=96;
                    motion.Prune(t);
                    renderer.Draw(outfit,t);
                    foreach(bool right in new[]{true,false})
                    {
                        panel.FaceRight=right;
                        Check(renderer.Draw(outfit,t),"turn used stale frame");
                        Check(panel.KeyDepth(key)==1 && panel.Target(key)==panel.Left.Position,"held contact lost");
                        var palm=panel.KeyContact;
                        Check((panel.MouseContact.X<palm.X)==(reverse!=right),"device placement");
                        Check(palm.X>30 && palm.X<290 && palm.Y>220 && palm.Y<302,"hand out of frame");
                        Check(panel.Left.KeyName==key,"lost "+key);
                        count++;
                    }
                    motion.GameEvent(key,false,false,t);
                    t+=36;
                    motion.Prune(t);
                    renderer.Draw(outfit,t);
                    t+=125;
                    motion.Prune(t);
                    renderer.Draw(outfit,t);
                    Check(panel.KeyDepth(key)==0,"key return");
                }
                foreach(bool right in new[]{true,false})
                {
                    panel.FaceRight=right;
                    renderer.Draw(outfit,t);
                    var before=panel.MouseContact;
                    motion.Board.Move(500,0);
                    motion.Prune(t);
                    renderer.Draw(outfit,t);
                    Check(panel.MouseContact.X>before.X,"right motion");
                    motion.Board.Move(-900,0);
                    motion.Prune(t);
                    renderer.Draw(outfit,t);
                    Check(panel.MouseContact.X<before.X,"left motion");
                    motion.Board.Move(360,0);
                    motion.Prune(t);
                    renderer.Draw(outfit,t);
                    float target=panel.MouseContact.X;
                    panel.ReverseDevices=!reverse;
                    Check(renderer.Draw(outfit,t),"swap used stale frame");
                    Check(Math.Abs(panel.MouseContact.X-target)>100,"device did not change sides");
                    panel.ReverseDevices=reverse;
                    renderer.Draw(outfit,t);
                }
            }
            var cap=new GameDisplay.Switch();
            cap.Step(1,0);
            cap.Step(1,65);
            Check(cap.Depth>.1f && cap.Depth<.9f,"missing key travel");
            cap.Step(1,78);
            Check(cap.Depth==1,"full press");
            cap.Step(0,100);
            cap.Step(0,158);
            Check(cap.Depth<0,"missing rebound");
            cap.Step(0,188);
            Check(cap.Depth==0,"cap did not settle");
            Console.WriteLine("Verified {0} mid-strike direction changes, mouse tracking and key travel.",count);
        }
    }
}
