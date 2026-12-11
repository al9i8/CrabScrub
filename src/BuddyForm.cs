using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Media;
using System.Runtime.InteropServices;
using System.Windows.Forms;

class BuddyForm : Form
{
    enum Phase { Ready, Cleaning, Done }
    enum Reason { Done, Esc, Cancel, System }

    static readonly string[] IdleKeys = { "idle.1", "idle.2", "idle.3" };
    static readonly string[] CleanKeys = { "clean.1", "clean.2", "clean.3", "clean.4", "clean.5", "clean.6", "clean.7" };

    internal static readonly Color Blue = Color.FromArgb(10, 132, 255);
    static readonly Color Orange = Color.FromArgb(247, 76, 0), Green = Color.FromArgb(40, 167, 69);
    // Follows Windows "app mode" (Settings > Personalization > Colors).
    internal static readonly bool Dark = IsDarkMode();
    internal static readonly Color Ink = Dark ? Color.FromArgb(235, 235, 240) : Color.FromArgb(30, 30, 35);
    internal static readonly Color Gray = Dark ? Color.FromArgb(150, 150, 158) : Color.FromArgb(110, 110, 118);
    internal static readonly Color Group = Dark ? Color.FromArgb(44, 44, 46) : Color.FromArgb(242, 242, 247);
    internal static readonly Color Back = Dark ? Color.FromArgb(28, 28, 30) : Color.White;
    static readonly Color HeadTop = Dark ? Color.FromArgb(52, 52, 56) : Color.FromArgb(236, 236, 238);
    static readonly Color HeadBottom = Dark ? Color.FromArgb(34, 34, 37) : Color.FromArgb(205, 205, 208);
    internal static readonly Color Line = Dark ? Color.FromArgb(62, 62, 66) : Color.FromArgb(220, 220, 226);
    static readonly Color Track = Dark ? Color.FromArgb(62, 62, 66) : Color.FromArgb(222, 222, 228);

    static bool IsDarkMode()
    {
        object v = Microsoft.Win32.Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "AppsUseLightTheme", 1);
        return v is int && (int)v == 0;
    }

    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);

    internal static void DarkTitleBar(Form f)
    {
        int on = Dark ? 1 : 0;
        DwmSetWindowAttribute(f.Handle, 20, ref on, 4); // DWMWA_USE_IMMERSIVE_DARK_MODE: dark title bar
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        DarkTitleBar(this);
    }

    const int TopH = 230, RowH = 46, GroupY = 285;
    readonly Rectangle groupRect = new Rectangle(25, GroupY, 410, RowH * 2);
    readonly Rectangle buttonRect = new Rectangle(160, 458, 140, 40);
    Rectangle GearRect { get { return Loc.Rtl ? new Rectangle(10, 8, 34, 30) : new Rectangle(ClientSize.Width - 44, 8, 34, 30); } }

    readonly Timer timer = new Timer();
    readonly Random rnd = new Random();
    Phase phase = Phase.Ready;
    bool cursorHidden;
    string remarkKey = "idle.2";
    int totalSec;
    int nextRemarkAt, nextBlinkAt, blinkUntil;
    readonly Font bubbleFont = new Font("Segoe UI", 11, FontStyle.Bold);
    readonly Font titleFont = new Font("Segoe UI", 10, FontStyle.Bold);
    readonly Font rowFont = new Font("Segoe UI", 10);
    readonly Font hintFont = new Font("Segoe UI", 9);
    readonly Font buttonFont = new Font("Segoe UI", 10);
    readonly Font clockFont = new Font("Segoe UI Light", 42);
    readonly Font gearFont = new Font("Segoe UI Symbol", 15);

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
        Loc.Changed += OnLangChanged;
        Microsoft.Win32.SystemEvents.SessionSwitch += OnSessionSwitch; // screen lock / sign-out ends cleaning
        Microsoft.Win32.SystemEvents.PowerModeChanged += OnPowerChanged;
    }

    void OnLangChanged() { Invalidate(); }
    void OnSessionSwitch(object s, Microsoft.Win32.SessionSwitchEventArgs e) { SystemStop(); }
    void OnPowerChanged(object s, Microsoft.Win32.PowerModeChangedEventArgs e) { if (e.Mode == Microsoft.Win32.PowerModes.Suspend) SystemStop(); }

    // System events arrive on another thread.
    void SystemStop()
    {
        Program.RemoveHooks(); // release immediately, then let the UI thread tidy up
        if (IsHandleCreated && !IsDisposed) BeginInvoke(new Action(delegate { if (phase == Phase.Cleaning) StopCleanup(Reason.System); }));
    }

    string NextRemarkKey()
    {
        string[] list = phase == Phase.Cleaning ? CleanKeys : IdleKeys;
        string r;
        do r = list[rnd.Next(list.Length)]; while (r == remarkKey && list.Length > 1);
        return r;
    }

    void Warn(string text)
    {
        MessageBox.Show(this, text, "CrabScrub", MessageBoxButtons.OK, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button1,
            Loc.Rtl ? MessageBoxOptions.RightAlign | MessageBoxOptions.RtlReading : 0);
    }

    void StartCleanup()
    {
        if (phase == Phase.Cleaning) return;
        if (!(Program.LockKeyboard || Program.LockMouse || Program.LockTouch)) { Warn(Loc.T("err.nodevice")); return; }
        try
        {
            if (!Program.Start(Config.Duration)) { Program.Stop(); Warn(Loc.T("err.lock")); return; }
        }
        catch (Exception ex) { Program.Stop(); Warn(Loc.F("err.generic", ex.Message)); return; }
        totalSec = Config.Duration;
        phase = Phase.Cleaning;
        TopMost = true;
        if (Program.LockMouse && !cursorHidden) { Cursor.Hide(); cursorHidden = true; }
        remarkKey = NextRemarkKey();
        nextRemarkAt = Environment.TickCount + 4500;
        Invalidate();
    }

    void StopCleanup(Reason reason)
    {
        bool ok;
        try { ok = Program.Stop(); } catch { ok = false; }
        if (cursorHidden) { Cursor.Show(); cursorHidden = false; }
        phase = reason == Reason.Done ? Phase.Done : Phase.Ready;
        TopMost = false;
        remarkKey = reason == Reason.Done ? "done" : reason == Reason.Esc ? "unlocked" : "cancelled";
        nextRemarkAt = Environment.TickCount + 5000;
        Invalidate();
        if (reason == Reason.Done && Config.Notify) Notify();
        if (!ok) Warn(Loc.T("err.unlock"));
    }

    void Notify()
    {
        try
        {
            SystemSounds.Asterisk.Play();
            var ni = new NotifyIcon { Icon = Icon, Visible = true, BalloonTipTitle = "CrabScrub", BalloonTipText = Loc.T("note.done") };
            ni.ShowBalloonTip(5000);
            var t = new Timer { Interval = 8000 };
            t.Tick += delegate { t.Stop(); t.Dispose(); ni.Visible = false; ni.Dispose(); };
            t.Start();
        }
        catch { /* a missing notification must never matter */ }
    }

    void OpenSettings()
    {
        if (phase == Phase.Cleaning) return;
        using (var f = new SettingsForm()) f.ShowDialog(this);
        Invalidate();
    }

    // Dev hook for --shot: draws a state without locking anything.
    internal void Preview(bool done, int remainingSec, int total)
    {
        phase = done ? Phase.Done : Phase.Cleaning;
        previewRemaining = done ? -1 : remainingSec;
        totalSec = total;
        remarkKey = done ? "done" : "clean.1";
        Invalidate();
    }
    int previewRemaining = -1;

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        Program.RemoveHooks();
        if (cursorHidden) { Cursor.Show(); cursorHidden = false; }
        base.OnFormClosing(e);
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        Loc.Changed -= OnLangChanged;
        Microsoft.Win32.SystemEvents.SessionSwitch -= OnSessionSwitch;
        Microsoft.Win32.SystemEvents.PowerModeChanged -= OnPowerChanged;
        base.OnFormClosed(e);
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (buttonRect.Contains(e.Location)) { if (phase == Phase.Cleaning) StopCleanup(Reason.Cancel); else StartCleanup(); return; }
        if (phase != Phase.Cleaning && (GearRect.Contains(e.Location) || groupRect.Contains(e.Location))) OpenSettings();
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (phase == Phase.Cleaning && Program.LockMouse) return; // keep the cursor hidden state untouched
        bool hand = buttonRect.Contains(e.Location) || (phase != Phase.Cleaning && (GearRect.Contains(e.Location) || groupRect.Contains(e.Location)));
        Cursor = hand ? Cursors.Hand : Cursors.Default;
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.KeyCode == Keys.Enter && phase != Phase.Cleaning) StartCleanup();
    }

    int RemainingSec { get { return previewRemaining >= 0 ? previewRemaining : (int)Math.Ceiling(Program.RemainingMs / 1000.0); } }

    void OnTick(object sender, EventArgs e)
    {
        try
        {
            int now = Environment.TickCount;
            if (phase == Phase.Cleaning && previewRemaining < 0)
            {
                if (Program.ShouldUnlock(Program.EscDownSince, Program.NowMs)) StopCleanup(Reason.Esc);
                else if (Program.Expired) StopCleanup(Reason.Done);
            }
            if (now - nextRemarkAt >= 0) { remarkKey = NextRemarkKey(); nextRemarkAt = now + (phase == Phase.Cleaning ? 4500 : 7000); }
            if (now - nextBlinkAt >= 0) { blinkUntil = now + 150; nextBlinkAt = now + 2000 + rnd.Next(3000); }
            Invalidate(new Rectangle(0, 0, ClientSize.Width, TopH));
            if (phase == Phase.Cleaning) Invalidate(new Rectangle(0, 245, ClientSize.Width, 275));
        }
        catch (Exception ex)
        {
            try { StopCleanup(Reason.System); } catch { Program.RemoveHooks(); }
            Warn(Loc.F("err.generic", ex.Message));
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
        int now = Environment.TickCount;
        int W = ClientSize.Width;
        bool cleaning = phase == Phase.Cleaning;
        var dir = Loc.Rtl ? StringFormatFlags.DirectionRightToLeft : 0;
        using (var center = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center, FormatFlags = dir })
        using (var start = new StringFormat { Alignment = StringAlignment.Near, LineAlignment = StringAlignment.Center, FormatFlags = dir })
        using (var end = new StringFormat { Alignment = StringAlignment.Far, LineAlignment = StringAlignment.Center, FormatFlags = dir })
        using (var ltrCenter = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
        {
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
            g.DrawString(Loc.T(remarkKey), bubbleFont, Brushes.White, Rectangle.Inflate(bubble, -14, -8), center);

            using (var b = new SolidBrush(Gray)) g.DrawString("\u2699", gearFont, b, GearRect, ltrCenter);

            // ---- status row: title on the start side, status indicator on the end side ----
            var row = new Rectangle(30, 250, 400, 24);
            Color sc = phase == Phase.Ready ? Gray : cleaning ? Orange : Green;
            string status = "\u25CF " + Loc.T(phase == Phase.Ready ? "status.ready" : cleaning ? "status.cleaning" : "status.done");
            using (var b = new SolidBrush(sc)) g.DrawString(status, titleFont, b, row, end);
            if (!cleaning) using (var b = new SolidBrush(Ink)) g.DrawString(Loc.T("main.title"), titleFont, b, new Rectangle(30, 250, 250, 24), start);

            if (cleaning)
            {
                int rem = RemainingSec;
                using (var b = new SolidBrush(Ink)) g.DrawString(Config.FormatTime(rem), clockFont, b, new Rectangle(0, 275, W, 80), ltrCenter);
                using (var b = new SolidBrush(Gray)) g.DrawString(Loc.T("cd.caption"), hintFont, b, new Rectangle(0, 352, W, 22), center);
                DrawBar(g, new Rectangle(40, 382, W - 80, 8), totalSec <= 0 ? 0 : 1.0 - (double)rem / totalSec);
                using (var b = new SolidBrush(Ink)) g.DrawString(DeviceSummary(), rowFont, b, new Rectangle(0, 394, W, 24), center);
            }
            else
            {
                using (var path = Rounded(groupRect, 10))
                using (var b = new SolidBrush(Group)) g.FillPath(b, path);
                using (var sep = new Pen(Line))
                using (var ink = new SolidBrush(Ink))
                using (var gray = new SolidBrush(Gray))
                {
                    g.DrawLine(sep, groupRect.X + 14, GroupY + RowH, groupRect.Right - 14, GroupY + RowH);
                    string[] labels = { Loc.T("row.duration"), Loc.T("row.devices") };
                    string[] values = { Config.DurationText(Config.Duration), DeviceSummary() };
                    for (int i = 0; i < 2; i++)
                    {
                        var r = new Rectangle(groupRect.X + 14, GroupY + i * RowH, groupRect.Width - 28, RowH);
                        g.DrawString(labels[i], rowFont, ink, r, start);
                        var v = Loc.Rtl ? new Rectangle(r.X + 16, r.Y, r.Width - 16, r.Height) : new Rectangle(r.X, r.Y, r.Width - 16, r.Height);
                        g.DrawString(values[i], rowFont, gray, v, end);
                        g.DrawString(Loc.Rtl ? "\u2039" : "\u203A", rowFont, gray, r, end);
                    }
                }
            }

            string hint = cleaning && Program.EscDownSince >= 0
                ? Loc.F("hint.escHolding", Math.Max(0, (Program.HoldToUnlockMs - (Program.NowMs - Program.EscDownSince)) / 1000.0))
                : Loc.T("hint.esc");
            using (var b = new SolidBrush(Gray)) g.DrawString(hint, hintFont, b, new Rectangle(0, 420, W, 22), center);

            using (var path = Rounded(buttonRect, 10))
            using (var b = new SolidBrush(cleaning ? (Dark ? Color.FromArgb(30, 70, 120) : Color.FromArgb(120, 170, 240)) : Blue)) g.FillPath(b, path);
            g.DrawString(Loc.T(cleaning ? "btn.cancel" : "btn.start"), buttonFont, Brushes.White, buttonRect, center);
        }
    }

    static string DeviceSummary()
    {
        var parts = new System.Collections.Generic.List<string>();
        if (Program.LockKeyboard) parts.Add(Loc.T("dev.keyboard"));
        if (Program.LockMouse) parts.Add(Loc.T("dev.mouse"));
        if (Program.LockTouch) parts.Add(Loc.T("dev.touch"));
        return parts.Count == 0 ? Loc.T("dev.none") : string.Join(Loc.T("dev.sep"), parts.ToArray());
    }

    // Elapsed share fills from the start side (right in Arabic).
    static void DrawBar(Graphics g, Rectangle r, double frac)
    {
        frac = Math.Max(0, Math.Min(1, frac));
        using (var path = Rounded(r, r.Height / 2f))
        using (var b = new SolidBrush(Track)) g.FillPath(b, path);
        int w = (int)(r.Width * frac);
        if (w < r.Height) return;
        var fill = Loc.Rtl ? new Rectangle(r.Right - w, r.Y, w, r.Height) : new Rectangle(r.X, r.Y, w, r.Height);
        using (var path = Rounded(fill, r.Height / 2f))
        using (var b = new SolidBrush(Blue)) g.FillPath(b, path);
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
        int[] sizes = { 256, 128, 64, 48, 32, 24, 16 };
        var pngs = new byte[sizes.Length][];
        // One crisp 256px master (blue rounded tile + crab on whole sprite pixels), then smooth downscales.
        using (var master = new Bitmap(256, 256))
        {
            using (var g = Graphics.FromImage(master))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                var tile = new Rectangle(8, 8, 240, 240);
                using (var tp = Rounded(tile, 54))
                using (var br = new LinearGradientBrush(tile, Color.FromArgb(46, 154, 255), Color.FromArgb(8, 112, 235), 90f))
                    g.FillPath(br, tp);
                int px = 11, w = Sprite[0].Length * px, h = Sprite.Length * px;
                DrawSprite(g, (256 - w) / 2, (256 - h) / 2, false, px); // exactly centered
            }
            for (int i = 0; i < sizes.Length; i++)
                using (var bmp = new Bitmap(sizes[i], sizes[i]))
                {
                    using (var g = Graphics.FromImage(bmp))
                    {
                        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                        g.DrawImage(master, 0, 0, sizes[i], sizes[i]);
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
