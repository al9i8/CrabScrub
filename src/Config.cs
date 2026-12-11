using System;
using System.IO;
using System.Text;

// Persists language, duration, device toggles and the notify flag to %APPDATA%\CrabScrub\settings.ini.
static class Config
{
    public const int MinSeconds = 10, MaxSeconds = 3600;
    public static readonly int[] Presets = { 30, 60, 120, 180, 300, 600 };
    public static int Duration = 60; // seconds
    public static bool Notify = true;

    static string FilePath
    {
        get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "CrabScrub", "settings.ini"); }
    }

    public static int Clamp(int s) { return Math.Max(MinSeconds, Math.Min(MaxSeconds, s)); }

    public static string FormatTime(int seconds) { return string.Format("{0}:{1:00}", seconds / 60, seconds % 60); }

    // Preset name when the duration is one of the presets, otherwise m:ss.
    public static string DurationText(int seconds)
    {
        return Array.IndexOf(Presets, seconds) >= 0 ? Loc.T("dur." + seconds) : FormatTime(seconds);
    }

    public static void Load()
    {
        try { if (File.Exists(FilePath)) Parse(File.ReadAllText(FilePath, Encoding.UTF8)); }
        catch { /* unreadable settings: keep defaults */ }
    }

    public static void Parse(string text)
    {
        foreach (string line in text.Split('\n'))
        {
            int i = line.IndexOf('=');
            if (i <= 0) continue;
            string k = line.Substring(0, i).Trim(), v = line.Substring(i + 1).Trim();
            int n;
            switch (k)
            {
                case "language": if (Array.IndexOf(Loc.Codes, v) >= 0) Loc.Current = v; break;
                case "duration": if (int.TryParse(v, out n)) Duration = Clamp(n); break;
                case "keyboard": Program.LockKeyboard = v == "1"; break;
                case "mouse": Program.LockMouse = v == "1"; break;
                case "touch": Program.LockTouch = v == "1"; break;
                case "notify": Notify = v == "1"; break;
            }
        }
    }

    public static string Serialize()
    {
        return string.Format("language={0}\nduration={1}\nkeyboard={2}\nmouse={3}\ntouch={4}\nnotify={5}\n",
            Loc.Current, Duration, Program.LockKeyboard ? 1 : 0, Program.LockMouse ? 1 : 0, Program.LockTouch ? 1 : 0, Notify ? 1 : 0);
    }

    public static void Save()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
            File.WriteAllText(FilePath, Serialize(), Encoding.UTF8);
        }
        catch { /* read-only profile: settings just won't persist */ }
    }
}
