using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

// Dev-only checks, run from the command line:
//   CrabScrub.exe --selftest   logic checks, instant, no real input
//   CrabScrub.exe --e2e        injects real keys/mouse to verify blocking, timeout and Esc hold (~7s, briefly blocks input)
//   CrabScrub.exe --shot <ar|en> <main|cleaning|done|settings> <out.png>
// Exit code 0 = pass; on failure the reason is in %TEMP%\crabscrub-selftest.txt
static class SelfTest
{
    [StructLayout(LayoutKind.Sequential)] struct MOUSEINPUT { public int dx, dy; public uint mouseData, dwFlags, time; public IntPtr dwExtraInfo; }
    [StructLayout(LayoutKind.Sequential)] struct KEYBDINPUT { public ushort wVk, wScan; public uint dwFlags, time; public IntPtr dwExtraInfo; }
    [StructLayout(LayoutKind.Explicit)] struct INPUTUNION { [FieldOffset(0)] public MOUSEINPUT mi; [FieldOffset(0)] public KEYBDINPUT ki; }
    [StructLayout(LayoutKind.Sequential)] struct INPUT { public uint type; public INPUTUNION u; }
    [DllImport("user32.dll", SetLastError = true)] static extern uint SendInput(uint n, INPUT[] inputs, int size);

    static int Fail(string why)
    {
        try { File.WriteAllText(Path.Combine(Path.GetTempPath(), "crabscrub-selftest.txt"), why); } catch { }
        return 1;
    }

    public static int Logic()
    {
        bool kb = Program.LockKeyboard, ms = Program.LockMouse, tc = Program.LockTouch;
        string lang = Loc.Current;
        int dur = Config.Duration; bool notify = Config.Notify;
        try
        {
            if (!Program.InstallHooks()) return Fail("hooks did not install");
            if (!Program.RemoveHooks()) return Fail("hooks did not remove");
            if (Program.ShouldUnlock(-1, 999999)) return Fail("ShouldUnlock: Esc up");
            if (Program.ShouldUnlock(1000, 2000)) return Fail("ShouldUnlock: too early");
            if (!Program.ShouldUnlock(1000, 1000 + Program.HoldToUnlockMs)) return Fail("ShouldUnlock: held 3s");
            if (!Program.IsTouch(0xFF515780) || Program.IsTouch(0) || Program.IsTouch(0x12345678)) return Fail("IsTouch");
            foreach (string row in BuddyForm.Sprite) if (row.Length != BuddyForm.Sprite[0].Length) return Fail("sprite rows differ");

            var bad = Loc.Mismatches();
            if (bad.Count > 0) return Fail("localization: " + string.Join("; ", bad.ToArray()));
            foreach (int p in Config.Presets) if (Loc.T("dur." + p) == "dur." + p) return Fail("missing preset label " + p);
            if (Config.FormatTime(65) != "1:05" || Config.FormatTime(600) != "10:00") return Fail("FormatTime");
            if (Config.Clamp(1) != Config.MinSeconds || Config.Clamp(99999) != Config.MaxSeconds) return Fail("Clamp");

            // hook decisions, called directly with fake structs
            IntPtr key = Marshal.AllocHGlobal(32), mouse = Marshal.AllocHGlobal(64);
            try
            {
                for (int i = 0; i < 64; i++) Marshal.WriteByte(mouse, i, 0);
                Marshal.WriteInt32(key, 0x87);
                int extraOff = IntPtr.Size == 8 ? 24 : 20;
                Program.LockKeyboard = Program.LockMouse = Program.LockTouch = true;
                Program.Start(60);
                if (Program.KeyboardHook(0, (IntPtr)Program.WM_KEYDOWN, key) != (IntPtr)1) return Fail("armed keyboard not blocked");
                if (Program.MouseHook(0, (IntPtr)0x200, mouse) != (IntPtr)1) return Fail("armed mouse not blocked");
                Marshal.WriteInt64(mouse, extraOff, 0xFF515780);
                if (Program.MouseHook(0, (IntPtr)0x200, mouse) != (IntPtr)1) return Fail("armed touch not blocked");
                Program.LockTouch = false; // touch unlocked, mouse still locked
                if (Program.MouseHook(0, (IntPtr)0x200, mouse) == (IntPtr)1) return Fail("unlocked touch was blocked");
                Program.LockTouch = true;
                Program.LockKeyboard = false;
                if (Program.KeyboardHook(0, (IntPtr)Program.WM_KEYDOWN, key) == (IntPtr)1) return Fail("unlocked keyboard was blocked");
                Program.LockKeyboard = true;
                if (!Program.Stop()) return Fail("Stop failed");
                if (Program.KeyboardHook(0, (IntPtr)Program.WM_KEYDOWN, key) == (IntPtr)1) return Fail("keyboard blocked after Stop");
                Program.Start(1); // expiry lets input through without any UI help
                Thread.Sleep(1100);
                if (!Program.Expired) return Fail("not Expired after deadline");
                if (Program.KeyboardHook(0, (IntPtr)Program.WM_KEYDOWN, key) == (IntPtr)1) return Fail("keyboard blocked after deadline");
                Program.Stop();
                // a hook given garbage must fail open, not throw
                if (Program.KeyboardHook(0, (IntPtr)Program.WM_KEYDOWN, IntPtr.Zero) == (IntPtr)1) return Fail("bad pointer was blocked");
            }
            finally { Program.Stop(); Marshal.FreeHGlobal(key); Marshal.FreeHGlobal(mouse); }

            // settings round trip
            Program.LockKeyboard = true; Program.LockMouse = false; Program.LockTouch = true;
            Config.Duration = 123; Config.Notify = false; Loc.Current = "en";
            string saved = Config.Serialize();
            Program.LockKeyboard = false; Program.LockMouse = true; Program.LockTouch = false; Config.Duration = 5; Config.Notify = true; Loc.Current = "ar";
            Config.Parse(saved);
            if (!Program.LockKeyboard || Program.LockMouse || !Program.LockTouch || Config.Duration != 123 || Config.Notify || Loc.Current != "en") return Fail("settings round trip");
            Config.Parse("duration=banana\nlanguage=xx\nduration=999999\n");
            if (Config.Duration != Config.MaxSeconds || Loc.Current != "en") return Fail("settings garbage handling");
            return 0;
        }
        finally
        {
            Program.RemoveHooks();
            Program.LockKeyboard = kb; Program.LockMouse = ms; Program.LockTouch = tc;
            Loc.Current = lang; Config.Duration = dur; Config.Notify = notify;
        }
    }

    static void Send(params INPUT[] i) { SendInput((uint)i.Length, i, Marshal.SizeOf(typeof(INPUT))); }
    static INPUT Key(ushort vk, bool up) { var x = new INPUT { type = 1 }; x.u.ki = new KEYBDINPUT { wVk = vk, dwFlags = up ? 2u : 0u }; return x; }
    static INPUT Move(int dx) { var x = new INPUT { type = 0 }; x.u.mi = new MOUSEINPUT { dx = dx, dwFlags = 1 }; return x; }
    static void Pump(int ms)
    {
        long end = Program.NowMs + ms;
        while (Program.NowMs < end) { Application.DoEvents(); Thread.Sleep(5); }
    }

    // Real injected input through the real hooks. F24 and a 1px mouse nudge are harmless if they leak.
    public static int Input()
    {
        try
        {
            Program.LockKeyboard = Program.LockMouse = Program.LockTouch = true;
            Program.KbBlocked = Program.MouseBlocked = 0;
            if (!Program.Start(6)) return Fail("Start failed");
            Pump(100);
            Send(Key(0x87, false), Key(0x87, true), Move(1), Move(-1));
            Pump(300);
            if (Program.KbBlocked < 2) return Fail("keys not blocked, count " + Program.KbBlocked);
            if (Program.MouseBlocked < 2) return Fail("mouse not blocked, count " + Program.MouseBlocked);

            Send(Key(0x1B, false)); // hold Esc
            Pump(Program.HoldToUnlockMs + 300);
            if (!Program.ShouldUnlock(Program.EscDownSince, Program.NowMs)) return Fail("Esc hold not detected");
            Send(Key(0x1B, true));
            Pump(200);
            if (Program.EscDownSince >= 0) return Fail("Esc release not detected");

            while (!Program.Expired) Pump(50); // timer runs out
            int kb = Program.KbBlocked, mo = Program.MouseBlocked;
            Send(Key(0x87, false), Key(0x87, true), Move(1), Move(-1));
            Pump(300);
            if (Program.KbBlocked != kb || Program.MouseBlocked != mo) return Fail("input still blocked after the timer ended");
            return 0;
        }
        finally { Program.Stop(); }
    }

    // Renders the real forms to a PNG so layouts can be checked without a display session.
    public static void Shot(string lang, string mode, string png)
    {
        Loc.Current = lang;
        Application.EnableVisualStyles();
        using (var main = new BuddyForm())
        {
            main.Show();
            Form f = main;
            if (mode == "settings") { f = new SettingsForm(); f.Show(); }
            else if (mode != "main") main.Preview(mode == "done", 37, 60);
            Application.DoEvents();
            using (var bmp = new Bitmap(f.Width, f.Height))
            {
                f.DrawToBitmap(bmp, new Rectangle(0, 0, f.Width, f.Height));
                bmp.Save(png, System.Drawing.Imaging.ImageFormat.Png);
            }
            if (f != main) f.Dispose();
        }
    }
}
