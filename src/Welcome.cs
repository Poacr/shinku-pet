using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace ShinkuPet
{
    internal sealed class Welcome : Form
    {
        private static readonly Color Ink = Color.FromArgb(66, 42, 56);
        private static readonly Color Rose = Color.FromArgb(170, 63, 89);
        private static readonly Color Muted = Color.FromArgb(123, 91, 105);
        private static readonly Color Pink = Color.FromArgb(250, 229, 232);
        private readonly Bitmap portrait;

        public bool ShowLabels { get; private set; }
        public bool EnableKeyboard { get; private set; }

        public Welcome(Bitmap idle, Icon icon)
        {
            SuspendLayout();
            Text = "初次见面 · 真红桌宠";
            Icon = icon;
            portrait = idle;
            Font = new Font("Microsoft YaHei UI", 10f);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = MinimizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            AutoScaleMode = AutoScaleMode.None;
            BackColor = Color.FromArgb(255, 249, 245);
            DoubleBuffered = true;
            ClientSize = new Size(488, 352);

            Say("你好，我是真红。", 20, 17, 292, 41, 17, Ink, true);
            Say("左键拖动我，按住不动就能摸摸头。", 22, 62, 288, 25, 10, Ink);
            Say("右键打开菜单，换装或调整设置。", 22, 88, 288, 25, 10, Ink);
            Say("左键点托盘图标，就能隐藏或唤回我。", 22, 114, 288, 25, 10, Ink);

            Say("键盘互动", 21, 165, 116, 32, 12, Ink, true);
            Say("按键只在本机响应，不记录、不上传。", 155, 165, 311, 32, 9, Muted)
                .TextAlign = ContentAlignment.MiddleRight;
            Say("开启气泡后，屏幕会显示你在其他窗口按下的键。", 22, 201, 444, 24, 10, Ink);
            Say("输入密码时也会显示键名。", 22, 225, 444, 24, 10, Rose, true);

            // Nothing is enabled unless a choice is explicitly made. Closing keeps both flags false.
            var off = new Choice("关闭键盘互动", 326, false);
            var actions = new Choice("只看敲键动作", 174, true);
            var labels = new Choice("显示键位气泡", 22, false);
            off.Click += delegate { Choose(false, false); };
            actions.Click += delegate { Choose(true, false); };
            labels.Click += delegate { Choose(true, true); };
            Controls.AddRange(new Control[] { labels, actions, off });
            ActiveControl = off;
            CancelButton = off;
            Say("关闭此窗口会停用键盘互动。之后可在右键菜单中更改。", 14, 312, 460, 29, 9, Muted)
                .TextAlign = ContentAlignment.MiddleCenter;

            using (Graphics screen = Graphics.FromHwnd(IntPtr.Zero))
                Scale(new SizeF(screen.DpiX / 96f, screen.DpiY / 96f));
            ResumeLayout(false);
        }

        private void Choose(bool enabled, bool labels)
        {
            EnableKeyboard = enabled;
            ShowLabels = labels;
            DialogResult = DialogResult.OK;
            Close();
        }

        private Label Say(string text, int x, int y, int w, int h, float size, Color color, bool bold = false)
        {
            var label = new Label {
                Text = text, Bounds = new Rectangle(x, y, w, h),
                Font = new Font(Font.FontFamily, size, bold ? FontStyle.Bold : FontStyle.Regular),
                TextAlign = ContentAlignment.MiddleLeft, ForeColor = color
            };
            Controls.Add(label);
            return label;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            float s = ClientSize.Width / 488f;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.ScaleTransform(s, s);
            using (var fill = new SolidBrush(Pink))
            using (var line = new Pen(Color.FromArgb(235, 204, 209)))
            {
                g.DrawLine(line, 24, 156, 464, 156);
                g.FillEllipse(fill, 326, 17, 128, 128);
                g.DrawEllipse(line, 321, 12, 138, 138);
                fill.Color = Color.FromArgb(213, 111, 134);
                Spark(g, fill, 320, 43, 8);
                Spark(g, fill, 455, 111, 6);
                fill.Color = Color.FromArgb(235, 162, 84);
                Spark(g, fill, 319, 114, 4);
                Spark(g, fill, 458, 54, 5);
            }
            float zoom = 134f / Math.Max(portrait.Width, portrait.Height);
            float w = zoom * portrait.Width, h = zoom * portrait.Height;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.DrawImage(portrait, 390 - w/2, 81 - h/2, w, h);
        }

        private static void Spark(Graphics g, Brush brush, float x, float y, float r)
        {
            float k = r * .28f;
            g.FillPolygon(brush, new[] { new PointF(x,y-r), new PointF(x+k,y-k),
                new PointF(x+r,y), new PointF(x+k,y+k), new PointF(x,y+r),
                new PointF(x-k,y+k), new PointF(x-r,y), new PointF(x-k,y-k) });
        }

        private sealed class Choice : Button
        {
            private readonly bool primary;

            public Choice(string text, int x, bool primary)
            {
                this.primary = primary;
                Text = text;
                Bounds = new Rectangle(x, 262, 140, 46);
                Cursor = Cursors.Hand;
                Font = new Font("Microsoft YaHei UI", 10, FontStyle.Bold);
                FlatStyle = FlatStyle.Flat;
                DoubleBuffered = true;
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                Graphics g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                bool hover = ClientRectangle.Contains(PointToClient(MousePosition));
                Color fore = primary ? Color.White : Rose;
                Color back = primary ? (hover ? Color.FromArgb(145, 44, 72) : Rose)
                    : (hover ? Color.FromArgb(246, 211, 218) : Pink);
                int d = Height * 2 / 5;
                using (var path = new GraphicsPath())
                using (var fill = new SolidBrush(back))
                {
                    g.Clear(BackColor);
                    path.AddArc(1, 1, d, d, 180, 90);
                    path.AddArc(Width-d-2, 1, d, d, 270, 90);
                    path.AddArc(Width-d-2, Height-d-2, d, d, 0, 90);
                    path.AddArc(1, Height-d-2, d, d, 90, 90);
                    path.CloseFigure();
                    g.FillPath(fill, path);
                }
                TextRenderer.DrawText(g, Text, Font, ClientRectangle, fore,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
                if (Focused && ShowFocusCues)
                    ControlPaint.DrawFocusRectangle(g, Rectangle.Inflate(ClientRectangle, -6, -6), fore, back);
            }
        }
    }
}
