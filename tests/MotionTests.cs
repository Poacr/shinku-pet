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

        private static void Slot(Motion motion, string pose, int start, int end)
        {
            Check(motion.Pose(start - 1, 0) != pose && motion.RestProgress(start, pose) == 0f &&
                motion.RestProgress((start + end) / 2, pose) == .5f && motion.Pose(end - 1, 0) == pose &&
                motion.Pose(end, 0) == "idle" && motion.RestProgress(end, pose) == -1f,
                pose + " interval [" + start + ", " + end + ")");
        }

        private static void Interactions()
        {
            var m = new Motion();
            Check(m.Pose(0, 0) == "idle" && m.Pose(4150, 0) == "blink", "idle blink");
            Slot(m, "think", 6500, 9700);
            Slot(m, "tea", 16500, 25500);
            Slot(m, "study", 31200, 35000);
            Slot(m, "read", 39000, 54000);
            Slot(m, "pencil", 57600, 62400);
            Slot(m, "pout", 67300, 69950);
            Slot(m, "love", 79000, 82500);
            Check(m.RestProgress(9700, "idle") == 0f && m.RestProgress(4200, "blink") == .5f,
                "progress follows the visible slot");
            Check(m.RestProgress(21000, "sip") == -1f, "the old cup pose lasts the full nine seconds");
            foreach (int outfit in new[] { 1, 2, 3, Art.Christmas })
            foreach (int time in new[] { 7000, 17000, 21000, 32000, 44000, 59000, 68000, 80000 })
                Check(m.Pose(time, outfit) == "idle", "no daily poses on other outfits");
            Check(m.Pose(89999, 0) != "sleep" && m.Pose(90000, 0) == "sleep" &&
                m.Pose(93600, 0) == "sleep", "sleep starts after ninety seconds");
            var manual = new Motion();
            manual.Play("love", 100, 500);
            Check(manual.Pose(200, 0) == "love" && manual.RestProgress(200, "love") == -1f,
                "manual heart is independent of the idle animation");
            var routine = new Motion();
            Check(routine.MovePointer(1, 0, 80000) && routine.Pose(111000, 0) == "tea" &&
                routine.Pose(113000, 0) == "tea" && routine.Pose(170000, 0) == "sleep",
                "awake pointer movement keeps the routine cycling without restarting it");
            routine.Key("A", 111010, false);
            Check(routine.Pose(111020, 0) == "type" && routine.Pose(111360, 0) == "idle" &&
                routine.Pose(118010, 0) == "think", "typing interrupts tea and restarts routine");
            routine.Mouse("right", 118020);
            Check(routine.Pose(118021, 0) == "right" && routine.Pose(118465, 0) == "idle",
                "click interrupts thinking");
            routine.Fixed = true;
            Check(routine.Pose(135020, 0) == "pad" && routine.RestProgress(135020, "pad") == -1f,
                "fixed controller overrides daily routine");
            routine.SwitchGame(GameProfile.Defaults()[0], 135100);
            Check(routine.Pose(179100, 0) == "type" && routine.RestProgress(179100, "type") == -1f,
                "game overrides daily routine");
            Check(m.Pose(91000, 1) == "sleep", "sleep after inactivity");
            Check(m.MovePointer(8, 0, 91001) && m.Pose(91002, 1) == "idle" && m.Pose(181002, 1) == "sleep",
                "pointer wake restarts the sleep timer");
            m.Key("A", 92000, true);
            Check(m.Pose(92349, 1) == "type" && m.Pose(92350, 1) == "idle", "wake and type");
            m.Mouse("left", 92400);
            Check(m.Pose(92401, 1) == "left", "left click");
            m.Mouse("right", 92500);
            Check(m.Pose(92501, 2) == "right", "new action supersedes previous");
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
            var m = new Motion();
            // These times would be in the middle of reading if the clock ran through sleep.
            Check(m.Pose(135000, 0) == "sleep" && !m.MovePointer(4, 0, 135000) &&
                !m.MovePointer(-4, 0, 135020) && !m.MovePointer(4, 0, 135040),
                "small back-and-forth jitter does not wake the pet");
            Check(!m.MovePointer(4, 0, 135500) && !m.MovePointer(2, 1, 135520) &&
                m.Pose(135520, 0) == "sleep", "isolated movements do not accumulate while asleep");
            Check(m.MovePointer(0, 1, 135540) && m.Pose(135540, 0) == "idle" &&
                m.Pose(142540, 0) == "think", "deliberate movement wakes into a fresh routine");
            Check(m.Pose(900000, 0) == "sleep", "sleep lasts until input");
            m.Mouse("left", 900010);
            Check(m.Pose(900010, 0) == "left", "click wakes immediately");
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

        // Keep breathing and floating decorations at the same wall-clock phase.
        // Use a fresh renderer so the sprite cache cannot hide a changed drawing.
        private static string RestFrame(Art art, string pose, int elapsed, bool still)
        {
            const int now = 180000;
            var motion = new Motion();
            motion.Clear(now - elapsed);
            Check(motion.Pose(now, 0) == pose, "expected " + pose + " at " + elapsed);
            using (var renderer = new Renderer(art, motion, 192))
            {
                Check(renderer.Draw(0, now), "first render of " + pose);
                if (still)
                    Check(!renderer.AnimatingPose && !renderer.Draw(0, now), pose + " must be cacheable");
                return Frame(renderer.Frame, pose);
            }
        }

        private static void StillPose(Art art, string pose, int start, params int[] samples)
        {
            string first = RestFrame(art, pose, start, true);
            foreach (int elapsed in samples)
                Check(RestFrame(art, pose, elapsed, true) == first, pose + " artwork changed at " + elapsed);
        }

        private static void RestFrames(Art art)
        {
            StillPose(art, "tea", 16500, 17800, 19100, 19799, 19800, 21000, 22200, 24900, 25499);
            StillPose(art, "read", 39000, 43000, 45800, 46500, 52000, 53600, 53999);
            StillPose(art, "sleep", 90000, 90900, 91800, 93600, 135000);
            // No second hand drawing or blink sneaks in at the end of a hold.
            StillPose(art, "think", 8700, 9150, 9699);
            StillPose(art, "study", 33000, 34500, 34999);
            StillPose(art, "pencil", 60900, 61700, 62399);
            StillPose(art, "pout", 68100, 69300, 69949);
            string idle = RestFrame(art, "idle", 0, true);
            foreach (int end in new[] { 9700, 25500, 35000, 54000, 62400, 69950, 82500 })
                Check(RestFrame(art, "idle", end, true) == idle, "direct switch to idle at " + end);

            var motion = new Motion();
            using (var renderer = new Renderer(art, motion, 192))
            {
                foreach (int start in new[] { 6500, 31200, 57600, 67300, 79000 })
                {
                    var frames = new HashSet<string>();
                    string pose = motion.Pose(start, 0);
                    for (int elapsed = start; elapsed < start + 1600 && frames.Count < 4; elapsed += 80)
                    {
                        if (renderer.Draw(0, elapsed) && renderer.AnimatingPose)
                            frames.Add(RestFrame(art, pose, elapsed, false));
                    }
                    Check(frames.Count >= 4, "missing intermediate frames for " + pose);
                }
                motion.Key("A", 82200, false);
                Check(renderer.Draw(0, 82200) && !renderer.AnimatingPose &&
                    motion.Pose(82200, 0) == "type", "key interrupts the heart");
                renderer.Draw(0, 135900);
                motion.Mouse("right", 135901);
                Check(renderer.Draw(0, 135901) && !renderer.AnimatingPose &&
                    motion.Pose(135901, 0) == "right", "click interrupts reading");
            }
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

        private static void Outfits()
        {
            string path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".zip");
            try
            {
                using (var art = new Art())
                {
                    Check(!art.HasCustom, "no theme on startup");
                    RestFrames(art);
                    BreathOffsets(art);
                    var frames = new HashSet<string>();
                    foreach (int id in new[] { 0, 1, 2, Art.Christmas })
                    {
                        foreach (string pose in Art.Names)
                            Check(frames.Add(Frame(art.Get(id, pose), id + "/" + pose)),
                                "duplicate outfit frame " + id + "/" + pose);
                        if (id != 0)
                        {
                            var gift = art.Get(id, "love");
                            Check(frames.Add(Frame(gift, id + "/love")), "dedicated heart pose " + id);
                            int padding = gift.Width - 320;
                            Color center = gift.GetPixel(138 + padding / 2, 267 + padding);
                            Check(center.A > 240 && center.R > 190 && center.R - center.G > 110,
                                "red heart between the hands " + id);
                            if (id == 2)
                            {
                                // Top arcs of the two tilted lenses, clear of the lashes.
                                foreach (Point top in new[] { new Point(125, 142), new Point(209, 116) })
                                {
                                    Color rim = gift.GetPixel(top.X + padding / 2, top.Y + padding);
                                    Check(rim.A > 225 && rim.R < 125 && rim.G < 70 && rim.B < 90,
                                        "missing upper rim on the casual heart pose");
                                }
                            }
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
                    art.SetCustom(null);
                    Check(!art.HasCustom && art.Get(3, "idle") == art.Get(0, "idle"), "restore built-in");
                }
            }
            finally { File.Delete(path); }
        }

        public static void Run()
        {
            Interactions();
            SleepAndWake();
            Bubbles();
            Outfits();
        }
    }
}
