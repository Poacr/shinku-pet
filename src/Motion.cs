using System;
using System.Collections.Generic;

namespace ShinkuPet
{
    internal sealed class Bubble
    {
        public string Label;
        public long Born;
        public int Count = 1;
        public int Lane;
        public string Text { get { return Count == 1 ? Label : Label + " × " + Count; } }
    }

    internal sealed class Motion
    {
        public readonly List<Bubble> Bubbles = new List<Bubble>();
        public readonly GameInput Board = new GameInput();
        public bool Fixed, UsingPad;
        public bool Holding { get { return !Board.Active && (Fixed || UsingPad); } }
        public long Activity;
        public long PointerActivity;
        private int sleepDx, sleepDy;
        private long lastSleepMove = -1;
        public string ActionName = "";
        public string Direction = "";
        public long Until;
        public long TouchStart = -1;
        public bool Dragging;
        private int lane;
        private long lastKey = -2000;
        private string source;
        public const int Lifetime = 1650;

        public void Clear(long t)
        {
            lastSleepMove=-1;
            Board.Set(null);
            Bubbles.Clear();
            ActionName = Direction = "";
            UsingPad = Dragging = false;
            TouchStart = -1;
            lastKey = -2000;
            Activity = Until = t;
        }

        public void Prune(long t)
        {
            Board.Advance(t);
            Bubbles.RemoveAll(b => t - b.Born >= Lifetime);
        }

        public void SwitchGame(GameProfile profile,long t)
        {
            Clear(t);
            if(profile!=null) Board.Set(profile);
        }

        public bool GameEvent(string name,bool down,bool mouse,long t)
        {
            // Map both edges to the game mouse's labels. Desktop events keep
            // their original Windows XButton names.
            if(mouse) name=name=="x1" ? "x2" : name=="x2" ? "x1" : name;
            if(!Board.Change(name,down,mouse,t)) return false;
            if(down) Play("type",t,180);
            return true;
        }

        private void Say(string label, string device, long t)
        {
            Prune(t);
            Bubble b = Bubbles.Count == 0 ? null : Bubbles[Bubbles.Count-1];
            if (b != null && source == device && b.Label == label && t - lastKey <= 950)
            {
                b.Count = Math.Min(9999, b.Count + 1);
                b.Born = t;
            }
            else
            {
                Bubbles.RemoveAll(x => x.Lane == lane);
                Bubbles.Add(new Bubble { Label = label, Born = t, Lane = lane });
                lane = (lane + 1) % 3;
            }
            lastKey = t;
            source = device;
        }

        public void Key(string key, long t, bool show)
        {
            UsingPad = false;
            if (show) Say(key, "keyboard", t);
            Play(Fixed ? "pad" : "type", t, 350);
        }

        public void Mouse(string key, long t)
        {
            UsingPad = false;
            if (key=="x1" || key=="x2")
            {
                Say(key=="x1"?"侧键 1":"侧键 2","mouse",t);
                key=key=="x1"?"left":"right";
            }
            if(key.StartsWith("wheel",StringComparison.Ordinal)) key="wheel";
            string pose = key == "middle" ? "wheel" : key;
            Play(Fixed ? (pose == "left" ? "wink" : pose == "right" ? "focus" : "jump") : pose, t, 445);
            if(key=="wheel") Direction="wheel";
        }

        public void Pad(string key, long t)
        {
            if (Board.Active) return;
            UsingPad = true;
            Say(key, "pad", t);
            string pose;
            switch (key)
            {
                case "A": pose = "jump"; break;
                case "B": case "Back": pose = "surprise"; break;
                case "X": case "LS": case "RS": pose = "wink"; break;
                case "Y": case "Start": pose = "jump"; break;
                case "LB": case "RB": pose = "wink"; break;
                case "LT": case "RT": pose = "focus"; break;
                default: pose = key.Contains("右摇杆") ? "focus" : "pad"; break;
            }
            Play(pose, t, 510);
            Direction = key;
        }

        public void Play(string pose, long t, int duration)
        {
            ActionName = pose;
            Direction = "";
            Activity = t;
            Until = t + duration;
        }

        private const int RestCycle = 90000;
        private const int BlinkCycle = 13200;

        // A resting mouse can report a pixel of motion. Wake on a deliberate
        // move, then start from the standing pose even after hours asleep.
        public bool MovePointer(int dx,int dy,long t)
        {
            if(t-Math.Max(Activity,PointerActivity)>=RestCycle)
            {
                if(lastSleepMove<0 || t-lastSleepMove>250) sleepDx=sleepDy=0;
                lastSleepMove=t;
                sleepDx+=dx;
                sleepDy+=dy;
                if(Math.Abs((long)sleepDx)+Math.Abs((long)sleepDy)<8) return false;
                Activity=t;
            }
            PointerActivity=t;
            return true;
        }

        private struct RestSlot
        {
            public readonly string Name;
            public readonly int Start, End, ReturnMs;
            public readonly bool Lowering;

            public RestSlot(string name, int start, int end, int returnMs, bool lowering = false)
            {
                Name = name;
                Start = start;
                End = end;
                ReturnMs = returnMs;
                Lowering = lowering;
            }
        }

        private static readonly RestSlot[] DailyRoutine = {
            new RestSlot("think", 6500, 9700, 580),
            new RestSlot("tea", 16500, 19800, 0),
            new RestSlot("sip", 19800, 22200, 0),
            new RestSlot("tea", 22200, 25500, 550, true),
            new RestSlot("study", 31200, 35000, 650),
            new RestSlot("read", 39000, 54000, 740),
            new RestSlot("pencil", 57600, 62400, 640),
            new RestSlot("pout", 67300, 69950, 510),
            new RestSlot("love", 79000, 82500, 620)
        };

        public string Pose(long t, int outfit)
        {
            float progress;
            bool lowering;
            return Resolve(t, outfit, out progress, out lowering);
        }

        public float RestProgress(long t, string pose)
        {
            float progress;
            bool lowering;
            return Resolve(t, 0, out progress, out lowering) == pose ? progress : -1f;
        }

        public bool LoweringCup(long t)
        {
            float progress;
            bool lowering;
            Resolve(t, 0, out progress, out lowering);
            return lowering;
        }

        private string Resolve(long t,int outfit,out float progress,out bool lowering)
        {
            float finish;
            return Resolve(t,outfit,out progress,out lowering,out finish);
        }

        internal string Resolve(long t,int outfit,out float progress,out bool lowering,out float finish)
        {
            finish = 0;
            progress = -1f;
            lowering = false;
            if (Board.Active) return "type";
            if (Dragging) return Holding ? "surprise" : "peek";
            if (TouchStart >= 0 && t - TouchStart >= 230)
                return Holding ? (t - TouchStart < 1050 ? "jump" : "wink")
                               : (t - TouchStart < 1050 ? "blink" : "peek");
            if (t < Until) return ActionName;
            if (Holding) return "pad";
            long sleeping = t - Math.Max(Activity, PointerActivity) - RestCycle;
            if (sleeping >= 0)
            {
                progress = sleeping % 3600 / 3600f;
                return "sleep";
            }
            long still = t - Activity;
            long start = 0, end = long.MaxValue;
            if (outfit == 0)
            {
                // Pointer movement keeps her awake without restarting the routine.
                still %= RestCycle;
                end = RestCycle;
                foreach (var slot in DailyRoutine)
                {
                    if (still < slot.Start) { end = slot.Start; break; }
                    if (still < slot.End)
                    {
                        progress = (still - slot.Start) / (float)(slot.End - slot.Start);
                        lowering = slot.Lowering;
                        if(slot.ReturnMs>0)
                            finish = Math.Max(0,1-(slot.End-still)/(float)slot.ReturnMs);
                        return slot.Name;
                    }
                    start = slot.End;
                }
            }
            // Limit idle progress to the gap between neighboring poses and blinks.
            long cycle = still - still % BlinkCycle;
            // Each return already includes a blink. A skipped blink must not split idle.
            for(int i=-1;i<=2;i++)
            {
                bool first=(i&1)==0;
                long when=cycle+(first?4100:9140)+(i<0?-BlinkCycle:i==2?BlinkCycle:0);
                if(when<start+800) continue;
                if(still<when) { end=Math.Min(end,when); break; }
                int length=first?200:180;
                if(still<when+length)
                {
                    progress=(still-when)/(float)length;
                    return "blink";
                }
                start=when+length;
            }
            progress = (still - start) / (float)(end - start);
            return "idle";
        }
    }
}
