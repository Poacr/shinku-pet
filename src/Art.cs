using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Reflection;

namespace ShinkuPet
{
    internal sealed class Art : IDisposable
    {
        internal static readonly string[] Names = { "idle","blink","peek","type","left","right","wheel","pad","jump","wink","focus","surprise" };
        // Keep slot 3 for installed custom themes, including older saved settings.
        internal const int Christmas=4;
        private readonly Dictionary<string, Bitmap>[] sheets = new Dictionary<string, Bitmap>[5];
        private readonly Dictionary<string, Bitmap> extras;
        private readonly Dictionary<string, Bitmap> typing;
        internal Art()
        {
            sheets[0] = Read("daily", Names);
            sheets[1] = Read("dress", Names);
            sheets[2] = Read("casual", Names);
            extras = Read("special", new [] {"tea","sleep","read","pout","love","study","wave","mail","cat","point","cheer","punch"});
            // The unused middle cell used to contain a second cup pose.
            foreach(var pair in Read("rest",new[]{"think",null,"pencil"}))
                extras.Add(pair.Key,pair.Value);
            typing = Read("typing",new[]{"daily","dress","casual"});
            sheets[Christmas] = Read("christmas",Names);
            foreach(int id in new[]{1,2,Christmas})
                sheets[id]["love"]=HeartGift.Create(extras["love"],sheets[id]["blink"],id);
            typing["santaHat"]=SantaHat.Create();
            foreach(string pose in new List<string>(sheets[Christmas].Keys))
            {
                var body=sheets[Christmas][pose];
                sheets[Christmas][pose]=SantaHat.Dress(body,typing["santaHat"]);
                // The game table obscures the original keyboard. Its moving
                // arms and headset need the character without the hat on top.
                if(pose=="type") typing["christmas"]=body;
                else body.Dispose();
            }
        }

        private static Dictionary<string, Bitmap> Read(string file, string[] names)
        {
            var result = new Dictionary<string, Bitmap>();
            using (Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(file + ".png"))
            using (Bitmap atlas = new Bitmap(stream))
            {
                int size = atlas.Width / 3;
                for (int i = 0; i < names.Length; i++)
                {
                    if(names[i]==null) continue;
                    result.Add(names[i], atlas.Clone(new Rectangle(i%3*size, i/3*size, size, size),atlas.PixelFormat));
                }
            }
            return result;
        }

        public bool HasCustom { get { return sheets[3] != null; } }
        public Bitmap ChristmasHat { get { return typing["santaHat"]; } }
        public Bitmap TypingBody(int id)
        {
            return typing[id==1 ? "dress":id==2 ? "casual":id==Christmas ? "christmas":"daily"];
        }
        public void SetCustom(Dictionary<string, Bitmap> custom)
        {
            Free(sheets[3]);
            sheets[3] = custom;
        }

        public Bitmap Get(int id, string pose)
        {
            var outfit = sheets[id] ?? sheets[0];
            Bitmap bitmap;
            if (outfit.TryGetValue(pose, out bitmap)) return bitmap;
            if (id == 3)
            {
                string fallback = "idle";
                if (pose == "focus" || pose == "jump" || pose == "wink" || pose == "surprise") fallback = "pad";
                if (pose == "sleep" || pose == "peek") fallback = "blink";
                return outfit.TryGetValue(fallback, out bitmap) ? bitmap : outfit["idle"];
            }
            if (id != 0) return outfit[pose == "sleep" ? "blink" : "peek"];
            return extras.TryGetValue(pose, out bitmap) ? bitmap : outfit["idle"];
        }

        public Dictionary<string, Bitmap> Export(int id)
        {
            if (id == 3) return sheets[id];
            var map = new Dictionary<string, Bitmap>(sheets[id]);
            map["sleep"] = Get(id, "sleep");
            map["love"] = Get(id, "love");
            return map;
        }

        public Dictionary<string, Bitmap> Example()
        {
            var map = Export(0);
            map["idle"] = extras["read"];
            map["peek"] = extras["mail"];
            map["left"] = extras["point"];
            map["right"] = extras["wave"];
            map["wheel"] = extras["cat"];
            return map;
        }

        private static void Free(Dictionary<string,Bitmap> map)
        {
            if (map != null) foreach (Bitmap b in map.Values) b.Dispose();
        }
        public void Dispose()
        {
            foreach (var sheet in sheets) Free(sheet);
            Free(extras);
            Free(typing);
        }
    }
}
