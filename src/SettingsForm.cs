using System;
using System.Diagnostics;
using System.Drawing;
using System.Reflection;
using System.Windows.Forms;

// Settings dialog. Standard controls, laid out by hand so Arabic mirrors cleanly (RTL) without restarting.
class SettingsForm : Form
{
    const int W = 420, M = 24, FullW = W - 2 * M;
    readonly Label hLang = Header(), hDur = Header(), hDev = Header(), hGen = Header(), hAbout = Header();
    readonly Label unit = new Label(), aName = new Label(), aDesc = new Label(), aOss = new Label(), aDev = new Label();
    readonly ComboBox cbLang = new ComboBox(), cbDur = new ComboBox();
    readonly NumericUpDown nud = new NumericUpDown();
    readonly CheckBox[] cbDev = { new CheckBox(), new CheckBox(), new CheckBox() };
    readonly CheckBox cbNotify = new CheckBox();
    readonly LinkLabel link = new LinkLabel();
    readonly Button close = new Button();
    bool busy; // ignore change events while we repopulate controls

    static Label Header() { return new Label { Font = new Font("Segoe UI", 10, FontStyle.Bold), AutoSize = false, Height = 22 }; }

    static string Meta(string key)
    {
        foreach (object a in Assembly.GetExecutingAssembly().GetCustomAttributes(typeof(AssemblyMetadataAttribute), false))
        {
            var m = (AssemblyMetadataAttribute)a;
            if (m.Key == key) return m.Value;
        }
        return "";
    }

    public SettingsForm()
    {
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        Font = new Font("Segoe UI", 9.5f);
        BackColor = BuddyForm.Back;
        ForeColor = BuddyForm.Ink;
        Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);

        cbLang.Items.AddRange(new object[] { "العربية", "English" }); // always shown in their own language
        cbLang.SelectedIndex = Array.IndexOf(Loc.Codes, Loc.Current);
        cbLang.SelectedIndexChanged += delegate
        {
            if (busy) return;
            Loc.Set(Loc.Codes[cbLang.SelectedIndex]); // raises Changed -> ApplyLanguage
            Config.Save();
        };
        cbDur.SelectedIndexChanged += delegate { if (!busy) DurationChosen(); };
        nud.Minimum = Config.MinSeconds; nud.Maximum = Config.MaxSeconds;
        nud.ValueChanged += delegate { if (!busy) { Config.Duration = (int)nud.Value; Config.Save(); } };
        for (int i = 0; i < 3; i++)
        {
            int k = i;
            cbDev[k].CheckedChanged += delegate
            {
                if (busy) return;
                if (k == 0) Program.LockKeyboard = cbDev[0].Checked;
                else if (k == 1) Program.LockMouse = cbDev[1].Checked;
                else Program.LockTouch = cbDev[2].Checked;
                Config.Save();
            };
        }
        cbNotify.CheckedChanged += delegate { if (!busy) { Config.Notify = cbNotify.Checked; Config.Save(); } };
        link.Text = Meta("RepositoryUrl");
        link.LinkColor = link.ActiveLinkColor = BuddyForm.Blue;
        link.LinkClicked += delegate
        {
            try { Process.Start(link.Text); } catch { /* no default browser: nothing to do */ }
        };
        close.DialogResult = DialogResult.OK;
        close.FlatStyle = FlatStyle.Flat;
        close.FlatAppearance.BorderColor = BuddyForm.Line;
        CancelButton = AcceptButton = close;

        foreach (ComboBox c in new[] { cbLang, cbDur })
        {
            c.DropDownStyle = ComboBoxStyle.DropDownList;
            c.FlatStyle = BuddyForm.Dark ? FlatStyle.Flat : FlatStyle.Standard;
            c.BackColor = BuddyForm.Group; c.ForeColor = BuddyForm.Ink;
        }
        nud.BackColor = BuddyForm.Group; nud.ForeColor = BuddyForm.Ink;
        aName.Font = new Font("Segoe UI", 11, FontStyle.Bold);
        aOss.ForeColor = aDev.ForeColor = BuddyForm.Gray;
        close.BackColor = BuddyForm.Group;

        Control[] all = { hLang, hDur, hDev, hGen, hAbout, unit, aName, aDesc, aOss, aDev, cbLang, cbDur, nud, cbDev[0], cbDev[1], cbDev[2], cbNotify, link, close };
        foreach (Control c in all) { if (c is Label && !(c is LinkLabel)) ((Label)c).AutoSize = false; Controls.Add(c); }
        unit.Height = 24; unit.TextAlign = ContentAlignment.MiddleLeft;
        foreach (Label l in new[] { hLang, hDur, hDev, hGen, hAbout }) l.ForeColor = BuddyForm.Ink;

        Loc.Changed += ApplyLanguage;
        ApplyLanguage();
    }

    protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); BuddyForm.DarkTitleBar(this); }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        Loc.Changed -= ApplyLanguage;
        base.OnFormClosed(e);
    }

    void DurationChosen()
    {
        int i = cbDur.SelectedIndex;
        if (i < 0) return;
        bool custom = i == Config.Presets.Length;
        if (!custom) Config.Duration = Config.Presets[i];
        else Config.Duration = (int)nud.Value;
        nud.Visible = unit.Visible = custom;
        Config.Save();
    }

    // x offset measured from the start edge (right in Arabic, left in English)
    void Put(Control c, int offset, int y, int w, int h)
    {
        c.SetBounds(Loc.Rtl ? W - M - offset - w : M + offset, y, w, h);
        c.RightToLeft = Loc.Rtl ? RightToLeft.Yes : RightToLeft.No;
    }

    void ApplyLanguage()
    {
        busy = true;
        SuspendLayout();
        Text = Loc.T("set.title");
        RightToLeft = Loc.Rtl ? RightToLeft.Yes : RightToLeft.No;
        RightToLeftLayout = false;
        hLang.Text = Loc.T("set.language"); hDur.Text = Loc.T("set.duration"); hDev.Text = Loc.T("set.devices");
        hGen.Text = Loc.T("set.general"); hAbout.Text = Loc.T("set.about");
        cbDev[0].Text = Loc.T("set.lockKeyboard"); cbDev[1].Text = Loc.T("set.lockMouse"); cbDev[2].Text = Loc.T("set.lockTouch");
        cbNotify.Text = Loc.T("set.notify");
        unit.Text = Loc.T("dur.seconds");
        close.Text = Loc.T("set.close");

        cbLang.SelectedIndex = Array.IndexOf(Loc.Codes, Loc.Current);
        cbDur.Items.Clear();
        foreach (int p in Config.Presets) cbDur.Items.Add(Loc.T("dur." + p));
        cbDur.Items.Add(Loc.T("dur.custom"));
        int idx = Array.IndexOf(Config.Presets, Config.Duration);
        cbDur.SelectedIndex = idx >= 0 ? idx : Config.Presets.Length;
        nud.Value = Config.Duration;
        nud.Visible = unit.Visible = idx < 0;
        cbDev[0].Checked = Program.LockKeyboard; cbDev[1].Checked = Program.LockMouse; cbDev[2].Checked = Program.LockTouch;
        cbNotify.Checked = Config.Notify;

        aName.Text = "CrabScrub v" + Assembly.GetExecutingAssembly().GetName().Version.ToString(3);
        aDesc.Text = Loc.T("about.desc");
        aOss.Text = Loc.T("about.oss");
        string company = ((AssemblyCompanyAttribute)Attribute.GetCustomAttribute(Assembly.GetExecutingAssembly(), typeof(AssemblyCompanyAttribute))).Company;
        aDev.Text = Loc.F("about.dev", company);

        int y = 16;
        Put(hLang, 0, y, FullW, 22); y += 26;
        Put(cbLang, 0, y, 200, 28); y += 44;
        Put(hDur, 0, y, FullW, 22); y += 26;
        Put(cbDur, 0, y, 200, 28); Put(nud, 210, y, 76, 28); Put(unit, 292, y + 2, 80, 24); y += 44;
        Put(hDev, 0, y, FullW, 22); y += 26;
        foreach (CheckBox c in cbDev) { Put(c, 0, y, FullW, 24); y += 28; }
        y += 12;
        Put(hGen, 0, y, FullW, 22); y += 26;
        Put(cbNotify, 0, y, FullW, 24); y += 40;
        Put(hAbout, 0, y, FullW, 22); y += 26;
        Put(aName, 0, y, FullW, 26); y += 30;
        Put(aDesc, 0, y, FullW, 40); y += 44;
        Put(aOss, 0, y, FullW, 22); y += 24;
        Put(aDev, 0, y, FullW, 22); y += 24;
        Put(link, 0, y, FullW, 22); y += 40;
        Put(close, 0, y, 100, 32); y += 48;
        // keep the close button at the end side, text/links aligned to the reading direction
        link.TextAlign = Loc.Rtl ? ContentAlignment.MiddleRight : ContentAlignment.MiddleLeft;
        foreach (Label l in new[] { hLang, hDur, hDev, hGen, hAbout, aName, aDesc, aOss, aDev })
            l.TextAlign = Loc.Rtl ? ContentAlignment.TopRight : ContentAlignment.TopLeft;
        unit.TextAlign = Loc.Rtl ? ContentAlignment.MiddleRight : ContentAlignment.MiddleLeft;
        ClientSize = new Size(W, y);
        ResumeLayout();
        busy = false;
    }
}
