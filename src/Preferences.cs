using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using Microsoft.Win32;

namespace ShinkuPet
{
    internal sealed class Preferences
    {
        public int X, Y, Size = 200, Outfit;
        public bool CasualGlasses = true, CasualBeret = true, SmartFade = true, EdgeSnap = true;
        public bool First = true, Placed, Locked, Through, Fixed, Paused, Keyboard, Labels, Pad = true;
        public bool AutoGame = true, MouseMotion = true, GameKeys, Cinema = true;
        // Round-trip the legacy field for users who go back to 1.5. It never changes hit testing.
        private bool legacyGameThrough = true;
        public bool Headset = true, GameMouseMotion = true;
        public Facing.Mode GameFacing = Facing.Mode.Auto;
        public bool ReverseDevices = true;
        public bool ShowGameKeys { get { return Keyboard && GameKeys; } }
        private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string Name = "ShinkuPet";
        public static readonly string Folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), Name);
        public static readonly string Custom = Path.Combine(Folder, "custom.zip");
        public static readonly string Config = Path.Combine(Folder, "settings.ini");
        public static readonly string Games = Path.Combine(Folder, "games.tsv");
        public static readonly int[] Sizes = {112,152,200,256,320,400,480};

        // Disjoint choices keep successive pauses longer in every combination.
        // The middle option is the default, including for older configuration files.
        internal static readonly int[] SingleIntervals = {500,650,750};
        internal static readonly int[] DoubleIntervals = {800,900,1000};
        internal static readonly int[] BurstIntervals = {1100,1200,1600};
        public bool ClickImmediate;
        public int ClickSingle = SingleIntervals[1], ClickDouble = DoubleIntervals[1], ClickBurst = BurstIntervals[1];

        private static int Interval(Dictionary<string,int> settings, string key, int[] choices)
        {
            int value;
            return settings.TryGetValue(key,out value) && Array.IndexOf(choices,value)>=0 ? value : choices[1];
        }

        public static Preferences Load(string path)
        {
            var p = new Preferences();
            if (!File.Exists(path)) return p;
            var kv = new Dictionary<string,int>();
            try
            {
                foreach(string line in File.ReadAllLines(path))
                {
                    string[] parts = line.Split('=');
                    int v;
                    if(parts.Length==2 && int.TryParse(parts[1],out v)) kv[parts[0]]=v;
                }
            }
            catch (IOException) { return p; }
            catch (UnauthorizedAccessException) { return p; }
            if (!kv.ContainsKey("Keyboard")) return p;
            p.First=false;
            p.Placed=kv.TryGetValue("X",out p.X) && kv.TryGetValue("Y",out p.Y);
            int n;
            if(kv.TryGetValue("Size",out n) && Array.IndexOf(Sizes,n)>=0) p.Size=n;
            if(kv.TryGetValue("Outfit",out n) && n>=0 && n<=4) p.Outfit=n;
            p.CasualGlasses=!kv.TryGetValue("CasualGlasses",out n) || n!=0;
            p.CasualBeret=!kv.TryGetValue("CasualBeret",out n) || n!=0;
            p.SmartFade=!kv.TryGetValue("SmartFade",out n) || n!=0;
            p.EdgeSnap=!kv.TryGetValue("EdgeSnap",out n) || n!=0;
            p.Paused=kv.TryGetValue("Paused",out n) && n==1;
            p.Locked=kv.TryGetValue("Locked",out n) && n==1;
            p.Through=kv.TryGetValue("Through",out n) && n==1;
            p.Fixed=kv.TryGetValue("Fixed",out n) && n==1;
            p.Keyboard=kv["Keyboard"]==1;
            p.Labels=p.Keyboard && kv.TryGetValue("Labels",out n) && n==1;
            // Import the old shared choice just once, then keep both settings separate.
            p.GameKeys=kv.TryGetValue("GameKeys",out n) ? n==1 : p.Labels;
            p.Pad=!kv.TryGetValue("Pad",out n) || n==1;
            p.AutoGame=!kv.TryGetValue("AutoGame",out n) || n==1;
            p.Cinema=!kv.TryGetValue("Cinema",out n) || n==1;
            p.legacyGameThrough=!kv.TryGetValue("GameThrough",out n) || n==1;
            p.MouseMotion=!kv.TryGetValue("MouseMotion",out n) || n==1;
            p.Headset=!kv.TryGetValue("Headset",out n) || n==1;
            p.GameMouseMotion=!kv.TryGetValue("GameMouseMotion",out n) || n==1;
            if(kv.TryGetValue("GameFacing",out n) && Enum.IsDefined(typeof(Facing.Mode),n))
                p.GameFacing=(Facing.Mode)n;
            p.ReverseDevices=!kv.TryGetValue("ReverseDevices",out n) || n!=0;
            p.ClickImmediate=kv.TryGetValue("ClickImmediate",out n) && n==1;
            p.ClickSingle=Interval(kv,"ClickSingle",SingleIntervals);
            p.ClickDouble=Interval(kv,"ClickDouble",DoubleIntervals);
            p.ClickBurst=Interval(kv,"ClickBurst",BurstIntervals);
            return p;
        }

        public void Save(string path)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var tmp=path+".new";
            var lines=new List<string>{
                "X="+X, "Y="+Y, "Size="+Size, "Outfit="+Outfit,
                "Locked="+(Locked?1:0), "Through="+(Through?1:0), "Fixed="+(Fixed?1:0),
                "Keyboard="+(Keyboard?1:0), "Labels="+(Labels?1:0), "Pad="+(Pad?1:0), "Paused="+(Paused?1:0),
                "AutoGame="+(AutoGame?1:0), "GameThrough="+(legacyGameThrough?1:0), "MouseMotion="+(MouseMotion?1:0),
                "GameKeys="+(GameKeys?1:0), "Headset="+(Headset?1:0), "GameMouseMotion="+(GameMouseMotion?1:0)
            };
            if(!CasualBeret) lines.Add("CasualBeret=0");
            if(!SmartFade) lines.Add("SmartFade=0");
            if(!EdgeSnap) lines.Add("EdgeSnap=0");
            if(!Cinema) lines.Add("Cinema=0");
            if(!CasualGlasses) lines.Add("CasualGlasses=0");
            if(GameFacing!=Facing.Mode.Auto) lines.Add("GameFacing="+(int)GameFacing);
            if(!ReverseDevices) lines.Add("ReverseDevices=0");
            if(ClickImmediate) lines.Add("ClickImmediate=1");
            if(ClickSingle!=SingleIntervals[1]) lines.Add("ClickSingle="+ClickSingle);
            if(ClickDouble!=DoubleIntervals[1]) lines.Add("ClickDouble="+ClickDouble);
            if(ClickBurst!=BurstIntervals[1]) lines.Add("ClickBurst="+ClickBurst);
            File.WriteAllLines(tmp,lines);
            if(File.Exists(path)) File.Replace(tmp,path,null);
            else File.Move(tmp,path);
        }

        // Motion keeps a reference to these settings. Restore into that same object.
        internal void Apply(Preferences source)
        {
            if(source==null) throw new ArgumentNullException("source");
            const System.Reflection.BindingFlags fields=System.Reflection.BindingFlags.Instance |
                System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic;
            foreach(var field in typeof(Preferences).GetFields(fields))
                field.SetValue(this,field.GetValue(source));
        }

        public static bool Startup
        {
            get
            {
                try
                {
                    using(var key=Registry.CurrentUser.OpenSubKey(RunKey))
                        return key!=null && key.GetValue(Name) is string;
                }
                catch (System.Security.SecurityException) { return false; }
            }
            set
            {
                using(var key=Registry.CurrentUser.CreateSubKey(RunKey))
                {
                    if(value) key.SetValue(Name,"\""+Application.ExecutablePath+"\"");
                    else key.DeleteValue(Name,false);
                }
            }
        }
    }
}
