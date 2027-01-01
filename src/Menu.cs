using System;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace ShinkuPet
{
    internal sealed partial class Pet
    {
        private readonly SunsetRenderer sunset = new SunsetRenderer();
        private ToolStripMenuItem padStatus;

        [DllImport("user32.dll")]
        private static extern bool SetForegroundWindow(IntPtr handle);

        // The layered pet itself never activates. A manually opened popup
        // needs foreground ownership so a click in another app dismisses it.
        private void ShowPopup(bool fromTray)
        {
            PopulateMenu(fromTray);
            menu.Show(Control.MousePosition,fromTray ? ToolStripDropDownDirection.AboveLeft : ToolStripDropDownDirection.BelowRight);
            if(!smoke && menu.Visible) SetForegroundWindow(menu.Handle);
        }
        // NotifyIcon owns right-click routing and foreground activation. The
        // menu must already have its final dimensions when Windows positions it.
        private void PrepareTrayMenu(object sender, MouseEventArgs e)
        {
            if(e.Button==MouseButtons.Right && !dialog && !closing && !menuActive) PopulateMenu(true);
        }

        private void TrayClick(object sender, MouseEventArgs e)
        {
            if(e.Button!=MouseButtons.Left || dialog || closing || menuActive) return;
            if(!Visible) ToggleVisible();
            else ShowPopup(true);
        }

        private void ShowPetMenu()
        {
            if(menuActive || !Visible || Suppressed || Through || dialog || closing) return;
            ShowPopup(false);
        }

        private ToolStripMenuItem Item(ToolStripItemCollection list,string name,string symbol,Action click,
            bool marked=false,bool toggle=false,string detail=null,bool accent=false)
        {
            var item=new ToolStripMenuItem(name) { Checked=marked };
            sunset.Style(item,symbol,detail,toggle,accent);
            if(click!=null)
            {
                // Ignore stale commands after a tray hide/show or a different dialog.
                bool visibleAtOpen=Visible;
                item.Click+=delegate
                {
                    if(closing || dialog) return;
                    BeginInvoke(new Action(delegate
                    {
                        if(closing || dialog || visibleAtOpen!=Visible) return;
                        motion.NoteInput(Now);
                        try {click(); if(!closing) Save();}
                        catch(Exception ex){MessageBox.Show(ex.Message,"真红桌宠",MessageBoxButtons.OK,MessageBoxIcon.Warning);}
                    }));
                };
            }
            list.Add(item);
            return item;
        }

        private void BuildMenu()
        {
            menu.Opening+=delegate(object sender,System.ComponentModel.CancelEventArgs e)
            {
                if(dialog || closing){e.Cancel=true;return;}
                // Accessibility tools can open a tray menu without MouseDown.
                if(!prepared || menuForHidden==Visible) PopulateMenu(true);
                prepared=false;
                motion.NoteInput(Now);
                input.ResetTracking();
                motion.Board.Set(motion.Board.Profile);
                menuActive=true;
                e.Cancel=false;
            };
            menu.Closed+=delegate{menuActive=false;};
        }

        private void StyleTree(ToolStripDropDown parent)
        {
            foreach(ToolStripItem row in parent.Items)
            {
                var item=row as ToolStripMenuItem;
                if(item!=null && item.HasDropDownItems) StyleTree(item.DropDown);
            }
            sunset.Style(parent);
        }

        private bool prepared, menuForHidden;
        private void PopulateMenu(bool fromTray)
        {
            menuForHidden=!Visible;
            var list=menu.Items;
            padStatus=null;
            menu.SuspendLayout();
            try
            {
                while(list.Count>0) list[0].Dispose();
                if(!Visible)
                {
                    if(!fromTray) return;
                    Item(list,"唤回真红","sunrise",ToggleVisible,accent:true);
                    list.Add(new ToolStripSeparator());
                    Item(list,"退出桌宠","power",Close);
                }
                else
                {
                    OutfitMenu(list);
                    GameMenu(list);
                    list.Add(new ToolStripSeparator());
                    Item(list,prefs.Paused?"恢复互动":"暂停互动",prefs.Paused?"play":"pause",
                        delegate {prefs.Paused=!prefs.Paused;ResetInput();},accent:prefs.Paused);
                    Item(list,"鼠标穿透","mouse-pointer-2",delegate
                    {
                        prefs.Through=!prefs.Through;
                        PassThrough(Through);
                        UpdateInput();
                    },Through,true);
                    Item(list,"隐藏真红","eye-off",ToggleVisible);
                    if(fromTray) AddHome(list);
                    list.Add(new ToolStripSeparator());
                    SettingsMenu(list);
                    if(fromTray) Item(list,"退出桌宠","power",Close);
                }
                StyleTree(menu);
                prepared=true;
            }
            finally {menu.ResumeLayout(true);}
        }

        private void AddHome(ToolStripItemCollection list)
        {
            if(Visible && !Suppressed && !Through)
                Item(list,"移回主屏右下角","move-down-right",delegate {if(Visible && !Suppressed && !Through) Home();});
        }

        private void OutfitMenu(ToolStripItemCollection list)
        {
            var looks=Item(list,"换装与主题","shirt",null,detail:Wardrobe.Names[prefs.Outfit],accent:true).DropDownItems;
            foreach(int id in Wardrobe.Order)
            {
                if(id==3 && !art.HasCustom) continue;
                int selected=id;
                Item(looks,Wardrobe.Names[id],"smile",delegate
                {
                    prefs.Outfit=selected;
                    art.PrepareReactions(prefs.Outfit);
                    Rebuild();
                    motion.Play(motion.Holding?"wink":"peek",Now,620);
                },selected==prefs.Outfit);
            }
            looks.Add(new ToolStripSeparator());
            if(prefs.Outfit==2)
            {
                Item(looks,"贝雷帽","beret",delegate {SetCasualBeret(!prefs.CasualBeret);},prefs.CasualBeret,true);
                Item(looks,"私服眼镜","glasses",delegate {SetCasualGlasses(!prefs.CasualGlasses);},prefs.CasualGlasses,true);
            }
            Item(looks,"衣橱与二创主题…","folder",Dress);
        }

        private void SetCasualBeret(bool enabled)
        {
            if(prefs.Outfit!=2 || prefs.CasualBeret==enabled) return;
            prefs.CasualBeret=art.CasualBeret=enabled;
            art.PrepareReactions(2);
            if(Visible) Draw(true);
            Wake();
        }

        private void SettingsMenu(ToolStripItemCollection root)
        {
            var settings=Item(root,"设置","settings-2",null).DropDownItems;
            var desktop=Item(settings,"桌面","monitor",null).DropDownItems;
            var sizes=Item(desktop,"桌宠大小","scaling",null,detail:prefs.Size+" px").DropDownItems;
            foreach(int value in Preferences.Sizes)
            {
                int size=value;
                Item(sizes,size+" px"+(size==200?"  ·  默认":""),"scaling",delegate{prefs.Size=size;Rebuild();},prefs.Size==size);
            }
            Item(desktop,"锁定位置","lock-keyhole",delegate{prefs.Locked=!prefs.Locked;},prefs.Locked,true);
            Item(desktop,"全屏视频与演示时避让","monitor",delegate
            {
                prefs.Cinema=!prefs.Cinema;
                nextCinemaCheck=0;
                SyncCinema(Now);
            },prefs.Cinema,true);
            AddDesktopOptions(desktop);
            Item(desktop,"开机自启动","power",delegate{Preferences.Startup=!Preferences.Startup;},Preferences.Startup,true);
            AddHome(desktop);
#if SHINKU_CURSOR
            desktop.Add(new ToolStripSeparator());
            Item(desktop,"真红光标","mouse-pointer",delegate{ShowPanel(delegate{CursorTool.Show(this);});},accent:true);
#endif
            var keys=Item(settings,"键鼠","keyboard",null).DropDownItems;
            Item(keys,"眼珠跟随鼠标","eye",delegate { prefs.MouseMotion=!prefs.MouseMotion; Wake(); },prefs.MouseMotion,true);
            Item(keys,"点击反馈频率…","mouse",delegate
            {
                ShowPanel(delegate
                {
                    using(var editor=new ClickSettings(prefs,art.Get(prefs.Outfit,"left"),badge))
                        if(editor.ShowDialog()==DialogResult.OK) editor.Apply(prefs);
                });
            });
            keys.Add(new ToolStripSeparator());
            Item(keys,"显示键位气泡","keyboard",delegate{SetKeyboard(true,true);},prefs.Keyboard && prefs.Labels);
            Item(keys,"只看敲键动作","keyboard",delegate{SetKeyboard(true,false);},prefs.Keyboard && !prefs.Labels);
            Item(keys,"关闭键盘互动","power",delegate{SetKeyboard(false,false);},!prefs.Keyboard);
            var pad=Item(settings,"手柄","gamepad-2",null).DropDownItems;
            padStatus=Item(pad,"连接状态","gamepad-2",null);
            padStatus.Enabled=false;
            UpdateStatus();
            pad.Add(new ToolStripSeparator());
            Item(pad,"自动检测并切换","gamepad-2",delegate{prefs.Pad=!prefs.Pad;ResetInput();},prefs.Pad,true);
            Item(pad,"固定握柄","hand",delegate{prefs.Fixed=!prefs.Fixed;Rebuild();},prefs.Fixed,true);
            Item(pad,demo<0?"试看手柄动作":"停止演示","play",delegate
            {
                if(demo>=0){StopDemo();return;}
                motion.Clear(Now);PassThrough(Through);demo=0;demoNext=Now;Wake();
            });
            var mailMenu=Item(settings,"来信","mail",null).DropDownItems;
            Item(mailMenu,"管理邮箱…","mail",ManageMail);
            Item(mailMenu,"预览举信","mail-open",delegate {
                if(!motion.Board.Active) ShowLetter();
            }).Enabled=!motion.Board.Active;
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
            if(cinema && !sessionLocked) SetSuppression(false,false);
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
                var centre=new Point(Left+Width/2,Top+Height/2);
                var monitor=Screen.FromPoint(centre).Bounds;
                bool right=WardrobePlayer.AutoRight(centre,monitor,facing.Right);
                using(var form=new Wardrobe(art,prefs,right,badge))
                {
                    if(form.ShowDialog()!=DialogResult.OK) return;
                    if(form.Imported)
                    {
                        var incoming=form.CopyCustom();
                        try
                        {
                            Directory.CreateDirectory(Preferences.Folder);
                            ThemeFile.Export(Preferences.Custom,incoming);
                        }
                        catch {foreach(var frame in incoming.Values) frame.Dispose(); throw;}
                        art.SetCustom(incoming);
                    }
                    form.Apply(prefs);
                    art.CasualGlasses=prefs.CasualGlasses;
                    art.CasualBeret=prefs.CasualBeret;
                    art.PrepareReactions(prefs.Outfit);
                }
                Rebuild();
                motion.Play(motion.Holding ? "wink":"peek",Now,620);
            });
        }
    }
}
