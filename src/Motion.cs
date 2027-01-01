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
        public string ActionName = "";
        public string Direction = "";
        public long Until;
        public long TouchStart = -1;
        public bool Dragging;
        public readonly DragMotion Drag = new DragMotion();
        private int lane;
        private long lastKey = -2000;
        private long lastClick = -1;
        private int clickCount;
        private readonly Preferences settings;
        private string source;
        public const int Lifetime = 1650;

        public void Clear(long t)
        {
            Drag.Reset(t);
            LeftTap=RightTap=-1000;
            lastMove = -1;
            StartGap(t);
            Board.Set(null);
            Bubbles.Clear();
            ActionName = Direction = "";
            UsingPad = Dragging = false;
            TouchStart = -1;
            lastKey = -2000;
            lastClick = -1;
            clickCount = 0;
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
            NoteInput(t);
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

        internal long LeftTap=-1000,RightTap=-1000;
        public void Key(string key, long t, bool show)
        {
            NoteInput(t);
            UsingPad = false;
            if (show) Say(key, "keyboard", t);
            if ((key.Length==1 && "123456QWERTASDFGZXCVB".Contains(key)) ||
                key=="Shift" || key=="Ctrl" || key=="Tab" || key=="Esc")
                LeftTap=t;
            else RightTap=t;
            Play(Fixed ? "pad" : "type", t, 350);
        }

        // Decide from the preceding presses, then record this one even if
        // suppressed. A held burst cannot queue a second gesture on release.
        private bool RespondToClick(long t)
        {
            // Immediate presses can interrupt either pointing pose. Keep them
            // out of the next burst if the user switches back to timed clicks.
            if(settings.ClickImmediate)
            {
                lastClick = -1;
                clickCount = 0;
                return true;
            }
            long gap = t - lastClick;
            if(lastClick < 0 || gap < 0 || gap >= settings.ClickBurst) clickCount = 0;
            int pause = clickCount == 0 ? 0 : clickCount == 1 ? settings.ClickSingle :
                clickCount == 2 ? settings.ClickDouble : settings.ClickBurst;
            lastClick = t;
            clickCount = Math.Min(3,clickCount+1);
            if(pause==0) return true;
            if(t < Until && (ActionName=="point" || ActionName=="cheer")) return false;
            return gap>=pause;
        }

        public void Mouse(string key, long t)
        {
            NoteInput(t);
            UsingPad = false;
            bool side = key=="x1" || key=="x2";
            if (!Fixed && (side || key=="left" || key=="right"))
            {
                if(!RespondToClick(t))
                {
                    // Keep blinks alive, but don't start a long idle pose in
                    // the middle of a sustained sequence of clicks.
                    if(t>=Until && t-gapStart>=10000) StartGap(t);
                    return;
                }
                if(side)
                {
                    if(key=="x1") Play("cheer",t,560);
                    else Play("point",t,480);
                    return;
                }
            }
            if(side) key=key=="x1"?"left":"right";
            if(key.StartsWith("wheel",StringComparison.Ordinal)) key="wheel";
            string pose = key == "middle" ? "wheel" : key;
            Play(Fixed ? (pose == "left" ? "wink" : pose == "right" ? "focus" : "jump") : pose, t, 445);
            if(key=="wheel") Direction="wheel";
        }

        public void Pad(string key, long t, bool realInput = true)
        {
            if (Board.Active) return;
            if (realInput) NoteInput(t);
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
            StartGap(Until);
        }

        public void EndDrag(long t)
        {
            Drag.Release(t);
            Activity=Until=t;
            ActionName=Direction="";
            StartGap(t);
        }

        internal const int SleepAfter = 60000;
        private readonly Random timing;
        private long featherAfter;
        private readonly List<long> blinks = new List<long>(16);
        private long lastInput;
        private long pointerDx, pointerDy, lastMove = -1;

        // Autonomous actions (greetings, incoming mail, the pad demo) can play
        // without postponing sleep. Only real input refreshes this clock.
        internal void NoteInput(long t)
        {
            if (t - lastInput >= SleepAfter)
            {
                ActionName = Direction = "";
                Activity = Until = t;
                UsingPad = false;
                StartGap(t);
            }
            else if (deferred)
            {
                // A deliberate move extended the deadline. Start the reserved
                // gesture from its first frame instead of jumping into the middle.
                deferred = false;
                startsAt = t;
            }
            lastInput = t;
            lastMove = -1;
        }

        public bool MovePointer(int dx, int dy, long t)
        {
            // Ignore jitter both before and during sleep. Signed deltas let
            // small back-and-forth packets cancel instead of adding up.
            bool sleeping = t - lastInput >= SleepAfter;
            if (lastMove < 0 || t - lastMove > 250) pointerDx = pointerDy = 0;
            lastMove = t;
            pointerDx += dx;
            pointerDy += dy;
            if (Math.Abs(pointerDx) + Math.Abs(pointerDy) < (sleeping ? 8 : 4))
                return !sleeping; // keep gaze responsive for tiny movements
            NoteInput(t);
            return true;
        }

        private struct Gesture
        {
            public readonly string Name;
            public readonly int Duration;

            public Gesture(string name, int duration)
            {
                Name = name;
                Duration = duration;
            }
        }

        // Each pet draws all seven poses once per shuffle. A key, click or
        // sleep interrupts the current pose, but never resets the shuffle.
        private readonly Gesture[] daily = {
            new Gesture("think", 3200), new Gesture("tea", 9000),
            new Gesture("study", 3800), new Gesture("read", 15000),
            new Gesture("pencil", 4800), new Gesture("pout", 2650),
            new Gesture("love", 3500)
        };
        // Each wardrobe keeps its place in a separate shuffle.
        private static Gesture[] Set(string special,int duration)
        {
            return new[]{new Gesture("tea",9000),new Gesture("read",15000),new Gesture(special,duration)};
        }
        private readonly Gesture[][] sets;
        private readonly Gesture[] unframed={new Gesture("tea",9000),new Gesture("read",15000)};
        private readonly int[] indices=new int[5];
        private int activeOutfit;
        private Gesture[] gestures;
        private readonly Random random;
        private int next;
        private Gesture current;
        private long gapStart, startsAt = -1;
        private bool deferred;
        private readonly Func<DateTime> localTime;
        private readonly Random occasions;
        private readonly string[] recent=new string[5];
        private Gesture trial;
        private long trialStart;

        public Motion(Preferences prefs=null) : this(Guid.NewGuid().GetHashCode(),prefs,() => DateTime.Now) { }
        // A caller replaying a recorded seed may also supply its local calendar.
        // With no wall clock the original shuffle runs independently of the date.
        internal Motion(int seed, Preferences prefs=null,Func<DateTime> clock=null)
        {
            settings=prefs ?? new Preferences();
            random = new Random(seed);
            timing = new Random(seed ^ 0x5ab17);
            localTime=clock;
            occasions=new Random(seed ^ 0x39942);
            featherAfter = timing.Next(360,601)*1000L;
            sets = new[]{daily,Set("flower",6100),Set("adjust",3400),null,Set("cocoa",9600)};
            gestures = daily;
            Shuffle(null);
            StartGap(0);
        }

        private void Shuffle(string previous)
        {
            for (int i = gestures.Length - 1; i > 0; --i)
                Swap(i, random.Next(i + 1));
            if (gestures[0].Name == previous)
                Swap(0, random.Next(1, gestures.Length));
            next = 0;
        }

        private void Swap(int i, int j)
        {
            Gesture a = gestures[i];
            gestures[i] = gestures[j];
            gestures[j] = a;
        }

        private void StartGap(long t)
        {
            trial=default(Gesture);
            gapStart = t;
            blinks.Clear();
            startsAt = -1;
            current = default(Gesture);
            deferred = false;
        }

        // Trial playback has a separate timeline from the live desktop. Rest
        // poses need progress but must not receive the active-click movement.
        internal void Preview(string pose,long t,int duration)
        {
            Clear(t);
            NoteInput(t);
            trialStart=t;
            trial=new Gesture(pose,Math.Max(1,duration));
        }

        // Optional slots leave the existing shuffle intact. Sample the local
        // time once at the start so a clock change cannot cut a pose in half.
        private Gesture Choose(int outfit,out bool extra)
        {
            extra=false;
            Gesture scheduled=gestures[next];
            if(localTime==null) return scheduled;
            DateTime now=localTime();
            int hour=now.Hour,roll=occasions.Next(100);
            Gesture bonus=default(Gesture);
            if(roll<16)
            {
                if(hour>=12 && hour<17)
                    bonus=occasions.Next(2)==0 ? new Gesture("tea",9000) : new Gesture("read",15000);
                else if(hour>=17 && hour<20 && outfit!=2)
                    bonus=new Gesture("horizon",5400);
                else if(outfit==0 && hour>=5 && hour<10)
                    bonus=new Gesture("rub",3200);
                else if(outfit==0 && (hour>=22 || hour<5))
                    bonus=new Gesture("yawn",4400);
            }
            else if(roll<28)
            {
                if(outfit==0) bonus=new Gesture("diary",8200);
                if(outfit==1) bonus=new Gesture("butterfly",6400);
            }
            extra=bonus.Name!=null && recent[outfit]!=bonus.Name && scheduled.Name!=bonus.Name &&
                startsAt+bonus.Duration<=lastInput+SleepAfter;
            if(extra) return bonus;
            if(outfit==Art.Christmas && now.Month==12 && now.Day==25 && scheduled.Name=="cocoa")
                return new Gesture("gift",6200);
            return scheduled;
        }

        private string RestPose(long t, int outfit, out float progress)
        {
            var choices=outfit==2 && !settings.CasualGlasses ? unframed : sets[outfit];
            if(activeOutfit==2 && outfit==2 && gestures!=choices)
            {
                // Do not interrupt tea/reading or re-use a 3-item shuffle
                // index in a 2-item list. Drop a current adjustment at once.
                gestures=choices;
                Shuffle(current.Name);
                if(current.Name=="adjust") StartGap(t);
                deferred=false;
            }
            if(gestures!=choices)
            {
                indices[activeOutfit]=next;
                activeOutfit=outfit;
                gestures=choices;
                next=indices[outfit];
                if(next>gestures.Length) next=0;
                if(next==0) Shuffle(null);
                StartGap(Until);
            }
            for (;;)
            {
                if (startsAt < 0) startsAt = gapStart + random.Next(120, 181) * 100;
                if (t < startsAt || deferred) break;
                if (current.Name == null)
                {
                    if (next == gestures.Length) Shuffle(gestures[next - 1].Name);
                    // A rare visitor can take a complete quiet slot, never the
                    // last seconds before sleep or a turn in the outfit shuffle.
                    if (startsAt>=featherAfter && startsAt-lastInput>=20000 &&
                        startsAt+Feather.Duration<=lastInput+SleepAfter && timing.Next(5)==0)
                    {
                        current=new Gesture("feather",Feather.Duration);
                        featherAfter=startsAt+timing.Next(720,1201)*1000L;
                    }
                    else
                    {
                        bool extra;
                        Gesture chosen=Choose(outfit,out extra);
                        if(startsAt + chosen.Duration > lastInput + SleepAfter)
                        {
                            deferred = true;
                            break;
                        }
                        if(!extra) ++next;
                        recent[outfit]=chosen.Name;
                        current=chosen;
                    }
                }
                if (t < startsAt + current.Duration)
                {
                    progress = (t - startsAt) / (float)current.Duration;
                    return current.Name;
                }
                StartGap(startsAt + current.Duration);
            }
            long gap = deferred ? long.MaxValue : startsAt - gapStart;
            return Standing(t - gapStart, gap, out progress);
        }

        private string Standing(long still, long gap, out float progress)
        {
            long start = 0, end = gap;
            // Sample once per interval, independent of the render rate.
            // Repainting the same instant must not roll another blink.
            while(blinks.Count==0 || blinks[blinks.Count-1]<=still)
            {
                long prior=blinks.Count==0 ? 0 : blinks[blinks.Count-1];
                if(still-prior>60000) prior=still-3000;
                if(blinks.Count>32) blinks.RemoveRange(0,16);
                long at=prior+timing.Next(3000,7001);
                blinks.Add(at);
                if(timing.Next(9)==0) blinks.Add(at+timing.Next(300,416));
            }
            foreach(long when in blinks)
            {
                const int length=160;
                if (when < 0) continue;
                if (when + length + 500 > gap) break;
                if (still < when) { end = when; break; }
                if (still < when + length)
                {
                    progress = (still - when) / (float)length;
                    return "blink";
                }
                start = when + length;
            }
            progress = (still - start) / (float)(end - start);
            return "idle";
        }

        internal bool Sleeping(long t)
        {
            return t-lastInput>=SleepAfter && TouchStart<0 && !Dragging;
        }

        public string Pose(long t, int outfit)
        {
            float progress;
            return Resolve(t, outfit, out progress);
        }

        public float RestProgress(long t, string pose)
        {
            float progress;
            return Resolve(t, 0, out progress) == pose ? progress : -1f;
        }

        internal string Resolve(long t, int outfit, out float progress)
        {
            progress = -1f;
            if(trial.Name!=null && t>=trialStart && t<trialStart+trial.Duration)
            {
                progress=(t-trialStart)/(float)trial.Duration;
                return trial.Name;
            }
            if (Sleeping(t)) { progress=0; return "sleep"; }
            if (Board.Active) return "type";
            if (Dragging) return Holding ? "surprise" : "peek";
            if (TouchStart >= 0 && t - TouchStart >= 230)
                return Holding ? (t - TouchStart < 1050 ? "jump" : "wink")
                               : (t - TouchStart < 1050 ? "blink" : "peek");
            if (t < Until) return ActionName;
            if (Holding) return "pad";
            return outfit==3 ? Standing(t-Until,long.MaxValue,out progress)
                             : RestPose(t,outfit,out progress);
        }
    }
}
