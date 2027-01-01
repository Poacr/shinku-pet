using System;
using System.Drawing;

namespace ShinkuPet
{
    // All synthetic input is confined to this private motion/renderer pair.
    // The owner keeps a separate Art instance so trying on a hat or importing
    // a ZIP can never change the live desktop, even for a single frame.
    internal sealed class WardrobePlayer : IDisposable
    {
        internal static readonly string[] Sections = {"待机","键鼠","游戏","手柄","特殊"};
        internal static readonly string[] Icons = {"coffee","mouse","monitor","gamepad-2","special"};
        private static readonly string[] Buttons = {"W","D","S","A","Q","R","A","D"};

        internal sealed class Clip
        {
            internal readonly string Key, Title;
            internal readonly int Length;
            internal Clip(string key,string title,int length)
            {
                Key=key; Title=title; Length=length;
            }
        }

        internal static Clip[] Clips(int outfit,int category,bool glasses)
        {
            var clips=new System.Collections.Generic.List<Clip>();
            Action<string,string,int> add=(name,title,ms)=>clips.Add(new Clip(name,title,ms));
            switch(category)
            {
                case 0:
                    add("idle","站立",2800); add("blink","眨眼",1200); add("peek","偷看",2200);
                    if(outfit!=3) { add("tea","喝茶",9000); add("read","看书",15000); }
                    add("sleep","趴睡",6100);
                    if(outfit==0)
                    {
                        add("think","思考",3200); add("pout","抱臂",2650);
                        add("rub","揉揉眼睛",3200); add("yawn","打哈欠",4400);
                    }
                    if(outfit!=2 && outfit!=3) add("horizon","远望",5400);
                    break;
                case 1:
                    add("type","打字",1200); add("left","左键",990); add("right","右键",990);
                    add("wheel","滚轮",990); add("cheer","侧键 1",990); add("point","侧键 2",990);
                    break;
                case 2:
                    add("game","常态",1600); add("intense","专注",1600); break;
                case 3:
                    add("pad","握柄",1600); add("jump","跳跃",1120); add("wink","单眼眨眼",1120);
                    add("focus","专注",1120); add("surprise","惊讶",1120); break;
                case 4:
                    add("love","举心",3500);
                    if(outfit==3) break;
                    add("mail","举信",3500);
                    string plume=outfit==Art.Christmas?"雪花":"白羽";
                    add("feather",plume+" · 左",Feather.Duration);
                    add("featherRight",plume+" · 右",Feather.Duration);
                    if(outfit==0)
                    {
                        add("wave","挥手",980); add("pencil","举铅笔",4800); add("study","推眼镜",3800);
                        add("cat","猫爪",990); add("punch","出拳",900); add("diary","写日记",8200);
                    }
                    if(outfit==1) { add("flower","闻花",6100); add("butterfly","看蝴蝶",6400); }
                    if(outfit==2 && glasses) add("adjust","推眼镜",3400);
                    if(outfit==4) { add("cocoa","热可可",9600); add("gift","圣诞礼物",6200); }
                    break;
            }
            return clips.ToArray();
        }

        private readonly Art art;
        private readonly Preferences options;
        private readonly bool autoRight;
        private Motion motion;
        private Renderer render;
        private int last, dx, dy, start;
        private Clip clip;

        internal static bool AutoRight(Point centre,Rectangle monitor,bool previous)
        {
            // The live Facing object updates only during games. A preview
            // must also account for the pet being moved on the desktop.
            if(2L*(centre.X-(long)monitor.Left)==monitor.Width) return previous;
            var preview=new Facing {Choice=Facing.Mode.Auto};
            preview.Update(centre,monitor);
            return preview.Right;
        }

        internal WardrobePlayer(Art art,Preferences draft,bool autoRight)
        {
            this.art=art; options=draft; this.autoRight=autoRight;
        }

        internal void Select(Clip value)
        {
            clip=value;
            Restart();
        }

        private void Restart()
        {
            if(render!=null) render.Dispose();
            motion=new Motion(42,options);
            render=new Renderer(art,motion,256);
            last=-1; dx=dy=0;
            start=1000;
            string key=clip.Key;
            if(key=="featherRight")
            {
                render.NextFeatherRight=true;
                key="feather";
            }
            switch(key)
            {
                case "game": case "intense":
                    start=9000;
                    render.Panel.FaceRight=options.GameFacing==Facing.Mode.Auto ? autoRight : options.GameFacing==Facing.Mode.Right;
                    render.Panel.ReverseDevices=options.ReverseDevices;
                    motion.SwitchGame(GameProfile.Defaults()[0],0);
                    if(key=="intense")
                        for(int t=0;t<start;t+=160)
                        {
                            motion.GameEvent("A",true,false,t); motion.GameEvent("A",false,false,t+60);
                            motion.Prune(t+131);
                        }
                    break;
                case "idle": case "type": case "blink": break;
                case "cat": case "wheel": motion.Mouse("wheelUp",start); break;
                case "left": case "right": motion.Mouse(key,start); break;
                case "point": case "cheer": motion.Mouse(key=="point"?"x2":"x1",start); break;
                case "jump": case "focus": case "surprise": case "wink":
                    motion.Pad(key=="jump"?"A":key=="focus"?"LT":key=="wink"?"X":"B",start);
                    break;
                case "pad": motion.Fixed=true; break;
                case "tea": case "read": case "think": case "pout": case "study": case "adjust":
                case "pencil": case "diary": case "butterfly": case "gift": case "horizon":
                case "yawn": case "rub": case "flower": case "cocoa": case "feather":
                    motion.Preview(key,start,clip.Length); break;
                default: motion.Play(key,start,clip.Length); break;
            }
        }

        // Replaying input at absolute times keeps scrubbing and slow motion
        // independent of how frequently the window can repaint.
        private void At(int n)
        {
            int t=start+50*n;
            if(motion.Board.Active)
            {
                string key=Buttons[n/4];
                if(n%4==0 || n%4==2) motion.GameEvent(key,n%4==0,false,t);
                if(n%8==1 || n%8==4) motion.GameEvent(n<16?"left":"right",n%8==1,true,t);
                int x=(int)(230*Math.Sin(n*Math.PI/16)), y=(int)(133*Math.Sin(n*Math.PI/8));
                motion.Board.Move(x-dx,y-dy); dx=x; dy=y;
                motion.Prune(t);
            }
            else if(clip.Key=="type" && n%4==0) motion.Key(n%8==0?"A":"K",t,false);
            else if((clip.Key=="idle" && n==38)||(clip.Key=="blink" && n==7)) motion.Play("blink",t,160);
        }

        internal Bitmap Frame(int elapsed)
        {
            int ms=Math.Max(0,Math.Min(clip.Length-1,elapsed));
            if(ms<last) Restart();
            for(int n=last<0?0:last/50+1;n<=ms/50;n++) At(n);
            last=ms;
            motion.Prune(start+ms);
            Point? pointer=null;
            if(clip.Key=="idle" || Art.ReactionColumn(clip.Key)>=0)
                pointer=new Point((int)(164+235*Math.Sin(2*Math.PI*ms/clip.Length)),148);
            render.Draw(options.Outfit,start+ms,true,options.Headset,pointer);
            return render.Frame;
        }

        public void Dispose()
        {
            if(render!=null) render.Dispose();
        }
    }
}
