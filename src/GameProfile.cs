using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace ShinkuPet
{
    internal sealed class GameProfile
    {
        public string Name, ProcessName;
        public string[] Keys;
        private const string Header = "ShinkuPet.Games\t1";
        private static readonly Dictionary<string,string> KeyNames = MakeKeyNames();

        public GameProfile(string name, string processName, string[] keys)
        {
            Name = name;
            ProcessName = processName;
            Keys = keys;
        }

        public static List<GameProfile> Defaults()
        {
            return new List<GameProfile> {
                new GameProfile("怪物猎人：世界", "MonsterHunterWorld", new[]{"W","A","S","D","Shift","Space","Ctrl","E","Q","R"}),
                new GameProfile("怪物猎人：崛起", "MonsterHunterRise", new[]{"W","A","S","D","Shift","Space","Ctrl","E","R","F"}),
                new GameProfile("CS2", "cs2", new[]{"W","A","S","D","Shift","Space","Ctrl","E","R","Q"}),
                new GameProfile("蔚蓝", "Celeste", new[]{"←","↑","↓","→","Z","X","C"}),
                new GameProfile("以撒的结合", "isaac-ng", new[]{"W","A","S","D","←","↑","↓","→","Space","Q"}),
                new GameProfile("深岩银河", "FSD-Win64-Shipping", new[]{"W","A","S","D","Shift","Space","E","R","F","V"}),
                new GameProfile("吉星派对（国服）", "AstralParty_CN", new[]{"Space","Enter","Tab","Esc"}),
                new GameProfile("吉星派对（国际服）", "AstralParty_INT", new[]{"Space","Enter","Tab","Esc"}),
                new GameProfile("杀戮尖塔 2", "SlayTheSpire2", new[]{"1","2","3","4","5","E","Space","Esc"}),
                new GameProfile("三角符文", "DELTARUNE", new[]{"←","↑","↓","→","Z","X","C","Esc"})
            };
        }

        public static string NormalizeProcess(string value)
        {
            if (String.IsNullOrWhiteSpace(value)) return null;
            string s = value.Trim();
            if (s.Length >= 2 && s[0] == '"' && s[s.Length-1] == '"')
                s = s.Substring(1, s.Length-2);
            int slash = Math.Max(s.LastIndexOf('\\'), s.LastIndexOf('/'));
            s = s.Substring(slash+1).Trim();
            if (s.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
                s = s.Substring(0,s.Length-4).TrimEnd();
            if (s.Length == 0 || s.Length > 251 || s.EndsWith(".", StringComparison.Ordinal)
                || s.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0) return null;
            return s;
        }

        private static Dictionary<string,string> MakeKeyNames()
        {
            var map = new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
            for (ushort vk=1; vk<255; vk++)
            {
                string label = InputMonitor.KeyName(vk, 0);
                if (label != null) map[label.Replace(" ","")] = label;
            }
            map["NumEnter"] = InputMonitor.KeyName(13, 2);
            map["Up"]="↑"; map["Down"]="↓"; map["Left"]="←"; map["Right"]="→";
            map["Control"]="Ctrl"; map["Escape"]="Esc"; map["Return"]="Enter";
            map["空格"]="Space"; map["回车"]="Enter"; map["Del"]="Delete";
            map["PageUp"]="PgUp"; map["PageDown"]="PgDn";
            return map;
        }

        public static string NormalizeKey(string value)
        {
            if (String.IsNullOrWhiteSpace(value)) return null;
            string key;
            string s = value.Trim().Replace(" ","");
            if (s.StartsWith("NumPad", StringComparison.OrdinalIgnoreCase)) s = "Num"+s.Substring(6);
            return KeyNames.TryGetValue(s, out key) ? key : null;
        }

        private static GameProfile Validate(GameProfile p)
        {
            if (p == null || String.IsNullOrWhiteSpace(p.Name) || p.Keys == null) return null;
            string name = p.Name.Trim(), process = NormalizeProcess(p.ProcessName);
            if (process == null || name.Length > 48) return null;
            foreach (char c in name) if (Char.IsControl(c)) return null;
            var keys = new List<string>();
            foreach (string raw in p.Keys)
            {
                string key = NormalizeKey(raw);
                if (key == null) return null;
                if (!keys.Contains(key)) keys.Add(key);
                if (keys.Count > 12) return null;
            }
            return keys.Count == 0 ? null : new GameProfile(name,process,keys.ToArray());
        }

        // Tab-separated fields preserve comma, semicolon and numeric keypad labels.
        // A header alone means the user deliberately removed every profile.
        public static List<GameProfile> Load(string path)
        {
            try
            {
                if (!File.Exists(path) || new FileInfo(path).Length > 256 * 1024) return Defaults();
                string[] lines = File.ReadAllLines(path, new UTF8Encoding(false, true));
                if (lines.Length == 0 || lines[0] != Header) return Defaults();
                var result = new List<GameProfile>();
                var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                for (int i=1; i<lines.Length && result.Count<64; i++)
                {
                    string[] columns = lines[i].Split('\t');
                    if (columns.Length < 3 || columns.Length > 14) continue;
                    var keys = new string[columns.Length-2];
                    Array.Copy(columns, 2, keys, 0, keys.Length);
                    var p = Validate(new GameProfile(columns[0], columns[1], keys));
                    if (p != null && seen.Add(p.ProcessName)) result.Add(p);
                }
                return result.Count == 0 && lines.Length > 1 ? Defaults() : result;
            }
            catch (IOException) { return Defaults(); }
            catch (UnauthorizedAccessException) { return Defaults(); }
            catch (DecoderFallbackException) { return Defaults(); }
        }

        public static void Save(string path, List<GameProfile> profiles)
        {
            if (profiles == null || profiles.Count > 64) throw new InvalidDataException("最多可配置 64 款游戏。");
            var lines = new List<string>{ Header };
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (GameProfile profile in profiles)
            {
                var p = Validate(profile);
                if (p == null) throw new InvalidDataException("请检查游戏名称、程序名和显示按键。");
                if (!seen.Add(p.ProcessName)) throw new InvalidDataException("同一程序只能设置一次。");
                lines.Add(p.Name + "\t" + p.ProcessName + "\t" + String.Join("\t",p.Keys));
            }
            string dir = Path.GetDirectoryName(Path.GetFullPath(path));
            Directory.CreateDirectory(dir);
            string temp = Path.Combine(dir, Path.GetRandomFileName());
            try
            {
                File.WriteAllLines(temp, lines, new UTF8Encoding(false, true));
                if (File.Exists(path)) File.Replace(temp, path, null);
                else File.Move(temp, path);
            }
            finally { if (File.Exists(temp)) File.Delete(temp); }
        }
    }
}
