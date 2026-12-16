using System;
using System.ComponentModel;
using System.Drawing;
using System.Reflection;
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
            var opening=typeof(ContextMenuStrip).GetMethod("OnOpening", BindingFlags.Instance | BindingFlags.NonPublic);
            for(int j=0;j<4;j++)
            {
                opening.Invoke(menu,new object[]{new CancelEventArgs()});
                if(menu.Items.Count<10 || padStatus==null) throw new Exception("Missing menu entries");
                menuActive=false;
            }
            Show();
            if(!Visible) throw new Exception("Window did not open");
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
    }
}
