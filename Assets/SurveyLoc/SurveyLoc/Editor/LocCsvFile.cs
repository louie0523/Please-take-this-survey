using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;

//에디터에서 strings.csv 읽고 쓰기~
public class LocCsvFile
{
    public static readonly string[] LangCols = { "ko", "en", "ja", "zh" };
    const string DefaultPath = "Assets/Resources/Loc/strings.csv";

    public string path;
    public readonly List<string> header = new List<string>();
    public readonly List<List<string>> rows = new List<List<string>>();
    readonly Dictionary<string, int> index = new Dictionary<string, int>();

    public bool Dirty { get; private set; }

    public static string FindPath()
    {
        foreach (var guid in AssetDatabase.FindAssets("strings t:TextAsset"))
        {
            string p = AssetDatabase.GUIDToAssetPath(guid).Replace('\\', '/');
            if (p.EndsWith("/Resources/Loc/strings.csv")) return p;
        }
        return null;
    }

    public static LocCsvFile Open()
    {
        string p = FindPath();
        if (p == null)
        {
            p = DefaultPath;
            Directory.CreateDirectory(Path.GetDirectoryName(p));
            File.WriteAllText(p, "key,ko,en,ja,zh,memo\n", new UTF8Encoding(true));
            AssetDatabase.ImportAsset(p);
        }

        var f = new LocCsvFile { path = p };
        f.Read(File.ReadAllText(p, Encoding.UTF8));
        return f;
    }

    void Read(string text)
    {
        header.Clear();
        rows.Clear();

        var all = Loc.ParseCsv(text.TrimStart('﻿'));
        if (all.Count == 0)
        {
            header.Add("key");
            header.AddRange(LangCols);
            header.Add("memo");
        }
        else
        {
            header.AddRange(all[0]);
            for (int i = 1; i < all.Count; i++) rows.Add(all[i]);
        }
        Reindex();
        Dirty = false;
    }

    void Reindex()
    {
        index.Clear();
        for (int i = 0; i < rows.Count; i++)
        {
            var r = rows[i];
            if (r.Count == 0) continue;
            string k = r[0].Trim();
            if (k.Length == 0 || k.StartsWith("//")) continue;
            index[k] = i;
        }
    }

    public int Col(string name, bool create = true)
    {
        for (int i = 0; i < header.Count; i++)
            if (string.Equals(header[i].Trim(), name, StringComparison.OrdinalIgnoreCase)) return i;
        if (!create) return -1;
        header.Add(name);
        Dirty = true;
        return header.Count - 1;
    }

    public bool Has(string key) => !string.IsNullOrEmpty(key) && index.ContainsKey(key);

    public string Get(string key, string col)
    {
        if (!Has(key)) return "";
        int c = Col(col, false);
        if (c < 0) return "";
        var r = rows[index[key]];
        return c < r.Count ? r[c] : "";
    }

    public void Set(string key, string col, string value)
    {
        if (string.IsNullOrEmpty(key)) return;
        int c = Col(col);
        var r = RowOf(key);
        while (r.Count <= c) r.Add("");
        value = value ?? "";
        if (r[c] == value) return;
        r[c] = value;
        Dirty = true;
    }

    public void EnsureKey(string key)
    {
        if (string.IsNullOrEmpty(key) || Has(key)) return;
        RowOf(key);
    }

    List<string> RowOf(string key)
    {
        if (index.TryGetValue(key, out int ri)) return rows[ri];
        var nr = new List<string> { key };
        rows.Add(nr);
        index[key] = rows.Count - 1;
        Dirty = true;
        return nr;
    }

    public void Save()
    {
        File.WriteAllText(path, ToCsv(header, rows), new UTF8Encoding(true));
        AssetDatabase.ImportAsset(path);
        Dirty = false;
        Loc.Reload();
    }

    public static string ToCsv(List<string> head, IEnumerable<List<string>> body)
    {
        var sb = new StringBuilder();
        WriteRow(sb, head);
        foreach (var r in body) WriteRow(sb, r);
        return sb.ToString();
    }

    static void WriteRow(StringBuilder sb, List<string> r)
    {
        for (int i = 0; i < r.Count; i++)
        {
            if (i > 0) sb.Append(',');
            sb.Append(Esc(r[i]));
        }
        sb.Append('\n');
    }

    static string Esc(string s)
    {
        if (string.IsNullOrEmpty(s)) return "";
        if (s.IndexOfAny(new[] { ',', '"', '\n', '\r' }) >= 0) return "\"" + s.Replace("\"", "\"\"") + "\"";
        return s;
    }
}
