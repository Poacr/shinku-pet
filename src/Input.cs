using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace ShinkuPet
{
    // Both WM_INPUT and the Forms timer run on the owner's UI thread. Raw Input
    // is non-exclusive. Never translate a key through the user's input method.
    internal sealed class InputMonitor : NativeWindow, IDisposable
    {
        public event Action<string,bool> KeyChanged;
        public event Action<string,bool> MouseChanged;
        public event Action<int,int> MouseMoved;
        public event Action<string> PadPressed;

        private readonly Timer timer = new Timer();
        private readonly Stopwatch clock = Stopwatch.StartNew();
        private readonly PadTracker[] pads = new PadTracker[4];
        private bool enabled, keyboardEnabled = true, keyboard, mouse, disposed;
        private bool xinputAvailable = true, sleeping;
        private int modifiers;
        private bool absolute;
        private IntPtr absoluteDevice;
        private int absoluteX, absoluteY, absoluteSpace;

        public InputMonitor()
        {
            timer.Tick += Poll;
            for (int i = 0; i < pads.Length; i++) pads[i] = new PadTracker();
        }

        public bool Available { get { return enabled && mouse && (!keyboardEnabled || keyboard); } }
        public int ConnectedCount { get; private set; }
        public bool Sleeping
        {
            get { return sleeping; }
            set
            {
                if(value==sleeping) return;
                sleeping=value;
                if(timer.Enabled) timer.Interval=PollInterval;
            }
        }
        private int PollInterval { get { return ConnectedCount>0 ? (sleeping?32:16) : (sleeping?1000:250); } }
        public bool KeyboardEnabled
        {
            get { return keyboardEnabled; }
            set
            {
                if (!value) modifiers = 0;
                keyboardEnabled = value;
                if (enabled) UpdateDevice(6, value, ref keyboard);
            }
        }

        public void SetEnabled(bool enabled, bool padEnabled)
        {
            if (disposed) return;
            if (!enabled) ResetTracking();
            this.enabled = enabled;
            if (enabled && Handle == IntPtr.Zero)
                CreateHandle(new CreateParams { Parent = new IntPtr(-3) }); // HWND_MESSAGE

            UpdateDevice(6, enabled && keyboardEnabled, ref keyboard);
            UpdateDevice(2, enabled, ref mouse);
            if (!enabled && Handle != IntPtr.Zero)
            {
                DestroyHandle();
                keyboard = mouse = false;
            }

            if (!enabled || !padEnabled || !xinputAvailable)
            {
                StopPolling();
            }
            else if (!timer.Enabled)
            {
                timer.Interval = 16;
                timer.Start();
                Poll(null, EventArgs.Empty);
            }
        }

        public void Dispose()
        {
            if (disposed) return;
            SetEnabled(false, false);
            timer.Dispose();
            disposed = true;
        }

        private void StopPolling()
        {
            timer.Stop();
            foreach (PadTracker pad in pads) pad.Reset();
            ConnectedCount = 0;
        }

        private void Poll(object sender, EventArgs e)
        {
            long now = clock.ElapsedMilliseconds;
            uint pressed = 0;
            int count = 0;
            for (int i = 0; i < pads.Length; i++)
            {
                PadTracker pad = pads[i];
                if (now >= pad.NextPoll)
                {
                    PadState state;
                    bool ok;
                    try { ok = XInputGetState(i, out state) == 0; }
                    catch (DllNotFoundException) { xinputAvailable = false; StopPolling(); return; }
                    catch (EntryPointNotFoundException) { xinputAvailable = false; StopPolling(); return; }
                    pressed |= pad.Update(now, ok, state);
                }
                if (pad.Connected) count++;
            }
            ConnectedCount = count;
            timer.Interval = PollInterval;
            Action<string> emit = PadPressed;
            if (emit == null) return;
            for (int i = 0; pressed != 0 && timer.Enabled; i++, pressed >>= 1)
                if ((pressed & 1) != 0) emit(PadTracker.Names[i]);
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct RawDevice
        {
            public ushort Page, Usage;
            public uint Flags;
            public IntPtr Target;
        }

        private void UpdateDevice(ushort usage, bool active, ref bool registered)
        {
            if (active == registered) return;
            RawDevice device = new RawDevice {
                Page = 1, Usage = usage,
                Flags = active ? 0x100u : 1u, // RIDEV_INPUTSINK / RIDEV_REMOVE
                Target = active ? Handle : IntPtr.Zero
            };
            if (RegisterRawInputDevices(ref device, 1, (uint)Marshal.SizeOf(typeof(RawDevice))))
                registered = active;
        }

        [StructLayout(LayoutKind.Explicit, Size = 24)]
        internal struct RawBody
        {
            [FieldOffset(0)] public ushort MakeCode;
            [FieldOffset(2)] public ushort KeyFlags;
            [FieldOffset(6)] public ushort VirtualKey;
            [FieldOffset(0)] public ushort MotionFlags;
            [FieldOffset(4)] public ushort MouseFlags;
            [FieldOffset(6)] public short WheelDelta;
            [FieldOffset(12)] public int X;
            [FieldOffset(16)] public int Y;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct RawPacket
        {
            public uint Type, Size;
            public IntPtr Device, Param;
            public RawBody Body;
        }

        private static readonly uint HeaderSize = (uint)Marshal.OffsetOf(typeof(RawPacket), "Body").ToInt32();
        private static readonly uint PacketSize = (uint)Marshal.SizeOf(typeof(RawPacket));

        protected override void WndProc(ref Message message)
        {
            if (message.Msg == 0xFF && enabled) // WM_INPUT
            {
                uint size = PacketSize;
                RawPacket packet;
                uint bytes = GetRawInputData(message.LParam, 0x10000003, out packet, ref size, HeaderSize);
                if (bytes <= PacketSize && ((keyboard && packet.Type == 1 && bytes >= HeaderSize + 16)
                    || (mouse && packet.Type == 0 && bytes >= HeaderSize + 24)))
                    Dispatch(packet.Type, packet.Device, packet.Body);
            }
            base.WndProc(ref message);
        }

        public void ResetTracking()
        {
            modifiers = 0;
            absolute = false;
        }

        private static readonly string[] Buttons = { "left", "right", "middle", "x1", "x2" };

        internal void Dispatch(uint type, IntPtr device, RawBody body)
        {
            if (type == 1)
            {
                if (keyboardEnabled && KeyChanged != null) DispatchKey(body);
                return;
            }
            if (type != 0) return;
            int x = body.X, y = body.Y;
            if ((body.MotionFlags & 1) != 0)
            {
                // Absolute coordinates are normalized to 0..65535. A device or
                // coordinate-space change starts a new baseline, never a jump.
                int space = body.MotionFlags & 2;
                if (absolute && absoluteDevice == device && absoluteSpace == space
                    && (body.MotionFlags & 4) == 0)
                {
                    x -= absoluteX;
                    y -= absoluteY;
                }
                else x = y = 0;
                absolute = true;
                absoluteDevice = device;
                absoluteSpace = space;
                absoluteX = body.X;
                absoluteY = body.Y;
            }
            else if (absolute && absoluteDevice == device) absolute = false;
            if ((x != 0 || y != 0) && MouseMoved != null) MouseMoved(x, y);

            int flags = body.MouseFlags;
            Action<string,bool> emit = MouseChanged;
            if (flags == 0 || emit == null) return;
            for (int i = 0; i < Buttons.Length; i++)
            {
                if ((flags & (1 << (2*i))) != 0) emit(Buttons[i], true);
                if ((flags & (2 << (2*i))) != 0) emit(Buttons[i], false);
            }
            if (body.WheelDelta == 0) return;
            if ((flags & 0x400) != 0) emit(body.WheelDelta > 0 ? "wheelUp" : "wheelDown", true);
            if ((flags & 0x800) != 0) emit(body.WheelDelta > 0 ? "wheelRight" : "wheelLeft", true);
        }

        private void DispatchKey(RawBody body)
        {
            int flags = body.KeyFlags;
            ushort vk = body.VirtualKey;
            bool down = (flags & 1) == 0;
            // Ignore keyboard overrun, IME packets and synthetic modifier
            // prefixes in the Print Screen and Pause sequences.
            if (body.MakeCode == 0xff || vk == 0xe5 || vk == 0xe7) return;
            string name = KeyName(vk, (ushort)(flags & ~1));
            if (name == null) return;
            int pair = 0, bit = 0;
            bool extended = (flags & 2) != 0;
            switch (name)
            {
                case "Shift":
                    if (extended) return;
                    pair = 3;
                    bit = vk == (int)Keys.RShiftKey || body.MakeCode == 0x36 ? 2 : 1;
                    break;
                case "Ctrl":
                    if ((flags & 4) != 0) return;
                    pair = 12;
                    bit = vk == (int)Keys.RControlKey || extended ? 8 : 4;
                    break;
                case "Alt":
                    pair = 48;
                    bit = vk == (int)Keys.RMenu || extended ? 32 : 16;
                    break;
                case "Win":
                    pair = 192;
                    bit = vk == (int)Keys.RWin ? 128 : 64;
                    break;
            }
            if (pair != 0)
            {
                // A shared keycap must remain lit while either side is held.
                bool held = (modifiers & pair) != 0;
                modifiers = down ? modifiers | bit : modifiers & ~bit;
                // Deliver the last release even if a profile switch reset the
                // tracker inside the original down callback.
                if (down ? held : (modifiers & pair) != 0) return;
            }
            KeyChanged(name, down);
        }

        internal static void EmitMouse(ushort flags, Action<string> emit)
        {
            if (emit == null) return;
            for (int i = 0; i < Buttons.Length; i++)
                if ((flags & (1 << (2*i))) != 0) emit(Buttons[i]);
            if ((flags & 0xC00) != 0) emit("wheel"); // vertical or horizontal
        }

        internal static string KeyName(ushort vk, ushort flags)
        {
            if ((flags & 1) != 0 || vk == 0 || vk >= 255) return null;
            if (vk >= 0x30 && vk <= 0x39) return ((char)vk).ToString();
            if (vk >= 0x41 && vk <= 0x5A) return ((char)vk).ToString();
            if (vk >= 0x60 && vk <= 0x69) return "Num " + (vk - 0x60);
            switch ((Keys)vk)
            {
                case Keys.ControlKey: case Keys.LControlKey: case Keys.RControlKey: return "Ctrl";
                case Keys.ShiftKey: case Keys.LShiftKey: case Keys.RShiftKey: return "Shift";
                case Keys.Menu: case Keys.LMenu: case Keys.RMenu: return "Alt";
                case Keys.LWin: case Keys.RWin: return "Win";
                case Keys.Return: return (flags & 2) != 0 ? "Num Enter" : "Enter";
                case Keys.Back: return "Backspace";
                case Keys.Escape: return "Esc";
                case Keys.Capital: return "Caps Lock";
                case Keys.Snapshot: return "PrtSc";
                case Keys.Next: return "PgDn";
                case Keys.Prior: return "PgUp";
                case Keys.Left: return "←";
                case Keys.Right: return "→";
                case Keys.Up: return "↑";
                case Keys.Down: return "↓";
                case Keys.Add: return "Num +";
                case Keys.Subtract: return "Num -";
                case Keys.Multiply: return "Num *";
                case Keys.Divide: return "Num /";
                case Keys.Decimal: return "Num .";
                case Keys.OemPeriod: return ".";
                case Keys.Oemcomma: return ",";
                case Keys.OemMinus: return "-";
                case Keys.Oemplus: return "=";
                case Keys.Oem1: return ";";
                case Keys.Oem2: return "/";
                case Keys.Oem3: return "\x60";
                case Keys.Oem4: return "[";
                case Keys.Oem5: return "\\";
                case Keys.Oem6: return "]";
                case Keys.Oem7: return "'";
                default: return Enum.GetName(typeof(Keys), (int)vk);
            }
        }

        [DllImport("user32.dll")]
        private static extern bool RegisterRawInputDevices(ref RawDevice device, uint count, uint size);
        [DllImport("user32.dll")]
        private static extern uint GetRawInputData(IntPtr handle, uint command, out RawPacket data,
                                                   ref uint size, uint headerSize);
        [DllImport("xinput1_4.dll")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        private static extern uint XInputGetState(int index, out PadState state);
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct PadState
    {
        public uint Packet;
        public ushort Buttons;
        public byte LT, RT;
        public short LX, LY, RX, RY;
    }

    // One tracker per XInput slot. Retain the previous edge state during a brief
    // disconnect, so reconnecting with a button held cannot create a second tap.
    internal sealed class PadTracker
    {
        internal static readonly string[] Names = {
            "方向键↑", "方向键↓", "方向键←", "方向键→", "Start", "Back", "LS", "RS",
            "LB", "RB", null, null, "A", "B", "X", "Y", "LT", "RT",
            "左摇杆↑", "左摇杆↓", "左摇杆←", "左摇杆→",
            "右摇杆↑", "右摇杆↓", "右摇杆←", "右摇杆→"
        };
        public bool Connected { get; private set; }
        public long NextPoll { get; private set; }
        private long lastSeen;
        private uint previous;

        public void Reset()
        {
            Connected = false;
            NextPoll = lastSeen = previous = 0;
        }

        public uint Update(long now, bool ok, PadState state)
        {
            if (now - lastSeen >= 1200) Reset();
            if (!ok)
            {
                NextPoll = Connected ? Math.Min(lastSeen + 1200, now + 80) : now + 500;
                return 0;
            }
            Connected = true;
            lastSeen = NextPoll = now;
            uint current = state.Buttons & 0xF3FFu;
            if (state.LT > ((previous & (1u << 16)) == 0 ? 30 : 20)) current |= 1u << 16;
            if (state.RT > ((previous & (1u << 17)) == 0 ? 30 : 20)) current |= 1u << 17;
            current |= Stick(state.LX, state.LY, (previous >> 18) & 15) << 18;
            current |= Stick(state.RX, state.RY, (previous >> 22) & 15) << 22;
            uint down = current & ~previous;
            previous = current;
            return down;
        }

        // Separate engagement and release thresholds reject stick drift. Retain
        // the dominant axis near diagonals to avoid flickering left/up/left.
        private static uint Stick(int x, int y, uint previous)
        {
            int ax = Math.Abs(x), ay = Math.Abs(y);
            if (Math.Max(ax, ay) < (previous == 0 ? 12000 : 8500)) return 0;
            bool horizontal = Math.Abs(ax - ay) < 1800 && previous != 0
                ? (previous & 12) != 0 : ax > ay;
            if (horizontal) return x < 0 ? 4u : 8u;
            return y < 0 ? 2u : 1u;
        }
    }
}
