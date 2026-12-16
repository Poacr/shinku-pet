using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace ShinkuPet
{
    internal sealed partial class Pet
    {
        private sealed class Palette : ProfessionalColorTable
        {
            private static readonly Color Cream=Color.FromArgb(255,250,248);
            private static readonly Color Pink=Color.FromArgb(252,226,232);
            private static readonly Color Line=Color.FromArgb(234,198,207);
            public override Color ToolStripDropDownBackground { get{return Cream;} }
            public override Color ImageMarginGradientBegin { get{return Cream;} }
            public override Color ImageMarginGradientMiddle { get{return Cream;} }
            public override Color ImageMarginGradientEnd { get{return Cream;} }
            public override Color MenuItemSelected { get{return Pink;} }
            public override Color MenuItemBorder { get{return Pink;} }
            public override Color CheckBackground { get{return Pink;} }
            public override Color CheckSelectedBackground { get{return Pink;} }
            public override Color MenuBorder { get{return Line;} }
            public override Color SeparatorDark { get{return Line;} }
            public override Color SeparatorLight { get{return Cream;} }
        }

        private ToolStripMenuItem padStatus;
        private ToolStripMenuItem Item(ToolStripItemCollection list,string name,Action click,bool marked=false)
        {
            var item=new ToolStripMenuItem(name);
            item.Checked=marked;
            item.Padding=new Padding(3,4,6,4);
            item.ForeColor=Color.FromArgb(68,43,59);
            if(click!=null)
                item.Click+=delegate
                {
                    if(closing || dialog) return;
                    BeginInvoke(new Action(delegate
                    {
                        if(closing || dialog) return;
                        motion.NoteInput(Now);
                        try {click(); if(!closing) Save();}
                        catch(Exception ex){MessageBox.Show(ex.Message,"真红桌宠",MessageBoxButtons.OK,MessageBoxIcon.Warning);}
                    }));
                };
            list.Add(item);
            return item;
        }

        private void BuildMenu()
        {
            menu.Font=new Font("Microsoft YaHei UI",10f);
            menu.Renderer=new ToolStripProfessionalRenderer(new Palette()){RoundedEdges=false};
            menu.ShowImageMargin=false;
            menu.ShowCheckMargin=true;
            menu.Opening+=delegate(object sender,System.ComponentModel.CancelEventArgs e)
            {
                if(dialog || closing){e.Cancel=true;return;}
                motion.NoteInput(Now);
                menuActive=true;
                input.ResetTracking();
                motion.Board.Set(motion.Board.Profile);
                var list=menu.Items;
                while(list.Count>0) list[0].Dispose();
                var dress=Item(list,"换装与二创主题…",Dress);
                dress.ForeColor=Color.FromArgb(170,51,85);
                GameMenu(list);
                var mailMenu=Item(list,"Outlook 来信提醒",null).DropDownItems;
                Item(mailMenu,"管理邮箱…",ManageMail);
                Item(mailMenu,"预览举信",delegate {
                    if(!Visible) ToggleVisible();
                    if(!motion.Board.Active) ShowLetter();
                }).Enabled=!motion.Board.Active;
                Item(list,"桌面眼珠跟随鼠标",delegate { prefs.MouseMotion=!prefs.MouseMotion; Wake(); },prefs.MouseMotion);
                var pad=Item(list,"手柄互动",null).DropDownItems;
                padStatus=Item(pad,"连接状态",null);
                padStatus.Enabled=false;
                UpdateStatus();
                pad.Add(new ToolStripSeparator());
                Item(pad,"自动检测并切换",delegate{prefs.Pad=!prefs.Pad;ResetInput();},prefs.Pad);
                Item(pad,"固定握柄",delegate{prefs.Fixed=!prefs.Fixed;Rebuild();},prefs.Fixed);
                Item(pad,demo<0?"试看手柄动作":"停止演示",delegate
                {
                    if(demo>=0){StopDemo();return;}
                    if(!Visible) ToggleVisible();
                    motion.Clear(Now);PassThrough(Through);demo=0;demoNext=Now;Wake();
                });
                var keys=Item(list,"键盘互动",null).DropDownItems;
                Item(keys,"显示键位气泡",delegate{SetKeyboard(true,true);},prefs.Keyboard && prefs.Labels);
                Item(keys,"只看敲键动作",delegate{SetKeyboard(true,false);},prefs.Keyboard && !prefs.Labels);
                Item(keys,"关闭键盘互动",delegate{SetKeyboard(false,false);},!prefs.Keyboard);
                Item(keys,"气泡会显示输入密码时的键名",null).Enabled=false;
                var sizes=Item(list,"桌宠大小",null).DropDownItems;
                foreach(int value in Preferences.Sizes)
                {
                    int size=value;
                    Item(sizes,size+" px"+(size==200?"  ·  默认":""),delegate{prefs.Size=size;Rebuild();},prefs.Size==size);
                }
                list.Add(new ToolStripSeparator());
                Item(list,"锁定位置",delegate{prefs.Locked=!prefs.Locked;},prefs.Locked);
                Item(list,"鼠标与触摸穿透",delegate
                {
                    prefs.Through=!prefs.Through;
                    PassThrough(Through);
                    if(prefs.Through) tray.ShowBalloonTip(2400,"已开启穿透","右键托盘里的真红可以关闭穿透。",ToolTipIcon.Info);
                    UpdateInput();
                },prefs.Through);
                Item(list,"开机自启动",delegate{Preferences.Startup=!Preferences.Startup;},Preferences.Startup);
                Item(list,"真红光标…",delegate{ShowPanel(delegate{using(var form=new CursorTool(art.Get(prefs.Outfit,"idle"),badge))form.ShowDialog();});});
                list.Add(new ToolStripSeparator());
                Item(list,prefs.Paused?"恢复输入互动":"暂停输入互动",delegate{prefs.Paused=!prefs.Paused;ResetInput();});
                Item(list,"移回主屏右下角",delegate{Home();if(!Visible)ToggleVisible();});
                Item(list,Visible?"隐藏真红":"唤回真红",ToggleVisible);
                Item(list,"退出桌宠",Close);
                e.Cancel=false;
            };
            menu.Closed+=delegate{menuActive=false;};
        }

        private void UpdateStatus()
        {
            if(padStatus==null || padStatus.IsDisposed) return;
            string label=demo>=0 ? "动作演示中" : !Visible || prefs.Paused ? "输入已暂停" :
                !prefs.Pad ? "自动检测已关闭" : input.ConnectedCount>0 ? "已连接 "+input.ConnectedCount+" 个手柄" : "等待连接 XInput 手柄";
            string status=label+"  ·  "+(motion.Board.Active?"游戏模式优先":motion.Fixed?"固定握柄":motion.UsingPad?"手柄模式":"键鼠模式");
            if(padStatus.Text!=status) padStatus.Text=status;
        }

        private void ResetInput()
        {
            StopDemo();
            input.ResetTracking();
            motion.Clear(Now);
            bubbles.Hide();
            UpdateInput();
            Wake();
        }

        private void SetKeyboard(bool enabled,bool labels)
        {
            prefs.Keyboard=enabled; prefs.Labels=labels; ResetInput();
        }

        private void ShowPanel(Action action)
        {
            dialog=true;
            ResetInput();
            try { action(); }
            finally
            {
                dialog=false;
                if(!closing) { motion.NoteInput(Now); UpdateInput(); Wake(); }
            }
        }

        private void Dress()
        {
            ShowPanel(delegate
            {
                var previews=new[]{art.Get(0,"idle"),art.Get(1,"idle"),art.Get(2,"idle"),
                    art.HasCustom?art.Get(3,"idle"):null,art.Get(4,"idle")};
                using(var form=new Wardrobe(previews,prefs.Outfit,prefs.Fixed,badge))
                {
                    if(form.ShowDialog()!=DialogResult.OK) return;
                    if(form.ExportPath!=null)
                    {
                        ThemeFile.Export(form.ExportPath,art.Export(form.Selection));
                        return;
                    }
                    if(form.ImportPath!=null)
                    {
                        var incoming=ThemeFile.Load(form.ImportPath);
                        try
                        {
                            Directory.CreateDirectory(Preferences.Folder);
                            ThemeFile.Export(Preferences.Custom,incoming);
                        }
                        catch {foreach(var frame in incoming.Values) frame.Dispose(); throw;}
                        art.SetCustom(incoming);
                    }
                    prefs.Outfit=form.Selection;
                    prefs.Fixed=form.FixedPad;
                }
                Rebuild();
                if(!Visible) ToggleVisible();
                motion.Play(motion.Holding ? "wink":"peek",Now,620);
            });
        }
    }
}
