using System;
using System.ComponentModel;
using System.Drawing;
using System.Linq;

namespace ShinkuPet
{
    internal static class CursorTests
    {
        private static void Check(bool value, string message)
        {
            if (!value) throw new Exception("Cursor: " + message);
        }

        public static void Run()
        {
            using (Bitmap source = new Bitmap(160, 140))
            {
                using (Graphics g = Graphics.FromImage(source))
                    g.FillEllipse(Brushes.Crimson, 0, 0, 159, 139);
                using (Bitmap small = Arrow.Paint(source, 64))
                using (Bitmap big = Arrow.Paint(source, 96))
                {
                    Check(small.Width == 64 && small.Height == 64 && big.Size == new Size(96,96), "sizes");
                    Check(big.GetPixel(2,2).A > 100 && big.GetPixel(94,2).A == 0, "tip and transparency");
                    Check(small.GetPixel(33,35).R > 180 && small.GetPixel(33,35).G < 60, "artwork");

                    // Only private HCURSORs are touched. This fake desktop never calls SetSystemCursor.
                    IntPtr current = Arrow.Create(source);
                    bool reject = false;
                    int writes = 0;
                    try
                    {
                        using (CursorSession session = new CursorSession(() => current, delegate(IntPtr next)
                        {
                            if (reject) { Arrow.DestroyCursor(next); throw new Win32Exception(5); }
                            Arrow.DestroyCursor(current);
                            current = next;
                            writes++;
                        }))
                        {
                            byte[] initial = Arrow.Pixels(current);
                            session.Restore();
                            Check(writes == 0, "inactive restore must not write");
                            session.Enable(small);
                            byte[] first = Arrow.Pixels(current);
                            Check(!first.SequenceEqual(initial) && session.Size == 64, "enable");
                            using (var cursor = new System.Windows.Forms.Cursor(current))
                                Check(cursor.HotSpot == new Point(2, 2), "native hotspot");
                            int center = (35 * 96 + 34) * 4;
                            Check(first[center+2] > 180 && first[center+1] < 60, "native artwork");
                            session.Enable(big);
                            Check(!first.SequenceEqual(Arrow.Pixels(current)) && session.Size == 96, "resize");
                            reject = true;
                            try { session.Restore(); throw new Exception("Expected restore failure"); }
                            catch (Win32Exception) { Check(session.Size == 96, "keep backup after failure"); }
                            reject = false;
                            session.Restore();
                            Check(initial.SequenceEqual(Arrow.Pixels(current)) && session.Size == 0, "restore original");
                            session.Enable(small);
                            Arrow.DestroyCursor(current);
                            current = Arrow.Create(big);
                            session.Restore();
                            Check(writes == 4 && session.Size == 0, "leave externally changed cursor alone");
                        }
                    }
                    finally { Arrow.DestroyCursor(current); }
                }
            }
        }
    }
}
