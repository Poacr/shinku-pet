using System;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;

[assembly:AssemblyTitle("真红桌宠")]
[assembly:AssemblyProduct("Shinku Pet")]
[assembly:AssemblyCompany("Poacr")]
[assembly:AssemblyCopyright("© 2026 Poacr. All rights reserved.")]
[assembly:AssemblyVersion("1.8.3.0")]
[assembly:AssemblyFileVersion("1.8.3.0")]

namespace ShinkuPet
{
    internal static class Program
    {
        [STAThread]
        private static void Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            try
            {
                if (args.Length==1 && args[0]=="--smoke-test")
                {
                    using(var art=new Art())
                    using(var icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath))
                    using(var pet=new Pet(art,icon,new Preferences { First=false, Paused=true },true))
                        Application.Run(pet);
                    return;
                }
                bool first;
                // Retain the original instance name for compatibility with earlier installations.
                using (var instance=new EventWaitHandle(false, EventResetMode.AutoReset, @"Local\Poacr.ShinkuPet.Recall",out first))
                {
                    if (!first) return;
                    using (var art=new Art())
                    using (var icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath))
                    {
                        var settings=Preferences.Load(Preferences.Config);
                        if (settings.First)
                        {
                            using(var intro=new Welcome(art.Get(0,"idle"),icon))
                            {
                                intro.ShowDialog();
                                settings.Keyboard=intro.EnableKeyboard;
                                settings.GameKeys=settings.Labels=intro.ShowLabels;
                            }
                        }
                        if(File.Exists(Preferences.Custom))
                        {
                            try { art.SetCustom(ThemeFile.Load(Preferences.Custom)); }
                            catch(Exception ex) { MessageBox.Show("自定义主题无法读取，已保留原文件。\n"+ex.Message,"真红桌宠"); }
                        }
                        if(settings.Outfit==3 && !art.HasCustom) settings.Outfit=0;
                        using(var pet=new Pet(art,icon,settings,false,args.Length==1 && args[0]=="--start-hidden"))
                        {
                            if(args.Length==1 && args[0]=="--outlook")
                                pet.Shown+=delegate { pet.BeginInvoke(new Action(pet.ManageMail)); };
                            Application.Run(pet);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                if (args.Length==1 && args[0]=="--smoke-test") Environment.ExitCode=1;
                else MessageBox.Show("桌宠没有正常启动。\n"+ex.Message,"真红桌宠",MessageBoxButtons.OK,MessageBoxIcon.Error);
            }
        }
    }
}
