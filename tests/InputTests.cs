using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using RawBody = ShinkuPet.InputMonitor.RawBody;

namespace ShinkuPet
{
    internal static class InputTests
    {
        private static void Check(bool ok, string message)
        {
            if (!ok) throw new Exception("Input: " + message);
        }

        private static void PacketTests()
        {
            Check(Marshal.SizeOf(typeof(RawBody)) == 24 &&
                Marshal.OffsetOf(typeof(RawBody), "MouseFlags").ToInt32() == 4 &&
                Marshal.OffsetOf(typeof(RawBody), "WheelDelta").ToInt32() == 6 &&
                Marshal.OffsetOf(typeof(RawBody), "X").ToInt32() == 12 &&
                Marshal.OffsetOf(typeof(RawBody), "Y").ToInt32() == 16, "RAWMOUSE layout");
            using (var input = new InputMonitor())
            {
                // Dispatch fabricated packets without registering any system devices.
                var events = new List<string>();
                Action<string,bool> collect = (key, down) => events.Add(key + (down ? "+" : "-"));
                input.KeyChanged += collect;
                input.MouseChanged += collect;
                input.MouseMoved += (dx,dy) => events.Add(dx + "/" + dy);
                var dev = new IntPtr(1);
                Action<ushort,ushort,ushort> keyEvent = (vk, scan, flags) =>
                    input.Dispatch(1, dev, new RawBody { VirtualKey=vk, MakeCode=scan, KeyFlags=flags });

                keyEvent(87, 17, 0);
                keyEvent(65, 30, 0);
                keyEvent(65, 30, 0);
                keyEvent(87, 17, 1);
                keyEvent(65, 30, 1);
                keyEvent(13, 28, 2);
                keyEvent(13, 28, 3);
                Check(String.Join(",", events) == "W+,A+,A+,W-,A-,Num Enter+,Num Enter-", "chords, repeat and break");
                events.Clear();
                keyEvent(16, 0x2a, 0);
                keyEvent(16, 0x36, 0);
                keyEvent(16, 0x2a, 1);
                keyEvent(17, 29, 2);
                keyEvent(17, 29, 0);
                keyEvent(17, 29, 3);
                keyEvent(16, 0x36, 1);
                keyEvent(17, 29, 1);
                Check(String.Join(",", events) == "Shift+,Ctrl+,Shift-,Ctrl-", "merge left and right modifiers");
                events.Clear();
                keyEvent(18, 56, 2);
                input.ResetTracking();
                keyEvent(18, 56, 3);
                Check(String.Join(",", events) == "Alt+,Alt-", "release after a profile switch");
                events.Clear();
                keyEvent(16, 0x2a, 2);
                keyEvent(17, 0x1d, 4);
                keyEvent(0xff, 1, 0);
                keyEvent(0xe5, 1, 0);
                keyEvent(0xe7, 1, 0);
                keyEvent(65, 0xff, 0);
                input.KeyboardEnabled = false;
                keyEvent(65, 30, 0);
                Check(events.Count == 0, "ignore fake keys, overrun, IME and disabled keyboard");
                input.Dispatch(0, dev, new RawBody { X=-7, Y=3, MouseFlags=0x155 });
                input.Dispatch(0, dev, new RawBody { MouseFlags=0x2aa });
                Check(String.Join(",",events) == "-7/3,left+,right+,middle+,x1+,x2+,left-,right-,middle-,x1-,x2-",
                    "mouse motion and all button edges in one packet");
                events.Clear();
                input.Dispatch(0, dev, new RawBody { WheelDelta=120, MouseFlags=0x400 });
                input.Dispatch(0, dev, new RawBody { WheelDelta=-15, MouseFlags=0x400 });
                input.Dispatch(0, dev, new RawBody { WheelDelta=120, MouseFlags=0x800 });
                input.Dispatch(0, dev, new RawBody { WheelDelta=-120, MouseFlags=0x800 });
                input.Dispatch(0, dev, new RawBody { MouseFlags=0x800 });
                Check(String.Join(",",events) == "wheelUp+,wheelDown+,wheelRight+,wheelLeft+", "signed wheel pulses");
                events.Clear();
                var p = new RawBody { X=25000, Y=48000, MotionFlags=1, MouseFlags=1 };
                input.Dispatch(0, dev, p);
                p.MouseFlags = 0;
                input.Dispatch(0, dev, p);
                p.Y -= 31;
                input.Dispatch(0, dev, p);
                p.MotionFlags = 3;
                p.X += 500;
                input.Dispatch(0, dev, p);
                p.X += 700;
                input.Dispatch(0, new IntPtr(2), p);
                input.ResetTracking();
                p.Y -= 100;
                input.Dispatch(0, new IntPtr(2), p);
                Check(String.Join(",",events) == "left+,0/-31", "absolute motion baseline and reset");
            }
        }

        public static void Run()
        {
            Check(InputMonitor.KeyName(65, 0) == "A", "letter");
            Check(InputMonitor.KeyName(49, 0) == "1", "number");
            Check(InputMonitor.KeyName(32, 0) == "Space", "space");
            Check(InputMonitor.KeyName(13, 2) == "Num Enter", "extended key");
            Check(InputMonitor.KeyName(17, 2) == "Ctrl", "right control");
            Check(InputMonitor.KeyName(65, 1) == null, "ignore release");
            Check(InputMonitor.KeyName(255, 0) == null, "ignore fake keys");

            var mouse = new List<string>();
            InputMonitor.EmitMouse(0x2A, mouse.Add); // button-up flags
            InputMonitor.EmitMouse(0x15, mouse.Add);
            InputMonitor.EmitMouse(0x400, mouse.Add);
            InputMonitor.EmitMouse(0x800, mouse.Add);
            Check(String.Join(",", mouse) == "left,right,middle,wheel,wheel", "mouse flags");
            PacketTests();

            Check(Marshal.SizeOf(typeof(PadState)) == 16, "XINPUT_STATE layout");
            var pad = new PadTracker();
            var neutral = new PadState();
            var held = new PadState { Buttons = 0x1104, RT = 180 };
            Check(pad.Update(0, false, neutral) == 0 && !pad.Connected, "empty slot");
            Check(pad.NextPoll == 500, "throttle disconnected slots");
            Check(pad.Update(500, true, held) == 0x21104 && pad.Connected, "simultaneous inputs");
            Check(pad.Update(516, true, held) == 0, "ignore hold");
            Check(pad.Update(535, false, neutral) == 0 && pad.Connected, "brief loss");
            Check(pad.Update(710, true, held) == 0, "no duplicate after reconnect");
            pad.Update(1909, false, neutral);
            Check(pad.Connected && pad.NextPoll == 1910, "grace period");
            pad.Update(1910, false, neutral);
            Check(!pad.Connected, "disconnect after 1.2 seconds");
            Check(pad.Update(2500, true, held) == 0x21104, "new session");
            pad.Reset();
            Check(!pad.Connected && pad.NextPoll == 0, "pause");
            Check(pad.Update(3000, true, new PadState { LX = 9000, LT = 15 }) == 0, "dead zone");
            Check(pad.Update(3020, true, new PadState { LX = -32768, RY = 29000, LT = 35 })
                == ((1u << 20) | (1u << 22) | (1u << 16)), "analog inputs");
            Check(pad.Update(3040, true, new PadState { LX = -23000, LY = -23500, LT = 25 }) == 0,
                "axis and trigger hysteresis");
            Check(pad.Update(3060, true, new PadState { LY = -32768, LT = 36 }) == (1u << 19),
                "direction change");
            Check(pad.Update(3080, true, new PadState { Buttons = 0x0CC0 }) == 0xC0,
                "stick clicks, reserved bits");
            Check(PadTracker.Names[6] == "LS" && PadTracker.Names[20] == "左摇杆←" &&
                PadTracker.Names[22] == "右摇杆↑", "stick labels");
        }
    }
}
