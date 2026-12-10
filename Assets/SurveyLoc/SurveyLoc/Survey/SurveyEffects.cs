using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public abstract class SurveyEffect
{
    public abstract void Run(SurveyContext ctx);

    public static void RunAll(List<SurveyEffect> list, SurveyContext ctx)
    {
        if (list == null) return;
        foreach (var e in list) e?.Run(ctx);
    }
}

[Serializable]
public class AddCounter : SurveyEffect
{
    public string counter = SurveyContext.ISANG;
    public int amount = 1;
    public override void Run(SurveyContext ctx) => ctx.Add(counter, amount);
}

[Serializable]
public class SetFlag : SurveyEffect
{
    public string flag;
    public bool on = true;
    public override void Run(SurveyContext ctx) => ctx.SetFlag(flag, on);
}

[Serializable]
public class SetTruth : SurveyEffect
{
    public string truthKey;
    public int value;
    public override void Run(SurveyContext ctx) => ctx.truths[truthKey] = value;
}

//고른 답이랑 맞는 방들 의심+
[Serializable]
public class UisimByAnswer : SurveyEffect
{
    public float amount = 10f;
    public float noMul = 0.4f; //예/아니오 질문에서 아니오면 "그 값 아닌 방들" + amount*noMul

    public override void Run(SurveyContext ctx)
    {
        var q = ctx.CurrentQuestion;
        if (q == null) return;

        if (q.askIs)
        {
            if (ctx.LastValue == 0) ctx.RaiseUisim(q.truthKey, q.askValue, amount);
            else ctx.RaiseUisim(q.truthKey, q.askValue, amount * noMul, true);
            return;
        }
        ctx.RaiseUisim(q.truthKey, ctx.LastValue, amount);
    }
}

//게임쪽에서 이름으로 받아서 처리~
[Serializable]
public class RaiseEvent : SurveyEffect
{
    public string name;
    public float f;
    public string s;
    public bool useAnswerValue = true;
    public int i;
    public override void Run(SurveyContext ctx) => ctx.Raise(name, useAnswerValue ? ctx.LastValue : i, f, s);
}

[Serializable]
public class PlaySound : SurveyEffect
{
    public AudioClip clip;
    [Range(0f, 1f)] public float volume = 1f;
    public bool holdQuestion = true; //소리 끝날때까지 다음 질문 대기

    public override void Run(SurveyContext ctx)
    {
        ctx.PlaySound(clip, volume);
        if (holdQuestion && clip != null) ctx.Hold(clip.length);
    }
}

[Serializable]
public class InsertQuestion : SurveyEffect
{
    public SurveyQuestion question;
    public override void Run(SurveyContext ctx) => ctx.flow?.Insert(question);
}

[Serializable]
public class SkipTo : SurveyEffect
{
    public string questionId;
    public override void Run(SurveyContext ctx) => ctx.flow?.SkipTo(questionId);
}

[Serializable]
public class EndSurvey : SurveyEffect
{
    public override void Run(SurveyContext ctx) => ctx.flow?.End();
}

[Serializable]
public class SetLanguage : SurveyEffect
{
    public Lang lang;
    public override void Run(SurveyContext ctx) => Loc.SetLang(lang);
}

[Serializable]
public class SetToken : SurveyEffect
{
    public string token;
    public string value;
    public override void Run(SurveyContext ctx) => Loc.SetToken(token, value);
}

[Serializable]
public class Chance : SurveyEffect
{
    [Range(0f, 1f)] public float p = 0.5f;
    [SerializeReference, SubclassPicker] public List<SurveyEffect> then = new List<SurveyEffect>();
    [SerializeReference, SubclassPicker] public List<SurveyEffect> otherwise = new List<SurveyEffect>();

    public override void Run(SurveyContext ctx)
    {
        RunAll(UnityEngine.Random.value < p ? then : otherwise, ctx);
    }
}

[Serializable]
public class IfThen : SurveyEffect
{
    [SerializeReference, SubclassPicker] public List<SurveyCondition> conditions = new List<SurveyCondition>();
    [SerializeReference, SubclassPicker] public List<SurveyEffect> then = new List<SurveyEffect>();
    [SerializeReference, SubclassPicker] public List<SurveyEffect> otherwise = new List<SurveyEffect>();

    public override void Run(SurveyContext ctx)
    {
        bool ok = true;
        foreach (var c in conditions)
            if (c != null && !c.Check(ctx)) { ok = false; break; }
        RunAll(ok ? then : otherwise, ctx);
    }
}

//씬 이동~ (Build Profiles 씬 목록에 있어야됨)
[Serializable]
public class LoadScene : SurveyEffect
{
    public string sceneName = "Game";
    public override void Run(SurveyContext ctx) => UnityEngine.SceneManagement.SceneManager.LoadScene(sceneName);
}

//첫 거짓말 뒤부터 위치질문마다 10% → 30% → 70% → 확정. 한번 나오면 10%로
[Serializable]
public class LieCheckChance : SurveyEffect
{
    public SurveyQuestion question;
    public float[] steps = { 0.1f, 0.3f, 0.7f, 1f };
    public string counter = "liecheck_step";

    public override void Run(SurveyContext ctx)
    {
        if (question == null || steps == null || steps.Length == 0) return;
        if (ctx.Geojit == 0) return;
        if (ctx.Geojit == 1 && ctx.LastWasLie) return; //첫 거짓말 한 그 질문은 패스, 다음부터~

        int i = Mathf.Min(ctx.Get(counter), steps.Length - 1);
        if (UnityEngine.Random.value < steps[i])
        {
            ctx.flow?.Insert(question);
            ctx.counters[counter] = 0;
        }
        else
        {
            ctx.Add(counter, 1);
        }
    }
}
