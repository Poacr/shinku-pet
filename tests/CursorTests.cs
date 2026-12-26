using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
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
            window.Dispatcher.BeginInvoke(DispatcherPriority.ContextIdle, new Action(delegate
            {
                owned = window.IsLoaded && new WindowInteropHelper(window).Owner == owner.Handle;
                var frame = demo.Source as BitmapSource;
                ready = mascot.ActualWidth > 0 && mascot.ActualHeight > 0 && preview.Cursor != null &&
                    frame != null && frame.PixelWidth == expected && frame.PixelHeight == expected;
                window.Close();
            }));
            CursorTool.ShowDialog(owner, studio);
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
