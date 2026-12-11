// CrabScrub for Windows: locks keyboard / mouse / touch screen while you wipe them.
// Build: build.cmd   Run: CrabScrub.exe [--selftest]   Unlock: hold Esc 3s
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

static class Program
{
    // ---- low-level hooks ----
    delegate IntPtr HookProc(int nCode, IntPtr wParam, IntPtr lParam);
    [DllImport("user32.dll", SetLastError = true)] static extern IntPtr SetWindowsHookEx(int idHook, HookProc fn, IntPtr hMod, uint threadId);
    [DllImport("user32.dll")] static extern bool UnhookWindowsHookEx(IntPtr hhk);
    [DllImport("user32.dll")] static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);
    [DllImport("kernel32.dll")] static extern IntPtr GetModuleHandle(string name);

    const int WH_KEYBOARD_LL = 13, WH_MOUSE_LL = 14;
    const int WM_KEYDOWN = 0x100, WM_KEYUP = 0x101, WM_SYSKEYDOWN = 0x104, WM_SYSKEYUP = 0x105;
    const int VK_ESCAPE = 0x1B;
    public const int HoldToUnlockMs = 3000;

    public static bool LockKeyboard = true, LockMouse = true, LockTouch = true;

    // static so the GC never collects them while hooked
    static HookProc kbProc = KeyboardHook, mouseProc = MouseHook;
    static IntPtr kbHook = IntPtr.Zero, mouseHook = IntPtr.Zero;
    public static int EscDownSince = -1; // Environment.TickCount when Esc went down, -1 = up

    static IntPtr KeyboardHook(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode < 0) return CallNextHookEx(kbHook, nCode, wParam, lParam);
        int vk = Marshal.ReadInt32(lParam);
        int msg = wParam.ToInt32();
        if (vk == VK_ESCAPE)
        {
            if ((msg == WM_KEYDOWN || msg == WM_SYSKEYDOWN) && EscDownSince < 0) EscDownSince = Environment.TickCount;
            if (msg == WM_KEYUP || msg == WM_SYSKEYUP) EscDownSince = -1;
        }
        return LockKeyboard ? (IntPtr)1 : CallNextHookEx(kbHook, nCode, wParam, lParam);
    }

    // Touch/pen input promoted to mouse carries this signature in dwExtraInfo.
    public static bool IsTouch(long extraInfo) { return (extraInfo & 0xFFFFFF00) == 0xFF515700; }

    static IntPtr MouseHook(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode < 0) return CallNextHookEx(mouseHook, nCode, wParam, lParam);
        long extra = Marshal.ReadIntPtr(lParam, IntPtr.Size == 8 ? 24 : 20).ToInt64(); // MSLLHOOKSTRUCT.dwExtraInfo
        bool block = IsTouch(extra) ? LockTouch : LockMouse;
        // shortcut: touch apps that read WM_POINTER directly can bypass this; a full-screen cover would fix it.
        return block ? (IntPtr)1 : CallNextHookEx(mouseHook, nCode, wParam, lParam);
    }

    public static bool InstallHooks()
    {
        IntPtr mod = GetModuleHandle(null);
        kbHook = SetWindowsHookEx(WH_KEYBOARD_LL, kbProc, mod, 0); // always on: Esc must be seen to unlock
        if (LockMouse || LockTouch) mouseHook = SetWindowsHookEx(WH_MOUSE_LL, mouseProc, mod, 0);
        return kbHook != IntPtr.Zero && (mouseHook != IntPtr.Zero || !(LockMouse || LockTouch));
    }

    public static void RemoveHooks()
    {
        if (kbHook != IntPtr.Zero) { UnhookWindowsHookEx(kbHook); kbHook = IntPtr.Zero; }
        if (mouseHook != IntPtr.Zero) { UnhookWindowsHookEx(mouseHook); mouseHook = IntPtr.Zero; }
        EscDownSince = -1;
    }

    public static bool ShouldUnlock(int escDownSince, int now)
    {
        return escDownSince >= 0 && now - escDownSince >= HoldToUnlockMs;
    }

    static int SelfTest()
    {
        bool ok = InstallHooks();
        RemoveHooks();
        if (!ok) return 1;
        if (ShouldUnlock(-1, 999999)) return 2;
        if (ShouldUnlock(1000, 2000)) return 3;
        if (!ShouldUnlock(1000, 1000 + HoldToUnlockMs)) return 4;
        if (!IsTouch(0xFF515780) || IsTouch(0) || IsTouch(0x12345678)) return 5;
        foreach (string row in BuddyForm.Sprite) if (row.Length != BuddyForm.Sprite[0].Length) return 6;
        return 0;
    }

    [STAThread]
    static int Main(string[] args)
    {
        if (Array.IndexOf(args, "--selftest") >= 0) return SelfTest();
        if (args.Length == 2 && args[0] == "--makeicon") { BuddyForm.WriteIcon(args[1]); return 0; }
        // never leave the machine locked if something throws
        Application.ThreadException += delegate { RemoveHooks(); Application.Exit(); };
        AppDomain.CurrentDomain.UnhandledException += delegate { RemoveHooks(); };
        Application.EnableVisualStyles();
        try { Application.Run(new BuddyForm()); }
        finally { RemoveHooks(); Cursor.Show(); }
        return 0;
    }
}

class BuddyForm : Form
{
    static readonly string[] IdleRemarks = {
        "كيبوردك يناديك… يبي حمّام",
        "جاهز؟ اضغط ابدأ وخلنا ننظف",
        "شكلك ما نظفته من زمان، صح؟"
    };
    static readonly string[] CleanRemarks = {
        "امسح براحتك، أنا ماسك كل شي",
        "هذا الفتات من أي سنة بالضبط؟",
        "التراكباد يلمع! تقريباً.",
        "زر المسافة يشكرك من قلبه",
        "ريحة معقم… أحب هالريحة",
        "لو لقيت بطاطس تحت المفاتيح لا تاكلها",
        "شغل نظيف! حرفياً."
    };
    static readonly string[] Labels = { "قفل الكيبورد", "قفل الماوس", "قفل شاشة اللمس" };

    static readonly Color Blue = Color.FromArgb(10, 132, 255);
    // Follows Windows "app mode" (Settings > Personalization > Colors).
    static readonly bool Dark = IsDarkMode();
    static readonly Color Ink = Dark ? Color.FromArgb(235, 235, 240) : Color.FromArgb(30, 30, 35);
    static readonly Color Gray = Dark ? Color.FromArgb(150, 150, 158) : Color.FromArgb(130, 130, 138);
    static readonly Color Group = Dark ? Color.FromArgb(44, 44, 46) : Color.FromArgb(242, 242, 247);
    static readonly Color Back = Dark ? Color.FromArgb(28, 28, 30) : Color.White;
    static readonly Color HeadTop = Dark ? Color.FromArgb(52, 52, 56) : Color.FromArgb(236, 236, 238);
    static readonly Color HeadBottom = Dark ? Color.FromArgb(34, 34, 37) : Color.FromArgb(205, 205, 208);
    static readonly Color Line = Dark ? Color.FromArgb(62, 62, 66) : Color.FromArgb(220, 220, 226);
    static readonly Color SwitchOff = Dark ? Color.FromArgb(72, 72, 76) : Color.FromArgb(209, 209, 214);

    static bool IsDarkMode()
    {
        object v = Microsoft.Win32.Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "AppsUseLightTheme", 1);
        return v is int && (int)v == 0;
    }

    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        int on = Dark ? 1 : 0;
        DwmSetWindowAttribute(Handle, 20, ref on, 4); // DWMWA_USE_IMMERSIVE_DARK_MODE: dark title bar
    }

    const int TopH = 230, RowH = 42, GroupY = 285;
    readonly Rectangle groupRect = new Rectangle(25, GroupY, 410, RowH * 3);
    readonly Rectangle buttonRect = new Rectangle(160, 458, 140, 40);

    readonly Timer timer = new Timer();
    readonly Random rnd = new Random();
    bool cleaning;
    string remark = IdleRemarks[1];
    int nextRemarkAt, nextBlinkAt, blinkUntil;
    float lookX;
    readonly Font bubbleFont = new Font("Segoe UI", 11, FontStyle.Bold);
    readonly Font titleFont = new Font("Segoe UI", 10, FontStyle.Bold);
    readonly Font rowFont = new Font("Segoe UI", 10);
    readonly Font hintFont = new Font("Segoe UI", 8);
    readonly Font buttonFont = new Font("Segoe UI", 10);

    public BuddyForm()
    {
        Text = "CrabScrub";
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(460, 520);
        BackColor = Back;
        Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); // the crab embedded by build.cmd
        DoubleBuffered = true;
        int now = Environment.TickCount;
        nextRemarkAt = now + 5000;
        nextBlinkAt = now + 2000;
        timer.Interval = 33;
        timer.Tick += OnTick;
        timer.Start();
    }

    bool Toggle(int i) { return i == 0 ? Program.LockKeyboard : i == 1 ? Program.LockMouse : Program.LockTouch; }
    void Flip(int i)
    {
        if (i == 0) Program.LockKeyboard = !Program.LockKeyboard;
        else if (i == 1) Program.LockMouse = !Program.LockMouse;
        else Program.LockTouch = !Program.LockTouch;
    }

    string NextRemark()
    {
        string[] list = cleaning ? CleanRemarks : IdleRemarks;
        string r;
        do r = list[rnd.Next(list.Length)]; while (r == remark && list.Length > 1);
        return r;
    }

    void StartCleanup()
    {
        if (cleaning || !(Program.LockKeyboard || Program.LockMouse || Program.LockTouch)) return;
        if (!Program.InstallHooks()) { Program.RemoveHooks(); MessageBox.Show("ما قدرت أقفل الإدخال."); return; }
        cleaning = true;
        TopMost = true;
        if (Program.LockMouse) Cursor.Hide();
        remark = NextRemark();
        nextRemarkAt = Environment.TickCount + 4500;
    }

    void StopCleanup()
    {
        Program.RemoveHooks();
        if (Program.LockMouse) Cursor.Show();
        cleaning = false;
        TopMost = false;
        remark = "تم! صار يلمع";
        nextRemarkAt = Environment.TickCount + 5000;
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        Program.RemoveHooks();
        base.OnFormClosing(e);
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (cleaning) return;
        if (buttonRect.Contains(e.Location)) { StartCleanup(); return; }
        for (int i = 0; i < 3; i++)
            if (new Rectangle(groupRect.X, GroupY + i * RowH, groupRect.Width, RowH).Contains(e.Location)) { Flip(i); Invalidate(); }
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.KeyCode == Keys.Enter) StartCleanup();
    }

    void OnTick(object sender, EventArgs e)
    {
        int now = Environment.TickCount;
        if (cleaning && Program.ShouldUnlock(Program.EscDownSince, now)) StopCleanup();
        if (now - nextRemarkAt >= 0) { remark = NextRemark(); nextRemarkAt = now + (cleaning ? 4500 : 7000); }
        if (now - nextBlinkAt >= 0) { blinkUntil = now + 150; nextBlinkAt = now + 2000 + rnd.Next(3000); }
        lookX = (float)Math.Sin(now / 900.0) * 6;
        Invalidate(new Rectangle(0, 0, ClientSize.Width, TopH));
        if (cleaning) Invalidate(new Rectangle(0, 410, ClientSize.Width, 110));
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
        int now = Environment.TickCount;
        int W = ClientSize.Width;
        var rtlCenter = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center, FormatFlags = StringFormatFlags.DirectionRightToLeft };
        var rtlStart = new StringFormat { Alignment = StringAlignment.Near, LineAlignment = StringAlignment.Center, FormatFlags = StringFormatFlags.DirectionRightToLeft };

        // ---- header: gray gradient, buddy, blue bubble ----
        var top = new Rectangle(0, 0, W, TopH);
        using (var b = new LinearGradientBrush(top, HeadTop, HeadBottom, 90f)) g.FillRectangle(b, top);
        using (var p = new Pen(Line)) g.DrawLine(p, 0, TopH, W, TopH);

        using (var b = new SolidBrush(Color.FromArgb(40, 0, 0, 0))) g.FillEllipse(b, 60, 200, 110, 14); // floor shadow
        // bob in whole sprite pixels so it stays crisp
        int bob = Math.Sin(now / (cleaning ? 150.0 : 450.0)) > 0 ? 0 : Px;
        DrawSprite(g, 115 - Sprite[0].Length * Px / 2, 202 - Sprite.Length * Px - bob, now - blinkUntil < 0);

        var bubble = new Rectangle(205, 40, 235, 88);
        using (var path = Rounded(bubble, 18))
        using (var b = new SolidBrush(Blue))
        {
            g.FillPath(b, path);
            g.FillPolygon(b, new[] { new Point(bubble.X + 2, bubble.Bottom - 30), new Point(bubble.X + 2, bubble.Bottom - 12), new Point(bubble.X - 10, bubble.Bottom - 8) });
        }
        var textRect = Rectangle.Inflate(bubble, -14, -8);
        g.DrawString(remark, bubbleFont, Brushes.White, textRect, rtlCenter);

        // ---- settings ----
        using (var b = new SolidBrush(Ink)) g.DrawString("إعدادات التنظيف", titleFont, b, new Rectangle(30, 250, 400, 24), rtlStart);
        using (var path = Rounded(groupRect, 10))
        using (var b = new SolidBrush(Group)) g.FillPath(b, path);
        using (var sep = new Pen(Line))
        using (var ink = new SolidBrush(Ink))
            for (int i = 0; i < 3; i++)
            {
                int y = GroupY + i * RowH;
                if (i > 0) g.DrawLine(sep, groupRect.X + 12, y, groupRect.Right - 12, y);
                g.DrawString(Labels[i], rowFont, ink, new Rectangle(groupRect.X + 12, y, groupRect.Width - 24, RowH), rtlStart);
                DrawSwitch(g, new Rectangle(groupRect.X + 12, y + 11, 38, 21), Toggle(i));
            }

        string hint = cleaning && Program.EscDownSince >= 0
            ? string.Format("استمر ضاغط Esc… {0:0.0}", Math.Max(0, (Program.HoldToUnlockMs - (now - Program.EscDownSince)) / 1000.0))
            : "اضغط Esc مطولاً لمدة 3 ثواني لفك القفل.";
        using (var b = new SolidBrush(Gray)) g.DrawString(hint, hintFont, b, new Rectangle(0, 420, W, 22), rtlCenter);

        using (var path = Rounded(buttonRect, 10))
        using (var b = new SolidBrush(cleaning ? (Dark ? Color.FromArgb(30, 70, 120) : Color.FromArgb(160, 200, 250)) : Blue)) g.FillPath(b, path);
        g.DrawString(cleaning ? "جاري التنظيف…" : "ابدأ التنظيف", buttonFont, Brushes.White, buttonRect, rtlCenter);
    }

    // Pixel take on Ferris the crab (Rust mascot, dedicated to the public domain / CC0 by Karen Rustad Tolva).
    public static readonly string[] Sprite = {
        ".....KWK..KWK.....",
        ".KK..KBK..KBK..KK.",
        "KOOK..K....K..KOOK",
        "KOoK.KKKKKKKK.KoOK",
        ".KOOKOOOOOOOOKOOK.",
        "..KKOOOOOOOOOOKK..",
        "...KOOOKOOKOOOK...",
        "...KOOOOKKOOOOK...",
        "..KKOOOOOOOOOOKK..",
        ".KoKKoOOOOOOoKKoK.",
        ".K.K.KKKKKKKK.K.K.",
        "K..K..........K..K"
    };
    const int Px = 6;

    static Color PixelColor(char c)
    {
        switch (c)
        {
            case 'K': return Color.FromArgb(70, 22, 6);
            case 'O': return Color.FromArgb(247, 76, 0);
            case 'o': return Color.FromArgb(190, 52, 0);
            case 'W': return Color.White;
            case 'B': return Color.Black;
            default: return Color.Empty;
        }
    }

    static void DrawSprite(Graphics g, int x, int y, bool blink) { DrawSprite(g, x, y, blink, Px); }

    // Writes a multi-size .ico (PNG-compressed entries, Vista+) of the sprite. Used by build.cmd.
    public static void WriteIcon(string path)
    {
        int[] sizes = { 256, 48, 32, 16 };
        var pngs = new byte[sizes.Length][];
        for (int i = 0; i < sizes.Length; i++)
        {
            int s = sizes[i];
            int px = Math.Max(1, s / Sprite[0].Length);
            using (var bmp = new Bitmap(s, s))
            using (var g = Graphics.FromImage(bmp))
            {
                int w = Sprite[0].Length * px, h = Sprite.Length * px;
                if (w > s * 0.7) // sprite fits crisply
                    DrawSprite(g, (s - w) / 2, (s - h) / 2, false, px);
                else
                    using (var big = new Bitmap(Sprite[0].Length * 8, Sprite.Length * 8))
                    {
                        using (var bg = Graphics.FromImage(big)) DrawSprite(bg, 0, 0, false, 8);
                        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                        int fh = s * Sprite.Length / Sprite[0].Length;
                        g.DrawImage(big, 0, (s - fh) / 2, s, fh);
                    }
                using (var ms = new System.IO.MemoryStream()) { bmp.Save(ms, System.Drawing.Imaging.ImageFormat.Png); pngs[i] = ms.ToArray(); }
            }
        }
        using (var w = new System.IO.BinaryWriter(System.IO.File.Create(path)))
        {
            w.Write((short)0); w.Write((short)1); w.Write((short)sizes.Length);
            int offset = 6 + 16 * sizes.Length;
            for (int i = 0; i < sizes.Length; i++)
            {
                w.Write((byte)(sizes[i] & 0xFF)); w.Write((byte)(sizes[i] & 0xFF)); // 256 is stored as 0
                w.Write((byte)0); w.Write((byte)0); w.Write((short)1); w.Write((short)32);
                w.Write(pngs[i].Length); w.Write(offset);
                offset += pngs[i].Length;
            }
            foreach (byte[] p in pngs) w.Write(p);
        }
    }

    static void DrawSprite(Graphics g, int x, int y, bool blink, int Px)
    {
        var old = g.SmoothingMode;
        g.SmoothingMode = SmoothingMode.None;
        for (int row = 0; row < Sprite.Length; row++)
            for (int col = 0; col < Sprite[row].Length; col++)
            {
                char c = Sprite[row][col];
                if (c == '.') continue;
                if (blink && (c == 'W' || c == 'B')) c = 'K';
                using (var b = new SolidBrush(PixelColor(c))) g.FillRectangle(b, x + col * Px, y + row * Px, Px, Px);
            }
        g.SmoothingMode = old;
    }

    static void DrawSwitch(Graphics g, Rectangle r, bool on)
    {
        using (var path = Rounded(r, r.Height / 2f))
        using (var b = new SolidBrush(on ? Blue : SwitchOff)) g.FillPath(b, path);
        int d = r.Height - 4;
        g.FillEllipse(Brushes.White, on ? r.Right - d - 2 : r.X + 2, r.Y + 2, d, d);
    }

    static GraphicsPath Rounded(RectangleF r, float rad)
    {
        var p = new GraphicsPath();
        float d = rad * 2;
        p.AddArc(r.X, r.Y, d, d, 180, 90);
        p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }
}
