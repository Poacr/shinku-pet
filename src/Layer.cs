using System;
using System.ComponentModel;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace ShinkuPet
{
    internal class Layer : Form
    {
        private bool transparent;
        public Layer(bool through)
        {
            transparent=through;
            FormBorderStyle=FormBorderStyle.None;
            StartPosition=FormStartPosition.Manual;
            ShowInTaskbar=false;
            TopMost=true;
            AutoScaleMode=AutoScaleMode.None;
        }
        protected override bool ShowWithoutActivation { get { return true; } }
        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams p=base.CreateParams;
                p.ExStyle |= 0x80000 | 0x08000000 | 0x80; // layered, no activate, tool window
                if (transparent) p.ExStyle|=0x20;
                return p;
            }
        }
        public void PassThrough(bool value)
        {
            if(transparent==value) return;
            transparent=value;
            UpdateStyles();
        }

        [StructLayout(LayoutKind.Sequential, Pack=1)]
        private struct Blend { public byte Op,Flags,Alpha,Format; }

        public void Present(Bitmap image,byte opacity=255)
        {
            IntPtr dc=CreateCompatibleDC(IntPtr.Zero);
            if(dc==IntPtr.Zero) throw new Win32Exception();
            IntPtr bitmap=IntPtr.Zero,old=IntPtr.Zero;
            try
            {
                bitmap=image.GetHbitmap(Color.FromArgb(0));
                old=SelectObject(dc,bitmap);
                var blend=new Blend {Alpha=opacity,Format=1};
                Size size=image.Size;
                Point dest=Location, src=Point.Empty;
                if(!UpdateLayeredWindow(Handle,IntPtr.Zero,ref dest,ref size,dc,ref src,0,ref blend,2))
                    throw new Win32Exception(Marshal.GetLastWin32Error());
            }
            finally
            {
                if(old!=IntPtr.Zero) SelectObject(dc,old);
                if(bitmap!=IntPtr.Zero) DeleteObject(bitmap);
                DeleteDC(dc);
            }
        }

        [DllImport("user32.dll",SetLastError=true)]
        private static extern bool UpdateLayeredWindow(IntPtr handle,IntPtr screen,ref Point position,ref Size size,
            IntPtr source,ref Point origin,int key,ref Blend blend,int flags);
        [DllImport("gdi32.dll")] private static extern IntPtr CreateCompatibleDC(IntPtr original);
        [DllImport("gdi32.dll")] private static extern bool DeleteDC(IntPtr dc);
        [DllImport("gdi32.dll")] private static extern IntPtr SelectObject(IntPtr dc,IntPtr obj);
        [DllImport("gdi32.dll")] private static extern bool DeleteObject(IntPtr obj);
    }
}
