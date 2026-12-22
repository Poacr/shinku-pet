using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace ShinkuPet
{
    // Only inspect the foreground program. Cache the answer while the same
    // process owns the same window, even on high-polling-rate input devices.
    internal sealed class ForegroundGame
    {
        private IntPtr window;
        private uint owner;
        private string process;
        private long retry;
        internal IntPtr Window { get { return window; } }
        internal string ProcessName { get { return process; } }

        [DllImport("user32.dll")] private static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);

        public bool Refresh(long now)
        {
            IntPtr next = GetForegroundWindow();
            uint pid = 0;
            if (next != IntPtr.Zero) GetWindowThreadProcessId(next, out pid);
            bool changed = next != window || owner != pid;
            if (!changed && (pid == 0 || process != null || now < retry)) return false;
            window = next;
            owner = pid;
            process = null;
            retry = now + 1500;
            if (pid != 0)
            {
                try { using (var p = Process.GetProcessById((int)pid)) process = p.ProcessName; }
                catch (ArgumentException) {}
                catch (InvalidOperationException) {}
                catch (System.ComponentModel.Win32Exception) {}
                catch (NotSupportedException) {}
            }
            return changed;
        }

        public GameProfile Match(List<GameProfile> profiles)
        {
            return Find(profiles, process);
        }

        internal static GameProfile Find(List<GameProfile> profiles, string process)
        {
            if (String.IsNullOrEmpty(process)) return null;
            foreach (var p in profiles)
                if (String.Equals(p.ProcessName, process, StringComparison.OrdinalIgnoreCase)) return p;
            return null;
        }
    }

    // Count accepted down edges in completed seconds, never key names or
    // pointer packets. A short combo cannot pay for several quiet seconds.
    internal sealed class FocusMeter
    {
        private const int Seconds=8, Rate=4, PerSecondCap=6;
        private const int Rise=440, Fall=640, Quiet=1850;
        private readonly byte[] counts=new byte[Seconds];
        private int slot;
        private long start=-1, last=-1, wheel=-1000, clock, changed=-1;
        private bool focused;
        internal bool Animating { get; private set; }

        internal void Reset()
        {
            Array.Clear(counts,0,Seconds);
            slot=0;
            start=last=changed=-1;
            wheel=-1000;
            clock=0;
            focused=Animating=false;
        }

        private bool Sustained()
        {
            int total=0;
            foreach(int n in counts)
            {
                if(n<2)return false;
                total+=n;
            }
            return total>=Seconds*Rate;
        }

        private void Relax(long at)
        {
            focused=false;
            changed=at;
            // A fresh run must earn the expression again.
            Array.Clear(counts,0,Seconds);
            start=-1;
        }

        private void Step(long now)
        {
            // A timer can sample just before a nested button event. Clamp tiny
            // differences, but discard history when the time base restarts.
            if(now<clock-32 || (last>=0 && now-last>=3000)) Reset();
            clock=Math.Max(clock,now);
            if(start<0)return;
            // Press() also advances the buckets, so after the idle guard this
            // loop is bounded even when drawing has been suspended.
            while(clock-start>=1000)
            {
                start+=1000;
                int n=counts[slot], prior=counts[(slot+Seconds-1)%Seconds];
                if(!focused && n>=3 && Sustained())
                {
                    focused=true;
                    changed=start;
                }
                else if(focused && n<3 && prior<3)
                {
                    Relax(Math.Min(start,last+Quiet));
                    return;
                }
                slot=(slot+1)%Seconds;
                counts[slot]=0;
            }
            if(focused && clock-last>=Quiet) Relax(last+Quiet);
        }

        internal void Press(long now,bool scroll)
        {
            Step(now);
            if(scroll && clock-wheel<165)return;
            if(scroll)wheel=clock;
            if(start<0)start=clock;
            last=clock;
            if(counts[slot]<PerSecondCap)counts[slot]++;
        }

        internal float Amount(long now)
        {
            Step(now);
            if(changed<0)return 0;
            int duration=focused?Rise:Fall;
            Animating=clock-changed<duration;
            float u=QuietMotion.Ease((clock-changed)/(float)duration);
            return focused?u:1-u;
        }
    }

    // All state here is short-lived and belongs to the UI thread. Never build
    // a text stream. Only selected keys and mouse buttons get an indicator.
    internal sealed class GameInput
    {
        internal readonly GameFace Face = new GameFace();
        private readonly FocusMeter focus=new FocusMeter();
        internal float FocusAmount(long now) { return focus.Amount(now); }
        internal bool FocusAnimating { get { return focus.Animating; } }
        public GameProfile Profile { get; private set; }
        public bool Active { get { return Profile != null; } }
        private readonly HashSet<string> held = new HashSet<string>();
        private readonly Dictionary<string,long> pulses = new Dictionary<string,long>();
        private readonly List<string> expired = new List<string>();
        private readonly List<string> fingers = new List<string>();
        private readonly Dictionary<string,int> strikes = new Dictionary<string,int>();
        public int Strike(string key)
        {
            int value;
            return key!=null && strikes.TryGetValue(key,out value) ? value : 0;
        }
        public int Generation { get; private set; }
        public string Recent(int index)
        {
            return index<fingers.Count ? fingers[fingers.Count-index-1] : null;
        }
        public int Revision { get; private set; }
        // Position on the virtual pad persists when the mouse stops.
        private const double HalfPad = 360;
        private double padCountsX,padCountsY;
        public float PadX { get; private set; }
        public float PadY { get; private set; }
        private float TargetX { get { return (float)(padCountsX/HalfPad); } }
        private float TargetY { get { return (float)(padCountsY/HalfPad); } }
        private bool Following { get { return PadX!=TargetX || PadY!=TargetY; } }
        private long movedAt;

        public void Set(GameProfile profile)
        {
            Profile = profile;
            Face.Reset();
            focus.Reset();
            held.Clear();
            pulses.Clear();
            fingers.Clear();
            strikes.Clear();
            Generation++;
            padCountsX = padCountsY = PadX = PadY = 0;
            movedAt=0;
            Revision++;
        }

        public bool Lit(string key) { return held.Contains(key) || pulses.ContainsKey(key); }

        public bool Change(string key, bool down, bool mouse, long now)
        {
            if (!Active || (!mouse && Array.IndexOf(Profile.Keys,key)<0)) return false;
            bool wheel = mouse && key.StartsWith("wheel",StringComparison.Ordinal);
            if (down)
            {
                if (!wheel && !held.Add(key)) return false;
                focus.Press(now,wheel);
                if(!mouse) { fingers.Remove(key); fingers.Add(key); strikes[key]=Revision+1; }
                // The pulse ensures that a click between two frames is visible.
                pulses[key] = now + (wheel ? 180 : 112);
            }
            else
            {
                if (!held.Remove(key)) return false;
                if (!pulses.ContainsKey(key)) { fingers.Remove(key); strikes.Remove(key); }
            }
            Revision++;
            return true;
        }

        public void Move(int x,int y)
        {
            if(!Active) return;
            // Clamp each raw packet so excess motion past an edge never has to
            // be undone, even when the direction reverses within a single frame.
            padCountsX=Math.Max(-HalfPad,Math.Min(HalfPad,padCountsX+x));
            padCountsY=Math.Max(-HalfPad,Math.Min(HalfPad,padCountsY+y));
            movedAt=-1;
        }

        public bool Animating { get { return Following || pulses.Count>0 || FocusAnimating; } }

        private float Follow(float position,float target,long now)
        {
            if(now-movedAt>=80 || Math.Abs(target)==1 || Math.Abs(target-position)<.004f) return target;
            return position+.75f*(target-position);
        }

        public void Advance(long now)
        {
            expired.Clear();
            foreach (var pair in pulses) if (now>=pair.Value) expired.Add(pair.Key);
            foreach (string key in expired)
            {
                pulses.Remove(key);
                if(!held.Contains(key)) { fingers.Remove(key); strikes.Remove(key); }
                Revision++;
            }
            if(Following)
            {
                // Time the settling interval from the first frame after the
                // newest packet. Motion against a clamped edge needs no redraw.
                if(movedAt<0) movedAt=now;
                PadX=Follow(PadX,TargetX,now);
                PadY=Follow(PadY,TargetY,now);
                Revision++;
            }
        }
    }
}
