using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace ShinkuPet
{
    internal static class InputTests
    {
        private static void Check(bool ok, string message)
        {
            if (!ok) throw new Exception("Input: " + message);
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
