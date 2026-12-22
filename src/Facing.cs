using System.Drawing;

namespace ShinkuPet
{
    // Coordinates are in the same virtual-desktop space as Screen.Bounds.
    // Decide from the centre of the rendered pet, excluding window chrome.
    internal sealed class Facing
    {
        // Numeric values are persisted in settings.ini.
        internal enum Mode { Auto=0, Left=1, Right=2 }
        internal Mode Choice { get; set; }
        internal bool Right { get; private set; }

        internal bool Update(Point centre,Rectangle monitor)
        {
            bool old=Right;
            long side=2L*(centre.X-(long)monitor.Left)-monitor.Width;
            if(Choice!=Mode.Auto) Right=Choice==Mode.Right;
            else if(side!=0) Right=side<0;
            // At the exact midpoint keep the last pose. One pixel into
            // either half always picks its correct inward-facing pose.
            return old!=Right;
        }
    }
}
