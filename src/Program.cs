// CrabScrub for Windows: locks keyboard / mouse / touch screen while you wipe them.
// Build: build.cmd   Run: CrabScrub.exe   Unlock: timer ends, or hold Esc 3s.
//
// Safety model: the hooks only block while Armed AND before the deadline. The deadline is checked inside
// the hook itself, so input is released on time even if the UI thread is busy. Ctrl+Alt+Del and Win+L can't
// be blocked by low-level hooks, and Windows removes the hooks if the process dies.
using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows.Forms;

static class Program
{
    delegate IntPtr HookProc(int nCode, IntPtr wParam, IntPtr lParam);
    [DllImport("user32.dll", SetLastError = true)] static extern IntPtr SetWindowsHookEx(int idHook, HookProc fn, IntPtr hMod, uint threadId);
    [DllImport("user32.dll")] static extern bool UnhookWindowsHookEx(IntPtr hhk);
    [DllImport("user32.dll")] static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);
    [DllImport("kernel32.dll")] static extern IntPtr GetModuleHandle(string name);

    const int WH_KEYBOARD_LL = 13, WH_MOUSE_LL = 14;
    public const int WM_KEYDOWN = 0x100, WM_KEYUP = 0x101, WM_SYSKEYDOWN = 0x104, WM_SYSKEYUP = 0x105;
    const int VK_ESCAPE = 0x1B;
    public const int HoldToUnlockMs = 3000;

    public static bool LockKeyboard = true, LockMouse = true, LockTouch = true;

    // static so the GC never collects them while hooked
    static HookProc kbProc = KeyboardHook, mouseProc = MouseHook;
    static IntPtr kbHook = IntPtr.Zero, mouseHook = IntPtr.Zero;

    static readonly Stopwatch clock = Stopwatch.StartNew(); // monotonic: immune to clock changes and TickCount wrap
    public static long NowMs { get { return clock.ElapsedMilliseconds; } }
    public static long EscDownSince = -1; // NowMs when Esc went down, -1 = up
    static long deadlineMs = -1;
    public static volatile bool Armed;
    public static int KbBlocked, MouseBlocked; // counters for the self-tests

    // True only while input should really be blocked.
    public static bool Active
    {
        get
        {
            if (!Armed) return false;
            if (deadlineMs >= 0 && NowMs >= deadlineMs) { Armed = false; return false; }
            return true;
        }
    }
    public static bool Expired { get { return deadlineMs >= 0 && NowMs >= deadlineMs; } }
    public static long RemainingMs { get { return deadlineMs < 0 ? 0 : Math.Max(0, deadlineMs - NowMs); } }

    // Hooks must never throw or stall: on any error let the input through.
    internal static IntPtr KeyboardHook(int nCode, IntPtr wParam, IntPtr lParam)
    {
        try
        {
            if (nCode >= 0)
            {
                int vk = Marshal.ReadInt32(lParam);
                int msg = wParam.ToInt32();
                if (vk == VK_ESCAPE)
                {
                    if ((msg == WM_KEYDOWN || msg == WM_SYSKEYDOWN) && EscDownSince < 0) EscDownSince = NowMs;
                    if (msg == WM_KEYUP || msg == WM_SYSKEYUP) EscDownSince = -1;
                }
                if (LockKeyboard && Active) { KbBlocked++; return (IntPtr)1; }
            }
        }
        catch { }
        return CallNextHookEx(kbHook, nCode, wParam, lParam);
    }

    // Touch/pen input promoted to mouse carries this signature in dwExtraInfo.
    public static bool IsTouch(long extraInfo) { return (extraInfo & 0xFFFFFF00) == 0xFF515700; }

    internal static IntPtr MouseHook(int nCode, IntPtr wParam, IntPtr lParam)
    {
        try
        {
            if (nCode >= 0)
            {
                long extra = Marshal.ReadIntPtr(lParam, IntPtr.Size == 8 ? 24 : 20).ToInt64(); // MSLLHOOKSTRUCT.dwExtraInfo
                bool block = IsTouch(extra) ? LockTouch : LockMouse;
                // shortcut: touch apps that read WM_POINTER directly can bypass this; a full-screen cover would fix it.
                if (block && Active) { MouseBlocked++; return (IntPtr)1; }
            }
        }
        catch { }
        return CallNextHookEx(mouseHook, nCode, wParam, lParam);
    }

    public static bool InstallHooks()
    {
        IntPtr mod = GetModuleHandle(null);
        kbHook = SetWindowsHookEx(WH_KEYBOARD_LL, kbProc, mod, 0); // always on: Esc must be seen to unlock
        if (LockMouse || LockTouch) mouseHook = SetWindowsHookEx(WH_MOUSE_LL, mouseProc, mod, 0);
        return kbHook != IntPtr.Zero && (mouseHook != IntPtr.Zero || !(LockMouse || LockTouch));
    }

    // Returns false if Windows refused to remove a hook; input is still released because Armed is cleared first.
    public static bool RemoveHooks()
    {
        Armed = false;
        bool ok = true;
        if (kbHook != IntPtr.Zero) { ok &= UnhookWindowsHookEx(kbHook); kbHook = IntPtr.Zero; }
        if (mouseHook != IntPtr.Zero) { ok &= UnhookWindowsHookEx(mouseHook); mouseHook = IntPtr.Zero; }
        EscDownSince = -1;
        return ok;
    }

    // Lock for `seconds`; on failure nothing stays locked.
    public static bool Start(int seconds)
    {
        Armed = false;
        EscDownSince = -1;
        if (!InstallHooks()) { RemoveHooks(); return false; }
        deadlineMs = NowMs + seconds * 1000L;
        Armed = true;
        return true;
    }

    public static bool Stop() { return RemoveHooks(); }

    public static bool ShouldUnlock(long escDownSince, long now)
    {
        return escDownSince >= 0 && now - escDownSince >= HoldToUnlockMs;
    }

    static void Panic() { try { RemoveHooks(); } catch { } try { Cursor.Show(); } catch { } }

    [STAThread]
    static int Main(string[] args)
    {
        if (args.Length > 0)
        {
            if (args[0] == "--selftest") return SelfTest.Logic();
            if (args[0] == "--e2e") return SelfTest.Input();
            if (args[0] == "--makeicon" && args.Length == 2) { BuddyForm.WriteIcon(args[1]); return 0; }
            if (args[0] == "--shot" && args.Length >= 4) { SelfTest.Shot(args[1], args[2], args[3]); return 0; } // --shot <lang> <mode> <png>
        }
        // never leave the machine locked if something throws
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += delegate { Panic(); Application.Exit(); };
        AppDomain.CurrentDomain.UnhandledException += delegate { Panic(); };
        Config.Load();
        Application.EnableVisualStyles();
        try { Application.Run(new BuddyForm()); }
        finally { Panic(); }
        return 0;
    }
}
