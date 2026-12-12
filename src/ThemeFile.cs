using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.IO.Compression;
using System.Text;

namespace ShinkuPet
{
    internal static class ThemeFile
    {
        private const int MaxSide = 1024, MaxFile = 6 * 1024 * 1024, MaxTotal = 32 * 1024 * 1024;
        private static readonly string[] Names = {
            "idle", "blink", "peek", "type", "left", "right", "wheel",
            "pad", "jump", "wink", "focus", "sleep", "love", "surprise"
        };

        // Match the entire entry name. Nothing is extracted to a filesystem path.
        private static string Match(string name)
        {
            foreach (string key in Names)
                if (String.Equals(name, key + ".png", StringComparison.OrdinalIgnoreCase))
                    return key;
            throw new InvalidDataException("请仅将指定动作的 PNG 放在 ZIP 根目录，不要包含子文件夹或其他文件。");
        }

        private static void CheckSize(int width, int height)
        {
            if (width < 1 || height < 1 || width > MaxSide || height > MaxSide)
                throw new InvalidDataException("每张主题图片的宽和高都应在 1 至 1024 像素之间。");
        }

        private static int ReadInt(byte[] data, int offset)
        {
            return data[offset] << 24 | data[offset + 1] << 16 |
                data[offset + 2] << 8 | data[offset + 3];
        }

        private static readonly uint[] CrcTable = MakeCrcTable();

        private static uint[] MakeCrcTable()
        {
            var table = new uint[256];
            for (uint i = 0; i < table.Length; i++)
            {
                uint value = i;
                for (int bit = 0; bit < 8; bit++)
                    value = (value >> 1) ^ ((value & 1) == 0 ? 0u : 0xedb88320u);
                table[i] = value;
            }
            return table;
        }

        // Check the dimensions before handing data to GDI+. Only pass pixel data,
        // the palette and transparency, never compressed text or color profiles.
        private static Bitmap Decode(byte[] data)
        {
            var invalid = new InvalidDataException("主题图片损坏，请使用完整的静态 PNG 文件。");
            if (data.Length < 45 || ReadInt(data, 0) != unchecked((int)0x89504E47) ||
                ReadInt(data, 4) != 0x0d0a1a0a || ReadInt(data, 8) != 13 ||
                Encoding.ASCII.GetString(data, 12, 4) != "IHDR")
                throw invalid;
            CheckSize(ReadInt(data, 16), ReadInt(data, 20));
            using (var clean = new MemoryStream(data.Length))
            {
                clean.Write(data, 0, 8);
                int pos = 8;
                bool hasData = false, end = false;
                while (pos <= data.Length - 12)
                {
                    int n = ReadInt(data, pos);
                    if (n < 0 || n > data.Length - pos - 12) throw invalid;
                    uint crc = UInt32.MaxValue;
                    for (int i = pos + 4; i < pos + 8 + n; i++)
                        crc = CrcTable[(crc ^ data[i]) & 0xff] ^ (crc >> 8);
                    if (~crc != unchecked((uint)ReadInt(data, pos + 8 + n))) throw invalid;
                    string tag = Encoding.ASCII.GetString(data, pos + 4, 4);
                    if (tag == "acTL" || (tag == "IHDR" && pos != 8)) throw invalid;
                    if (tag == "IDAT") hasData = true;
                    if (tag == "IEND")
                    {
                        if (n != 0 || pos + 12 != data.Length) throw invalid;
                        end = true;
                    }
                    if (tag == "IHDR" || tag == "IDAT" || tag == "IEND" || tag == "PLTE" || tag == "tRNS")
                        clean.Write(data, pos, n + 12);
                    else if ((data[pos + 4] & 32) == 0) throw invalid;
                    pos += n + 12;
                }
                if (!end || !hasData) throw invalid;
                clean.Position = 0;
                using (Image source = Image.FromStream(clean, false, true))
                    return ((Bitmap)source).Clone(new Rectangle(0, 0, source.Width, source.Height), PixelFormat.Format32bppArgb);
            }
        }

        private static byte[] ReadEntry(ZipArchiveEntry entry, ref long total)
        {
            if (entry.Length <= 0 || entry.Length > MaxFile || (total += entry.Length) > MaxTotal)
                throw new InvalidDataException("主题图片不能为空，单张上限 6 MiB，解压后合计上限 32 MiB。");
            byte[] bytes = new byte[(int)entry.Length];
            using (Stream input = entry.Open())
            {
                int count, offset = 0;
                while (offset < bytes.Length &&
                    (count = input.Read(bytes, offset, bytes.Length - offset)) > 0)
                    offset += count;
                if (offset != bytes.Length || input.ReadByte() != -1)
                    throw new InvalidDataException("主题包内的实际文件大小与目录不符。");
            }
            return bytes;
        }

        public static Dictionary<string, Bitmap> Load(string zipPath)
        {
            var sprites = new Dictionary<string, Bitmap>(StringComparer.OrdinalIgnoreCase);
            try
            {
                using (var file = File.OpenRead(zipPath))
                {
                    if (file.Length > MaxTotal + 1024 * 1024)
                        throw new InvalidDataException("主题压缩包不能超过 33 MiB。");
                    using (var zip = new ZipArchive(file, ZipArchiveMode.Read))
                    {
                        long total = 0;
                        if (zip.Entries.Count > Names.Length)
                            throw new InvalidDataException("主题包最多可以放 " + Names.Length + " 张动作图片。");
                        foreach (var entry in zip.Entries)
                        {
                            string key = Match(entry.FullName);
                            if (sprites.ContainsKey(key))
                                throw new InvalidDataException("主题包中有重复的动作文件 " + key + ".png。");
                            sprites.Add(key, Decode(ReadEntry(entry, ref total)));
                        }
                    }
                }
                if (!sprites.ContainsKey("idle"))
                    throw new InvalidDataException("请在主题 ZIP 的根目录放入待机图片 idle.png。");
                return sprites;
            }
            catch (Exception ex)
            {
                foreach (var image in sprites.Values) image.Dispose();
                if (ex is InvalidDataException)
                    throw new InvalidDataException("无法导入主题。" + ex.Message, ex);
                throw new InvalidDataException("无法读取主题，请检查 ZIP 文件、图片格式及文件权限。", ex);
            }
        }

        public static void Export(string zipPath, Dictionary<string, Bitmap> sprites)
        {
            var frames = new Dictionary<string, Bitmap>();
            foreach (var pair in sprites)
            {
                string key = Match(pair.Key + ".png");
                if (frames.ContainsKey(key) || pair.Value == null)
                    throw new InvalidDataException("动作缺少图片或名称重复：" + key);
                CheckSize(pair.Value.Width, pair.Value.Height);
                frames.Add(key, pair.Value);
            }
            if (!frames.ContainsKey("idle")) throw new InvalidDataException("主题缺少待机图片 idle.png。");

            // Commit only a complete archive, even if an encoder fails halfway.
            string target = Path.GetFullPath(zipPath);
            string temp = Path.Combine(Path.GetDirectoryName(target), Path.GetRandomFileName());
            bool created = false;
            try
            {
                using (var output = new FileStream(temp, FileMode.CreateNew, FileAccess.Write))
                {
                    created = true;
                    using (var zip = new ZipArchive(output, ZipArchiveMode.Create))
                    {
                        long total = 0;
                        foreach (var pair in frames)
                        using (var bytes = new MemoryStream())
                        {
                            pair.Value.Save(bytes, ImageFormat.Png);
                            if (bytes.Length > MaxFile || (total += bytes.Length) > MaxTotal)
                                throw new InvalidDataException("主题图片过大，单张上限 6 MiB，合计上限 32 MiB。");
                            using (var entry = zip.CreateEntry(pair.Key + ".png").Open())
                                bytes.WriteTo(entry);
                        }
                    }
                }
                if (File.Exists(target)) File.Replace(temp, target, null);
                else File.Move(temp, target);
                created = false;
            }
            finally
            {
                if (created) File.Delete(temp);
            }
        }
    }
}
