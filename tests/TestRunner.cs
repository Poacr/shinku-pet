using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace ShinkuPet
{
    internal static class TestRunner
    {
        [STAThread]
        private static void Main()
        {
            try { Run(); }
            catch (Exception e)
            {
                for (Exception at=e; at!=null; at=at.InnerException)
                    Console.Error.WriteLine(at.GetType().Name+" "+at.Message+"\n"+at.StackTrace);
                Environment.ExitCode=1;
            }
        }

        private static void Run()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            InputTests.Run();
            DesktopTests.Run();
            LifeScenesTests.Run();
            ReviewTests.Run();
            WardrobeTests.Run();
            GameProfileTests.Run();
            FacingTests.Run();
            FocusTests.Run();
            HdTests.Run();
            GameModeTests.Run();
            HeadsetTests.Run();
            MouseTravelTests.Run();
            GazeTests.Run();
            ReactionGazeTests.Run();
            CinemaTests.Run();
            GameFaceTests.Run();
            SideCheck.Run();
#if SHINKU_CURSOR
            CursorTests.Run();
#endif
            ThemeTests.Run();
            MotionTests.Run();
            ClickTests.Run();
            QuietTests.Run();
            OutfitMoveTests.Run();
            InboxDeltaTests.Run();
            OutlookTests.Run();
            ChristmasTests.Run();
            var cfg=new Preferences { X=-278, Y=57, Size=256, Outfit=2, Keyboard=true, Labels=false, Locked=true, Paused=true };
            string path=Path.Combine(Path.GetTempPath(),Guid.NewGuid()+".ini");
            try
            {
                cfg.Save(path);
                cfg.Save(path);
                var restored=Preferences.Load(path);
                if(restored.First || restored.X!=-278 || !restored.Placed || restored.Labels || !restored.Locked ||
                   !restored.Keyboard || !restored.Paused || restored.Size!=256 || restored.Outfit!=2) throw new Exception("settings");
            }
            finally {if(File.Exists(path))File.Delete(path);}
            using(var art=new Art())
            {
                PaletteTests.Run(art);
                OutfitContinuityTests.Run(art);
                CasualGlassesTests.Run(art);
                using(var icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath))
                using(var pet=new Pet(art,icon,new Preferences { First=false, Paused=true },true))
                    pet.CheckWindow();
                ThemeFile.Export("dist/ReadingTime.zip",art.Example());
                art.SetCustom(ThemeFile.Load("dist/ReadingTime.zip"));
                foreach(int size in Preferences.Sizes)
                {
                    var m=new Motion();
                    using(var r=new Renderer(art,m,size))
                    {
                        for(int outfit=0;outfit<=Art.Christmas;outfit++)
                        {
                            m.Clear(0);
                            foreach(string pose in Art.Names.Concat(new[]{"love"}))
                            {
                                m.Play(pose,10,500);
                                r.Draw(outfit,260);
                                int w=r.Frame.Width,h=r.Frame.Height;
                                if(r.Frame.GetPixel(w/2,h/2).A<128 || r.Frame.GetPixel(0,0).A>0)
                                    throw new Exception("Bad frame: "+pose);
                            }
                            m.Key("A",550,true);
                            m.Key("A",600,true);
                            m.Pad("左摇杆↑",670);
                            m.Pad("X",680);
                            r.DrawLabels(760);
                            r.Draw(outfit,760);
                            if(size==200 && outfit==0)
                            {
                                r.Labels.Save("build/bubbles.png",ImageFormat.Png);
                                r.Frame.Save("build/pet.png",ImageFormat.Png);
                            }
                        }
                    }
                }
            }
#if SHINKU_CURSOR
            Console.WriteLine("Embedded pointer studio, 17 roles and shared backup tests passed.");
#endif
            Console.WriteLine("Pet menu, input, games, controller, themes, gaze, Christmas, Outlook (offline), settings and rendering tests passed.");
        }
    }
}
