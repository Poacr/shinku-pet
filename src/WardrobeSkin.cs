using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace ShinkuPet
{
    // Use real buttons and tab stops for the player as well as the wardrobe.
    // An extra settings row must never reflow the preview or change its zoom.
    internal sealed partial class Wardrobe
    {
        private static readonly Color Ivory=Color.FromArgb(255,246,238);
        private static readonly Color Gold=Color.FromArgb(255,205,157);
        private static readonly Color Muted=Color.FromArgb(204,190,207);
        private static readonly Color Ink=Color.FromArgb(57,36,52);
        private const TextFormatFlags Center=TextFormatFlags.HorizontalCenter |
            TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine;
        private readonly List<Font> fonts=new List<Font>();
        private Font regular, small, bold, title;
        private Bitmap backdrop;
        private float scale;

        private Font Typeface(int size,bool heavy)
        {
            var face=new Font("Microsoft YaHei UI",size*scale,heavy?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel);
            fonts.Add(face); return face;
        }

        private int Px(float value) { return (int)Math.Round(value*scale); }
        private Rectangle Box(int x,int y,int w,int h)
        {
            return Rectangle.FromLTRB(Px(x),Px(y),Px(x+w),Px(y+h));
        }

        private void Setup(Icon icon)
        {
            SuspendLayout();
            Text="真红的衣橱"; Icon=icon;
            StartPosition=FormStartPosition.Manual;
            FormBorderStyle=FormBorderStyle.FixedDialog;
            AutoScaleMode=AutoScaleMode.None;
            MaximizeBox=MinimizeBox=false;
            DoubleBuffered=true;
            // Size and centre on the same display, including when the tray
            // is on a smaller screen than the primary monitor.
            Rectangle screen=Screen.FromPoint(System.Windows.Forms.Cursor.Position).WorkingArea;
            Size chrome=SizeFromClientSize(new Size(990,648))-new Size(990,648);
            using(var g=Graphics.FromHwnd(IntPtr.Zero))
                scale=Math.Min(g.DpiX/96f,Math.Min(Math.Max(1,screen.Width-chrome.Width-24)/990f,
                    Math.Max(1,screen.Height-chrome.Height-24)/648f));
            ClientSize=new Size(Px(990),Px(648));
            Location=new Point(screen.Left+(screen.Width-Width)/2,screen.Top+(screen.Height-Height)/2);
            regular=Typeface(14,false); bold=Typeface(15,true); small=Typeface(13,false); title=Typeface(20,true);
            Font=regular;
            BackColor=Color.FromArgb(40,40,63); ForeColor=Ivory;
            backdrop=new Bitmap(ClientSize.Width,ClientSize.Height);
            using(var g=Graphics.FromImage(backdrop))
            {
                g.ScaleTransform(scale,scale);
                g.SmoothingMode=SmoothingMode.AntiAlias;
                DrawBackground(g);
            }
            BackgroundImageLayout=ImageLayout.None; BackgroundImage=backdrop;
            LabelText("真红的衣橱",65,8,324,46,title,Ivory);
            Button("导入 ZIP…",592,13,105,37,Import,TileStyle.Link).Symbol="folder";
            Button("导出所选…",702,13,119,37,Export,TileStyle.Link);
            settings=Button("试穿设置",835,13,129,37,delegate {more=!more; PanelRows();},TileStyle.Link);
            settings.Symbol="settings-2";
            scene=new Scene { Bounds=Box(0,63,434,405), Font=small, AccessibleName="试穿效果" };
            Controls.Add(scene);
            counter=LabelText("",330,76,81,34,small,Ivory,ContentAlignment.MiddleRight);

            actionName=LabelText("",153,480,128,37,bold,Ivory,ContentAlignment.MiddleCenter);
            Navigation("prev","上一个动作",110,480,delegate {NextClip(-1);});
            Navigation("next","下一个动作",287,480,delegate {NextClip(1);});
            play=Navigation("pause","暂停",17,523,TogglePlay);
            slider=new Scrubber {Bounds=Box(66,523,240,37),Seek=Seek,AccessibleName="动作进度"};
            Controls.Add(slider);
            loop=Navigation("repeat","循环播放",319,523,delegate {repeat=!repeat;PanelRows();});
            speed=Button("1×",364,523,52,37,delegate {rate=rate==1?.5:rate==.5?1.5:1;PanelRows();},TileStyle.Link);
            speed.AccessibleName="切换播放速度";
            status=LabelText("",52,586,424,48,small,Muted);
            Button("恢复默认",601,588,117,44,ResetDraft,TileStyle.Action);
            var cancel=Button("取消",731,588,90,44,null,TileStyle.Action);
            cancel.DialogResult=DialogResult.Cancel; CancelButton=cancel;
            var apply=Button("应用装扮",834,588,130,44,null,TileStyle.Apply);
            apply.DialogResult=DialogResult.OK; AcceptButton=apply;
            ResumeLayout(false);
        }

        private Label LabelText(string text,int x,int y,int w,int h,Font font,Color ink,
            ContentAlignment align=ContentAlignment.MiddleLeft)
        {
            var label=new Label {Text=text,Bounds=Box(x,y,w,h),Font=font,ForeColor=ink,
                BackColor=Color.Transparent, TextAlign=align,UseMnemonic=false};
            Controls.Add(label); return label;
        }

        private void Caption(string text,int x,int y,int w,bool emphasis=false,bool right=false)
        {
            dynamicRows.Add(LabelText(text,x,y,w,30,emphasis?bold:right?small:regular,
                emphasis&&more?Gold:right?Muted:Ivory,right?ContentAlignment.MiddleRight:ContentAlignment.MiddleLeft));
        }

        private void Divider(int y)
        {
            var line=new Panel {Bounds=Box(460,y,502,1),BackColor=Color.FromArgb(69,67,90)};
            Controls.Add(line); dynamicRows.Add(line);
        }

        private Tile Button(string text,int x,int y,int w,int h,Action click,TileStyle style)
        {
            var b=new Tile {Text=text,Style=style,Bounds=Box(x,y,w,h),Unit=scale,
                AccessibleName=text,Font=style==TileStyle.Apply?bold:regular};
            if(click!=null) b.Click+=delegate {click();};
            Controls.Add(b);return b;
        }

        private Tile Navigation(string icon,string label,int x,int y,Action click)
        {
            var b=Button("",x,y,37,37,click,TileStyle.Link);
            b.AccessibleName=label; b.Symbol=icon;
            return b;
        }

        private Tile Row(string text,int x,int y,int w,int h,Action click,bool on)
        {
            var b=Button(text,x,y,w,h,click,TileStyle.Action);
            b.On=on;
            dynamicRows.Add(b); return b;
        }

        private void Toggle(string text,string icon,int x,int y,bool on,Action click)
        {
            var b=Row(text,x,y,174,35,click,on);
            b.Style=TileStyle.Switch; b.Symbol=icon;
            b.AccessibleDescription=on?"已开启":"已关闭";
        }

        private enum TileStyle { Link, Action, Apply, Tab, Switch }
        private sealed class Tile:Button
        {
            internal TileStyle Style;
            internal string Symbol;
            internal bool On;
            internal Bitmap Picture;
            internal float Unit;

            internal Tile()
            {
                SetStyle(ControlStyles.UserPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.SupportsTransparentBackColor,true);
                BackColor=Color.Transparent;
                FlatStyle=FlatStyle.Flat; Cursor=Cursors.Hand;
                UseVisualStyleBackColor=false;
            }

            private int Px(int n) {return (int)Math.Round(Unit*n);}

            protected override void OnPaint(PaintEventArgs e)
            {
                Graphics g=e.Graphics;
                g.SmoothingMode=SmoothingMode.AntiAlias;
                var ink=On?Gold:Ivory;
                bool hover=ClientRectangle.Contains(PointToClient(MousePosition));
                var area=ClientRectangle;
                bool primary=Style==TileStyle.Apply;
                if(Style==TileStyle.Tab && On)
                {
                    using(var pen=new Pen(Gold,2*Unit))g.DrawLine(pen,Px(9),Height-2,Width-Px(9),Height-2);
                }
                else if(primary || Style==TileStyle.Action || hover || (On && Style==TileStyle.Link))
                {
                    using(var shape=Renderer.Pill(1,1,Width-2,Height-2,Px(Picture!=null?14:9)))
                    {
                        if(primary)
                        {
                            ink=Ink;
                            using(var fill=new LinearGradientBrush(area,hover?Ivory:Gold,Color.FromArgb(246,151,124),12f))
                                g.FillPath(fill,shape);
                        }
                        else
                        {
                            using(var fill=new SolidBrush(On?Color.FromArgb(36,Gold):Color.FromArgb(hover?32:15,Ivory)))
                                g.FillPath(fill,shape);
                            if(Style==TileStyle.Action)
                                using(var border=new Pen(On?Color.FromArgb(Picture==null?145:255,Gold):Color.FromArgb(hover?88:31,Ivory),Unit))
                                    g.DrawPath(border,shape);
                        }
                    }
                }
                if(Picture!=null)
                {
                    int d=Math.Min(Width-Px(6),Height-Px(32));
                    g.InterpolationMode=InterpolationMode.HighQualityBicubic;
                    g.PixelOffsetMode=PixelOffsetMode.HighQuality;
                    g.DrawImage(Picture,new Rectangle((Width-d)/2,Px(2),d,d));
                    g.PixelOffsetMode=PixelOffsetMode.Default;
                    area.Y=Height-Px(31); area.Height=Px(27);
                    if(On)
                    {
                        using(var dot=new SolidBrush(Gold))g.FillEllipse(dot,Width-Px(24),Px(6),Px(18),Px(18));
                        SunsetRenderer.DrawSymbol(g,"check",Width-Px(22),Px(8),Px(14),Ink);
                    }
                }
                if(Style==TileStyle.Switch)
                {
                    int left=Width-Px(45), top=(Height-Px(24))/2;
                    using(var path=Renderer.Pill(left,top,Px(42),Px(24),Px(12)))
                    using(var brush=new LinearGradientBrush(area,On?Color.FromArgb(242,129,92):Color.FromArgb(117,107,127),
                        On?Color.FromArgb(255,184,117):Color.FromArgb(117,107,127),10f))g.FillPath(brush,path);
                    using(var knob=new SolidBrush(Ivory))g.FillEllipse(knob,left+Px(On?21:3),top+Px(3),Px(18),Px(18));
                    SunsetRenderer.DrawSymbol(g,Symbol,Px(4),(Height-Px(20))/2,Px(20),Gold);
                    TextRenderer.DrawText(g,Text,Font,new Rectangle(Px(32),0,left-Px(32),Height),Ivory,
                        TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine|TextFormatFlags.NoPadding);
                }
                else
                {
                    if(!string.IsNullOrEmpty(Symbol))
                    {
                        int width=string.IsNullOrEmpty(Text)?0:TextRenderer.MeasureText(g,Text,Font).Width;
                        int side=Px(19);
                        SunsetRenderer.DrawSymbol(g,Symbol,(Width-side-width)/2,(Height-side)/2,side,ink);
                        area.X+=side; area.Width-=side;
                    }
                    if(Text.Length>0)TextRenderer.DrawText(g,Text,Font,area,ink,Center);
                }
                if(Focused && ShowFocusCues)
                    ControlPaint.DrawFocusRectangle(g,Rectangle.Inflate(ClientRectangle,-4,-4),Ivory,Ink);
            }
        }

        private sealed class Scene : Control
        {
            internal Bitmap Picture;
            internal bool Game;
            internal string Heading;
            internal Scene()
            {
                SetStyle(ControlStyles.UserPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.SupportsTransparentBackColor,true);
                BackColor=Color.Transparent;
                TabStop=false;
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                if(Picture==null) return;
                var g=e.Graphics;
                float scale=Width/434f;
                int d=(int)((Game?335:370)*scale);
                g.InterpolationMode=InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode=PixelOffsetMode.HighQuality;
                g.DrawImage(Picture,new Rectangle((Width-d)/2,Height-d,d,d));
                g.PixelOffsetMode=PixelOffsetMode.Default;
                g.SmoothingMode=SmoothingMode.AntiAlias;
                using(var dot=new SolidBrush(Gold))g.FillEllipse(dot,22*scale,27*scale,6*scale,6*scale);
                TextRenderer.DrawText(g,Heading,Font,new Rectangle((int)(34*scale),(int)(13*scale),
                    (int)(250*scale),(int)(34*scale)),Ivory,TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine);
            }
        }

        private sealed class Scrubber:Control
        {
            internal double Value;
            internal Action<double> Seek;
            internal Scrubber()
            {
                SetStyle(ControlStyles.UserPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.SupportsTransparentBackColor|
                    ControlStyles.Selectable,true);
                BackColor=Color.Transparent; Cursor=Cursors.Hand;
                AccessibleRole=AccessibleRole.Slider;
            }
            protected override void OnMouseDown(MouseEventArgs e)
            {
                if(e.Button==MouseButtons.Left) {Focus(); Capture=true; OnMouseMove(e);}
            }
            protected override void OnMouseMove(MouseEventArgs e)
            {
                if(Capture && e.Button==MouseButtons.Left)
                    Seek(Math.Max(0,Math.Min(1,(e.X-Height*.2)/(Width-Height*.4))));
            }
            protected override bool IsInputKey(Keys key)
            {
                return key==Keys.Left || key==Keys.Right || key==Keys.Home || key==Keys.End || base.IsInputKey(key);
            }
            protected override void OnKeyDown(KeyEventArgs e)
            {
                if(e.KeyCode==Keys.Home || e.KeyCode==Keys.End) Seek(e.KeyCode==Keys.Home?0:1);
                else if(e.KeyCode==Keys.Left || e.KeyCode==Keys.Right)
                    Seek(Math.Max(0,Math.Min(1,Value+(e.KeyCode==Keys.Left?-.02:.02))));
                else base.OnKeyDown(e);
            }
            protected override void OnPaint(PaintEventArgs e)
            {
                var g=e.Graphics; g.SmoothingMode=SmoothingMode.AntiAlias;
                float x=Height*.2f,y=Height*.5f,mark=x+(Width-2*x)*(float)Value,r=.15f*Height;
                using(var pen=new Pen(Color.FromArgb(62,Ivory),Height/10f){StartCap=LineCap.Round,EndCap=LineCap.Round})
                {
                    g.DrawLine(pen,x,y,Width-x,y);
                    pen.Color=Gold;g.DrawLine(pen,x,y,mark,y);
                }
                using(var dot=new SolidBrush(Ivory))g.FillEllipse(dot,mark-r,y-r,2*r,2*r);
                if(Focused && ShowFocusCues)ControlPaint.DrawFocusRectangle(g,ClientRectangle,Gold,Ink);
            }
        }

        private static void Feather(Graphics g,float x,float y,float angle,float zoom)
        {
            var save=g.Save();
            g.TranslateTransform(x,y);g.RotateTransform(angle);g.ScaleTransform(zoom,zoom);
            using(var path=new GraphicsPath())
            using(var brush=new SolidBrush(Color.FromArgb(255,230,197)))
            using(var pen=new Pen(Color.FromArgb(215,143,125),1.7f))
            {
                path.AddBezier(8,34,5,23,20,7,39,5);
                path.AddBezier(39,5,38,10,34,17,29,19);
                path.AddLine(29,19,35,18);
                path.AddBezier(35,18,33,22,30,27,21,29);
                path.AddLine(21,29,25,30);
                path.AddBezier(25,30,22,33,14,36,8,34);
                g.FillPath(brush,path);
                g.DrawBezier(pen,4,40,12,30,22,19,33,11);
            }
            g.Restore(save);
        }

        private static void Mill(Graphics g,float x,float y,float zoom)
        {
            var save=g.Save();
            g.TranslateTransform(x,y);g.ScaleTransform(zoom,zoom);
            using(var fill=new SolidBrush(Color.FromArgb(110,78,63,96)))
            {
                g.FillPolygon(fill,new[]{new Point(-3,0),new Point(-1,-80),new Point(1,-80),new Point(3,0)});
                g.TranslateTransform(0,-80);g.RotateTransform(26);
                using(var blade=new GraphicsPath())
                {
                    blade.AddBezier(0,0,-6,-12,-1,-32,0,-49);
                    blade.AddBezier(0,-49,4,-40,2,-11,0,0);
                    for(int i=0;i<3;i++) {g.FillPath(fill,blade);g.RotateTransform(120);}
                }
                g.FillEllipse(fill,-3,-3,6,6);
            }
            g.Restore(save);
        }

        private static void DrawBackground(Graphics g)
        {
            using(var fill=new LinearGradientBrush(new Rectangle(0,0,990,648),Color.FromArgb(49,50,80),
                Color.FromArgb(51,42,63),36f)) g.FillRectangle(fill,0,0,990,648);
            var stage=new Rectangle(0,63,434,510);
            using(var sky=new LinearGradientBrush(stage,Color.White,Color.Black,88f))
            {
                sky.InterpolationColors=new ColorBlend {
                    Colors=new[]{Color.FromArgb(54,57,92),Color.FromArgb(142,96,132),Color.FromArgb(241,152,129),
                        Color.FromArgb(255,211,158), Color.FromArgb(149,106,135), Color.FromArgb(34,30,52)},
                    Positions=new[]{0f,.28f,.53f,.64f,.8f,1f}
                };
                g.FillRectangle(sky,stage);
            }
            using(var halo=new GraphicsPath())
            {
                halo.AddEllipse(-145,191,390,345);
                using(var light=new PathGradientBrush(halo){CenterColor=Color.FromArgb(144,255,229,176),
                    SurroundColors=new[]{Color.Transparent}}) g.FillEllipse(light,-145,191,390,345);
            }
            using(var sun=new SolidBrush(Color.FromArgb(255,242,200)))g.FillEllipse(sun,19,340,49,49);
            using(var cloud=new SolidBrush(Color.FromArgb(69,255,225,202)))
            {
                g.FillPolygon(cloud,new[]{new Point(0,190),new Point(108,208),new Point(43,203),new Point(75,210),new Point(0,205)});
                g.FillPolygon(cloud,new[]{new Point(434,241),new Point(260,287),new Point(347,262),new Point(307,269),new Point(434,221)});
                g.FillPolygon(cloud,new[]{new Point(0,315),new Point(138,320),new Point(0,319)});
            }
            using(var hill=new SolidBrush(Color.FromArgb(140,132,90,122)))
                g.FillPolygon(hill,new[]{new Point(0,408),new Point(66,395),new Point(290,420),new Point(434,382),
                    new Point(434,573),new Point(0,573)});
            Mill(g,388,414,.84f); Mill(g,349,418,.48f); Mill(g,16,426,.49f);
            using(var land=new GraphicsPath())
            using(var brush=new SolidBrush(Color.FromArgb(68,52,79)))
            {
                land.AddBezier(0,425,55,410,273,464,434,410);
                land.AddLine(434,410,434,573);land.AddLine(434,573,0,573);
                g.FillPath(brush,land);
            }
            using(var bottom=new LinearGradientBrush(new Rectangle(0,440,434,134),
                Color.FromArgb(0,33,29,52),Color.FromArgb(33,29,52),90f))g.FillRectangle(bottom,0,440,434,133);
            Feather(g,21,12,0,.85f);Feather(g,26,156,-11,.6f);
            Feather(g,352,111,72,.68f);Feather(g,388,223,-28,.36f);Feather(g,122,105,51,.38f);
            using(var pen=new Pen(Color.FromArgb(32,Ivory)))
            {
                g.DrawLine(pen,0,63,990,63);g.DrawLine(pen,0,573,990,573);
            }
            SunsetRenderer.DrawSymbol(g,"eye",26,601,18,Gold);
        }
    }
}
