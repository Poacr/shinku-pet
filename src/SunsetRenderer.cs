using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Reflection;
using System.Windows.Forms;

namespace ShinkuPet
{
    // Leave native ToolStrip keyboard navigation, hit testing and submenu handling intact.
    internal sealed class SunsetRenderer : ToolStripRenderer, IDisposable
    {
        private sealed class Row
        {
            internal string Symbol, Detail;
            internal bool Toggle, Accent;
        }

        private static readonly Color Ink = Color.FromArgb(255,249,244);
        private static readonly Color Gold = Color.FromArgb(255,204,153);
        private static readonly Color IconInk = Color.FromArgb(255,229,206);
        private static readonly Color Secondary = Color.FromArgb(226,215,219);
        private static readonly Color Muted = Color.FromArgb(194,180,191);
        private const TextFormatFlags TextFlags = TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter |
            TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis;
        private readonly Font normal, bold, small;
        private readonly Bitmap sticker;
        private readonly float scale;

        public SunsetRenderer()
        {
            // The executable uses system DPI awareness. Get the same DPI before opening the first menu.
            using (var desktop = Graphics.FromHwnd(IntPtr.Zero)) scale = desktop.DpiX / 96f;
            normal = new Font("Microsoft YaHei UI",14 * scale,FontStyle.Regular,GraphicsUnit.Pixel);
            bold = new Font(normal,FontStyle.Bold);
            small = new Font(normal.FontFamily,12 * scale,FontStyle.Regular,GraphicsUnit.Pixel);
            using (var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("feathers.png"))
            using (var image = new Bitmap(stream))
            {
                int height = Px(37);
                sticker = new Bitmap((int)Math.Round((double)height * image.Width / image.Height),height);
                using (var g = Graphics.FromImage(sticker))
                {
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                    g.DrawImage(image,0,0,sticker.Width,sticker.Height);
                }
            }
        }

        public void Dispose()
        {
            sticker.Dispose();
            small.Dispose();
            bold.Dispose();
            normal.Dispose();
        }

        private int Px(float value) { return (int)Math.Round(value * scale,MidpointRounding.AwayFromZero); }

        public void Style(ToolStripMenuItem item,string symbol,string detail,bool toggle,bool accent)
        {
            item.Tag = new Row { Symbol = symbol, Detail = detail, Toggle = toggle, Accent = accent };
        }

        private static bool HasArrow(ToolStripMenuItem item,Row row)
        {
            return item.HasDropDownItems || row.Symbol == "settings-2" || row.Symbol == "shirt" ||
                !string.IsNullOrEmpty(row.Detail);
        }

        private static string Label(ToolStripItem item) { return (item.Text ?? "").Replace("&&","&"); }

        private static int TextWidth(string text, Font font)
        {
            // Measuring with EndEllipsis and an empty proposed size returns the
            // width of the truncated string, even for short labels like 日常装.
            return TextRenderer.MeasureText(text,font,Size.Empty,
                TextFlags & ~TextFormatFlags.EndEllipsis).Width;
        }

        public void Style(ToolStripDropDown menu)
        {
            menu.SuspendLayout();
            try
            {
                menu.AutoSize = false;
                menu.Renderer = this;
                menu.Font = normal;
                menu.ShowItemToolTips = false;
                var dropdown = menu as ToolStripDropDownMenu;
                if (dropdown != null) { dropdown.ShowImageMargin = false; dropdown.ShowCheckMargin = false; }
                int width = Px(250), logicalHeight = 14;
                foreach (ToolStripItem item in menu.Items)
                {
                    logicalHeight += item is ToolStripSeparator ? 9 : 39;
                    var row = item.Tag as Row;
                    if (row == null) continue;
                    int needed = Px(76) + TextWidth(Label(item),row.Accent ? bold : normal);
                    // Connection status can change in place after the submenu opens.
                    if (!item.Enabled && row.Symbol == "gamepad-2") needed = Math.Max(needed,Px(330));
                    if (row.Toggle) needed += Px(31);
                    if (HasArrow((ToolStripMenuItem)item,row)) needed += Px(16);
                    if (row.Symbol == "settings-2") needed += sticker.Width;
                    else if (!string.IsNullOrEmpty(row.Detail))
                        needed += TextWidth(row.Detail,small);
                    width = Math.Max(width,Math.Min(needed,Px(400)));
                }
                // ToolStripDropDownMenu calculates its own padding. Reserve the remaining
                // round-corner inset on the first and last item instead of adding dummy rows.
                int top = Math.Max(0,Px(7)-menu.Padding.Top), logicalY = 7;
                int bottom = Math.Max(0,Px(logicalHeight)-Px(logicalHeight-7)-menu.Padding.Bottom);
                for (int index = 0; index < menu.Items.Count; index++)
                {
                    var item = menu.Items[index];
                    item.AutoSize = false;
                    item.Padding = Padding.Empty;
                    item.Margin = new Padding(0,index == 0 ? top : 0,0,index == menu.Items.Count-1 ? bottom : 0);
                    int nextY = logicalY + (item is ToolStripSeparator ? 9 : 39);
                    item.Size = new Size(width,Px(nextY)-Px(logicalY));
                    logicalY = nextY;
                }
                menu.Size = new Size(width,Px(logicalHeight));
            }
            finally { menu.ResumeLayout(true); }
            menu.SizeChanged -= ClipCorners;
            menu.SizeChanged += ClipCorners;
            ClipCorners(menu,EventArgs.Empty);
        }

        private void ClipCorners(object sender,EventArgs args)
        {
            var menu = (ToolStripDropDown)sender;
            if (menu.Width < 1 || menu.Height < 1) return;
            using (var path = Round(0,0,menu.Width,menu.Height,Px(15))) menu.Region = new Region(path);
        }

        private static GraphicsPath Round(float x,float y,float width,float height,float radius)
        {
            float d = Math.Min(2*radius,Math.Min(width,height));
            var path = new GraphicsPath();
            path.AddArc(x,y,d,d,180,90);
            path.AddArc(x+width-d,y,d,d,270,90);
            path.AddArc(x+width-d,y+height-d,d,d,0,90);
            path.AddArc(x,y+height-d,d,d,90,90);
            path.CloseFigure();
            return path;
        }

        protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e)
        {
            var b = e.ToolStrip.ClientRectangle;
            if (b.Width == 0 || b.Height == 0) return;
            using (var sky = new LinearGradientBrush(b,Color.Empty,Color.Empty,64f))
            {
                sky.InterpolationColors = new ColorBlend {
                    Colors = new [] {Color.FromArgb(36,46,76),Color.FromArgb(53,51,78),Color.FromArgb(83,54,71)},
                    Positions = new [] {0f,.5f,1f}
                };
                e.Graphics.FillRectangle(sky,b);
            }
            using (var glow = new GraphicsPath())
            {
                glow.AddEllipse(.17f*b.Width,.60f*b.Height,1.8f*b.Width,b.Height);
                using (var sunset = new PathGradientBrush(glow))
                {
                    sunset.CenterColor = Color.FromArgb(102,251,145,101);
                    sunset.SurroundColors = new [] {Color.FromArgb(0,251,145,101)};
                    e.Graphics.FillRectangle(sunset,b);
                }
            }
        }

        protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
        {
            var b = e.ToolStrip.ClientRectangle;
            if (b.Width < 2 || b.Height < 2) return;
            var original = e.Graphics.SmoothingMode;
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using (var path = Round(.5f,.5f,b.Width-1,b.Height-1,Px(15)))
            using (var pen = new Pen(Color.FromArgb(102,255,223,188),scale))
                e.Graphics.DrawPath(pen,path);
            e.Graphics.SmoothingMode = original;
        }

        protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e)
        {
            int margin = Px(17)-e.Item.Bounds.Left;
            int y = e.Item.Height/2, end = e.Item.Width-margin;
            if(end <= margin) return;
            var line = Color.FromArgb(39,255,240,225);
            var next = e.Item.Owner == null ? null : e.Item.Owner.GetNextItem(e.Item,ArrowDirection.Down);
            var row = next == null ? null : next.Tag as Row;
            using (var brush = new LinearGradientBrush(new Point(margin,y),new Point(end,y),line,
                row != null && row.Symbol == "settings-2" ? Color.FromArgb(119,255,219,168) : line))
                e.Graphics.FillRectangle(brush,margin,y,end-margin,Math.Max(1,(int)scale));
        }

        protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
        {
            var item = e.Item as ToolStripMenuItem;
            var row = e.Item.Tag as Row;
            if (row == null || item == null) { base.OnRenderMenuItemBackground(e); return; }
            var g = e.Graphics;
            int w = item.Width, h = item.Height, right = w-Px(18);
            bool hover = item.Enabled && (item.Selected || item.Pressed);
            bool tick = item.Checked && !row.Toggle;
            var state = g.Save();
            g.SmoothingMode = SmoothingMode.AntiAlias;
            if (hover)
                using (var path = Round(Px(7),0,w-Px(7)*2,h,Px(9)))
                using (var brush = new SolidBrush(Color.FromArgb(28,255,213,170))) g.FillPath(brush,path);
            DrawSymbol(g,tick ? "check" : row.Symbol,Px(18),(h-Px(17))/2,Px(17),
                !item.Enabled ? Muted : row.Accent || tick ? Gold : IconInk);
            if (row.Toggle)
            {
                right -= Px(31);
                DrawToggle(g,right,(h-Px(19))/2,item.Checked,item.Enabled);
            }
            else if (HasArrow(item,row))
            {
                DrawSymbol(g,"next",right-Px(14),(h-Px(14))/2,Px(14),Secondary);
                right -= Px(18);
                if (row.Symbol == "settings-2")
                {
                    right -= sticker.Width;
                    g.DrawImageUnscaled(sticker,right,(h-sticker.Height)/2);
                }
                else if (!string.IsNullOrEmpty(row.Detail))
                {
                    int length = Math.Min(w/3,TextWidth(row.Detail,small));
                    right -= length;
                    TextRenderer.DrawText(g,row.Detail,small,new Rectangle(right,0,length,h),Secondary,
                        TextFlags | TextFormatFlags.Right);
                }
            }
            var label = new Rectangle(Px(47),0,Math.Max(1,right-Px(56)),h);
            TextRenderer.DrawText(g,Label(item),row.Accent ? bold : normal,label,
                !item.Enabled ? Muted : hover || row.Accent || tick ? Gold : Ink,TextFlags);
            g.Restore(state);
        }

        // All styled rows are painted as a whole to keep the native check, text and
        // submenu columns from reserving space twice. Keep native scroll controls.
        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        { if (!(e.Item.Tag is Row)) base.OnRenderItemText(e); }
        protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e)
        { if (!(e.Item.Tag is Row)) base.OnRenderItemCheck(e); }
        protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e)
        { if (e.Item == null || !(e.Item.Tag is Row)) base.OnRenderArrow(e); }

        private void DrawToggle(Graphics g,int x,int y,bool on,bool enabled)
        {
            int width = Px(31), height = Px(19), dot = Px(13);
            using (var shape = Round(x,y,width,height,height/2f))
            using (var track = new LinearGradientBrush(new Rectangle(x,y,width,height),
                on ? Color.FromArgb(239,132,91) : Color.FromArgb(69,Color.White),
                on ? Color.FromArgb(255,188,120) : Color.FromArgb(69,Color.White),10f))
                g.FillPath(track,shape);
            using (var knob = new SolidBrush(enabled ? Color.FromArgb(255,250,242) : Muted))
                g.FillEllipse(knob,x+(on ? width-height : 0)+(height-dot)/2,y+(height-dot)/2,dot,dot);
        }

        // The symbols share a 24-unit view box, round joins and a constant stroke.
        private static void Lines(Graphics g,Pen pen,params int[] coordinates)
        {
            var points = new Point[coordinates.Length/2];
            for (int i=0; i<points.Length; i++) points[i] = new Point(coordinates[2*i],coordinates[2*i+1]);
            g.DrawLines(pen,points);
        }

        internal static void DrawSymbol(Graphics g,string name,int x,int y,int size,Color color)
        {
            var state = g.Save();
            g.TranslateTransform(x,y);
            g.ScaleTransform(size/24f,size/24f);
            using (var p = new Pen(color,1.75f) { StartCap=LineCap.Round,EndCap=LineCap.Round,LineJoin=LineJoin.Round })
            {
                switch (name)
                {
                    case "beret":
                        g.DrawBezier(p,3,17,-3,10,16,0,21,8);
                        g.DrawBezier(p,21,8,24,14,20,14,3,17);
                        Lines(g,p,4,17,5,20,20,17,20,14);g.DrawLine(p,12,6,11,3);break;
                    case "prev": Lines(g,p,15,5,8,12,15,19);break;
                    case "coffee":
                        Lines(g,p,4,9,17,9,17,15);g.DrawArc(p,9,11,8,8,0,90);
                        g.DrawLine(p,13,19,8,19);g.DrawArc(p,4,11,8,8,90,90);g.DrawLine(p,4,15,4,9);
                        g.DrawArc(p,14,9,7,6,270,180);
                        for(int x1=6;x1<=14;x1+=4) g.DrawLine(p,x1,3,x1,5);
                        break;
                    case "repeat":
                        Lines(g,p,16,2,20,6,16,10); Lines(g,p,8,14,4,18,8,22);
                        g.DrawLine(p,20,6,8,6);g.DrawArc(p,4,6,8,8,180,90);
                        g.DrawLine(p,4,18,16,18);g.DrawArc(p,12,10,8,8,0,90);break;
                    case "special":
                        g.DrawBezier(p,11,3,10,9,9,10,2,12);g.DrawBezier(p,2,12,9,14,10,15,11,22);
                        g.DrawBezier(p,11,22,13,15,14,14,20,12);g.DrawBezier(p,20,12,14,10,13,9,11,3);
                        g.DrawLine(p,19,3,19,7);g.DrawLine(p,17,5,21,5);break;
                    case "shirt":
                        Lines(g,p,8,3,3,5,2,11,6,12,6,21,18,21,18,12,22,11,21,5,16,3);
                        g.DrawArc(p,8,-1,8,8,0,180); break;
                    case "gamepad-2":
                        g.DrawBezier(p,12,6,6,6,4,4,2,15);
                        g.DrawBezier(p,2,15,1,21,5,20,8,16);
                        g.DrawLine(p,8,16,16,16);
                        g.DrawBezier(p,16,16,19,20,23,21,22,15);
                        g.DrawBezier(p,22,15,20,4,18,6,12,6);
                        g.DrawLine(p,6,11,10,11); g.DrawLine(p,8,9,8,13);
                        g.DrawLine(p,15,12,15.2f,12); g.DrawLine(p,18,10,18.2f,10); break;
                    case "pause":
                        using (var a = Round(4,3,5,18,1)) using (var b = Round(15,3,5,18,1))
                        {g.DrawPath(p,a);g.DrawPath(p,b);} break;
                    case "play": Lines(g,p,6,3,21,12,6,21,6,3); break;
                    case "mouse-pointer-2": Lines(g,p,3,3,21,10,13,13,10,21,3,3); break;
                    case "mouse-pointer": Lines(g,p,3,3,21,10,13,13,10,21,3,3);g.DrawLine(p,13,13,21,21);break;
                    case "glasses":
                        using (var a = Round(2,10,8,8,3)) using (var b = Round(14,10,8,8,3))
                        {g.DrawPath(p,a);g.DrawPath(p,b);}
                        g.DrawArc(p,10,12,4,4,180,180);
                        Lines(g,p,2,13,4,6,6,6);Lines(g,p,22,13,20,6,18,6);break;
                    case "eye": case "eye-off":
                        g.DrawBezier(p,2,12,6,3,18,3,22,12);g.DrawBezier(p,2,12,6,21,18,21,22,12);
                        g.DrawEllipse(p,9,9,6,6);
                        if (name=="eye-off") g.DrawLine(p,2,2,22,22); break;
                    case "settings-2":
                        g.DrawLine(p,3,7,6,7);g.DrawEllipse(p,6,4,6,6);g.DrawLine(p,12,7,21,7);
                        g.DrawLine(p,3,17,12,17);g.DrawEllipse(p,12,14,6,6);g.DrawLine(p,18,17,21,17);break;
                    case "power": g.DrawArc(p,3,3,18,18,310,280);g.DrawLine(p,12,2,12,12);break;
                    case "move-down-right": Lines(g,p,5,5,19,19,19,9);g.DrawLine(p,9,19,19,19);break;
                    case "check": Lines(g,p,4,12,9,17,20,6);break;
                    case "next": Lines(g,p,9,5,16,12,9,19);break;
                    case "keyboard":
                        using (var rect = Round(2,5,20,14,2)) g.DrawPath(p,rect);
                        for (int n=6;n<=18;n+=4) {g.DrawLine(p,n,9,n+.2f,9);g.DrawLine(p,n,12,n+.2f,12);}
                        g.DrawLine(p,8,15,16,15);break;
                    case "lock-keyhole": case "lock":
                        using (var rect = Round(4,10,16,11,2)) g.DrawPath(p,rect);
                        g.DrawArc(p,7,2,10,10,180,180);g.DrawLine(p,7,7,7,10);g.DrawLine(p,17,7,17,10);
                        g.DrawLine(p,12,14,12,17);break;
                    case "monitor":
                        using (var rect = Round(2,3,20,14,2)) g.DrawPath(p,rect);
                        g.DrawLine(p,12,17,12,21);g.DrawLine(p,8,21,16,21);break;
                    case "mail": case "mail-open":
                        using (var rect = Round(2,5,20,14,2)) g.DrawPath(p,rect);
                        Lines(g,p,2,7,12,13,22,7);break;
                    case "smile":
                        g.DrawEllipse(p,2,2,20,20);g.DrawArc(p,7,7,10,10,25,130);
                        g.DrawLine(p,8,9,8.2f,9);g.DrawLine(p,16,9,16.2f,9);break;
                    case "headphones":
                        g.DrawArc(p,3,3,18,18,180,180);
                        using (var a = Round(3,12,5,8,2)) using (var b = Round(16,12,5,8,2))
                        {g.DrawPath(p,a);g.DrawPath(p,b);}break;
                    case "mouse":
                        using (var rect = Round(5,2,14,20,7)) g.DrawPath(p,rect);
                        g.DrawLine(p,12,6,12,10);break;
                    case "type": Lines(g,p,4,8,4,4,20,4,20,8);g.DrawLine(p,12,4,12,20);g.DrawLine(p,8,20,16,20);break;
                    case "hand":
                        Lines(g,p,7,14,7,5,10,5,10,11,10,2,13,2,13,11,13,4,16,4,16,12,16,7,19,7,19,15);
                        g.DrawBezier(p,19,15,19,23,10,23,7,19);Lines(g,p,7,19,2,12,4,11,7,14);break;
                    case "scaling": Lines(g,p,3,10,3,3,10,3);Lines(g,p,14,21,21,21,21,14);
                        g.DrawLine(p,3,3,9,9);g.DrawLine(p,15,15,21,21);break;
                    case "folder": case "folder-open": Lines(g,p,2,19,2,5,9,5,12,8,22,8,22,19,2,19);break;
                    case "pen": case "pencil": Lines(g,p,3,21,4,16,17,3,21,7,8,20,3,21);g.DrawLine(p,14,6,18,10);break;
                    case "gear": case "settings":
                        g.DrawEllipse(p,4,4,16,16);g.DrawEllipse(p,9,9,6,6);
                        for(int n=0;n<8;n++){g.DrawLine(p,12,2,12,4);g.TranslateTransform(12,12);g.RotateTransform(45);g.TranslateTransform(-12,-12);}break;
                    case "home": Lines(g,p,2,11,12,3,22,11,19,9,19,21,15,21,15,14,9,14,9,21,5,21,5,9);break;
                    case "sunrise":
                        g.DrawArc(p,6,10,12,12,180,180);g.DrawLine(p,2,16,22,16);g.DrawLine(p,5,20,19,20);
                        Lines(g,p,9,5,12,2,15,5);g.DrawLine(p,12,2,12,7);
                        g.DrawLine(p,3,7,5,9);g.DrawLine(p,21,7,19,9);break;
                    case "pin":
                        Lines(g,p,7,3,17,3,16,10,20,14,4,14,8,10,7,3);g.DrawLine(p,12,14,12,21);break;
                    case "bell":
                        g.DrawBezier(p,4,17,7,15,3,3,12,3);g.DrawBezier(p,12,3,21,3,17,15,20,17);
                        g.DrawLine(p,4,17,20,17);g.DrawArc(p,9,16,6,6,30,120);break;
                    default: g.DrawEllipse(p,6,6,12,12);break;
                }
            }
            g.Restore(state);
        }
    }
}
