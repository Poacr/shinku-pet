using System;
using System.Drawing;
using System.Windows.Forms;

namespace ShinkuPet
{
    internal sealed class ClickSettings : Form
    {
        private static readonly Color Rose = Color.FromArgb(165,52,83);
        private static readonly Color Pink = Color.FromArgb(250,227,232);
        private readonly CheckBox immediate = new CheckBox();
        private readonly Panel[] rows = new Panel[3];
        private readonly RadioButton[] defaults = new RadioButton[3];
        private readonly int[] selected = new int[3];

        public ClickSettings(Preferences prefs, Bitmap gesture, Icon icon)
        {
            SuspendLayout();
            Text="点击反馈频率 · 真红桌宠";
            Icon=icon;
            FormBorderStyle=FormBorderStyle.FixedDialog;
            StartPosition=FormStartPosition.CenterScreen;
            MaximizeBox=MinimizeBox=false;
            AutoScaleMode=AutoScaleMode.None;
            ClientSize=new Size(430,336);
            Font=new Font("Microsoft YaHei UI",10f);
            ForeColor=Color.FromArgb(66,42,56);
            BackColor=Color.FromArgb(255,249,245);
            Controls.Add(new Label {
                Text="点击反馈频率", Font=new Font(Font.FontFamily,15f,FontStyle.Bold),
                Bounds=new Rectangle(18,12,300,34), TextAlign=ContentAlignment.MiddleLeft
            });
            var description=new Label {
                Bounds=new Rectangle(19,47,310,28), ForeColor=Color.FromArgb(120,84,97)
            };
            Controls.Add(description);
            Controls.Add(new PictureBox { Image=gesture, SizeMode=PictureBoxSizeMode.Zoom,
                Bounds=new Rectangle(333,5,78,78), TabStop=false });
            Controls.Add(new Panel { Bounds=new Rectangle(22,84,386,1), BackColor=Pink });

            immediate.Text="无间隔（每次点击都响应）";
            immediate.Bounds=new Rectangle(22,93,300,34);
            immediate.ForeColor=Rose;
            immediate.Cursor=Cursors.Hand;
            immediate.Checked=prefs.ClickImmediate;
            Controls.Add(immediate);
            AddRow(0,"单击后",Preferences.SingleIntervals,prefs.ClickSingle);
            AddRow(1,"双击后",Preferences.DoubleIntervals,prefs.ClickDouble);
            AddRow(2,"连点 3 次及以上",Preferences.BurstIntervals,prefs.ClickBurst);
            immediate.CheckedChanged+=delegate { UpdateRows(description); };
            UpdateRows(description);

            var reset=ActionButton("恢复默认",22,100,DialogResult.None);
            reset.Click+=delegate
            {
                immediate.Checked=false;
                foreach(var option in defaults) option.Checked=true;
            };
            CancelButton=ActionButton("取消",222,88,DialogResult.Cancel);
            AcceptButton=ActionButton("确定",320,88,DialogResult.OK);
            using(var screen=Graphics.FromHwnd(IntPtr.Zero))
                Scale(new SizeF(screen.DpiX/96f,screen.DpiY/96f));
            ResumeLayout(false);
        }

        private void UpdateRows(Label description)
        {
            description.Text=immediate.Checked ? "左右键和两个侧键每次按下都重新播放动作。" :
                "从最后一次点击算起，间隔越长，抬手越少。";
            foreach(var row in rows) row.Enabled=!immediate.Checked;
        }

        private void AddRow(int row,string label,int[] values,int current)
        {
            // Separate containers make arrow-key selection independent in each row.
            var group=new Panel { Bounds=new Rectangle(20,139+row*45,390,36), AccessibleName=label };
            rows[row]=group;
            Controls.Add(group);
            group.Controls.Add(new Label {
                Bounds=new Rectangle(0,0,115,36), Text=label, TextAlign=ContentAlignment.MiddleLeft
            });
            for(int i=0;i<values.Length;i++)
            {
                int ms=values[i];
                string time=(ms/1000d).ToString("0.##")+" 秒";
                var option=new RadioButton {
                    Bounds=new Rectangle(120+i*90,0,88,36), Text=time, AccessibleName=label+" "+time,
                    Appearance=Appearance.Button, FlatStyle=FlatStyle.Flat, Cursor=Cursors.Hand,
                    TextAlign=ContentAlignment.MiddleCenter, BackColor=Pink, ForeColor=Rose
                };
                option.FlatAppearance.BorderSize=0;
                option.FlatAppearance.CheckedBackColor=Rose;
                option.EnabledChanged+=delegate
                {
                    option.FlatAppearance.CheckedBackColor=option.Enabled ? Rose : Color.FromArgb(229,207,215);
                };
                option.CheckedChanged+=delegate
                {
                    option.ForeColor=option.Checked ? Color.White : Rose;
                    if(option.Checked) selected[row]=ms;
                };
                group.Controls.Add(option);
                if(i==1) defaults[row]=option;
                option.Checked=ms==current;
            }
            if(selected[row]==0) defaults[row].Checked=true;
        }

        private Button ActionButton(string label,int x,int width,DialogResult result)
        {
            bool primary=result==DialogResult.OK;
            var button=new Button {
                Text=label, Bounds=new Rectangle(x,282,width,35), DialogResult=result,
                ForeColor=primary?Color.White:Rose, BackColor=primary?Rose:Pink,
                FlatStyle=FlatStyle.Flat, Cursor=Cursors.Hand
            };
            button.FlatAppearance.BorderSize=0;
            Controls.Add(button);
            return button;
        }

        internal void Apply(Preferences prefs)
        {
            prefs.ClickImmediate=immediate.Checked;
            prefs.ClickSingle=selected[0];
            prefs.ClickDouble=selected[1];
            prefs.ClickBurst=selected[2];
        }
    }
}
