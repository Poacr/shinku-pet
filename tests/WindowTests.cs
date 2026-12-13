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
            CheckGameWindow();
            Hide();
            timer.Stop();
        }
    }
}
