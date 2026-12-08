using System;
using UnityEngine;

[Serializable]
public abstract class SurveyCondition
{
    public bool not;

    public bool Check(SurveyContext ctx)
    {
        return Eval(ctx) != not;
    }

    protected abstract bool Eval(SurveyContext ctx);
}

[Serializable]
public class FlagSet : SurveyCondition
{
    public string flag;
    protected override bool Eval(SurveyContext ctx) => ctx.HasFlag(flag);
}

[Serializable]
public class CounterAtLeast : SurveyCondition
{
    public string counter;
    public int value = 1;
    protected override bool Eval(SurveyContext ctx) => ctx.Get(counter) >= value;
}

[Serializable]
public class AnsweredWith : SurveyCondition
{
    public string questionId;
    public int value;
    protected override bool Eval(SurveyContext ctx) =>
        ctx.answers.TryGetValue(questionId, out int v) && v == value;
}

[Serializable]
public class TruthIs : SurveyCondition
{
    public string truthKey;
    public int value;
    protected override bool Eval(SurveyContext ctx) =>
        ctx.truths.TryGetValue(truthKey, out int v) && v == value;
}

[Serializable]
public class PrevWasLie : SurveyCondition
{
    protected override bool Eval(SurveyContext ctx) => ctx.PrevWasLie;
}

[Serializable]
public class ProgressAtLeast : SurveyCondition
{
    public int count;
    protected override bool Eval(SurveyContext ctx) => ctx.AnsweredCount >= count;
}

[Serializable]
public class LangIs : SurveyCondition
{
    public Lang lang;
    protected override bool Eval(SurveyContext ctx) => Loc.Current == lang;
}

[Serializable]
public class RandomChance : SurveyCondition
{
    [Range(0f, 1f)] public float p = 0.5f;
    protected override bool Eval(SurveyContext ctx) => UnityEngine.Random.value < p;
}
