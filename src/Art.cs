using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Reflection;
using System.Threading.Tasks;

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
        // Cache both casual variants independently. A pending HD load owns
        // a copy of the selected head and must not overwrite the other one.
        internal bool CasualGlasses=true;
        private const int Bare=5;
        private int Slot(int id) {return id==2 && !CasualGlasses ? Bare : id;}
        private readonly Bitmap[] desktopHD=new Bitmap[Bare+1];
        private readonly Task<Bitmap[]>[] mouseHD=new Task<Bitmap[]>[Bare+1];
        private readonly Dictionary<string,Bitmap> plain=new Dictionary<string,Bitmap>();
        private readonly HashSet<Bitmap> matched=new HashSet<Bitmap>();

        // A pose can be used as a donor while constructing other outfits.
        // Apply its own colours only once, after assembly and before caching.
        private Bitmap Match(Bitmap image,int id,string pose)
        {
            if(id!=3 && matched.Add(image))
            {
                if(ReactionColumn(pose)<0) PosePalette.Match(image,id,pose);
                else Compose(image,id,pose,Idle(id));
            }
            return image;
        }

        private Bitmap Idle(int id)
        {
            if(Slot(id)==Bare) return Get(id,"idle");
            return (id==Christmas?winter:sheets[id])["idle"];
        }

        internal const int ReactionSize=480;
        private static readonly string[] Reactions={"left","right","point","cheer"};

        internal static int ReactionColumn(string pose)
        {
            return Array.IndexOf(Reactions,pose);
        }

        private static void Compose(Bitmap image,int id,string pose,Bitmap idle)
        {
            PosePalette.Match(image,id,pose);
            ClickLayers.Align(image,idle,id,ReactionColumn(pose));
        }

        // Start loading only the selected outfit. The worker owns its copy
        // of the idle drawing and never accesses a live GDI+ surface.
        internal void PrepareReactions(int id)
        {
            int slot=Slot(id);
            if(id==3 || mouseHD[slot]!=null) return;
            var idle=(Bitmap)Idle(id).Clone();
            mouseHD[slot]=Task.Factory.StartNew(delegate {
                var cells=new Bitmap[4];
                string name=id==0?"daily":id==1?"dress":id==2?"casual":"christmas";
                try
                {
                    using(idle)
                    using(var stream=typeof(Art).Assembly.GetManifestResourceStream("mouse-"+name+".png"))
                    using(var atlas=new Bitmap(stream))
                    {
                        if(atlas.Width!=2*ReactionSize || atlas.Height!=2*ReactionSize)
                            throw new InvalidDataException("Mouse artwork: "+name);
                        for(int k=0;k<cells.Length;k++)
                        {
                            var rect=new Rectangle(k%2*ReactionSize,k/2*ReactionSize,ReactionSize,ReactionSize);
                            cells[k]=atlas.Clone(rect,PixelFormat.Format32bppArgb);
                            Compose(cells[k],id,Reactions[k],idle);
                        }
                    }
                    return cells;
                }
                catch
                {
                    foreach(var b in cells) if(b!=null) b.Dispose();
                    throw;
                }
            },System.Threading.CancellationToken.None,TaskCreationOptions.None,TaskScheduler.Default);
        }

        internal Bitmap DesktopReaction(int id,string pose)
        {
            int col=ReactionColumn(pose);
            if(id==3 || col<0) return null;
            PrepareReactions(id);
            return mouseHD[Slot(id)].Result[col];
        }

        // Keep theme exports and eye tracking in the original 320px space.
        // Load a larger typing cel only when this outfit first receives input.
        internal Bitmap DesktopBody(int id)
        {
            if(id==3) return Get(id,"type");
            int slot=Slot(id);
            if(desktopHD[slot]==null)
            {
                string name=id==0?"daily":id==1?"dress":id==2?"casual":"christmas";
                using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("desktop-"+name+".png"))
                using(var raw=new Bitmap(stream))
                    desktopHD[slot]=slot==Bare ? CasualFrames.Unframed(raw,"type") : id==2 ? CasualFrames.Complete(raw,"type") : new Bitmap(raw);
                if(id==0) SailorFit.Apply(desktopHD[slot],"type");
                if(id==1) SummerFit.Apply(desktopHD[slot],"type");
            }
            return Match(desktopHD[slot],id,"type");
        }

        private readonly Dictionary<string,Bitmap> behindGlass=new Dictionary<string,Bitmap>();
        internal Bitmap EyeSource(int id,string pose)
        {
            if(id!=3 && ReactionColumn(pose)>=0) pose="idle";
            if(id==2 && pose=="read") return Match(plain[pose],id,pose);
            Bitmap source;
            return id==2 && CasualGlasses && behindGlass.TryGetValue(pose,out source) ? source : Get(id,pose);
        }

        private readonly Dictionary<string,Bitmap> winter;
        // The glasses adjustment uses the old sleeve, not the new pointing hand.
        internal readonly Bitmap AdjustmentBase;

        internal Art()
        {
            sheets[0] = Read("daily", Names);
            sheets[1] = Read("dress", Names);
            sheets[2] = Read("casual", Names);
            // Pointing poses come from the reaction sheet, including the sample theme.
            extras = Read("special", new [] {"tea","sleep","read","pout","love","study","wave","mail","cat",null,null,"punch"});
            // The unused middle cell used to contain a second cup pose.
            foreach(var pair in Read("rest",new[]{"think",null,"pencil"}))
                extras.Add(pair.Key,pair.Value);
            typing = Read("typing",new[]{"daily","dress","casual"});
            foreach(string pose in Names) CompleteFrames(sheets[2],pose,pose);
            CompleteFrames(typing,"casual","game");
            sheets[Christmas] = Read("christmas",Names);
            foreach(int id in new[]{1,2,Christmas})
            {
                var uniform=sheets[id]["blink"];
                sheets[id]["love"]=HeartGift.Create(extras["love"],uniform,id);
                sheets[id]["mail"]=OutfitMoves.Letter(extras["mail"],uniform,id);
                foreach(string pose in new[]{"tea","read","sleep"})
                    sheets[id][pose]=Rest(extras[pose],uniform,id,pose);
            }
            // These five poses already have a clean face. Keep the complete
            // beret layer and paint the optical layer only on the framed copy.
            foreach(string key in new[]{"love","mail","tea","read","sleep"})
            {
                var image=sheets[2][key];
                plain[key]=(Bitmap)image.Clone();
                using(var g=Graphics.FromImage(image))
                {
                    g.TranslateTransform(CasualFrames.Padding/2,CasualFrames.Padding);
                    CasualFrames.Glass(g,key);
                }
            }
            sheets[1]["flower"]=OutfitMoves.Flower(extras["tea"],sheets[1]["blink"]);
            AdjustmentBase=sheets[2]["left"];
            sheets[2]["adjust"]=OutfitMoves.Adjust(sheets[2]["idle"],AdjustmentBase);
            // Finish the clothing after all poses that borrow a hand or prop
            // have been assembled. The reaction sheet is already dressed.
            foreach(var pair in sheets[0]) SailorFit.Apply(pair.Value,pair.Key);
            foreach(var pair in extras) SailorFit.Apply(pair.Value,pair.Key);
            foreach(var pair in sheets[1]) SummerFit.Apply(pair.Value,pair.Key);
            LoadReactions();
            sheets[Christmas]["cocoa"]=OutfitMoves.Cocoa(sheets[Christmas]["tea"]);
            // Keep unadorned poses for the moving cap and the game headset.
            // Composed stills are cached on demand, including theme exports.
            winter=sheets[Christmas];
            sheets[Christmas]=new Dictionary<string,Bitmap>();
        }

        // All four outfits have complete shoulders, sleeves and hands.
        // Reuse idle heads at both resolutions before adding hats and live gaze.
        private void LoadReactions()
        {
            string[] poses=Reactions;
            int[] ids={0,1,2,Christmas};
            using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("reactions.png"))
            using(var atlas=new Bitmap(stream))
            {
                if(atlas.Width!=1280 || atlas.Height!=1280) throw new InvalidDataException("reactions.png");
                for(int row=0;row<ids.Length;row++)
                for(int col=0;col<poses.Length;col++)
                {
                    var sheet=sheets[ids[row]];
                    string key=poses[col];
                    Bitmap old;
                    if(sheet.TryGetValue(key,out old) && old!=AdjustmentBase) old.Dispose();
                    sheet[key]=atlas.Clone(new Rectangle(col*320,row*320,320,320),PixelFormat.Format32bppArgb);
                    if(ids[row]==2) plain[key]=(Bitmap)sheet[key].Clone();
                }
            }
        }

        private Bitmap Rest(Bitmap original,Bitmap uniform,int id,string pose)
        {
            int pad=id==2?CasualFrames.Padding:0;
            var image=new Bitmap(320+pad,320+pad,PixelFormat.Format32bppArgb);
            using(var g=Graphics.FromImage(image))
            {
                g.TranslateTransform(pad/2,pad);
                g.DrawImage(original,0,0,320,320);
                if(pose=="tea") TeaOutfit.Draw(g,original,uniform,id);
                else if(pose=="read") ReadOutfit.Draw(g,original,uniform,id);
                else SleepOutfit.Draw(g,original,uniform,id);
                if(id==2) CasualFrames.Beret(g,uniform,pose);
            }
            return image;
        }

        private void CompleteFrames(Dictionary<string,Bitmap> sprites,string key,string pose)
        {
            Bitmap old=sprites[key];
            sprites[key]=CasualFrames.Complete(old,pose);
            if(pose=="left" || pose=="right") old.Dispose();
            else behindGlass[pose]=old;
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
        public void DrawWinter(Bitmap frame,string pose,float flex)
        {
            SantaHat.Dress(frame,Match(winter[pose],Christmas,pose),pose,flex);
        }
        public Bitmap TypingBody(int id)
        {
            if(id==Christmas) return winter["type"];
            if(Slot(id)==Bare) return BarePose("game");
            return typing[id==1 ? "dress":id==2 ? "casual":"daily"];
        }
        public void SetCustom(Dictionary<string, Bitmap> custom)
        {
            Free(sheets[3]);
            sheets[3] = custom;
        }

        private Bitmap BarePose(string pose)
        {
            Bitmap image;
            if(!plain.TryGetValue(pose,out image))
            {
                Bitmap original;
                if(!behindGlass.TryGetValue(pose,out original))
                    return BarePose(pose=="adjust" ? "idle" : "peek");
                plain[pose]=image=CasualFrames.Unframed(original,pose);
            }
            return Match(image,2,pose);
        }

        public Bitmap Get(int id, string pose)
        {
            if(Slot(id)==Bare) return BarePose(pose);
            var outfit = sheets[id] ?? sheets[0];
            Bitmap bitmap;
            if(id==Christmas)
            {
                if(!winter.ContainsKey(pose)) pose="peek";
                if(!outfit.TryGetValue(pose,out bitmap))
                    outfit[pose]=bitmap=SantaHat.Still(Match(winter[pose],id,pose),pose);
                return bitmap;
            }
            if (outfit.TryGetValue(pose, out bitmap)) return Match(bitmap,id,pose);
            if (id == 3)
            {
                string fallback = "idle";
                if (pose == "focus" || pose == "jump" || pose == "wink" || pose == "surprise") fallback = "pad";
                if (pose == "sleep" || pose == "peek") fallback = "blink";
                return outfit.TryGetValue(fallback, out bitmap) ? bitmap : outfit["idle"];
            }
            if (id != 0) return outfit["peek"];
            return extras.TryGetValue(pose, out bitmap) ? Match(bitmap,id,pose) : outfit["idle"];
        }

        public Dictionary<string, Bitmap> Export(int id)
        {
            if (id == 3) return sheets[id];
            var map = new Dictionary<string, Bitmap>();
            foreach(string key in Names) map.Add(key,Get(id,key));
            map["sleep"] = Get(id, "sleep");
            map["love"] = Get(id, "love");
            return map;
        }

        public Dictionary<string, Bitmap> Example()
        {
            var map = Export(0);
            map["idle"] = Get(0,"read");
            map["peek"] = Get(0,"mail");
            map["left"] = Get(0,"point");
            map["right"] = Get(0,"wave");
            map["wheel"] = Get(0,"cat");
            return map;
        }

        private static void Free(Dictionary<string,Bitmap> map)
        {
            if (map != null) foreach (Bitmap b in map.Values) b.Dispose();
        }
        public void Dispose()
        {
            foreach (var sheet in sheets) Free(sheet);
            Free(winter);
            AdjustmentBase.Dispose();
            Free(behindGlass);
            Free(plain);
            Free(extras);
            Free(typing);
            foreach(var bmp in desktopHD) if(bmp!=null)bmp.Dispose();
            foreach(var task in mouseHD)
            {
                if(task==null) continue;
                try { foreach(var bmp in task.Result) bmp.Dispose(); }
                catch(AggregateException) { /* The worker disposed unfinished cells. */ }
            }
            matched.Clear();
        }
    }
}
