using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Interop;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Microsoft.Win32;
using Shinku;
using Forms = System.Windows.Forms;

namespace ShinkuPet
{
    internal static class CursorTests
    {
        static void Check(bool value, string message)
        {
            if (!value) throw new Exception("Cursor: " + message);
        }

        static void Press(Window window, Button button)
        {
            window.UpdateLayout();
            var p = button.TranslatePoint(new Point(button.ActualWidth / 2, button.ActualHeight / 2), window);
            var hit = window.InputHitTest(p) as DependencyObject;
            Check(button.IsEnabled && button.IsVisible && hit != null &&
                  (hit == button || button.IsAncestorOf(hit)), "blocked button " + button.Name);
            button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        }

        static void ExerciseGallery(Studio studio)
        {
            var window = studio.Window;
            Action<string> click = name => Press(window, studio.Get<Button>(name));
            click("Audio");
            click("Effects");
            Check(studio.Get<Image>("Sample1").Source != null, "missing diary thumbnail");
            click("RandomMode");
            click("NoMotion");
            Check(!studio.Get<Button>("Rehearse").IsEnabled, "preview enabled when off");
            click("Diary");
            Check(studio.Get<Button>("Rehearse").IsEnabled, "missing preview");
            studio.Get<Slider>("Volume1").Value = 32;
            click("MixerDone");
            var caption = studio.Get<TextBlock>("Caption");
            var row = studio.Get<FrameworkElement>("CaptionRow");
            Check(caption.Text == "初次见面" && row.IsVisible, "initial greeting");
            click("Text");
            Check(String.IsNullOrEmpty(caption.Text) && !row.IsVisible, "non-default caption");
            click("Gallery");

            // Pump actual input priority. A repeating Loaded callback on scaled
            // displays can otherwise starve clicks even with every button visible.
            var frame = new DispatcherFrame();
            bool responsive = false;
            var timeout = new DispatcherTimer(DispatcherPriority.Send) { Interval = TimeSpan.FromSeconds(5) };
            timeout.Tick += delegate { frame.Continue = false; };
            window.Dispatcher.BeginInvoke(DispatcherPriority.Input, new Action(delegate
            {
                responsive = true;
                frame.Continue = false;
            }));
            timeout.Start();
            try { Dispatcher.PushFrame(frame); }
            finally { timeout.Stop(); }
            Check(responsive, "gallery starved input");

            var tiles = studio.Get<UniformGrid>("Tiles");
            Check(tiles.Children.Count == Theme.Count + 1, "gallery count");
            Press(window, (Button)tiles.Children[5]);
            var roleLabel = studio.Get<TextBlock>("Role");
            var trial = studio.Get<Border>("BigZone");
            Check(roleLabel.Text == Theme.RoleName(5, false), "Chinese gallery role");
            click("Try");
            Check(trial.Cursor != null, "detail trial");
            click("Language");
            Check(studio.Get<TextBlock>("LanguageLabel").Text == "中文" &&
                  roleLabel.Text == Theme.RoleName(5, true) && trial.Cursor != null, "English detail during trial");
            click("Next");
            Check(roleLabel.Text == Theme.RoleName(6, true), "next gallery role");
            click("Prev");
            Check(roleLabel.Text == Theme.RoleName(5, true), "previous gallery role");
            click("All");
            Check(trial.Cursor == null && tiles.IsVisible, "trial cleanup");
            click("Back");
            Check(!row.IsVisible && String.IsNullOrEmpty(caption.Text), "English non-default caption");
            click("Normal");
            Check(caption.Text == "Nice to meet you" && row.IsVisible, "English greeting");
            click("Language");
            Check(caption.Text == "初次见面" && row.IsVisible, "Chinese greeting");
        }

        static void OpenAndClose(Forms.Form owner, CursorInstallation target)
        {
            var studio = new Studio(target);
            var window = studio.Window;
            var preview = studio.Get<Border>("TestZone");
            var mascot = studio.Get<Image>("FeatherPet");
            var demo = studio.Get<Image>("Demo");
            var icon = studio.Get<Slider>("IconSize");
            var face = studio.Get<Slider>("FaceSize");
            Check(icon.Maximum == 25 && face.Maximum == 25, "size controls");
            Check(icon.Value == target.SavedLevel && face.Value == target.SavedFaceLevel, "saved sizes");
            Check(studio.Get<Image>("Portrait").Source != null, "portrait");
            Check(mascot != null && mascot.Source != null, "missing feather mascot in embedded studio");
            int scale = Theme.RequiredBase(target.SavedLevel, target.SavedFaceLevel, target.SavedStickers);
            int expected = Theme.PhysicalSide(Theme.NominalSide, target.Preview(scale).Target);

            window.ShowInTaskbar = false;
            window.ShowActivated = false;
            window.Opacity = 0;
            window.WindowStartupLocation = WindowStartupLocation.Manual;
            window.Left = Forms.SystemInformation.VirtualScreen.Left - window.Width - 1024;
            bool owned = false, ready = false;
            Exception failure = null;
            window.Dispatcher.BeginInvoke(DispatcherPriority.ContextIdle, new Action(delegate
            {
                owned = window.IsLoaded && new WindowInteropHelper(window).Owner == owner.Handle;
                var frame = demo.Source as BitmapSource;
                ready = mascot.ActualWidth > 0 && mascot.ActualHeight > 0 && preview.Cursor != null &&
                    frame != null && frame.PixelWidth == expected && frame.PixelHeight == expected;
                // Only switch languages on the second visit, after testing that
                // opening the unconfigured studio does not create any files.
                try { if (target.HasBackup) ExerciseGallery(studio); }
                catch (Exception e) { failure = e; }
                finally { window.Close(); }
            }));
            CursorTool.ShowDialog(owner, studio);
            if (failure != null) throw new Exception("Embedded gallery test failed", failure);
            Check(owned && owner.Enabled && !window.Dispatcher.HasShutdownStarted, "WinForms owner and reusable STA");
            Check(ready, "embedded mascot, trial cursor and native preview size");
            Check(preview.Cursor == null, "trial cursor released");
        }

        internal static void Run()
        {
            var assembly = typeof(Studio).Assembly;
            var resources = assembly.GetManifestResourceNames();
            Check(resources.Contains(assembly.GetName().Name + ".g.resources"), "missing compiled WPF resources");
            Check(!resources.Any(name => name.EndsWith(".xaml", StringComparison.OrdinalIgnoreCase) ||
                                         name.EndsWith(".cs", StringComparison.OrdinalIgnoreCase)), "loose source resource");
            // Only use a disposable HKCU test key and local callbacks. Never
            // install a cursor in the user's session during the build.
            string id = "ShinkuPet-Cursors-" + Guid.NewGuid().ToString("N");
            string folder = Path.Combine(Path.GetTempPath(), id);
            string original = Path.Combine(folder, "original.v1");
            string path = @"Software\" + id;
            int refreshes = 0;
            var standalone = new CursorInstallation(folder, path, delegate { refreshes++; });
            var embedded = new CursorInstallation(folder, path, delegate { refreshes++; });
            try
            {
                using (var key = Registry.CurrentUser.CreateSubKey(path))
                    key.SetValue("Arrow", "prior.cur");
                using (var owner = new Forms.Form())
                {
                    OpenAndClose(owner, embedded);
                    Check(!Directory.Exists(folder) && refreshes == 0, "preview made changes");

                    var pack = new Theme(11, 17, true).PackForBase(32);
                    Check(pack.Length == 17, "all system roles");
                    standalone.Apply(11, 17, true, pack);
                    byte[] backup = File.ReadAllBytes(original);
                    Check(embedded.SavedLevel == 11 && embedded.SavedFaceLevel == 17, "shared sizes");
                    using (var key = Registry.CurrentUser.OpenSubKey(path))
                        foreach (string role in Theme.Keys)
                            Check(File.Exists((string)key.GetValue(role)), "missing animation for " + role);
                    OpenAndClose(owner, embedded);
                    var effects = standalone.LoadEffects();
                    Check(effects.Mode == Playback.Fixed && effects.Style == 1 && effects.Muted &&
                        effects.Volume.SequenceEqual(new [] {55,32,65}), "shared effects and independent volume");
                    Check(refreshes == 1, "reopen changed installation");
                    embedded.Apply(8, 8, false, new Theme(8, 8, false).PackForBase(32));
                    Check(backup.SequenceEqual(File.ReadAllBytes(original)), "first backup overwritten");
                    Check(!standalone.SavedStickers && standalone.SavedLevel == 8, "shared preferences");
                    embedded.Restore();
                    using (var key = Registry.CurrentUser.OpenSubKey(path))
                        Check(key.ValueCount == 1 && (string)key.GetValue("Arrow") == "prior.cur", "restore");
                    Check(refreshes == 3 && !standalone.HasBackup, "shared restore state");
                }
            }
            finally
            {
                Registry.CurrentUser.DeleteSubKey(path, false);
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }
        }
    }
}
