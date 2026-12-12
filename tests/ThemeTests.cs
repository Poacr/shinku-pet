using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.IO.Compression;

namespace ShinkuPet
{
    internal static class ThemeTests
    {
        private static void Reject(string path, byte[] contents, params string[] names)
        {
            using (var file = File.Create(path))
            using (var zip = new ZipArchive(file, ZipArchiveMode.Create))
            {
                foreach (string name in names)
                    using (var entry = zip.CreateEntry(name).Open())
                        entry.Write(contents, 0, contents.Length);
            }
            try
            {
                foreach (var image in ThemeFile.Load(path).Values) image.Dispose();
            }
            catch (InvalidDataException) { return; }
            throw new Exception("Invalid theme was accepted: " + String.Join(", ", names));
        }

        public static void Run()
        {
            string path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".zip");
            try
            {
                byte[] png;
                using (var image = new Bitmap(48, 32))
                using (var buffer = new MemoryStream())
                {
                    image.SetPixel(3, 4, Color.FromArgb(128, 255, 0, 0));
                    image.Save(buffer, ImageFormat.Png);
                    png = buffer.ToArray();
                    var frames = new Dictionary<string, Bitmap> { { "idle", image } };
                    ThemeFile.Export(path, frames);
                    frames.Add("BLINK", image);
                    ThemeFile.Export(path, frames);
                }
                var theme = ThemeFile.Load(path);
                try
                {
                    File.Delete(path);
                    if (theme.Count != 2 || theme["idle"].GetPixel(3, 4).A != 128 ||
                        theme["blink"].Width != 48 || theme["blink"].Height != 32)
                        throw new Exception("Theme round trip lost transparency, dimensions or key names.");
                }
                finally { foreach (var image in theme.Values) image.Dispose(); }

                Reject(path, png, "blink.png");
                Reject(path, png, "idle.png", "IDLE.PNG");
                Reject(path, png, "idle.png", "../blink.png");
                Reject(path, png, "idle.png", @"folder\love.png");
                Reject(path, png, "idle.png", "run.exe");
                Reject(path, new byte[] { 1, 2, 3 }, "idle.png");
                Reject(path, new byte[6 * 1024 * 1024 + 1], "idle.png");
                var oversized = (byte[])png.Clone();
                oversized[18] = 8;
                Reject(path, oversized, "idle.png");
                var badChecksum = (byte[])png.Clone();
                badChecksum[badChecksum.Length - 1] ^= 1;
                Reject(path, badChecksum, "idle.png");
                Array.Resize(ref png, png.Length - 1);
                Reject(path, png, "idle.png");
            }
            finally { File.Delete(path); }
        }
    }
}
