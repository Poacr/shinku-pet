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

        public string Pose(long t, int outfit)
        {
            if (Board.Active) return "type";
            if (Dragging) return Holding ? "surprise" : "peek";
            if (TouchStart >= 0 && t - TouchStart >= 230)
                return Holding ? (t - TouchStart < 1050 ? "jump" : "wink")
                               : (t - TouchStart < 1050 ? "blink" : "peek");
            if (t < Until) return ActionName;
            if (Holding) return "pad";
            long still = t - Activity;
            if (still > 90000 && t-PointerActivity > 90000) return "sleep";
            if (outfit == 0)
            {
                if (still >= 16500 && still < 20300) return "tea";
                if (still >= 43000 && still < 52500) return "read";
            }
            long blink = still % 13200;
            return (blink >= 4100 && blink < 4300) || (blink >= 9140 && blink < 9320) ? "blink" : "idle";
        }
    }
}
