using System;
using System.Linq;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace ShinkuPet
{
    internal sealed partial class Pet
    {
        [DllImport("user32.dll", EntryPoint="GetWindowLongW")]
        private static extern int ReadStyle(IntPtr h, int i);

        private void CheckTouchRelease()
        {
            var up=new MouseEventArgs(MouseButtons.Left,1,0,0,0);
            motion.Clear(0);
            motion.TouchStart=100;
            FinishTouch(329,true);
            if(motion.ActionName!="peek" || motion.Until!=839) throw new Exception("Short tap");

            // The mouse-up callback reads the window clock, unlike the timed cases below.
            if(!System.Threading.SpinWait.SpinUntil(()=>Now>=230,500))
                throw new Exception("Window clock did not reach the long press threshold");
            motion.Clear(0);
            motion.TouchStart=Now-230;
            OnMouseUp(up);
            if(motion.TouchStart!=-1 || motion.ActionName!="love" || motion.Until-motion.Activity!=970)
                throw new Exception("Mouse-up completes a long press");

            motion.Clear(0);
            motion.TouchStart=Now-230;
            OnMouseCaptureChanged(EventArgs.Empty);
            if(motion.TouchStart!=-1) throw new Exception("Capture change cancels the press");
            OnMouseUp(up);
            if(motion.ActionName!="") throw new Exception("Mouse-up after capture loss");

            // Polling saw the release first. The delayed mouse-up must not restart it.
            motion.TouchStart=1000;
            FinishTouch(1230,true);
            OnMouseUp(up);
            foreach(int outfit in new[]{0,1,2,Art.Christmas})
                if(motion.Pose(2199,outfit)!="love" || motion.Pose(2200,outfit)!="idle")
                    throw new Exception("Long press release duration for outfit "+outfit);

            motion.Clear(0);
            motion.TouchStart=100;
            FinishTouch(500,false);
            OnMouseUp(up);
            if(motion.TouchStart>=0 || motion.ActionName!="") throw new Exception("Lost capture");
            motion.TouchStart=600;
            motion.Dragging=true;
            FinishTouch(1000,true);
            if(motion.Dragging || motion.ActionName!="") throw new Exception("Drag release");

            motion.Pad("X",1100);
            motion.TouchStart=1200;
            FinishTouch(1300,true);
            if(!motion.Holding || motion.ActionName!="wink") throw new Exception("Short tap with pad");
            motion.TouchStart=1400;
            FinishTouch(1800,true);
            if(motion.Holding || motion.ActionName!="love") throw new Exception("Long press leaves automatic pad mode");
            motion.Fixed=true;
            motion.TouchStart=1900;
            FinishTouch(2300,true);
            if(!motion.Holding || motion.ActionName!="wink") throw new Exception("Keep fixed pad");
            motion.Fixed=false;

            motion.TouchStart=2400;
            ApplyGame(profiles[0],true,2500);
            OnMouseUp(up);
            if(motion.TouchStart>=0 || motion.ActionName!="" || motion.Pose(2700,0)!="type")
                throw new Exception("Game switch cancels long press");
            ApplyGame(null,true,Now);
        }

        internal void CheckWindow()
        {
            int mask=0x80000 | 0x08000000 | 0x80;
            if((ReadStyle(Handle,-20)&mask)!=mask) throw new Exception("Missing layered or no-activate style");
            PassThrough(true);
            if((ReadStyle(Handle,-20)&0x20)==0) throw new Exception("Pass-through on");
            PassThrough(false);
            if((ReadStyle(Handle,-20)&0x20)!=0) throw new Exception("Pass-through off");
            Show();
            timer.Stop();
            if(!Visible) throw new Exception("Window did not open");
            CheckMenus();
            motion.Key("H",Now,true);
            Draw();
            if(!bubbles.Visible || (ReadStyle(bubbles.Handle,-20)&0x20)==0)
                throw new Exception("Labels must pass through clicks");
            ToggleVisible();
            if(Visible || bubbles.Visible || motion.Bubbles.Count!=0) throw new Exception("Hide pet");
            ToggleVisible();
            if(!Visible || bubbles.Visible) throw new Exception("Recall pet");
            CheckTouchRelease();
            CheckGameWindow();
            Hide();
            timer.Stop();
        }

        private static ToolStripMenuItem Entry(ToolStripItemCollection list,string text)
        {
            return list.OfType<ToolStripMenuItem>().Single(item=>item.Text==text);
        }

        private static int CountEntries(ToolStripItemCollection list,string text)
        {
            return list.OfType<ToolStripMenuItem>().Sum(i=>(i.Text==text ? 1 : 0)+
                (i.HasDropDownItems ? CountEntries(i.DropDownItems,text) : 0));
        }

        private void CheckMenus()
        {
            var left=new MouseEventArgs(MouseButtons.Left,1,0,0,0);
            var right=new MouseEventArgs(MouseButtons.Right,1,0,0,0);
            prefs.Paused=false;
            PassThrough(false);
            OnMouseDown(left);
            OnMouseUp(left);
            if(menuActive || menu.Visible || motion.ActionName!="peek") throw new Exception("Left click must only interact");
            menu.Opacity=0;
            OnMouseUp(right);
            if(!menuActive || !menu.Visible) throw new Exception("Right click did not open menu");
            var wanted=new[]{"换装与主题","游戏模式","暂停互动","鼠标穿透","隐藏真红","设置"};
            if(!menu.Items.OfType<ToolStripMenuItem>().Select(i=>i.Text).SequenceEqual(wanted) || padStatus==null)
                throw new Exception("Compact pet menu");
            var settings=Entry(menu.Items,"设置").DropDownItems;
            if(settings.Count!=4 || CountEntries(menu.Items,"鼠标穿透")!=1 ||
                CountEntries(menu.Items,"移回主屏右下角")!=1) throw new Exception("Menu grouping");
#if SHINKU_CURSOR
            Entry(Entry(settings,"桌面").DropDownItems,"真红光标");
#endif
            using(var snapshot=new Bitmap(menu.Width,menu.Height))
            {
                menu.DrawToBitmap(snapshot,menu.ClientRectangle);
                snapshot.Save("build/sunset-menu.png",System.Drawing.Imaging.ImageFormat.Png);
            }
            menu.Close();
            Entry(menu.Items,"鼠标穿透").PerformClick();
            Application.DoEvents();
            if(!Through) throw new Exception("Pass-through switch");
            OnMouseUp(right);
            if(menuActive || menu.Visible) throw new Exception("Pass-through accepted pet right click");
            TrayClick(tray,left);
            if(!menu.Visible || CountEntries(menu.Items,"移回主屏右下角")!=0 ||
                CountEntries(menu.Items,"鼠标穿透")!=1 || !Entry(menu.Items,"鼠标穿透").Checked)
                throw new Exception("Pass-through tray menu");
            menu.Close();
            Entry(menu.Items,"隐藏真红").PerformClick();
            Application.DoEvents();
            if(Visible) throw new Exception("Hide via menu");
            OnMouseUp(right);
            if(menu.Visible) throw new Exception("Hidden pet opened menu");
            PrepareTrayMenu(tray,right);
            if(!menu.Items.OfType<ToolStripMenuItem>().Select(i=>i.Text).SequenceEqual(new[]{"唤回真红","退出桌宠"}))
                throw new Exception("Hidden tray actions");
            TrayClick(tray,left);
            if(!Visible || !Through || menu.Visible) throw new Exception("Tray-only wake lost pass-through");
            PrepareTrayMenu(tray,right);
            Entry(menu.Items,"鼠标穿透").PerformClick();
            Application.DoEvents();
            if(Through) throw new Exception("Tray could not turn off pass-through");
            for(int i=0;i<3;i++)
            {
                PrepareTrayMenu(tray,right);
                Entry(menu.Items,"移回主屏右下角");
                Entry(menu.Items,"退出桌宠");
            }
            prefs.Paused=true;
        }
    }
}
