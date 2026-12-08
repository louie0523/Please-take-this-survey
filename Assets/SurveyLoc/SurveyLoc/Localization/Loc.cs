using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

//CSV 열 이름이랑 똑같이 (ko, en, ja, zh)
public enum Lang { KO = 0, EN = 1, JA = 2, ZH = 3 }

public static class Loc
{
    const string CsvPath = "Loc/strings";
    const string PrefKey = "lang";

    public static Lang Current { get; private set; } = Lang.KO;
    public static Lang Fallback = Lang.EN;
    public static event Action OnLangChanged;

    static readonly Dictionary<string, string[]> table = new Dictionary<string, string[]>();
    static readonly Dictionary<string, string> tokens = new Dictionary<string, string>();
    static readonly HashSet<string> warned = new HashSet<string>();
    static bool loaded;

    public static void Load()
    {
        table.Clear();
        loaded = true;

        int same = 0;
        foreach (var t in Resources.LoadAll<TextAsset>("Loc")) if (t.name == "strings") same++;
        if (same > 1) Debug.LogWarning("Loc: Resources/Loc/strings 가 " + same + "개 있음. 하나만 남겨야됨");

        var ta = Resources.Load<TextAsset>(CsvPath);
        if (ta == null)
        {
            Debug.LogWarning("Loc csv 없음: Resources/" + CsvPath);
            return;
        }

        var rows = ParseCsv(ta.text.TrimStart('﻿'));
        if (rows.Count == 0) return;

        int langCount = Enum.GetValues(typeof(Lang)).Length;
        var header = rows[0];
        var colToLang = new int[header.Count];
        for (int c = 0; c < header.Count; c++)
            colToLang[c] = Enum.TryParse(header[c].Trim(), true, out Lang l) ? (int)l : -1;

        for (int r = 1; r < rows.Count; r++)
        {
            var row = rows[r];
            if (row.Count == 0) continue;
            string key = row[0].Trim();
            if (key.Length == 0 || key.StartsWith("//")) continue;

            var vals = new string[langCount];
            for (int c = 1; c < row.Count && c < colToLang.Length; c++)
            {
                if (colToLang[c] < 0) continue;
                vals[colToLang[c]] = row[c].Replace("\\n", "\n");
            }

            if (table.ContainsKey(key)) Debug.LogWarning("Loc 키 중복: " + key);
            table[key] = vals;
        }
    }

    public static void Reload()
    {
        Load();
        OnLangChanged?.Invoke();
    }

    public static void SetLang(Lang l)
    {
        Current = l;
        PlayerPrefs.SetInt(PrefKey, (int)l);
        OnLangChanged?.Invoke();
    }

    public static void LoadSavedLang()
    {
        if (PlayerPrefs.HasKey(PrefKey))
        {
            Current = (Lang)PlayerPrefs.GetInt(PrefKey);
            return;
        }

        switch (Application.systemLanguage)
        {
            case SystemLanguage.Korean: Current = Lang.KO; break;
            case SystemLanguage.Japanese: Current = Lang.JA; break;
            case SystemLanguage.Chinese:
            case SystemLanguage.ChineseSimplified:
            case SystemLanguage.ChineseTraditional: Current = Lang.ZH; break;
            default: Current = Lang.EN; break;
        }
    }

    public static bool Has(string key)
    {
        if (!loaded) Load();
        return !string.IsNullOrEmpty(key) && table.ContainsKey(key);
    }

    public static string Get(string key)
    {
        if (!loaded) Load();
        if (string.IsNullOrEmpty(key)) return "";
        if (!table.TryGetValue(key, out var row))
        {
            if (warned.Add(key)) Debug.LogWarning("Loc 키 없음: " + key);
            return "#" + key;
        }

        string s = row[(int)Current];
        if (string.IsNullOrEmpty(s)) s = row[(int)Fallback];
        if (string.IsNullOrEmpty(s)) return "#" + key;
        return ApplyTokens(s);
    }

    //{room} 같은거 바꿔치기~
    public static void SetToken(string name, string value)
    {
        tokens[name] = value;
    }

    static string ApplyTokens(string s)
    {
        if (tokens.Count == 0 || s.IndexOf('{') < 0) return s;
        foreach (var kv in tokens) s = s.Replace("{" + kv.Key + "}", kv.Value);
        return s;
    }

    public static List<List<string>> ParseCsv(string text)
    {
        var rows = new List<List<string>>();
        var row = new List<string>();
        var sb = new StringBuilder();
        bool inQuote = false;

        for (int i = 0; i < text.Length; i++)
        {
            char c = text[i];
            if (inQuote)
            {
                if (c == '"')
                {
                    if (i + 1 < text.Length && text[i + 1] == '"') { sb.Append('"'); i++; }
                    else inQuote = false;
                }
                else sb.Append(c);
            }
            else
            {
                if (c == '"') inQuote = true;
                else if (c == ',') { row.Add(sb.ToString()); sb.Clear(); }
                else if (c == '\n') { row.Add(sb.ToString()); sb.Clear(); rows.Add(row); row = new List<string>(); }
                else if (c != '\r') sb.Append(c);
            }
        }

        if (sb.Length > 0 || row.Count > 0)
        {
            row.Add(sb.ToString());
            rows.Add(row);
        }
        return rows;
    }
}
