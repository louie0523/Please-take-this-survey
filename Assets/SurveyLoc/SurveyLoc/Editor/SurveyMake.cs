using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

//설문 에셋 코드로 만드는 도우미~ (예제/메뉴 만들기에서 씀)
public static class SurveyMake
{
    public static LocCsvFile csv;

    public static void Begin()
    {
        csv = LocCsvFile.Open();
    }

    public static void End()
    {
        csv.Save();
        AssetDatabase.SaveAssets();
    }

    //위치질문 공통: 의심 + 거짓확인 50% (최대 2번)
    public static void Tracking(SurveyQuestion q, SurveyQuestion lie)
    {
        q.afterAny.Add(new UisimByAnswer { amount = 10f });

        var ch = new Chance { p = 0.5f };
        ch.then.Add(new InsertQuestion { question = lie });
        ch.then.Add(new AddCounter { counter = "liecheck", amount = 1 });

        var it = new IfThen();
        it.conditions.Add(new CounterAtLeast { counter = "liecheck", value = 2, not = true });
        it.then.Add(ch);
        q.afterAny.Add(it);
    }

    public static SurveyQuestion AskIs(string folder, string id, string key, int value, string ko, string en, SurveyQuestion lie)
    {
        var q = Q(folder, id, QType.Tracking, ko, en, key);
        q.askIs = true;
        q.askValue = value;
        Yes(q, 0);
        No(q, 1);
        Tracking(q, lie);
        return q;
    }

    public static SurveyQuestion Pool(string folder, string id, List<SurveyQuestion> pool)
    {
        var q = Q(folder, id, QType.Tracking, null, null);
        q.textKeys = new string[0];
        q.pool = new List<SurveyQuestion>(pool);
        return q;
    }

    // ───────── 도우미 ─────────
    public static void Folder(string parent, string name)
    {
        if (!AssetDatabase.IsValidFolder(parent + "/" + name)) AssetDatabase.CreateFolder(parent, name);
    }

    public static void T(string key, string ko, string en)
    {
        csv.Set(key, "ko", ko);
        csv.Set(key, "en", en);
    }

    public static SurveyQuestion Q(string folder, string id, QType type, string ko, string en, string truthKey = "")
    {
        string path = folder + "/" + id + ".asset";
        var q = AssetDatabase.LoadAssetAtPath<SurveyQuestion>(path);
        if (q == null)
        {
            q = ScriptableObject.CreateInstance<SurveyQuestion>();
            AssetDatabase.CreateAsset(q, path);
        }

        q.id = id;
        q.type = type;
        q.truthKey = truthKey;
        q.chance = 1f;
        q.textKeys = new[] { id + ".text" };
        q.answers = new List<SurveyAnswer>();
        q.showIf = new List<SurveyCondition>();
        q.afterAny = new List<SurveyEffect>();
        q.useRange = false;
        q.rangeEffects = new List<SurveyEffect>();
        q.askIs = false;
        q.askValue = 0;
        q.pool = new List<SurveyQuestion>();

        if (ko != null) T(id + ".text", ko, en);
        EditorUtility.SetDirty(q);
        return q;
    }

    public static void Variant(SurveyQuestion q, string ko, string en)
    {
        string key = q.id + ".text" + (q.textKeys.Length + 1);
        T(key, ko, en);
        var arr = new List<string>(q.textKeys) { key };
        q.textKeys = arr.ToArray();
    }

    public static SurveyAnswer Add(SurveyQuestion q, SurveyAnswer a, SurveyEffect[] fx)
    {
        if (fx != null) a.effects.AddRange(fx);
        q.answers.Add(a);
        return a;
    }

    public static SurveyAnswer A(SurveyQuestion q, string ko, string en, int value, bool isang = false, params SurveyEffect[] fx)
    {
        string key = q.id + ".a" + q.answers.Count;
        T(key, ko, en);
        return Add(q, new SurveyAnswer { textKey = key, value = value, isang = isang }, fx);
    }

    public static SurveyAnswer Raw(SurveyQuestion q, string text, int value, params SurveyEffect[] fx)
        => Add(q, new SurveyAnswer { rawText = text, value = value }, fx);

    public static SurveyAnswer Ans(SurveyQuestion q, string key, int value, params SurveyEffect[] fx)
        => Add(q, new SurveyAnswer { textKey = key, value = value }, fx);

    public static SurveyAnswer Yes(SurveyQuestion q, int value, params SurveyEffect[] fx) => Ans(q, "answer.yes", value, fx);
    public static SurveyAnswer No(SurveyQuestion q, int value, params SurveyEffect[] fx) => Ans(q, "answer.no", value, fx);

    public static void Range(SurveyQuestion q, int from, int to, params SurveyEffect[] fx)
    {
        q.useRange = true;
        q.rangeFrom = from;
        q.rangeTo = to;
        q.rangeStep = 1;
        q.rangeEffects = new List<SurveyEffect>(fx);
    }

    public static SurveySet Set(string path, params SurveyQuestion[] qs)
    {
        var s = AssetDatabase.LoadAssetAtPath<SurveySet>(path);
        if (s == null)
        {
            s = ScriptableObject.CreateInstance<SurveySet>();
            AssetDatabase.CreateAsset(s, path);
        }
        s.questions = new List<SurveyQuestion>(qs);
        EditorUtility.SetDirty(s);
        return s;
    }
}
