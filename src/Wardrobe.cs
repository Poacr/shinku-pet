using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Windows.Forms;

namespace ShinkuPet
{
    internal sealed class Wardrobe : Form
    {
        internal static readonly string[] Names = { "日常装", "白裙", "私服", "自定义", "圣诞装" };
        // Persisted custom themes keep ID 3 even as more outfits are added.
        internal static readonly int[] Order = { 0, 1, 2, 4, 3 };
        private static readonly Color Ink = Color.FromArgb(66, 42, 56);
        private static readonly Color Rose = Color.FromArgb(170, 63, 89);
        private static readonly Color Cream = Color.FromArgb(255, 249, 245);
        private static readonly Color Pink = Color.FromArgb(250, 229, 232);
        private static readonly Color Outline = Color.FromArgb(235, 204, 209);

        public int Selection { get; private set; }
        public bool FixedPad { get; private set; }
        public string ImportPath { get; private set; }
        public string ExportPath { get; private set; }

        public Wardrobe(Bitmap[] previews, int current, bool fixedPad, Icon icon)
        {
            SuspendLayout();
            Text = "真红的衣橱";
            Icon = icon;
            Font = new Font("Microsoft YaHei UI", 10f);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = MinimizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            AutoScaleMode = AutoScaleMode.None;
            ForeColor = Ink;
            BackColor = Cream;
            ClientSize = new Size(778, 342);
            Controls.Add(new Label {
                Text = "换装与二创主题", Font = new Font(Font.FontFamily, 16f, FontStyle.Bold),
                Bounds = new Rectangle(20, 14, 298, 42), TextAlign = ContentAlignment.MiddleLeft
            });

            bool hasCustom = previews.Length > 3 && previews[3] != null;
            Selection = current >= 0 && current < previews.Length && previews[current]!=null ? current : 0;
            for (int i = 0; i < Order.Length; i++)
            {
                int index = Order[i];
                bool empty = index == 3 && !hasCustom;
                var card = new Card(empty ? null : previews[index]) {
                    Bounds = new Rectangle(20 + 150 * i, 68, 138, 190),
                    Text = empty ? "导入主题" : Names[index],
                    Font = new Font(Font.FontFamily, 11f, FontStyle.Bold),
                    AutoCheck = !empty, Checked = Selection == index
                };
                if (empty) card.Click += Import;
                else card.CheckedChanged += delegate { if (card.Checked) Selection = index; };
                Controls.Add(card);
            }

            FixedPad = fixedPad;
            var grip = new CheckBox {
                Text = "固定握柄", Checked = FixedPad, Bounds = new Rectangle(24, 273, 240, 24),
                Cursor = Cursors.Hand, Font = new Font(Font, FontStyle.Bold),
                FlatStyle = FlatStyle.Flat, ForeColor = Rose
            };
            grip.CheckedChanged += delegate { FixedPad = grip.Checked; };
            Controls.Add(grip);
            Controls.Add(new Label {
                Text = "未连接手柄时也保持握柄，键位气泡照常显示。",
                Font = new Font(Font.FontFamily, 9f), ForeColor = Color.FromArgb(123, 91, 105),
                Bounds = new Rectangle(21, 297, 348, 26), TextAlign = ContentAlignment.MiddleLeft
            });

            var apply = new ActionButton("应用装扮", 616, 277, 142, 44, true) { DialogResult = DialogResult.OK };
            var cancel = new ActionButton("取消", 526, 277, 80, 44, false) { DialogResult = DialogResult.Cancel };
            Controls.Add(apply);
            Controls.Add(cancel);
            AcceptButton = apply;
            CancelButton = cancel;
            var import = new ActionButton("导入 ZIP…", 528, 17, 108, 36, false);
            var export = new ActionButton("导出所选…", 644, 17, 114, 36, false);
            import.Click += Import;
            export.Click += Export;
            Controls.Add(import);
            Controls.Add(export);

            using (Graphics screen = Graphics.FromHwnd(IntPtr.Zero))
                Scale(new SizeF(screen.DpiX / 96f, screen.DpiY / 96f));
            ResumeLayout(false);
        }

        private const string ZipFilter = "真红主题包 (*.zip)|*.zip";

        private void Import(object sender, EventArgs e)
        {
            using (var picker = new OpenFileDialog {
                Title = "导入自定义主题", Filter = ZipFilter, RestoreDirectory = true
            })
            {
                if (picker.ShowDialog(this) != DialogResult.OK) return;
                ImportPath = picker.FileName;
                Selection = 3;
                DialogResult = DialogResult.OK;
            }
        }

        private void Export(object sender, EventArgs e)
        {
            using (var picker = new SaveFileDialog {
                Title = "导出所选装扮", Filter = ZipFilter, FileName = "真红_" + Names[Selection] + ".zip",
                DefaultExt = "zip", RestoreDirectory = true
            })
            {
                if (picker.ShowDialog(this) != DialogResult.OK) return;
                ExportPath = picker.FileName;
                DialogResult = DialogResult.OK;
            }
        }

        private static GraphicsPath Rounded(Control control, float scale, int radius)
        {
            float margin = 2 * scale, d = 2 * radius * scale;
            float x = control.Width - margin - d, y = control.Height - margin - d;
            var shape = new GraphicsPath();
            shape.AddArc(margin, margin, d, d, 180, 90);
            shape.AddArc(x, margin, d, d, 270, 90);
            shape.AddArc(x, y, d, d, 0, 90);
            shape.AddArc(margin, y, d, d, 90, 90);
            shape.CloseFigure();
            return shape;
        }

        private const TextFormatFlags Centered = TextFormatFlags.HorizontalCenter |
                                                TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine;

        private sealed class ActionButton : Button
        {
            private readonly bool primary;
            private readonly float baseHeight;

            public ActionButton(string text, int x, int y, int w, int h, bool primary)
            {
                SetStyle(ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
                Bounds = new Rectangle(x, y, w, h);
                baseHeight = h;
                this.primary = primary;
                Text = text;
                Cursor = Cursors.Hand;
                FlatStyle = FlatStyle.Flat;
                Font = new Font("Microsoft YaHei UI", primary ? 10f : 9.5f, FontStyle.Bold);
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                Graphics g = e.Graphics;
                g.Clear(Cream);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                bool hover = ClientRectangle.Contains(PointToClient(MousePosition));
                Color ink = primary ? Color.White : Rose;
                Color background = primary ? (hover ? Color.FromArgb(145, 44, 72) : Rose)
                    : (hover ? Color.FromArgb(246, 211, 218) : Pink);
                using (var path = Rounded(this, Height / baseHeight, 9))
                using (var brush = new SolidBrush(background))
                    g.FillPath(brush, path);
                TextRenderer.DrawText(g, Text, Font, ClientRectangle, ink, Centered);
                if (Focused && ShowFocusCues)
                    ControlPaint.DrawFocusRectangle(g, Rectangle.Inflate(ClientRectangle, -7, -6), ink, background);
            }
        }

        private sealed class Card : RadioButton
        {
            private readonly Bitmap preview;

            public Card(Bitmap preview)
            {
                SetStyle(ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
                this.preview = preview; // Borrowed from the caller.
                AutoSize = false;
                Cursor = Cursors.Hand;
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                Graphics g = e.Graphics;
                g.Clear(Cream);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                float s = Width / 138f;
                bool hover = ClientRectangle.Contains(PointToClient(MousePosition));
                Color background = Checked ? Color.FromArgb(255, 232, 237)
                    : (hover ? Color.FromArgb(255, 243, 245) : Color.White);
                using (var path = Rounded(this, s, 14))
                using (var fill = new SolidBrush(background))
                using (var line = new Pen(Checked || hover ? Rose : Outline, (Checked ? 2f : 1f) * s))
                {
                    if (preview == null) line.DashStyle = DashStyle.Dash;
                    g.FillPath(fill, path);
                    g.DrawPath(line, path);
                }
                if (preview != null)
                {
                    float zoom = 120f * s / Math.Max(preview.Width, preview.Height);
                    int w = Math.Max(1, (int)Math.Round(preview.Width * zoom));
                    int h = Math.Max(1, (int)Math.Round(preview.Height * zoom));
                    var bounds = new Rectangle((Width - w) / 2, (int)(84 * s) - h / 2, w, h);
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                    using (var edge = new ImageAttributes())
                    {
                        edge.SetWrapMode(WrapMode.TileFlipXY);
                        g.DrawImage(preview, bounds, 0, 0, preview.Width, preview.Height, GraphicsUnit.Pixel, edge);
                    }
                    g.PixelOffsetMode = PixelOffsetMode.Default;
                }
                else
                {
                    using (var brush = new SolidBrush(Pink))
                    using (var pen = new Pen(Rose, 2.4f * s))
                    {
                        pen.StartCap = pen.EndCap = LineCap.Round;
                        g.FillEllipse(brush, 43*s, 58*s, 52*s, 52*s);
                        g.DrawLine(pen, 59*s, 84*s, 79*s, 84*s);
                        g.DrawLine(pen, 69*s, 74*s, 69*s, 94*s);
                    }
                }
                if (Checked)
                {
                    using (var brush = new SolidBrush(Rose))
                    using (var tick = new Pen(Color.White, 2f * s))
                    {
                        g.FillEllipse(brush, 106*s, 11*s, 20*s, 20*s);
                        tick.StartCap = tick.EndCap = LineCap.Round;
                        g.DrawLines(tick, new[] { new PointF(111.5f*s, 21*s),
                            new PointF(115*s, 24*s), new PointF(121*s, 17.5f*s) });
                    }
                }
                TextRenderer.DrawText(g, Text, Font, new Rectangle(0, (int)(146*s), Width, (int)(34*s)),
                    Checked || preview == null ? Rose : Ink, Centered);
                if (Focused && ShowFocusCues)
                    ControlPaint.DrawFocusRectangle(g, Rectangle.Inflate(ClientRectangle, -9, -9), Rose, background);
            }
        }
    }
}
