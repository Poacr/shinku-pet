using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Cryptography;

namespace ShinkuPet
{
    internal static class MotionTests
    {
        private static void Check(bool ok, string message)
        {
            if (!ok) throw new Exception("Motion / Art: " + message);
        }

        private static readonly int[] BuiltIn = { 0, 1, 2, Art.Christmas };

        private static float Progress(Motion motion, int t, int outfit, string pose)
        {
            float progress;
            return motion.Resolve(t, outfit, out progress) == pose ? progress : -1f;
        }

        private static void Slot(Motion motion, int outfit, string pose, int start, int end)
        {
            Check(motion.Pose(start - 1, outfit) != pose && Progress(motion, start, outfit, pose) == 0f &&
                Progress(motion, (start + end) / 2, outfit, pose) == .5f && motion.Pose(end - 1, outfit) == pose &&
                motion.Pose(end, outfit) == "idle" && Progress(motion, end, outfit, pose) == -1f,
                outfit + "/" + pose + " interval [" + start + ", " + end + ")");
        }

        private static readonly Dictionary<string,int> Durations = new Dictionary<string,int> {
            { "think", 3200 }, { "tea", 9000 }, { "study", 3800 }, { "read", 15000 },
            { "pencil", 4800 }, { "pout", 2650 }, { "love", 3500 },
            { "flower", 6100 }, { "adjust", 3400 }, { "cocoa", 9600 }
        };

        private static int NextGesture(Motion m, int from, int outfit)
        {
            for (int t = from; t <= from + 18000; t += 100)
            {
                string pose = m.Pose(t, outfit);
                if (pose == "idle" || pose == "blink") continue;
                bool unique=outfit==1 ? pose=="flower" : outfit==2 ? pose=="adjust" :
                    outfit==Art.Christmas ? pose=="cocoa" : pose!="flower" && pose!="adjust" && pose!="cocoa";
                Check(unique || pose == "tea" || pose == "read", "unexpected gesture " + outfit + "/" + pose);
                Check(Durations.ContainsKey(pose) && t >= from + 12000, "standing interval before " + pose);
                Check(Progress(m, t, outfit, pose) == 0, "stable draw at gesture start");
                return t;
            }
            throw new Exception("No gesture within 18 seconds for outfit " + outfit);
        }

        private static void Shuffle()
        {
            foreach (int outfit in BuiltIn)
            foreach (bool interrupt in new[] { false, true })
            {
                var m = new Motion(72);
                int count = outfit == 0 ? 7 : 3;
                int from = 0;
                string previous = null;
                var gaps = new HashSet<int>();
                for (int cycle = 0; cycle < 4; cycle++)
                {
                    var seen = new HashSet<string>();
                    for (int i = 0; i < count; i++)
                    {
                        m.NoteInput(from);
                        int at = NextGesture(m, from, outfit);
                        gaps.Add(at - from);
                        string name = m.Pose(at, outfit);
                        Check(name != previous && seen.Add(name), "repeated gesture " + name);
                        previous = name;
                        if (interrupt)
                        {
                            m.Key("A", at + 50, false);
                            Check(m.Pose(at + 50, outfit) == "type", "key interrupts " + name);
                            from = at + 400;
                        }
                        else
                        {
                            Check(m.MovePointer(15, 1, at) && m.Pose(at, outfit) == name,
                                "awake pointer keeps the selected gesture");
                            from = at + Durations[name];
                            Slot(m, outfit, name, at, from);
                            Check(Progress(m, from, outfit, "idle") == 0f, "direct return to standing");
                        }
                    }
                }
                Check(gaps.Count > 1, "idle delays vary");
            }
        }

        private static void Interactions()
        {
            var m = new Motion();
            var times=new HashSet<int>();
            bool paired=false;
            for(int seed=0;seed<80;seed++)
            {
                var blinking=new Motion(seed);
                int at=0;
                while(at<=7000 && blinking.Pose(at,0)!="blink") at++;
                Check(at>=3000 && at<=7000 && blinking.RestProgress(at+80,"blink")==.5f,
                    "first blink timing");
                times.Add(at);
                for(int i=300;i<420;i+=10) paired|=blinking.Pose(at+i,0)=="blink";
            }
            Check(times.Count>30 && paired,"irregular and paired blinks");
            var drag = new Motion(51);
            int start=NextGesture(drag,0,2);
            drag.EndDrag(start+100);
            Check(drag.Pose(start+101,2)=="idle","dragging cancels the previous gesture");
            NextGesture(drag,start+100,2);
            var custom = new Motion();
            for (int time = 0; time < Motion.SleepAfter; time += 500)
            {
                string pose = custom.Pose(time, 3);
                Check(pose == "idle" || pose == "blink", "no built-in gestures on custom themes");
            }
            Check(custom.Pose(60000, 3) == "sleep", "custom theme sleep");
            var manual = new Motion();
            manual.Play("love", 100, 500);
            Check(manual.Pose(200, 0) == "love" && manual.RestProgress(200, "love") == -1f,
                "manual heart is independent of the idle animation");
            var routine = new Motion();
            routine.Key("A", 111010, false);
            Check(routine.Pose(111020, 0) == "type" && routine.Pose(111360, 0) == "idle",
                "typing restarts routine");
            routine.Mouse("right", 118020);
            Check(routine.Pose(118021, 0) == "right" && routine.Pose(118465, 0) == "idle",
                "click interrupts standing");
            routine.Fixed = true;
            Check(routine.Pose(135020, 0) == "pad" && routine.RestProgress(135020, "pad") == -1f,
                "fixed controller overrides daily routine");
            routine.SwitchGame(GameProfile.Defaults()[0], 135100);
            Check(routine.Pose(178019, 0) == "type" && routine.RestProgress(178019, "type") == -1f,
                "game overrides the daily routine while awake");
            Check(routine.Pose(178020, 0) == "sleep", "game detection does not reset the last click time");
            Check(m.Pose(91000, 1) == "sleep", "sleep after inactivity");
            Check(m.MovePointer(8, 0, 91001) && m.Pose(91002, 1) == "idle","pointer wake");
            m.Key("A", 92000, true);
            Check(m.Pose(92349, 1) == "type" && m.Pose(92350, 1) == "idle", "wake and type");
            m.Mouse("left", 92400);
            Check(m.Pose(92401, 1) == "left", "left click");
            m.Mouse("right", 92500);
            Check(m.Pose(92501, 2) == "left" && m.Until==92845, "rapid clicks preserve the first pose and its end");
            m.Mouse("middle", 92600);
            Check(m.Pose(92601, 0) == "wheel", "middle click");

            m.Pad("A", 93000);
            Check(m.Holding && m.Pose(93509, 2) == "jump" && m.Pose(93510, 2) == "pad", "tap A");
            m.Pad("X", 93600);
            Check(m.Pose(93601, 2) == "wink", "tap X");
            m.Pad("左摇杆←", 93700);
            Check(m.Direction == "左摇杆←" && m.Pose(93701, 0) == "pad", "stick direction");
            m.Mouse("wheel", 93800);
            Check(!m.Holding && m.Direction == "wheel" && m.Pose(93801, 2) == "wheel", "mouse takeover");
            foreach(string wheel in new[]{"wheelUp","wheelDown","wheelLeft","wheelRight"})
            {
                m.Mouse(wheel,93810);
                Check(m.Pose(93820,0)=="wheel" && m.Direction=="wheel","original wheel pose with ears");
            }
            m.Pad("LT", 93900);
            Check(m.Pose(93901, 2) == "focus", "trigger");
            m.Key("Space", 94000, false);
            Check(!m.Holding && m.Pose(94001, 2) == "type", "keyboard takeover");

            m.Clear(95000);
            m.TouchStart = 95000;
            Check(m.Pose(95229, 0) == "idle" && m.Pose(95230, 0) == "blink", "hold head");
            Check(m.Pose(96049, 1) == "blink" && m.Pose(96050, 1) == "peek", "peek after hold");
            m.TouchStart = -1;
            Check(m.Pose(96051, 1) == "idle", "release");
            m.Fixed = true;
            m.Key("A", 96100, true);
            Check(!m.UsingPad && m.Holding && m.Pose(96101, 2) == "pad" &&
                m.Bubbles[0].Text == "A", "fixed grip with keyboard bubble");
            m.Mouse("left", 96200);
            Check(m.Pose(96201, 1) == "wink" && m.Pose(97000, 1) == "pad", "fixed mouse response");
            m.TouchStart = 97000;
            Check(m.Pose(97300, 0) == "jump" && m.Pose(98100, 0) == "wink", "hold with pad");
            m.Dragging = true;
            Check(m.Pose(98101, 2) == "surprise", "drag overrides hold");
            m.Clear(99000);
            Check(m.Holding && m.TouchStart == -1 && !m.Dragging && m.Bubbles.Count == 0 &&
                m.Pose(99001, 2) == "pad", "reset preserves fixed grip");
        }

        private static void SleepAndWake()
        {
            // A late random choice must never squeeze a fraction of a gesture
            // into the last moments before the mandatory sleep deadline.
            foreach (int outfit in BuiltIn)
            for (int seed = 0; seed < 100; seed++)
            {
                var run = new Motion(seed);
                int end = 0;
                for (int time = 0; time < 60000; time += 50)
                {
                    string pose = run.Pose(time, outfit);
                    if (!Durations.ContainsKey(pose)) continue;
                    if (time >= end)
                    {
                        end = time + Durations[pose];
                        Check(end <= 60000, "partial gesture before sleep");
                    }
                }
                Check(run.Pose(59999, outfit) != "sleep" && run.Pose(60000, outfit) == "sleep", "one-minute deadline");
                Check(run.MovePointer(8, 0, 60001) && run.Pose(60001, outfit) == "idle", "fresh standing pose");
                NextGesture(run, 60001, outfit);
                Check(run.Pose(120000, outfit) != "sleep" && run.Pose(120001, outfit) == "sleep", "new deadline");
            }
            var m = new Motion();
            m.Clear(58000);
            m.Play("mail", 59000, 3500);
            Check(m.Pose(59999, 0) == "mail" && m.Pose(60000, 0) == "sleep", "automatic activity cannot delay sleep");
            m.Clear(70000);
            m.Pad("A", 70000, false);
            Check(m.Pose(70001, 0) == "sleep", "demo input cannot wake the pet");
            m.Pad("A", 72000);
            Check(m.Pose(72001, 0) == "jump" && m.Pose(131999, 0) == "pad" &&
                m.Pose(132000, 0) == "sleep", "real pad input wakes and eventually sleeps");
            Check(m.Pose(135000, 0) == "sleep" && !m.MovePointer(4, 0, 135000) &&
                !m.MovePointer(-4, 0, 135020) && !m.MovePointer(4, 0, 135040),
                "small back-and-forth jitter does not wake the pet");
            Check(!m.MovePointer(4, 0, 135500) && !m.MovePointer(2, 1, 135520) &&
                m.Pose(135520, 0) == "sleep", "isolated movements do not accumulate while asleep");
            Check(m.MovePointer(0, 1, 135540) && m.Pose(135540, 0) == "idle", "deliberate pointer movement wakes");
            for (int i = 0; i < 6000; ++i) m.MovePointer((i&1)==0 ? 1 : -1, 0, 135540 + i*10);
            Check(m.Pose(195540, 0) == "sleep" && m.Pose(900000, 0) == "sleep", "jitter does not prevent sleep");
            m.Mouse("left", 900010);
            Check(m.Pose(900010, 0) == "left", "click wakes immediately");
            m.Fixed = true;
            Check(m.Pose(960009, 1) == "pad" && m.Pose(960010, 1) == "sleep", "controller grip can sleep");
        }

        private static void Bubbles()
        {
            var m = new Motion();
            m.Key("A", 0, false);
            Check(m.Bubbles.Count == 0, "hidden keys");
            m.Key("A", 100, true);
            m.Key("A", 200, true);
            m.Key("A", 1150, true);
            Check(m.Bubbles.Count == 1 && m.Bubbles[0].Text == "A × 3", "consecutive taps");
            m.Prune(1150 + Motion.Lifetime - 1);
            Check(m.Bubbles.Count == 1, "last tap extends lifetime");
            m.Prune(1150 + Motion.Lifetime);
            Check(m.Bubbles.Count == 0, "bubble expiry");
            m.Key("A", 3000, true);
            m.Key("A", 3951, true);
            Check(m.Bubbles.Count == 2, "late tap starts new bubble");
            m.Pad("A", 4000);
            Check(m.Bubbles.Count == 3, "separate keyboard and controller");
            m.Pad("A", 4050);
            Check(m.Bubbles[2].Count == 2, "pad tap repeat");
            m.Key("B", 4100, true);
            var lanes = new HashSet<int>();
            foreach (Bubble b in m.Bubbles) lanes.Add(b.Lane);
            Check(m.Bubbles.Count == 3 && lanes.Count == 3 && m.Bubbles[0].Born == 3951,
                "three independent lanes, oldest replaced first");
        }

        private static string Frame(Bitmap image, string label)
        {
            var rect = new Rectangle(Point.Empty, image.Size);
            var bits = image.LockBits(rect, ImageLockMode.ReadOnly, PixelFormat.Format32bppPArgb);
            byte[] pixels = new byte[rect.Width * rect.Height * 4];
            try
            {
                for (int y = 0; y < rect.Height; y++)
                    Marshal.Copy(IntPtr.Add(bits.Scan0, y * bits.Stride), pixels,
                        y * rect.Width * 4, rect.Width * 4);
            }
            finally { image.UnlockBits(bits); }
            int clear = 0, visible = 0;
            for (int i = 3; i < pixels.Length; i += 4)
            {
                if (pixels[i] == 0) clear++;
                if (pixels[i] > 192) visible++;
            }
            Check(clear > rect.Width * rect.Height / 20 && visible > rect.Width * rect.Height / 10,
                label + " must contain both transparent space and visible artwork");
            using (var sha = SHA256.Create())
                return rect.Width + "x" + rect.Height + "/" + Convert.ToBase64String(sha.ComputeHash(pixels));
        }

        private static void RoundTrip(Art art, Dictionary<string, Bitmap> source, string path)
        {
            var expected = new Dictionary<string, string>();
            foreach (var pair in source) expected.Add(pair.Key, Frame(pair.Value, pair.Key));
            foreach (string pose in Art.Names)
                Check(expected.ContainsKey(pose), "export missing pose " + pose);
            Check(expected.ContainsKey("sleep") && expected.ContainsKey("love"), "export missing extras");
            ThemeFile.Export(path, source);
            art.SetCustom(ThemeFile.Load(path));
            Check(art.HasCustom && art.Export(3).Count == expected.Count, "imported frame count");
            foreach (var pair in expected)
                Check(Frame(art.Get(3, pair.Key), pair.Key) == pair.Value, "PNG round trip " + pair.Key);
        }

        // Keep breathing at the same phase and use fresh renderers so the
        // cache cannot hide any changes to the artwork.
        private static string RestFrame(Art art, int outfit, int seed, string pose, int elapsed, bool still)
        {
            const int now = 180000;
            var motion = new Motion(seed);
            motion.NoteInput(now - elapsed);
            motion.Clear(now - elapsed);
            Check(motion.Pose(now, outfit) == pose, "expected " + outfit + "/" + pose + " at " + elapsed);
            using (var renderer = new Renderer(art, motion, 192))
            {
                Check(renderer.Draw(outfit, now), "first render of " + pose);
                if (still)
                    Check(!renderer.AnimatingPose && !renderer.Draw(outfit, now), pose + " must be cacheable");
                return Frame(renderer.Frame, pose);
            }
        }

        private static void RestFrames(Art art, int outfit)
        {
            string sleeping = RestFrame(art, outfit, 0, "sleep", 60000, true);
            foreach (int t in new[] { 60900, 61800, 90000, 135000 })
                Check(RestFrame(art, outfit, 0, "sleep", t, true) == sleeping, "sleep is still");
            string idle = RestFrame(art, outfit, 0, "idle", 0, true);
            var seen = new HashSet<string>();
            int count = outfit == 0 ? 7 : 3;
            // Find each starting pose using the normal shuffle, without a
            // privileged pose selector or relying on a specific random order.
            for (int seed = 0; seed < 200 && seen.Count < count; ++seed)
            {
                var motion = new Motion(seed);
                int start = NextGesture(motion, 0, outfit);
                string pose = motion.Pose(start, outfit);
                if (!seen.Add(pose)) continue;
                int duration = Durations[pose], end = start + duration;
                Check(RestFrame(art, outfit, seed, "idle", end, true) == idle, "direct return from " + pose);

                if (pose != "love" && pose!="read" && pose!="cocoa")
                {
                    int hold = pose == "tea" || pose == "read" ? start : start + duration*7/10;
                    string first = RestFrame(art, outfit, seed, pose, hold, true);
                    for (int i = 1; i <= 6; ++i)
                        Check(RestFrame(art, outfit, seed, pose, hold + (end - 1 - hold)*i/6, true) == first,
                            "artwork changed during hold for " + pose);
                }
                using (var renderer = new Renderer(art, motion, 192))
                {
                    if (pose=="read" || pose=="cocoa")
                    {
                        var samples=new HashSet<string>();
                        for(int n=0;n<9;n++) samples.Add(RestFrame(art,outfit,seed,pose,start+n*duration/9,false));
                        Check(samples.Count>=5,"missing gaze or steam in "+pose);
                    }
                    else if (GestureDetails.End(pose)>0 || pose=="adjust")
                    {
                        var frames = new HashSet<string>();
                        for (int t = start; t < start + 1600 && frames.Count < 4; t += 80)
                        {
                            if (renderer.Draw(outfit, t) && renderer.AnimatingPose)
                                frames.Add(RestFrame(art, outfit, seed, pose, t, false));
                        }
                        Check(frames.Count >= 4, "missing intermediate frames for " + pose);
                    }
                    int click = end - 1;
                    renderer.Draw(outfit, click - 1);
                    motion.Mouse("right", click);
                    Check(renderer.Draw(outfit, click) && !renderer.FloatingHearts &&
                        motion.Pose(click, outfit) == "right", "click interrupts " + pose);
                    renderer.Draw(outfit,click+168);
                    Check(!renderer.AnimatingPose,"outgoing action did not settle after "+pose);
                }
            }
            Check(seen.Count == count, "all gestures can be first for outfit " + outfit);
        }

        private static void BreathOffsets(Art art)
        {
            // Compare cached and freshly drawn artwork over one full breath,
            // including when it changes direction at the bottom of the arc.
            var offsets = new HashSet<string>();
            var m = new Motion();
            using (var cached = new Renderer(art, m, 256))
            {
                for (int t = 0; t < 2860; t += 63)
                using (var reference = new Renderer(art, m, 256))
                {
                    cached.Draw(0, t);
                    reference.Draw(0, t);
                    string image = Frame(cached.Frame, "breathing");
                    Check(image == Frame(reference.Frame, "fresh"), "stale breathing offset at " + t);
                    offsets.Add(image);
                }
            }
            Check(offsets.Count >= 12, "breathing must use fractional pixel offsets");
        }

        private static void Spectacles(Art art)
        {
            var poses=new List<string>(Art.Names){"game","tea","read","sleep","love"};
            foreach(string pose in poses)
            {
                var image=pose=="game" ? art.TypingBody(2) : art.Get(2,pose);
                int pad=image.Width-320;
                // Both lower corners and the bridge have red wire, even
                // on closed eyes with no irises to supply red pixels.
                foreach(int x in new[]{117,167,216})
                {
                    int count=0;
                    for(int y=136;y<=236;y++)
                    {
                        Color c=image.GetPixel(x+pad/2,y+pad);
                        if(c.R>=190 && c.G<113 && c.R-c.B>96 && c.B>45) count++;
                    }
                    Check(count>0,"red half frame at "+x+" on "+pose);
                }
            }
            var gift=art.Get(2,"love");
            var original=art.Get(0,"love");
            int padding=gift.Width-320;
            foreach(int left in new[]{112,190})
            {
                int highlights=0;
                for(int y=102;y<149;y++)
                for(int x=left;x<left+33;x++)
                {
                    Color under=original.GetPixel(x,y);
                    Color over=gift.GetPixel(x+padding/2,y+padding);
                    if(over.G>under.G+25 && over.R>218) highlights++;
                    Check(over.G+2>=under.G,"opaque upper wire on the heart pose");
                }
                Check(highlights>=8,"missing transparent upper lens on the heart pose");
            }
        }

        private static void Outfits()
        {
            string path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".zip");
            try
            {
                using (var art = new Art())
                {
                    Check(!art.HasCustom, "no theme on startup");
                    BreathOffsets(art);
                    var frames = new HashSet<string>();
                    foreach (int id in BuiltIn)
                    {
                        RestFrames(art, id);
                        foreach (string pose in Art.Names)
                            Check(frames.Add(Frame(art.Get(id, pose), id + "/" + pose)),
                                "duplicate outfit frame " + id + "/" + pose);
                        if (id != 0)
                        {
                            // Compare pixels with all normal poses, including the
                            // blink and peek fallbacks used by older outfits.
                            foreach (string pose in new[] { "tea", "read", "sleep" })
                                Check(frames.Add(Frame(art.Get(id, pose), id + "/" + pose)),
                                    "missing dedicated pose " + id + "/" + pose);
                            var gift = art.Get(id, "love");
                            Check(frames.Add(Frame(gift, id + "/love")), "dedicated heart pose " + id);
                            int padding = gift.Width - 320;
                            Color center = gift.GetPixel(138 + padding / 2, 267 + padding);
                            Check(center.A > 240 && center.R > 190 && center.R - center.G > 110,
                                "red heart between the hands " + id);
                            foreach (Point point in new[] { new Point(101, 288), new Point(185, 282), new Point(111, 234) })
                            {
                                // GDI+ can round channels when it composites the Christmas hat.
                                Color actual = gift.GetPixel(point.X + padding / 2, point.Y + padding);
                                Color daily = art.Get(0, "love").GetPixel(point.X, point.Y);
                                Check(actual.A > 240 && Math.Abs(actual.R - daily.R) <= 2 &&
                                    Math.Abs(actual.G - daily.G) <= 2 && Math.Abs(actual.B - daily.B) <= 2,
                                    "hands and heart align with daily pose " + id);
                            }
                        }
                        RoundTrip(art, art.Export(id), path);
                    }
                    foreach (string pose in new[] { "tea", "sleep", "read", "pout", "love", "study",
                        "wave", "mail", "cat", "point", "cheer", "punch", "think", "pencil" })
                        Check(frames.Add(Frame(art.Get(0, pose), pose)), "duplicate special frame " + pose);
                    RoundTrip(art, art.Example(), path);
                    RoundTrip(art, art.Export(3), path);
                    ThemeFile.Export(path, new Dictionary<string, Bitmap> { { "idle", art.Get(1, "idle") } });
                    art.SetCustom(ThemeFile.Load(path));
                    foreach (string pose in Art.Names)
                        Check(art.Get(3, pose) == art.Get(3, "idle"), "single-frame theme fallback " + pose);
                    foreach (string pose in new[] { "tea", "read", "sleep" })
                        Check(art.Get(3, pose) == art.Get(3, "idle"), "single-frame theme fallback " + pose);
                    art.SetCustom(null);
                    Check(!art.HasCustom && art.Get(3, "idle") == art.Get(0, "idle"), "restore built-in");
                }
            }
            finally { File.Delete(path); }
        }

        public static void Run()
        {
            Interactions();
            Shuffle();
            SleepAndWake();
            Bubbles();
            Outfits();
        }
    }
}
