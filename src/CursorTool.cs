using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace ShinkuPet
{
    internal sealed class CursorTool : Form
    {
        private static readonly Color Ink = Color.FromArgb(66, 42, 56);
        private static readonly Color Rose = Color.FromArgb(170, 63, 89);
        private static readonly Color Cream = Color.FromArgb(255, 249, 245);
        private static readonly CursorSession Session = new CursorSession(Arrow.Current, Arrow.Replace);

        private readonly Label status;
        private readonly Button restore;
        private readonly Preview large;
        private readonly Preview extra;

        static CursorTool()
        {
            Application.ApplicationExit += delegate
            {
                try { Session.Restore(); }
                catch (Win32Exception) { /* Windows reloads the unchanged scheme at sign-in. */ }
                finally { Session.Dispose(); }
            };
        }

        public CursorTool(Bitmap idle, Icon icon)
        {
            SuspendLayout();
            Text = "真红光标";
            Icon = icon;
            Font = new Font("Microsoft YaHei UI", 10f);
            ForeColor = Ink;
            BackColor = Cream;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterScreen;
            MaximizeBox = MinimizeBox = false;
            AutoScaleMode = AutoScaleMode.None;
            ClientSize = new Size(412, 404);

            Label title = Caption("真红光标", 20, 14, 200, 38);
            title.Font = new Font(Font.FontFamily, 16f, FontStyle.Bold);
            status = Caption("", 226, 17, 166, 32);
            status.TextAlign = ContentAlignment.MiddleRight;
            status.ForeColor = Rose;
            Caption("只替换普通选择箭头，文字和链接指针保持原样。", 20, 52, 372, 26);

            large = new Preview(idle, 64, 20, "大号");
            extra = new Preview(idle, 96, 212, "特大");
            Controls.Add(large);
            Controls.Add(extra);
            (Session.Size == 96 ? extra : large).Checked = true;

            Button apply = ActionButton("启用真红指针", 268, Rose, Color.White);
            restore = ActionButton("恢复启用前的指针", 318, Color.FromArgb(250, 229, 232), Ink);
            apply.Click += delegate { Change(true); };
            restore.Click += delegate { Change(false); };
            Label tip = Caption("关闭面板后仍生效，正常退出桌宠时自动恢复。", 12, 364, 388, 32);
            tip.TextAlign = ContentAlignment.MiddleCenter;
            tip.ForeColor = Color.FromArgb(123, 91, 105);
            tip.Font = new Font(Font.FontFamily, 9f);
            Activated += delegate { RefreshStatus(); };
            // Scale layout once. Pointer previews intentionally remain at their native pixel sizes.
            using (Graphics screen = Graphics.FromHwnd(IntPtr.Zero))
                Scale(new SizeF(screen.DpiX / 96f, screen.DpiY / 96f));
            ResumeLayout(false);
            RefreshStatus();
        }

        private Label Caption(string text, int x, int y, int w, int h)
        {
            Label label = new Label { Text = text, Bounds = new Rectangle(x, y, w, h),
                TextAlign = ContentAlignment.MiddleLeft };
            Controls.Add(label);
            return label;
        }

        private Button ActionButton(string text, int y, Color fill, Color foreground)
        {
            Button button = new Button { FlatStyle = FlatStyle.Flat, Text = text,
                Bounds = new Rectangle(20, y, 372, 42), BackColor = fill, ForeColor = foreground,
                Font = new Font(Font, FontStyle.Bold), Cursor = Cursors.Hand };
            button.FlatAppearance.BorderSize = 0;
            Controls.Add(button);
            return button;
        }

        private void RefreshStatus()
        {
            try { Session.CheckOwnership(); }
            catch (Win32Exception) { status.Text = "暂时无法读取指针"; return; }
            restore.Enabled = Session.Size != 0;
            status.Text = restore.Enabled ? "已启用  ·  " + Session.Size + " px" : "未启用";
        }

        private void Change(bool enable)
        {
            try
            {
                if (enable) Session.Enable(extra.Checked ? extra.Image : large.Image);
                else Session.Restore();
            }
            catch (Exception error)
            {
                MessageBox.Show(this, "无法切换指针，请稍后再试。\n" + error.Message,
                    Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            RefreshStatus();
        }

        private sealed class Preview : RadioButton
        {
            public Preview(Bitmap idle, int size, int x, string label)
            {
                SetStyle(ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
                AutoSize = false;
                Bounds = new Rectangle(x, 90, 180, 164);
                Text = label + "  ·  " + size + " px";
                Cursor = Cursors.Hand;
                Image = Arrow.Paint(idle, size);
            }

            protected override void Dispose(bool disposing)
            {
                if (disposing && Image != null) { Image.Dispose(); Image = null; }
                base.Dispose(disposing);
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                Graphics g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                float scale = Width / 180f;
                int d = (int)(26 * scale);
                using (GraphicsPath path = new GraphicsPath())
                {
                    path.AddArc(2, 2, d, d, 180, 90);
                    path.AddArc(Width - d - 3, 2, d, d, 270, 90);
                    path.AddArc(Width - d - 3, Height - d - 3, d, d, 0, 90);
                    path.AddArc(2, Height - d - 3, d, d, 90, 90);
                    path.CloseFigure();
                    using (Brush fill = new SolidBrush(Checked ? Color.FromArgb(72, 51, 71) : Color.White))
                    using (Pen line = new Pen(Checked ? Rose : Color.FromArgb(235, 204, 209), scale))
                    {
                        g.FillPath(fill, path);
                        g.DrawPath(line, path);
                    }
                }
                int top = (int)(124 * scale);
                g.DrawImageUnscaled(Image, (Width - Image.Width) / 2, (top - Image.Height) / 2 + 2);
                Color caption = Checked ? Cream : Ink;
                TextRenderer.DrawText(g, Text, Font, new Rectangle(0, top, Width, Height - top - 8),
                    caption, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                if (Checked)
                {
                    using (Pen tick = new Pen(Color.FromArgb(255, 179, 189), 2 * scale))
                        g.DrawLines(tick, new[] { new PointF(154*scale, 18*scale),
                            new PointF(158*scale, 22*scale), new PointF(166*scale, 13*scale) });
                }
                if (Focused && ShowFocusCues)
                    ControlPaint.DrawFocusRectangle(g, new Rectangle(9, 9, Width-18, Height-18), caption, BackColor);
            }
        }
    }

    // SetSystemCursor consumes its argument. Keep a private copy until restoration succeeds.
    internal sealed class CursorSession : IDisposable
    {
        private readonly Func<IntPtr> current;
        private readonly Action<IntPtr> replace;
        private IntPtr original;
        private byte[] expected;
        internal int Size { get; private set; }

        internal CursorSession(Func<IntPtr> read, Action<IntPtr> write)
        {
            current = read;
            replace = write;
        }

        internal void CheckOwnership()
        {
            // A scheme change in Windows or a separate cursor app takes precedence.
            if (expected != null && !expected.SequenceEqual(Arrow.Pixels(current()))) Dispose();
        }

        internal void Enable(Image preview)
        {
            CheckOwnership();
            bool first = original == IntPtr.Zero;
            if (first) original = Arrow.Copy(current());
            try { replace(Arrow.Create(preview)); }
            catch { if (first) Dispose(); throw; }
            Size = preview.Width;
            expected = null;
            try { expected = Arrow.Pixels(current()); }
            catch { Restore(); throw; }
        }

        internal void Restore()
        {
            CheckOwnership();
            if (original == IntPtr.Zero) return;
            replace(Arrow.Copy(original));
            Dispose();
        }

        public void Dispose()
        {
            if (original != IntPtr.Zero) Arrow.DestroyCursor(original);
            original = IntPtr.Zero;
            expected = null;
            Size = 0;
        }
    }

    internal static class Arrow
    {
        private const int Normal = 32512;
        private const int Hotspot = 2;

        internal static Bitmap Paint(Bitmap idle, int size)
        {
            Bitmap image = new Bitmap(size, size, PixelFormat.Format32bppArgb);
            using (Graphics g = Graphics.FromImage(image))
            using (ImageAttributes edge = new ImageAttributes())
            {
                float scale = size / 96f;
                double ratio = size * .84 / Math.Max(idle.Width, idle.Height);
                int w = Math.Max(1, (int)Math.Round(idle.Width * ratio));
                int h = Math.Max(1, (int)Math.Round(idle.Height * ratio));
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                edge.SetWrapMode(WrapMode.TileFlipXY);
                g.DrawImage(idle, new Rectangle(size-w-1, size-h-1, w, h), 0, 0, idle.Width,
                    idle.Height, GraphicsUnit.Pixel, edge);

                // A two-tone edge keeps the point legible against both light and dark windows.
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.PixelOffsetMode = PixelOffsetMode.Default;
                g.TranslateTransform(Hotspot, Hotspot);
                g.ScaleTransform(scale, scale);
                PointF[] arrow = { new PointF(0,0), new PointF(3,24), new PointF(9,18),
                    new PointF(14,27), new PointF(19,24), new PointF(14,15), new PointF(23,14) };
                using (Pen halo = new Pen(Color.FromArgb(255, 211, 207), 4.6f))
                using (Pen edgePen = new Pen(Color.FromArgb(102, 39, 61), 2.7f))
                {
                    halo.LineJoin = edgePen.LineJoin = LineJoin.Round;
                    g.DrawPolygon(halo, arrow);
                    g.FillPolygon(Brushes.White, arrow);
                    g.DrawPolygon(edgePen, arrow);
                }
            }
            return image;
        }

        internal static IntPtr Create(Image image)
        {
            using (MemoryStream resource = new MemoryStream())
            {
                // RT_CURSOR has a two-WORD hotspot followed by a PNG or DIB.
                resource.Write(new byte[] { Hotspot, 0, Hotspot, 0 }, 0, 4);
                using (MemoryStream png = new MemoryStream())
                {
                    image.Save(png, ImageFormat.Png);
                    png.WriteTo(resource);
                }
                return Require(CreateIconFromResourceEx(resource.ToArray(), (int)resource.Length, false,
                    0x30000, image.Width, image.Height, 0));
            }
        }

        internal static byte[] Pixels(IntPtr cursor)
        {
            using (Bitmap canvas = new Bitmap(96, 96, PixelFormat.Format32bppRgb))
            {
                using (Graphics g = Graphics.FromImage(canvas))
                {
                    g.Clear(Color.White);
                    IntPtr dc = g.GetHdc();
                    try
                    {
                        if (!DrawIconEx(dc, 0, 0, cursor, 0, 0, 0, IntPtr.Zero, 3))
                            throw new Win32Exception(Marshal.GetLastWin32Error());
                    }
                    finally { g.ReleaseHdc(dc); }
                }
                BitmapData pixels = canvas.LockBits(new Rectangle(0, 0, 96, 96),
                    ImageLockMode.ReadOnly, canvas.PixelFormat);
                try
                {
                    byte[] data = new byte[96 * 96 * 4];
                    Marshal.Copy(pixels.Scan0, data, 0, data.Length);
                    // The fourth channel of Format32bppRgb is unused and driver-dependent.
                    for (int i = 3; i < data.Length; i += 4) data[i] = 0;
                    return data;
                }
                finally { canvas.UnlockBits(pixels); }
            }
        }

        private static IntPtr Require(IntPtr handle)
        {
            if (handle == IntPtr.Zero) throw new Win32Exception(Marshal.GetLastWin32Error());
            return handle;
        }

        // Win32 CopyCursor is a macro for CopyIcon. CopyImage can lose alpha
        // pixels when a private backup is copied a second time for restoration.
        internal static IntPtr Copy(IntPtr cursor) { return Require(CopyIcon(cursor)); }
        internal static IntPtr Current() { return Require(LoadCursor(IntPtr.Zero, new IntPtr(Normal))); }
        internal static void Replace(IntPtr cursor)
        {
            if (!SetSystemCursor(cursor, Normal)) throw new Win32Exception(Marshal.GetLastWin32Error());
        }

        [DllImport("user32.dll", SetLastError=true)]
        private static extern IntPtr CreateIconFromResourceEx(byte[] data, int length, bool icon,
            int version, int width, int height, int flags);
        [DllImport("user32.dll", SetLastError=true)]
        private static extern bool DrawIconEx(IntPtr dc, int x, int y, IntPtr icon, int width, int height,
            int frame, IntPtr brush, int flags);
        [DllImport("user32.dll", CharSet=CharSet.Unicode, SetLastError=true)]
        private static extern IntPtr LoadCursor(IntPtr instance, IntPtr name);
        [DllImport("user32.dll", SetLastError=true)]
        private static extern IntPtr CopyIcon(IntPtr handle);
        [DllImport("user32.dll", SetLastError=true)]
        private static extern bool SetSystemCursor(IntPtr cursor, int id);
        [DllImport("user32.dll")]
        internal static extern bool DestroyCursor(IntPtr cursor);
    }
}
