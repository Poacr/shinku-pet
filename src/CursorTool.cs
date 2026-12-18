using System.Windows.Forms;
using WindowInteropHelper = System.Windows.Interop.WindowInteropHelper;
using Shinku;

namespace ShinkuPet
{
    internal static class CursorTool
    {
        internal static void Show(IWin32Window owner)
        {
            // Read the shared installation afresh, including any changes made
            // in the standalone studio since the last visit.
            ShowDialog(owner, new Studio(Installer.Current));
        }

        internal static void ShowDialog(IWin32Window owner, Studio studio)
        {
            // ShowDialog pumps the pet's STA. Creating a WPF Application here
            // would shut down its dispatcher on closing the first window.
            var window = studio.Window;
            try
            {
                new WindowInteropHelper(window).Owner = owner.Handle;
                window.ShowDialog();
            }
            finally
            {
                // Also release preview cursors and timers on early dismissal.
                window.Close();
            }
        }
    }
}
