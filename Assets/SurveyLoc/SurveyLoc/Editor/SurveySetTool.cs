using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

public class SurveySetTool : EditorWindow
{
    SurveySet set;
    LocCsvFile csv;
    SerializedObject qso;

    int sel = -1;
    string search = "";
    Vector2 listScroll, detailScroll, helpScroll, problemScroll;
    bool showHelp;
    readonly bool[] showLang = { true, true, false, false };

    QType newType = QType.Normal;
    string idPrefix = "q_";
    const int IdDigits = 3;
    string nextId = "";

    bool exportMissingOnly;
    int missingLang = 1;

    readonly List<(string msg, int q)> problems = new List<(string, int)>();
    readonly Dictionary<string, bool> fold = new Dictionary<string, bool>();

    [MenuItem("Tools/설문 셋 툴")]
    static void Open()
    {
        GetWindow<SurveySetTool>("설문 셋 툴");
    }

    void OnEnable()
    {
        csv = LocCsvFile.Open();
        RefreshNextId();
    }

    void OnFocus() => RefreshNextId();
    void OnProjectChange() { RefreshNextId(); Repaint(); }

    void OnDestroy()
    {
        if (csv != null && csv.Dirty &&
            EditorUtility.DisplayDialog("설문 셋 툴", "저장 안 한 문장 수정이 있음. 저장할까?", "저장", "버리기"))
            csv.Save();
    }

    void OnGUI()
    {
        if (csv == null) csv = LocCsvFile.Open();

        Toolbar();

        if (showHelp)
        {
            HelpPane();
            return;
        }

        if (set == null)
        {
            EditorGUILayout.HelpBox("위에 SurveySet 넣기 (Project 우클릭 → Create → Survey → Set)", MessageType.Info);
            return;
        }

        EditorGUILayout.BeginHorizontal();
        ListPane();
        DetailPane();
        EditorGUILayout.EndHorizontal();

        ProblemPane();
    }

    // ───────── 툴바 ─────────
    void Toolbar()
    {
        EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);
        var ns = (SurveySet)EditorGUILayout.ObjectField(set, typeof(SurveySet), false, GUILayout.Width(220));
        if (ns != set)
        {
            set = ns;
            sel = -1;
            qso = null;
            problems.Clear();
        }

        GUILayout.FlexibleSpace();

        GUI.enabled = csv.Dirty;
        if (GUILayout.Button(csv.Dirty ? "CSV 저장 *" : "CSV 저장", EditorStyles.toolbarButton, GUILayout.Width(72))) csv.Save();
        GUI.enabled = true;

        if (GUILayout.Button("CSV 다시 읽기", EditorStyles.toolbarButton))
        {
            if (!csv.Dirty || EditorUtility.DisplayDialog("다시 읽기", "저장 안 한 수정이 날아감. 괜찮?", "ㅇㅇ", "취소"))
                csv = LocCsvFile.Open();
        }

        GUI.enabled = set != null;
        if (GUILayout.Button("내보내기", EditorStyles.toolbarButton)) Export();
        if (GUILayout.Button("가져오기", EditorStyles.toolbarButton)) Import();
        if (GUILayout.Button("검사", EditorStyles.toolbarButton)) Validate();
        GUI.enabled = true;

        showHelp = GUILayout.Toggle(showHelp, "사용법", EditorStyles.toolbarButton);
        EditorGUILayout.EndHorizontal();

        EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);
        GUILayout.Label("보이는 언어", GUILayout.Width(62));
        for (int i = 0; i < LocCsvFile.LangCols.Length; i++)
            showLang[i] = GUILayout.Toggle(showLang[i], LocCsvFile.LangCols[i].ToUpper(), EditorStyles.toolbarButton, GUILayout.Width(34));

        GUILayout.Space(16);
        exportMissingOnly = GUILayout.Toggle(exportMissingOnly, "번역 안 된 것만 내보내기", EditorStyles.toolbarButton);
        if (exportMissingOnly)
            missingLang = EditorGUILayout.Popup(missingLang, Upper(LocCsvFile.LangCols), EditorStyles.toolbarPopup, GUILayout.Width(48));

        GUILayout.FlexibleSpace();
        GUILayout.Label(csv.path, EditorStyles.miniLabel);
        EditorGUILayout.EndHorizontal();
    }

    // ───────── 왼쪽 목록 ─────────
    void ListPane()
    {
        EditorGUILayout.BeginVertical(GUILayout.Width(320));
        search = EditorGUILayout.TextField(search, EditorStyles.toolbarSearchField);

        listScroll = EditorGUILayout.BeginScrollView(listScroll);
        var qs = set.questions;
        for (int i = 0; i < qs.Count; i++)
        {
            var q = qs[i];
            string label = q == null ? $"{i}. (비어있음)" : $"{i}. {q.id}  [{q.type}]  {Preview(q)}";
            if (search.Length > 0 && label.IndexOf(search, StringComparison.OrdinalIgnoreCase) < 0) continue;

            var bg = GUI.backgroundColor;
            if (i == sel) GUI.backgroundColor = new Color(0.45f, 0.7f, 1f);
            EditorGUILayout.BeginHorizontal("box");
            GUI.backgroundColor = bg;

            if (GUILayout.Button(label, EditorStyles.label, GUILayout.MinWidth(150))) Select(i);
            if (GUILayout.Button("▲", GUILayout.Width(22)) && i > 0) { Move(i, -1); GUIUtility.ExitGUI(); }
            if (GUILayout.Button("▼", GUILayout.Width(22)) && i < qs.Count - 1) { Move(i, 1); GUIUtility.ExitGUI(); }
            if (GUILayout.Button("X", GUILayout.Width(22))) { RemoveAt(i); GUIUtility.ExitGUI(); }
            EditorGUILayout.EndHorizontal();
        }
        EditorGUILayout.EndScrollView();

        EditorGUILayout.BeginHorizontal();
        GUILayout.Label("id 앞글자", GUILayout.Width(56));
        string np = EditorGUILayout.TextField(idPrefix, GUILayout.Width(60));
        if (np != idPrefix) { idPrefix = np; RefreshNextId(); }
        newType = (QType)EditorGUILayout.EnumPopup(newType);
        EditorGUILayout.EndHorizontal();

        if (GUILayout.Button($"+ 새 질문 ({nextId})", GUILayout.Height(24))) { AddNew(); GUIUtility.ExitGUI(); }

        var add = (SurveyQuestion)EditorGUILayout.ObjectField("기존 에셋 추가", null, typeof(SurveyQuestion), false);
        if (add != null)
        {
            Undo.RecordObject(set, "질문 추가");
            set.questions.Add(add);
            EditorUtility.SetDirty(set);
            Select(set.questions.Count - 1);
        }

        EditorGUILayout.EndVertical();
    }

    string Preview(SurveyQuestion q)
    {
        if (q.pool != null && q.pool.Count > 0) return "(풀 " + q.pool.Count + "개)";
        if (q.textKeys == null || q.textKeys.Length == 0) return "";
        string s = csv.Get(q.textKeys[0], "ko");
        if (string.IsNullOrEmpty(s)) s = csv.Get(q.textKeys[0], "en");
        return s.Length > 22 ? s.Substring(0, 22) + "…" : s;
    }

    void Select(int i)
    {
        sel = i;
        qso = null;
        GUI.FocusControl(null);
    }

    void Move(int i, int d)
    {
        Undo.RecordObject(set, "질문 순서");
        var q = set.questions[i];
        set.questions.RemoveAt(i);
        set.questions.Insert(i + d, q);
        EditorUtility.SetDirty(set);
        if (sel == i) sel = i + d;
        else if (sel == i + d) sel = i;
    }

    void RemoveAt(int i)
    {
        var q = set.questions[i];
        int r = q == null ? 0 : EditorUtility.DisplayDialogComplex("질문 빼기",
            $"{q.id} 어떻게 할까?\n(CSV 문장은 그대로 남음)", "셋에서만 빼기", "취소", "에셋까지 삭제");
        if (r == 1) return;

        Undo.RecordObject(set, "질문 빼기");
        set.questions.RemoveAt(i);
        EditorUtility.SetDirty(set);
        if (r == 2) AssetDatabase.DeleteAsset(AssetDatabase.GetAssetPath(q));

        sel = Mathf.Min(sel, set.questions.Count - 1);
        qso = null;
        RefreshNextId();
    }

    // ───────── id 자동 ─────────
    void RefreshNextId()
    {
        int max = 0;
        foreach (var guid in AssetDatabase.FindAssets("t:SurveyQuestion"))
        {
            var q = AssetDatabase.LoadAssetAtPath<SurveyQuestion>(AssetDatabase.GUIDToAssetPath(guid));
            if (q == null || string.IsNullOrEmpty(q.id) || !q.id.StartsWith(idPrefix)) continue;
            if (int.TryParse(q.id.Substring(idPrefix.Length), out int n)) max = Mathf.Max(max, n);
        }
        nextId = idPrefix + (max + 1).ToString("D" + IdDigits);
    }

    void AddNew()
    {
        RefreshNextId();
        string id = nextId;

        string setDir = Path.GetDirectoryName(AssetDatabase.GetAssetPath(set)).Replace('\\', '/');
        string dir = setDir + "/Questions";
        if (!AssetDatabase.IsValidFolder(dir)) AssetDatabase.CreateFolder(setDir, "Questions");

        var q = CreateInstance<SurveyQuestion>();
        q.id = id;
        q.type = newType;
        q.textKeys = new[] { id + ".text" };
        q.answers = new List<SurveyAnswer>
        {
            new SurveyAnswer { textKey = "answer.yes", value = 0 },
            new SurveyAnswer { textKey = "answer.no", value = 1 },
        };

        AssetDatabase.CreateAsset(q, AssetDatabase.GenerateUniqueAssetPath(dir + "/" + id + ".asset"));

        Undo.RecordObject(set, "새 질문");
        int at = sel >= 0 ? sel + 1 : set.questions.Count;
        set.questions.Insert(at, q);
        EditorUtility.SetDirty(set);
        AssetDatabase.SaveAssets();

        csv.EnsureKey(id + ".text");
        csv.EnsureKey("answer.yes");
        csv.EnsureKey("answer.no");

        Select(at);
        RefreshNextId();
    }

    // ───────── 오른쪽 상세 ─────────
    void DetailPane()
    {
        EditorGUILayout.BeginVertical();

        if (sel < 0 || sel >= set.questions.Count || set.questions[sel] == null)
        {
            EditorGUILayout.HelpBox("왼쪽에서 질문 고르기", MessageType.None);
            EditorGUILayout.EndVertical();
            return;
        }

        var q = set.questions[sel];
        if (qso == null || qso.targetObject != q) qso = new SerializedObject(q);
        qso.Update();

        detailScroll = EditorGUILayout.BeginScrollView(detailScroll);

        EditorGUILayout.BeginHorizontal();
        EditorGUILayout.LabelField(AssetDatabase.GetAssetPath(q), EditorStyles.miniLabel);
        if (GUILayout.Button("인스펙터로", GUILayout.Width(72))) Selection.activeObject = q;
        EditorGUILayout.EndHorizontal();

        EditorGUILayout.PropertyField(qso.FindProperty("id"));
        EditorGUILayout.PropertyField(qso.FindProperty("type"));
        EditorGUILayout.PropertyField(qso.FindProperty("truthKey"));
        EditorGUILayout.PropertyField(qso.FindProperty("chance"));

        var askIs = qso.FindProperty("askIs");
        EditorGUILayout.PropertyField(askIs, new GUIContent("예/아니오 값확인"));
        if (askIs.boolValue)
        {
            EditorGUI.indentLevel++;
            EditorGUILayout.PropertyField(qso.FindProperty("askValue"), new GUIContent("이 값입니까?"));
            EditorGUILayout.LabelField("답 value: 예 0 / 아니오 1. 아니오한 값, 예한 항목은 다시 안 나옴", EditorStyles.miniLabel);
            EditorGUI.indentLevel--;
        }
        EditorGUILayout.PropertyField(qso.FindProperty("pool"), new GUIContent("풀 (여기서 하나 뽑힘)"), true);

        // 질문 문장
        Header("질문 문장");
        var tk = qso.FindProperty("textKeys");
        for (int i = 0; i < tk.arraySize; i++)
        {
            EditorGUILayout.BeginVertical("box");
            EditorGUILayout.BeginHorizontal();
            var kp = tk.GetArrayElementAtIndex(i);
            EditorGUILayout.PropertyField(kp, new GUIContent(i == 0 ? "key" : "변형 " + i));
            if (GUILayout.Button("X", GUILayout.Width(22)))
            {
                tk.DeleteArrayElementAtIndex(i);
                EditorGUILayout.EndHorizontal();
                EditorGUILayout.EndVertical();
                break;
            }
            EditorGUILayout.EndHorizontal();
            LangFields(kp.stringValue, q.id);
            EditorGUILayout.EndVertical();
        }
        if (GUILayout.Button("+ 문장 변형"))
        {
            string k = q.id + ".text" + (tk.arraySize + 1);
            tk.arraySize++;
            tk.GetArrayElementAtIndex(tk.arraySize - 1).stringValue = k;
            csv.EnsureKey(k);
        }

        // 답
        Header("답");
        var useRange = qso.FindProperty("useRange");
        EditorGUILayout.PropertyField(useRange, new GUIContent("숫자 범위 답"));
        if (useRange.boolValue)
        {
            EditorGUILayout.PropertyField(qso.FindProperty("rangeFrom"));
            EditorGUILayout.PropertyField(qso.FindProperty("rangeTo"));
            EditorGUILayout.PropertyField(qso.FindProperty("rangeStep"));
            EditorGUILayout.PropertyField(qso.FindProperty("rangeEffects"), true);
        }
        else
        {
            AnswersGUI(q, qso.FindProperty("answers"));
        }

        Header("질문 조건 / 공통 효과");
        EditorGUILayout.PropertyField(qso.FindProperty("showIf"), true);
        EditorGUILayout.PropertyField(qso.FindProperty("afterAny"), true);
        EditorGUILayout.PropertyField(qso.FindProperty("beforeShow"), new GUIContent("Before Show (뜨기 직전)"), true);

        EditorGUILayout.EndScrollView();
        qso.ApplyModifiedProperties();
        EditorGUILayout.EndVertical();
    }

    void AnswersGUI(SurveyQuestion q, SerializedProperty ans)
    {
        for (int i = 0; i < ans.arraySize; i++)
        {
            var a = ans.GetArrayElementAtIndex(i);
            var keyP = a.FindPropertyRelative("textKey");
            var rawP = a.FindPropertyRelative("rawText");

            EditorGUILayout.BeginVertical("box");
            EditorGUILayout.BeginHorizontal();
            GUILayout.Label("답 " + i, EditorStyles.boldLabel, GUILayout.Width(40));
            GUILayout.Label("value", GUILayout.Width(36));
            EditorGUILayout.PropertyField(a.FindPropertyRelative("value"), GUIContent.none, GUILayout.Width(40));
            var isang = a.FindPropertyRelative("isang");
            isang.boolValue = GUILayout.Toggle(isang.boolValue, "이상한 답", GUILayout.Width(72));
            GUILayout.FlexibleSpace();
            bool stop = false;
            if (GUILayout.Button("▲", GUILayout.Width(22)) && i > 0) { ans.MoveArrayElement(i, i - 1); stop = true; }
            if (!stop && GUILayout.Button("▼", GUILayout.Width(22)) && i < ans.arraySize - 1) { ans.MoveArrayElement(i, i + 1); stop = true; }
            if (!stop && GUILayout.Button("X", GUILayout.Width(22))) { ans.DeleteArrayElementAtIndex(i); stop = true; }
            EditorGUILayout.EndHorizontal();

            if (stop)
            {
                EditorGUILayout.EndVertical();
                break;
            }

            EditorGUILayout.PropertyField(keyP, new GUIContent("key"));
            if (string.IsNullOrEmpty(rawP.stringValue)) LangFields(keyP.stringValue, q.id);
            EditorGUILayout.PropertyField(rawP, new GUIContent("rawText (번역X)"));

            string fk = q.name + "/" + i;
            fold.TryGetValue(fk, out bool open);
            open = EditorGUILayout.Foldout(open, "언어 제한 / 조건 / 효과", true);
            fold[fk] = open;
            if (open)
            {
                EditorGUI.indentLevel++;
                EditorGUILayout.PropertyField(a.FindPropertyRelative("onlyLangs"), true);
                EditorGUILayout.PropertyField(a.FindPropertyRelative("showIf"), true);
                EditorGUILayout.PropertyField(a.FindPropertyRelative("effects"), true);
                EditorGUI.indentLevel--;
            }
            EditorGUILayout.EndVertical();
        }

        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("+ 답 (" + q.id + ".a?)")) AddAnswer(ans, NextAnswerKey(q, ans), ans.arraySize);
        if (GUILayout.Button("+ 예/아니오"))
        {
            AddAnswer(ans, "answer.yes", 0);
            AddAnswer(ans, "answer.no", 1);
        }
        if (GUILayout.Button("+ 예/아니오/모르겠습니다"))
        {
            AddAnswer(ans, "answer.yes", 0);
            AddAnswer(ans, "answer.no", 1);
            AddAnswer(ans, "answer.dontknow", 2);
        }
        EditorGUILayout.EndHorizontal();
    }

    string NextAnswerKey(SurveyQuestion q, SerializedProperty ans)
    {
        var used = new HashSet<string>();
        for (int i = 0; i < ans.arraySize; i++)
            used.Add(ans.GetArrayElementAtIndex(i).FindPropertyRelative("textKey").stringValue);

        int n = 0;
        while (used.Contains(q.id + ".a" + n) || csv.Has(q.id + ".a" + n)) n++;
        return q.id + ".a" + n;
    }

    void AddAnswer(SerializedProperty ans, string key, int value)
    {
        ans.arraySize++;
        var a = ans.GetArrayElementAtIndex(ans.arraySize - 1);
        a.FindPropertyRelative("textKey").stringValue = key;
        a.FindPropertyRelative("rawText").stringValue = "";
        a.FindPropertyRelative("value").intValue = value;
        a.FindPropertyRelative("isang").boolValue = false;
        a.FindPropertyRelative("onlyLangs").ClearArray();
        //복사된 참조 끊기~
        a.FindPropertyRelative("showIf").ClearArray();
        a.FindPropertyRelative("effects").ClearArray();
        csv.EnsureKey(key);
    }

    void LangFields(string key, string ownerId)
    {
        if (string.IsNullOrEmpty(key)) return;

        if (!csv.Has(key))
        {
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.HelpBox("CSV에 없는 키", MessageType.Warning);
            if (GUILayout.Button("키 만들기", GUILayout.Width(72), GUILayout.Height(38))) csv.EnsureKey(key);
            EditorGUILayout.EndHorizontal();
            return;
        }

        if (!key.StartsWith(ownerId + "."))
            EditorGUILayout.LabelField("공용 키: 고치면 쓰는 곳 전부 바뀜", EditorStyles.miniLabel);

        for (int l = 0; l < LocCsvFile.LangCols.Length; l++)
        {
            if (!showLang[l]) continue;
            string col = LocCsvFile.LangCols[l];
            string old = csv.Get(key, col);
            string nv = EditorGUILayout.TextField(col.ToUpper(), old);
            if (nv != old) csv.Set(key, col, nv);
        }
    }

    static void Header(string t)
    {
        EditorGUILayout.Space(6);
        EditorGUILayout.LabelField(t, EditorStyles.boldLabel);
    }

    static string[] Upper(string[] a)
    {
        var r = new string[a.Length];
        for (int i = 0; i < a.Length; i++) r[i] = a[i].ToUpper();
        return r;
    }

    // ───────── 내보내기 / 가져오기 ─────────
    IEnumerable<(string key, string info)> CollectKeys()
    {
        foreach (var q in set.questions)
        {
            if (q == null) continue;

            if (q.textKeys != null)
                for (int i = 0; i < q.textKeys.Length; i++)
                    if (!string.IsNullOrEmpty(q.textKeys[i]))
                        yield return (q.textKeys[i], $"{q.id} | {q.type} | 질문" + (i > 0 ? " 변형" + i : ""));

            if (q.useRange || q.answers == null) continue;
            for (int i = 0; i < q.answers.Count; i++)
            {
                var a = q.answers[i];
                if (a == null || string.IsNullOrEmpty(a.textKey)) continue;
                yield return (a.textKey, $"{q.id} | 답{i} | value={a.value}" + (a.isang ? " | 이상한 답" : ""));
            }
        }
    }

    void Export()
    {
        string p = EditorUtility.SaveFilePanel("설문 문장 내보내기", "", set.name + "_loc.csv", "csv");
        if (string.IsNullOrEmpty(p)) return;

        var head = new List<string> { "key" };
        head.AddRange(LocCsvFile.LangCols);
        head.Add("info");

        var body = new List<List<string>>();
        var done = new HashSet<string>();
        foreach (var (key, info) in CollectKeys())
        {
            if (!done.Add(key)) continue;
            if (exportMissingOnly && !string.IsNullOrEmpty(csv.Get(key, LocCsvFile.LangCols[missingLang]))) continue;

            var r = new List<string> { key };
            foreach (var col in LocCsvFile.LangCols) r.Add(csv.Get(key, col));
            r.Add(info);
            body.Add(r);
        }

        File.WriteAllText(p, LocCsvFile.ToCsv(head, body), new UTF8Encoding(true));
        ShowNotification(new GUIContent(body.Count + "줄 내보냄"));
        EditorUtility.RevealInFinder(p);
    }

    void Import()
    {
        string p = EditorUtility.OpenFilePanel("번역 CSV 가져오기", "", "csv");
        if (string.IsNullOrEmpty(p)) return;

        var all = Loc.ParseCsv(File.ReadAllText(p, Encoding.UTF8).TrimStart('﻿'));
        if (all.Count < 2)
        {
            EditorUtility.DisplayDialog("가져오기", "내용 없음", "ㅇㅋ");
            return;
        }

        var h = all[0];
        int keyCol = h.FindIndex(x => x.Trim().Equals("key", StringComparison.OrdinalIgnoreCase));
        if (keyCol < 0) keyCol = 0;

        var langCols = new List<(int c, string name)>();
        for (int c = 0; c < h.Count; c++)
        {
            string n = h[c].Trim().ToLower();
            if (Array.IndexOf(LocCsvFile.LangCols, n) >= 0) langCols.Add((c, n));
        }

        var pending = new List<(string key, string col, string val)>();
        int newKeys = 0;
        for (int r = 1; r < all.Count; r++)
        {
            var row = all[r];
            if (keyCol >= row.Count) continue;
            string key = row[keyCol].Trim();
            if (key.Length == 0 || key.StartsWith("//")) continue;
            if (!csv.Has(key)) newKeys++;

            foreach (var (c, name) in langCols)
            {
                if (c >= row.Count) continue;
                string v = row[c];
                if (string.IsNullOrEmpty(v)) continue; //빈칸은 안건드림
                if (csv.Get(key, name) != v) pending.Add((key, name, v));
            }
        }

        if (pending.Count == 0)
        {
            EditorUtility.DisplayDialog("가져오기", "바뀐 거 없음", "ㅇㅋ");
            return;
        }

        if (!EditorUtility.DisplayDialog("가져오기",
                $"{pending.Count}칸 바뀜 (새 키 {newKeys}개)\n적용하고 strings.csv 저장할까?", "적용", "취소"))
            return;

        foreach (var (key, col, val) in pending) csv.Set(key, col, val);
        csv.Save();
        ShowNotification(new GUIContent(pending.Count + "칸 적용"));
    }

    // ───────── 검사 ─────────
    void Validate()
    {
        problems.Clear();
        var ids = new Dictionary<string, int>();

        for (int i = 0; i < set.questions.Count; i++)
        {
            var q = set.questions[i];
            if (q == null) { problems.Add(($"{i}번 칸 비어있음", i)); continue; }

            if (string.IsNullOrEmpty(q.id)) problems.Add(($"{i}번 id 없음", i));
            else if (ids.TryGetValue(q.id, out int prev)) problems.Add(($"{q.id} id 중복 ({prev}번이랑)", i));
            else ids[q.id] = i;

            bool isPool = q.pool != null && q.pool.Count > 0;
            if (isPool) { }
            else if (q.textKeys == null || q.textKeys.Length == 0) problems.Add(($"{q.id} 질문 문장 없음", i));
            else foreach (var k in q.textKeys) CheckKey(k, q.id + " 질문", i);

            if (q.askIs && string.IsNullOrEmpty(q.truthKey))
                problems.Add(($"{q.id} 예/아니오 값확인인데 truthKey 없음", i));
            if (q.askIs && q.answers != null)
                foreach (var an in q.answers)
                    if (an.value != 0 && an.value != 1) { problems.Add(($"{q.id} 예/아니오 값확인은 답 value 0/1만", i)); break; }
            if (q.pool != null && q.pool.Count > 0)
            {
                foreach (var pq in q.pool)
                {
                    if (pq == null) problems.Add(($"{q.id} 풀에 빈 칸", i));
                    else if (pq.textKeys != null) foreach (var k in pq.textKeys) CheckKey(k, $"{q.id} 풀 {pq.id}", i);
                }
                continue; //풀 자리는 자기 문장/답 없어도 됨
            }

            if (!string.IsNullOrEmpty(q.truthKey) && q.type == QType.Normal)
                problems.Add(($"{q.id} Normal인데 truthKey 있음 (거짓말 판정됨)", i));

            CheckEffects(q.showIf, q.id + " showIf", i);
            CheckEffects(q.afterAny, q.id + " afterAny", i);
            CheckEffects(q.beforeShow, q.id + " beforeShow", i);

            if (q.useRange) continue;
            if (q.answers == null || q.answers.Count == 0) { problems.Add(($"{q.id} 답 없음", i)); continue; }

            for (int a = 0; a < q.answers.Count; a++)
            {
                var an = q.answers[a];
                if (string.IsNullOrEmpty(an.textKey) && string.IsNullOrEmpty(an.rawText))
                    problems.Add(($"{q.id} 답{a} 글자 없음", i));
                else if (string.IsNullOrEmpty(an.rawText))
                    CheckKey(an.textKey, $"{q.id} 답{a}", i);

                CheckEffects(an.showIf, $"{q.id} 답{a} showIf", i);
                CheckEffects(an.effects, $"{q.id} 답{a} effects", i);
            }
        }

        if (problems.Count == 0) problems.Add(("문제 없음", -1));
    }

    void CheckKey(string key, string where, int qi)
    {
        if (string.IsNullOrEmpty(key)) { problems.Add(($"{where}: 빈 키", qi)); return; }
        if (!csv.Has(key)) { problems.Add(($"{where}: CSV에 없는 키 {key}", qi)); return; }
        if (string.IsNullOrEmpty(csv.Get(key, "ko"))) problems.Add(($"{where}: KO 비어있음 ({key})", qi));
        if (string.IsNullOrEmpty(csv.Get(key, "en"))) problems.Add(($"{where}: EN 비어있음 ({key})", qi));
    }

    void CheckEffects<T>(List<T> list, string where, int qi) where T : class
    {
        if (list == null) return;
        foreach (var e in list)
            if (e == null) problems.Add(($"{where}: 종류 안 고른 빈 블록", qi));
    }

    void ProblemPane()
    {
        if (problems.Count == 0) return;

        EditorGUILayout.BeginHorizontal();
        EditorGUILayout.LabelField($"검사 결과 ({problems.Count})", EditorStyles.boldLabel);
        if (GUILayout.Button("닫기", GUILayout.Width(44))) problems.Clear();
        EditorGUILayout.EndHorizontal();

        problemScroll = EditorGUILayout.BeginScrollView(problemScroll, GUILayout.MaxHeight(120));
        foreach (var (msg, q) in problems)
        {
            if (GUILayout.Button(msg, EditorStyles.helpBox) && q >= 0) Select(q);
        }
        EditorGUILayout.EndScrollView();
    }

    // ───────── 사용법 ─────────
    void HelpPane()
    {
        helpScroll = EditorGUILayout.BeginScrollView(helpScroll);
        var st = new GUIStyle(EditorStyles.label) { wordWrap = true, richText = true };
        GUILayout.Label(HelpText, st);
        EditorGUILayout.EndScrollView();
    }

    const string HelpText =
@"<b><size=14>설문 셋 툴</size></b>
Tools → 설문 셋 툴

<b>■ 기본 흐름</b>
1. Project 우클릭 → Create → Survey → Set 으로 셋 만들기
2. 툴 맨 위 칸에 셋 넣기
3. 왼쪽 아래 [+ 새 질문] → id 자동으로 붙음 (q_001, q_002 ...)
   셋 에셋 옆 Questions 폴더에 질문 에셋 생김
   선택된 질문 바로 다음에 끼워짐 (선택 없으면 맨 뒤)
4. 오른쪽에서 문장 입력 (KO, EN 칸에 바로 쓰면 됨)
5. 다 썼으면 툴바 [CSV 저장] → Resources/Loc/strings.csv에 저장
   * 붙어있으면 저장 안 한 거. 창 닫을 때도 물어봄

<b>■ 키 규칙 (자동으로 이렇게 만들어짐)</b>
질문 문장   q_001.text
문장 변형   q_001.text2, q_001.text3   (여러 개면 랜덤으로 하나 나옴)
답          q_001.a0, q_001.a1 ...
공용 답     answer.yes / answer.no / answer.dontknow
공용 키(질문 id로 시작 안하는 키)는 고치면 쓰는 곳 전부 바뀜

<b>■ 왼쪽 목록</b>
검색칸: id, 타입, 한국어 문장으로 검색
▲ ▼: 순서 바꾸기 (게임에서 나오는 순서)
X: 셋에서 빼기 / 에셋까지 삭제 선택. CSV 문장은 안 지워짐
id 앞글자: 기본 q_ . 메뉴용이면 menu_ 같은 걸로 바꾸면 menu_001부터 따로 셈
기존 에셋 추가: 다른 셋에 있는 질문 재활용

<b>■ 오른쪽 상세</b>
id         겹치면 안됨. AnsweredWith, SkipTo가 이걸로 찾음
type       Normal 평범 / Creepy 섬뜩 / Tracking 위치 / Event 사건 / LieCheck 거짓확인 / Menu 메뉴
truthKey   넣으면 거짓말 판정함. ctx.truths[truthKey] 랑 답 value 비교
chance     이 질문이 나올 확률
value      답마다 숫자. 위치질문이면 방 정보 값이랑 맞춰야됨 (예: 0 빨강, 1 파랑)
이상한 답  체크하면 고를 때 isang 카운터 +1
rawText    번역 안하는 글자 (숫자 같은거). 있으면 key 무시
숫자 범위 답  0~100 볼륨 같은거. 답이 자동으로 생기고 rangeEffects가 실행됨
언어 제한  onlyLangs에 KO만 넣으면 한국어에서만 보이는 답
조건/효과  + 누르고 드롭다운에서 종류 고르기. [인스펙터로] 눌러서 봐도 똑같음

<b>■ 번역 보내기 / 받기</b>
[내보내기]   이 셋에 쓰인 키만 골라서 csv로 저장
             열: key, ko, en, ja, zh, info
             info는 어느 질문/답인지 메모라 번역할 때 참고용 (가져올 때 무시됨)
번역 안 된 것만 내보내기   켜고 언어 고르면 그 언어가 빈 줄만 나감
[가져오기]   번역된 csv 고르면 바뀐 칸 수 보여주고 적용
             빈 칸은 안 건드림 (실수로 지워지는거 방지)
             새 키도 추가됨
             적용하면 strings.csv 바로 저장
엑셀로 열 때: UTF-8 BOM으로 저장돼서 한글 안 깨짐
구글 시트: 파일 → 가져오기 → 업로드, 다 하면 파일 → 다운로드 → CSV

<b>■ 검사</b>
id 중복, 빈 칸, CSV에 없는 키, KO/EN 빈 번역, 종류 안 고른 빈 블록 찾아줌
결과 누르면 그 질문으로 감

<b>■ 기타</b>
보이는 언어   상세 화면에 보일 언어 칸 고르기 (JA, ZH 켜면 일본어 중국어 칸 나옴)
CSV 다시 읽기 밖에서 strings.csv 직접 고쳤을 때
줄바꿈        문장에 \n 쓰면 게임에서 줄바꿈
토큰          {now} 같은거 쓰고 코드에서 Loc.SetToken(""now"", ""12"")

<b>■ 주의</b>
효과/조건 클래스 이름 바꾸면 넣어둔 블록 날아감
CSV 저장 전에 플레이 누르면 예전 문장으로 나옴";
}
