using System;
using System.Collections.Generic;

// Tiny localization layer. Strings live in Lang.ar.cs / Lang.en.cs - never inline them in UI code.
static class Loc
{
    public static readonly string[] Codes = { "ar", "en" };
    public static string Current = "ar"; // default language
    public static event Action Changed;
    public static bool Rtl { get { return Current == "ar"; } }

    static readonly Dictionary<string, Dictionary<string, string>> tables = new Dictionary<string, Dictionary<string, string>>
    {
        { "ar", LangAr.Strings },
        { "en", LangEn.Strings }
    };

    public static string T(string key)
    {
        string v;
        if (tables[Current].TryGetValue(key, out v)) return v;
        if (tables["en"].TryGetValue(key, out v)) return v;
        return key;
    }

    public static string F(string key, params object[] args) { return string.Format(T(key), args); }

    public static void Set(string code)
    {
        if (Array.IndexOf(Codes, code) < 0 || code == Current) return;
        Current = code;
        if (Changed != null) Changed();
    }

    // Keys present in one language but not the other (self-test asserts this is empty).
    public static List<string> Mismatches()
    {
        var bad = new List<string>();
        foreach (string k in tables["en"].Keys) if (!tables["ar"].ContainsKey(k)) bad.Add("ar missing " + k);
        foreach (string k in tables["ar"].Keys) if (!tables["en"].ContainsKey(k)) bad.Add("en missing " + k);
        foreach (var t in tables)
            foreach (var kv in t.Value)
                if (kv.Value.Trim().Length == 0) bad.Add(t.Key + " empty " + kv.Key);
        return bad;
    }
}
