using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Windows.Forms;

namespace ShinkuPet
{
    // Configuration only. Never walk the application folder or include a
    // theme, Outlook token, executable or cursor-studio data in the archive.
    internal sealed class DesktopBackup
    {
        private static readonly string[] Names={"settings.ini","games.tsv",DesktopPositions.FileName};
        public Preferences Settings;
        public List<GameProfile> Games;
        public DesktopPositions Positions;

        private void Stage(string folder)
        {
            Settings.Save(Path.Combine(folder,Names[0]));
            GameProfile.Save(Path.Combine(folder,Names[1]),Games);
            Positions.Save(Path.Combine(folder,Names[2]));
        }

        private static string Scratch()
        {
            return Directory.CreateDirectory(Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString("N"))).FullName;
        }

        public void Write(string path)
        {
            string folder=Scratch(),temp=Path.Combine(Path.GetDirectoryName(path),Path.GetRandomFileName());
            try
            {
                Stage(folder);
                using(var output=new FileStream(temp,FileMode.CreateNew,FileAccess.Write))
                using(var zip=new ZipArchive(output,ZipArchiveMode.Create))
                    foreach(string name in Names)
                        using(var stream=zip.CreateEntry(name).Open())
                        using(var input=File.OpenRead(Path.Combine(folder,name))) input.CopyTo(stream);
                if(File.Exists(path)) File.Replace(temp,path,null);
                else File.Move(temp,path);
            }
            finally
            {
                Directory.Delete(folder,true);
                if(File.Exists(temp)) File.Delete(temp);
            }
        }

        // Accept only complete exports. Re-serialize after parsing to reject
        // malformed values instead of letting legacy loaders substitute defaults.
        public static DesktopBackup Read(string path)
        {
            var bad=new InvalidDataException("请选用由真红桌宠导出的完整配置备份。");
            if(new FileInfo(path).Length>512*1024) throw bad;
            string folder=Scratch();
            try
            {
                var original=new Dictionary<string,byte[]>();
                using(var file=File.OpenRead(path))
                using(var zip=new ZipArchive(file,ZipArchiveMode.Read))
                {
                    if(zip.Entries.Count!=Names.Length) throw bad;
                    foreach(string name in Names)
                    {
                        var entry=zip.GetEntry(name);
                        if(entry==null || entry.Length<1 || entry.Length>(name=="games.tsv" ? 262144 : 65536)) throw bad;
                        byte[] bytes=new byte[(int)entry.Length];
                        using(var stream=entry.Open())
                        {
                            for(int offset=0;offset<bytes.Length;)
                            {
                                int n=stream.Read(bytes,offset,bytes.Length-offset);
                                if(n==0) throw bad;
                                offset+=n;
                            }
                            if(stream.ReadByte()!=-1) throw bad;
                        }
                        File.WriteAllBytes(Path.Combine(folder,name),bytes);
                        original[name]=bytes;
                    }
                }
                var backup=new DesktopBackup {
                    Settings=Preferences.Load(Path.Combine(folder,Names[0])),
                    Games=GameProfile.Load(Path.Combine(folder,Names[1])),
                    Positions=DesktopPositions.Load(Path.Combine(folder,Names[2]))
                };
                if(backup.Settings.First || !backup.Settings.Placed || backup.Positions.Count==0) throw bad;
                backup.Stage(folder);
                foreach(string name in Names)
                    if(!original[name].SequenceEqual(File.ReadAllBytes(Path.Combine(folder,name)))) throw bad;
                return backup;
            }
            finally { Directory.Delete(folder,true); }
        }

        // Stage all files before replacing any. Roll back earlier replacements
        // if another process has locked one of the destination files.
        internal void Restore(string folder)
        {
            Directory.CreateDirectory(folder);
            string temp=Directory.CreateDirectory(Path.Combine(folder,Path.GetRandomFileName())).FullName;
            bool clean=true;
            var changed=new Stack<string>();
            try
            {
                Stage(temp);
                foreach(string name in Names)
                {
                    string source=Path.Combine(temp,name),dest=Path.Combine(folder,name);
                    if(File.Exists(dest)) File.Replace(source,dest,source+".previous");
                    else File.Move(source,dest);
                    changed.Push(name);
                }
            }
            catch
            {
                clean=false;
                while(changed.Count>0)
                {
                    string name=changed.Pop(),old=Path.Combine(temp,name+".previous"),dest=Path.Combine(folder,name);
                    if(File.Exists(old)) File.Replace(old,dest,null);
                    else File.Delete(dest);
                }
                clean=true;
                throw;
            }
            finally { if(clean) Directory.Delete(temp,true); }
        }
    }

    internal sealed partial class Pet
    {
        private void AddDesktopOptions(ToolStripItemCollection desktop)
        {
            Item(desktop,"穿透时智能避让","eye",delegate { prefs.SmartFade=!prefs.SmartFade; Wake(); },prefs.SmartFade,true);
            Item(desktop,"轻吸附","pin",delegate { prefs.EdgeSnap=!prefs.EdgeSnap; },prefs.EdgeSnap,true);
            Item(desktop,"位置记忆…","monitor",delegate
            {
                RecordPosition(false);
                ShowPanel(delegate { MessageBox.Show("按显示器和分辨率记录水平、垂直位置\n\n"+
                    String.Join("\n",positions.Labels()),"位置记忆",MessageBoxButtons.OK,MessageBoxIcon.Information); });
            });
            var backups=Item(desktop,"配置备份与恢复","folder",null).DropDownItems;
            Item(backups,"导出配置…","folder-open",delegate { Save(); ShowPanel(ExportSettings); });
            Item(backups,"恢复配置…","folder",delegate { ShowPanel(RestoreSettings); });
            Item(desktop,"检查更新…","bell",delegate
            {
                ShowPanel(delegate { using(var form=new UpdateCheck(badge)) form.ShowDialog(); });
            });
        }

        private const string BackupFilter="真红桌宠配置 (*.zip)|*.zip";
        private void ExportSettings()
        {
            using(var chooser=new SaveFileDialog {
                Title="导出设置、游戏按键和屏幕位置",Filter=BackupFilter,
                FileName="ShinkuPet-Settings-"+DateTime.Now.ToString("yyyyMMdd-HHmmss")+".zip" })
            {
                if(chooser.ShowDialog()!=DialogResult.OK) return;
                var backup=new DesktopBackup { Settings=prefs, Games=profiles, Positions=positions };
                backup.Write(chooser.FileName);
            }
        }

        private void RestoreSettings()
        {
            using(var chooser=new OpenFileDialog { Title="恢复桌宠配置",Filter=BackupFilter })
            {
                if(chooser.ShowDialog()!=DialogResult.OK) return;
                var backup=DesktopBackup.Read(chooser.FileName);
                if(backup.Settings.Outfit==3 && !art.HasCustom)
                    throw new InvalidDataException("请先在衣橱导入对应的自定义主题，再恢复这份配置。");
                string summary=Wardrobe.Names[backup.Settings.Outfit]+"　"+backup.Settings.Size+" px\n"+
                    "游戏方案　"+backup.Games.Count+" 个\n屏幕位置　"+backup.Positions.Count+" 条\n\n"+
                    "要覆盖本机的设置、游戏按键和屏幕位置吗？\n邮箱、主题文件和系统启动项保持原样。";
                if(MessageBox.Show(summary,"确认恢复配置",MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.Yes) return;
                backup.Restore(Preferences.Folder);
                prefs.Apply(backup.Settings);
                positions=backup.Positions;
                profiles=backup.Games;
                manual=null;
                art.CasualGlasses=prefs.CasualGlasses;
                art.CasualBeret=prefs.CasualBeret;
                art.PrepareReactions(prefs.Outfit);
                Rebuild();
                RestoreDisplay();
                nextCinemaCheck=0;
                Wake();
            }
        }
    }
}
