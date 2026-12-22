using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;

namespace ShinkuPet
{
    internal sealed class GameEditor : Form
    {
        private static readonly Color Ink = Color.FromArgb(66,42,56);
        private static readonly Color Rose = Color.FromArgb(165,52,83);
        private static readonly Color Pink = Color.FromArgb(250,227,232);
        private static readonly Color Muted = Color.FromArgb(120,84,97);
        private readonly List<GameProfile> output;
        private readonly List<GameProfile> drafts = new List<GameProfile>();
        private readonly ListBox games = new ListBox();
        private readonly TextBox nameBox = new TextBox();
        private readonly ComboBox processBox = new ComboBox();
        private readonly Button[] slots = new Button[12];
        private readonly List<Button> shortcuts = new List<Button>();
        private readonly Button add, delete, browse;
        private readonly KeyButton capture = new KeyButton();
        private readonly Label count, status;
        private readonly bool labels;
        private readonly float scale;
        private readonly RadioButton[] directions = new RadioButton[3];
        private readonly CheckBox swap = new CheckBox();
        internal Facing.Mode GameFacing { get; private set; }
        internal bool ReverseDevices { get; private set; }
        private bool loading;
        private GameProfile active;

        public GameEditor(List<GameProfile> profiles, Bitmap typing, Icon icon, bool labels,
            Facing.Mode gameFacing=Facing.Mode.Auto, bool reverseDevices=true)
        {
            output = profiles;
            this.labels = labels;
            GameFacing = gameFacing;
            ReverseDevices = reverseDevices;
            foreach (var p in profiles) drafts.Add(new GameProfile(p.Name,p.ProcessName,p.Keys));
            SuspendLayout();
            Text = "配置游戏与按键 · 真红桌宠";
            Icon = icon;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            AutoScaleMode = AutoScaleMode.None;
            MaximizeBox = MinimizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.FromArgb(255,249,245);
            ForeColor = Ink;
            DoubleBuffered = true;
            Rectangle work = Screen.FromPoint(Cursor.Position).WorkingArea;
            const int widthPx=744, heightPx=592;
            using (Graphics g = Graphics.FromHwnd(IntPtr.Zero))
                scale = Math.Min(g.DpiX/96f,Math.Min((work.Width-36)/widthPx,(work.Height-72)/heightPx));
            scale = Math.Max(.86f,scale);
            Font = Face(14,false);
            ClientSize = new Size(Px(widthPx),Px(heightPx));
            Say("配置游戏与按键",20,12,460,34,22,Ink,true);
            Say("自动模式按前台程序切换。每款游戏最多显示 12 个键，鼠标单独反馈。",21,46,652,28,13,Muted,false);
            Place(new PictureBox { Image=typing, SizeMode=PictureBoxSizeMode.Zoom },646,5,76,76);
            Place(new Panel {BackColor=Pink},22,83,700,1);

            Say("游戏列表",20,93,114,34,15,Ink,true);
            ButtonAt("恢复预设",143,95,88,30,false,Restore);
            games.BorderStyle = BorderStyle.None;
            games.DrawMode = DrawMode.OwnerDrawFixed;
            games.ItemHeight = Px(47);
            games.IntegralHeight = false;
            games.AccessibleName = "游戏列表";
            games.DrawItem += DrawGame;
            games.SelectedIndexChanged += delegate { SelectDraft(); };
            Place(games,22,136,209,282);
            add = ButtonAt("＋ 添加游戏",22,429,122,34,false,AddGame);
            delete = ButtonAt("删除",152,429,79,34,false,DeleteGame);
            Say("游戏名称",255,94,458,32,14,Ink,true);
            nameBox.MaxLength = 48;
            nameBox.AccessibleName = "游戏名称";
            Place(nameBox,258,131,464,28);
            Say("游戏程序",255,164,82,30,14,Ink,true);
            Say("输入文件名，或从下拉列表选取运行中的程序",337,164,385,30,12,Muted,false);
            processBox.MaxLength = 512;
            processBox.AccessibleName = "游戏程序文件名";
            processBox.DropDownStyle = ComboBoxStyle.DropDown;
            processBox.DropDown += delegate { RefreshProcesses(); };
            Place(processBox,258,195,368,28);
            browse = ButtonAt("浏览…",634,193,88,30,false,Browse);
            nameBox.TextChanged += delegate { UpdateFields(); };
            processBox.TextChanged += delegate { UpdateFields(); };

            count = Say("",255,234,228,34,14,Ink,true);
            StyleButton(capture,"＋ 录入按键",572,234,150,33,true);
            capture.Record = delegate(string value) {
                string key = GameProfile.NormalizeKey(value);
                if (String.IsNullOrEmpty(key)) Warn("暂不支持这个键，请换一个。");
                else if (Array.IndexOf(active.Keys,key)>=0) Warn(key+" 已经在列表中。");
                else Toggle(key);
            };
            for (int i=0;i<slots.Length;i++)
            {
                int index = i;
                var button = ButtonAt("",258+(i%6)*78,278+(i/6)*39,73,33,false,
                    delegate { if(active!=null && index<active.Keys.Length) Toggle(active.Keys[index]); });
                slots[i] = button;
            }
            Say("常用键",255,357,72,28,14,Ink,true);
            Say("点击添加或移除，按上方顺序显示。",322,357,394,28,12,Muted,false);
            string[][] rows = {
                new[]{"W","A","S","D","Q","E","R","F","C","V"},
                new[]{"Shift","Ctrl","Space","Tab","←","↑","↓","→"}
            };
            for(int row=0;row<rows.Length;row++)
                for(int i=0;i<rows[row].Length;i++)
                {
                    string key = rows[row][i];
                    int x = row==0 ? i*47 : i<4 ? i*70 : 280+(i-4)*47;
                    int width = row==1 && i<4 ? 64 : 41;
                    var b = ButtonAt(key,258+x,390+row*39,width,33,false,delegate { Toggle(key); });
                    shortcuts.Add(b);
                }
            Place(new Panel {BackColor=Pink},22,477,700,1);
            Say("所有游戏",20,488,209,34,15,Ink,true);
            Say("朝向",255,488,50,34,14,Ink,true);
            string[] modes={"自动","朝左","朝右"};
            for(int i=0;i<directions.Length;i++)
            {
                var option=new RadioButton {
                    Text=modes[i], AccessibleName="游戏朝向 "+modes[i],
                    Appearance=Appearance.Button, FlatStyle=FlatStyle.Flat, Cursor=Cursors.Hand,
                    TextAlign=ContentAlignment.MiddleCenter, Font=Face(13,true),
                    BackColor=Pink, ForeColor=Rose
                };
                option.FlatAppearance.BorderSize=0;
                option.FlatAppearance.CheckedBackColor=Rose;
                option.CheckedChanged+=delegate { option.ForeColor=option.Checked?Color.White:Rose; };
                Place(option,306+i*78,489,76,32);
                directions[i]=option;
                option.Checked=i==(int)GameFacing;
            }
            swap.Text="键鼠对调";
            swap.Font=Face(14,true);
            swap.Cursor=Cursors.Hand;
            swap.Checked=ReverseDevices;
            Place(swap,602,488,120,34);
            Place(new Panel {BackColor=Pink},22,531,700,1);
            status = Say("",20,537,468,48,13,Muted,false);
            var cancel = ButtonAt("取消",514,544,80,35,false,delegate { DialogResult=DialogResult.Cancel; });
            cancel.DialogResult = DialogResult.Cancel;
            CancelButton = cancel;
            ButtonAt("保存配置",603,544,119,35,true,Apply);
            Refill(0);
            ResumeLayout(false);
        }

        private int Px(int value) { return (int)Math.Round(value*scale); }
        private Font Face(int size,bool bold)
        {
            return new Font("Microsoft YaHei UI",size*scale,bold ? FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel);
        }
        private void Place(Control control,int x,int y,int w,int h)
        {
            control.Bounds = new Rectangle(Px(x),Px(y),Px(w),Px(h));
            Controls.Add(control);
        }
        private Label Say(string text,int x,int y,int w,int h,int size,Color color,bool bold)
        {
            var label = new Label {Text=text,ForeColor=color,Font=Face(size,bold),TextAlign=ContentAlignment.MiddleLeft,UseMnemonic=false};
            Place(label,x,y,w,h);
            return label;
        }
        private void StyleButton(Button b,string text,int x,int y,int w,int h,bool primary)
        {
            b.FlatStyle = FlatStyle.Flat;
            b.FlatAppearance.BorderSize = 0;
            b.Text = text;
            b.Font = Face(13,true);
            b.UseMnemonic = false;
            b.ForeColor = primary ? Color.White : Rose;
            b.BackColor = primary ? Rose : Pink;
            b.Cursor = Cursors.Hand;
            Place(b,x,y,w,h);
        }
        private Button ButtonAt(string text,int x,int y,int w,int h,bool primary,Action action)
        {
            var b = new Button();
            StyleButton(b,text,x,y,w,h,primary);
            b.Click += delegate { action(); };
            return b;
        }
        private void DrawGame(object sender,DrawItemEventArgs e)
        {
            if(e.Index<0 || e.Index>=drafts.Count) return;
            var p = drafts[e.Index];
            bool selected = (e.State&DrawItemState.Selected)!=0;
            Rectangle r = e.Bounds;
            using(var bg = new SolidBrush(selected ? Pink:Color.White)) e.Graphics.FillRectangle(bg,r);
            if(selected) using(var line = new SolidBrush(Rose)) e.Graphics.FillRectangle(line,r.X,r.Y,Px(3),r.Height);
            var flags = TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine;
            var upper = new Rectangle(r.X+Px(9),r.Y+Px(2),r.Width-Px(16),Px(24));
            var lower = new Rectangle(upper.X,r.Y+Px(23),upper.Width,Px(20));
            using(var bold = Face(14,true))
                TextRenderer.DrawText(e.Graphics,String.IsNullOrWhiteSpace(p.Name) ? "新游戏":p.Name,bold,upper,selected?Rose:Ink,flags);
            string process = GameProfile.NormalizeProcess(p.ProcessName);
            using(var small = Face(12,false))
                TextRenderer.DrawText(e.Graphics,process==null ? "请选择程序" : process+".exe",small,lower,Muted,flags);
            e.DrawFocusRectangle();
        }

        private void Refill(int select)
        {
            loading=true;
            games.Items.Clear();
            foreach(var p in drafts) games.Items.Add(p.Name);
            games.SelectedIndex = Math.Min(drafts.Count-1,Math.Max(0,select));
            loading=false;
            SelectDraft();
        }
        private void SelectDraft()
        {
            if(loading) return;
            loading=true;
            int i=games.SelectedIndex;
            active=i<0 ? null : drafts[i];
            nameBox.Text=active==null ? "" : active.Name;
            processBox.Text=active==null ? "" : active.ProcessName;
            add.Enabled=drafts.Count<64;
            nameBox.Enabled=processBox.Enabled=delete.Enabled=browse.Enabled=active!=null;
            loading=false;
            ShowKeys();
        }
        private void UpdateFields()
        {
            if(loading || active==null) return;
            active.Name=nameBox.Text;
            active.ProcessName=processBox.Text;
            games.Invalidate();
            Hint();
        }
        private void Hint()
        {
            status.ForeColor=labels?Muted:Rose;
            status.Text=!labels ? "开启键盘互动后，可在「游戏模式」勾选「显示游戏键位」。" :
                active==null ? "添加游戏后可设置独立键位。" : "仅保存程序名和配置，不记录按键历史。";
        }
        private void Warn(string message)
        {
            status.Text=message;
            status.ForeColor=Rose;
        }
        private void ShowKeys()
        {
            var keys = active==null ? new string[0] : active.Keys;
            count.Text="显示按键    "+keys.Length+" / 12";
            capture.Enabled=active!=null && keys.Length<12;
            for(int i=0;i<12;i++)
            {
                var b=slots[i];
                b.Enabled=i<keys.Length;
                b.Text=b.Enabled?keys[i]:"·";
                b.AccessibleName=b.Enabled ? "移除 "+keys[i] : "空位";
                b.BackColor=b.Enabled ? Rose : Color.FromArgb(247,239,238);
                b.ForeColor=Color.White;
                b.Font = b.Font.Size==Px(13) && b.Text.Length<=6 ? b.Font : Face(b.Text.Length>8?10:b.Text.Length>6?11:13,true);
            }
            foreach(var b in shortcuts)
            {
                bool chosen=Array.IndexOf(keys,b.Text)>=0;
                b.BackColor=chosen?Pink:Color.White;
                b.ForeColor=chosen?Rose:Ink;
                b.Enabled=active!=null && (chosen||keys.Length<12);
            }
            Hint();
        }
        private void Toggle(string key)
        {
            if(active==null) return;
            var keys=new List<string>(active.Keys);
            if(!keys.Remove(key) && keys.Count<12) keys.Add(key);
            active.Keys=keys.ToArray();
            ShowKeys();
        }
        private void AddGame()
        {
            if(drafts.Count>=64) return;
            drafts.Add(new GameProfile("","",new[]{"W","A","S","D","Space","Shift"}));
            Refill(drafts.Count-1);
            nameBox.Focus();
        }
        private void DeleteGame()
        {
            int i=games.SelectedIndex;
            if(i<0) return;
            drafts.RemoveAt(i);
            Refill(i);
        }
        private void Restore()
        {
            if(MessageBox.Show(this,"恢复后会替换列表中所有游戏与键位。继续吗？","恢复预设",MessageBoxButtons.YesNo,
                MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.Yes) return;
            drafts.Clear();
            drafts.AddRange(GameProfile.Defaults());
            Refill(0);
        }
        private void RefreshProcesses()
        {
            string old=processBox.Text;
            var names=new SortedSet<string>(StringComparer.OrdinalIgnoreCase);
            int self;
            using(var current=Process.GetCurrentProcess()) self=current.Id;
            foreach(var process in Process.GetProcesses())
                using(process)
                {
                    try
                    {
                        if(process.Id!=self && process.MainWindowHandle!=IntPtr.Zero)
                            names.Add(process.ProcessName+".exe");
                    }
                    catch(InvalidOperationException) {}
                    catch(System.ComponentModel.Win32Exception) {}
                }
            loading=true;
            processBox.Items.Clear();
            foreach(var n in names) processBox.Items.Add(n);
            processBox.Text=old;
            loading=false;
        }
        private void Browse()
        {
            using(var file = new OpenFileDialog {Title="选择游戏主程序",Filter="游戏程序 (*.exe)|*.exe",RestoreDirectory=true})
                if(file.ShowDialog(this)==DialogResult.OK)
                {
                    processBox.Text=file.SafeFileName;
                    if(String.IsNullOrWhiteSpace(nameBox.Text)) nameBox.Text=GameProfile.NormalizeProcess(file.SafeFileName);
                }
        }
        private void Apply()
        {
            var list=new List<GameProfile>();
            var names=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for(int i=0;i<drafts.Count;i++)
            {
                var p=drafts[i];
                string exe=GameProfile.NormalizeProcess(p.ProcessName);
                string name=p.Name.Trim();
                string problem=null;
                if(name.Length==0 || name.Length>48 || Array.Exists(name.ToCharArray(),Char.IsControl))
                    problem="请填写游戏名称，最多 48 个字符。";
                else if(String.IsNullOrEmpty(exe)) problem="请选择游戏程序，或输入有效的文件名。";
                else if(!names.Add(exe)) problem="该游戏程序已在其他配置中使用。";
                else if(p.Keys.Length==0 || p.Keys.Length>12) problem="请为游戏选择 1 至 12 个按键。";
                if(problem!=null)
                {
                    games.SelectedIndex=i;
                    Warn(problem);
                    return;
                }
                list.Add(new GameProfile(name,exe,p.Keys));
            }
            output.Clear();
            output.AddRange(list);
            for(int i=0;i<directions.Length;i++)
                if(directions[i].Checked) GameFacing=(Facing.Mode)i;
            ReverseDevices=swap.Checked;
            DialogResult=DialogResult.OK;
        }

        // Receive just one key while this button owns focus. Never install a hook.
        private sealed class KeyButton : Button
        {
            public Action<string> Record;
            private bool armed;
            private void Arm(bool enabled)
            {
                armed=enabled;
                Text=enabled ? "请按一个键…" : "＋ 录入按键";
            }
            protected override void OnClick(EventArgs e)
            {
                base.OnClick(e);
                Focus();
                Arm(!armed);
            }
            protected override void OnLeave(EventArgs e)
            {
                Arm(false);
                base.OnLeave(e);
            }
            public override bool PreProcessMessage(ref Message msg)
            {
                if(armed && (msg.Msg==0x100 || msg.Msg==0x104))
                {
                    Arm(false);
                    var flags=(ushort)((msg.LParam.ToInt64()&0x1000000)!=0?2:0);
                    Record(InputMonitor.KeyName((ushort)msg.WParam.ToInt32(),flags));
                    return true;
                }
                return base.PreProcessMessage(ref msg);
            }
        }
    }
}
