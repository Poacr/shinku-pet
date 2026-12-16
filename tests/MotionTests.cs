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

        private static void Interactions()
        {
            var m = new Motion();
            Check(m.Pose(0, 0) == "idle" && m.Pose(4150, 0) == "blink", "idle blink");
            Check(m.Pose(17000, 0) == "tea" && m.Pose(44000, 0) == "read", "daily routine");
            Check(m.Pose(17000, 1) != "tea" && m.Pose(44000, 2) != "read", "outfit-specific routine");
            Check(m.Pose(91000, 1) == "sleep", "sleep after inactivity");
            m.PointerActivity=91001;
            Check(m.Pose(91002, 1)=="idle" && m.Pose(181002, 1)=="sleep","pointer keeps eyes awake without restarting blinks");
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

        private static void Outfits()
        {
            string path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".zip");
            try
            {
                using (var art = new Art())
                {
                    Check(!art.HasCustom, "no theme on startup");
                    var frames = new HashSet<string>();
                    for (int id = 0; id < 3; id++)
                    {
                        foreach (string pose in Art.Names)
                            Check(frames.Add(Frame(art.Get(id, pose), id + "/" + pose)),
                                "duplicate outfit frame " + id + "/" + pose);
                        RoundTrip(art, art.Export(id), path);
                    }
                    foreach (string pose in new[] { "tea", "sleep", "read", "pout", "love", "study",
                        "wave", "mail", "cat", "point", "cheer", "punch" })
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
            Bubbles();
            Outfits();
        }
    }
}
