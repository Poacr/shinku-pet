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
        private int lane;
        private long lastKey = -2000;
        private string source;
        public const int Lifetime = 1650;

        public void Clear(long t)
        {
            lastMove = -1;
            StartGap(t);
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

        public void Key(string key, long t, bool show)
        {
            NoteInput(t);
            UsingPad = false;
            if (show) Say(key, "keyboard", t);
            Play(Fixed ? "pad" : "type", t, 350);
        }

        public void Mouse(string key, long t)
        {
            NoteInput(t);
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
            Activity=Until=t;
            ActionName=Direction="";
            StartGap(t);
        }

        internal const int SleepAfter = 60000;
        private const int BlinkCycle = 13200;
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
        // Other built-in outfits have their own cup and book. Keep their
        // order independent of the daily outfit so changing clothes never
        // selects a pose without artwork.
        private readonly Gesture[] shared = { new Gesture("tea",9000), new Gesture("read",15000) };
        private Gesture[] gestures;
        private int dailyIndex, sharedIndex;
        private readonly Random random;
        private int next;
        private Gesture current;
        private long gapStart, startsAt = -1;
        private bool deferred;

        public Motion() : this(Guid.NewGuid().GetHashCode()) { }
        internal Motion(int seed)
        {
            random = new Random(seed);
            gestures = daily;
            Shuffle(null);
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
            gapStart = t;
            startsAt = -1;
            current = default(Gesture);
            deferred = false;
        }

        private string RestPose(long t, int outfit, out float progress)
        {
            var choices=outfit==0 ? daily : shared;
            if(gestures!=choices)
            {
                if(gestures==daily) dailyIndex=next; else sharedIndex=next;
                bool firstShared=choices==shared && sharedIndex==0;
                gestures=choices;
                next=gestures==daily ? dailyIndex : sharedIndex;
                if(firstShared) Shuffle(null);
                StartGap(Until);
            }
            for (;;)
            {
                if (startsAt < 0) startsAt = gapStart + random.Next(120, 181) * 100;
                if (t < startsAt || deferred) break;
                if (current.Name == null)
                {
                    if (next == gestures.Length) Shuffle(gestures[next - 1].Name);
                    // Let even a long reading pose finish intact. Reserve it
                    // for the next wake if it cannot fit before the deadline.
                    if (startsAt + gestures[next].Duration > lastInput + SleepAfter)
                    {
                        deferred = true;
                        break;
                    }
                    current = gestures[next++];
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

        private static string Standing(long still, long gap, out float progress)
        {
            long start = 0, end = gap;
            long cycle = still - still % BlinkCycle;
            // Keep a neutral beat beside each gesture. A suppressed blink
            // must not split one continuous standing interval in two.
            for (int i = -1; i <= 2; ++i)
            {
                bool first = (i & 1) == 0;
                long when = cycle + (first ? 4100 : 9140) + (i < 0 ? -BlinkCycle : i == 2 ? BlinkCycle : 0);
                int length = first ? 200 : 180;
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
