using System;
using System.Collections.Generic;
using System.IO;

namespace ShinkuPet
{
    internal static class GameProfileTests
    {
        private static void Check(bool condition, string message)
        {
            if (!condition) throw new Exception("Game profiles: " + message);
        }

        private static void Reject(string path, List<GameProfile> profiles)
        {
            string before = File.ReadAllText(path);
            try { GameProfile.Save(path, profiles); }
            catch (InvalidDataException)
            {
                Check(before == File.ReadAllText(path), "invalid input must not replace settings");
                return;
            }
            throw new Exception("Expected invalid game profile to be rejected");
        }

        public static void Run()
        {
            Check(GameProfile.NormalizeProcess("\"C:\\Games\\A.B 2.ExE\"")=="A.B 2", "executable name");
            Check(GameProfile.NormalizeProcess("Bad*") == null && GameProfile.NormalizeProcess(".exe")==null, "bad process");
            Check(GameProfile.NormalizeKey("left")=="←" && GameProfile.NormalizeKey("numPad0")=="Num 0", "aliases");
            Check(GameProfile.NormalizeKey("Shift")=="Shift" && GameProfile.NormalizeKey("Ctrl")=="Ctrl", "modifiers");
            Check(GameProfile.NormalizeKey("??")==null, "bad key");
            for(ushort vk=1; vk<255; vk++)
            {
                string key = InputMonitor.KeyName(vk,0);
                if(key!=null) Check(GameProfile.NormalizeKey(key)==key, "key round trip "+key);
            }

            string path = Path.Combine(Path.GetTempPath(),Guid.NewGuid()+".tsv");
            try
            {
                var defaults = GameProfile.Load(path);
                Check(defaults.Count >= 10, "missing presets");
                GameProfile.Save(path,defaults);
                var restored = GameProfile.Load(path);
                Check(restored.Count==defaults.Count && restored[0].Keys[0]=="W", "preset round trip");
                var profiles = new List<GameProfile> {
                    new GameProfile("游戏 1", @"C:\Games\Game.EXE", new[]{"w","W","Num Enter",";","\\",",","F1","space"})
                };
                GameProfile.Save(path,profiles);
                restored = GameProfile.Load(path);
                Check(restored.Count==1 && restored[0].Name=="游戏 1" && restored[0].ProcessName=="Game", "custom");
                Check(!File.ReadAllText(path).Contains(@"C:\Games"), "no full paths on disk");
                Check(String.Join("|",restored[0].Keys)=="W|Num Enter|;|\\|,|F1|Space","key order");
                profiles.Add(new GameProfile("重复","game",new[]{"Ctrl"}));
                Reject(path,profiles);
                profiles[1] = new GameProfile("溢出","B","A B C D E F G H I J K L M".Split(' '));
                Reject(path,profiles);
                profiles[1].Keys = new string[0];
                Reject(path,profiles);
                File.AppendAllText(path,"bad row\n重复\tgAmE.exe\tSpace\n未知\tother\tInvalidKey\n");
                Check(GameProfile.Load(path).Count == 1,"recover intact profiles");
                GameProfile.Save(path,new List<GameProfile>());
                Check(GameProfile.Load(path).Count==0,"explicit empty list");
                File.WriteAllText(path,"broken");
                Check(GameProfile.Load(path).Count==defaults.Count,"bad file recovery");
            }
            finally { if (File.Exists(path)) File.Delete(path); }
        }
    }
}
