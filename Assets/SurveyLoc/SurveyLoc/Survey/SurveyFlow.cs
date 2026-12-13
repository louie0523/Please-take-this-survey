using System;
using System.Collections.Generic;
using UnityEngine;

public class SurveyFlow
{
    public readonly SurveyContext ctx = new SurveyContext();

    readonly List<SurveyQuestion> main;
    readonly LinkedList<SurveyQuestion> inserted = new LinkedList<SurveyQuestion>();
    int index;

    public bool Ended { get; private set; }
    public int MainCount => main.Count;
    public SurveyQuestion Current { get; private set; }
    public string CurrentTextKey { get; private set; }
    public readonly List<SurveyAnswer> CurrentAnswers = new List<SurveyAnswer>();

    public event Action<SurveyQuestion> OnQuestion;
    public event Action OnEnd;

    public SurveyFlow(SurveySet set) : this(set.questions) { }

    public SurveyFlow(IEnumerable<SurveyQuestion> list)
    {
        main = new List<SurveyQuestion>(list);
        ctx.flow = this;
    }

    public SurveyQuestion Next()
    {
        while (!Ended)
        {
            SurveyQuestion q;
            if (inserted.Count > 0)
            {
                q = inserted.First.Value;
                inserted.RemoveFirst();
            }
            else if (index < main.Count)
            {
                q = main[index++];
            }
            else
            {
                End();
                break;
            }

            if (q == null || !CanShow(q)) continue;
            if (q.pool != null && q.pool.Count > 0)
            {
                q = PickFromPool(q);
                if (q == null) continue;
            }

            Current = q;
            ctx.CurrentQuestion = q;
            CurrentTextKey = q.PickTextKey();
            BuildAnswers(q);
            SurveyEffect.RunAll(q.beforeShow, ctx);
            OnQuestion?.Invoke(q);
            return q;
        }
        return null;
    }

    SurveyQuestion PickFromPool(SurveyQuestion holder)
    {
        var list = new List<SurveyQuestion>();
        foreach (var p in holder.pool)
            if (p != null && (p.pool == null || p.pool.Count == 0) && CanShow(p)) list.Add(p);
        if (list.Count == 0) return null;
        return list[UnityEngine.Random.Range(0, list.Count)];
    }

    public static string AskedFlag(string key, int value) => "asked:" + key + ":" + value;
    public static string KnowsFlag(string key) => "knows:" + key;

    bool CanShow(SurveyQuestion q)
    {
        if (q.askIs && !string.IsNullOrEmpty(q.truthKey))
        {
            //예라고 했으면 그 항목 끝, 아니오한 값은 다시 안물어봄
            if (ctx.HasFlag(KnowsFlag(q.truthKey))) return false;
            if (ctx.HasFlag(AskedFlag(q.truthKey, q.askValue))) return false;
        }
        if (q.chance < 1f && UnityEngine.Random.value > q.chance) return false;
        foreach (var c in q.showIf)
            if (c != null && !c.Check(ctx)) return false;
        return true;
    }

    //조건 붙은 답은 문항 뜰때 한번만 판정~
    void BuildAnswers(SurveyQuestion q)
    {
        CurrentAnswers.Clear();
        foreach (var a in q.GetAnswers())
        {
            if (!a.VisibleIn(Loc.Current)) continue;
            bool ok = true;
            foreach (var c in a.showIf)
                if (c != null && !c.Check(ctx)) { ok = false; break; }
            if (ok) CurrentAnswers.Add(a);
        }
    }

    public void Answer(SurveyAnswer a)
    {
        var q = Current;
        if (q == null || Ended || a == null) return;

        ctx.PrevWasLie = ctx.LastWasLie;
        ctx.LastAnswer = a;
        ctx.LastValue = a.value;
        ctx.LastWasLie = IsLie(q, a);

        if (ctx.LastWasLie) ctx.Add(SurveyContext.GEOJIT, 1);
        if (a.isang) ctx.Add(SurveyContext.ISANG, 1);
        if (!string.IsNullOrEmpty(q.id)) ctx.answers[q.id] = a.value;
        ctx.AnsweredCount++;

        if (q.askIs && !string.IsNullOrEmpty(q.truthKey))
        {
            ctx.SetFlag(AskedFlag(q.truthKey, q.askValue), true);
            if (a.value == 0) ctx.SetFlag(KnowsFlag(q.truthKey), true);
        }

        answering = true;
        SurveyEffect.RunAll(a.effects, ctx);
        SurveyEffect.RunAll(q.afterAny, ctx);
        answering = false;

        //한 답에서 끼운건 넣은 순서대로 나오게~
        for (int i = pendingInsert.Count - 1; i >= 0; i--) inserted.AddFirst(pendingInsert[i]);
        pendingInsert.Clear();
    }

    bool answering;
    readonly List<SurveyQuestion> pendingInsert = new List<SurveyQuestion>();

    bool IsLie(SurveyQuestion q, SurveyAnswer a)
    {
        if (string.IsNullOrEmpty(q.truthKey)) return false;
        if (!ctx.truths.TryGetValue(q.truthKey, out int t)) return false;
        if (q.askIs) return a.value != (t == q.askValue ? 0 : 1);
        return t != a.value;
    }

    public void Insert(SurveyQuestion q)
    {
        if (q == null) return;
        if (answering) pendingInsert.Add(q);
        else inserted.AddFirst(q);
    }

    //치트용~ 끼운거 다 버리고 마지막 본 문항으로
    public void SkipToLast()
    {
        inserted.Clear();
        pendingInsert.Clear();
        index = Math.Max(0, main.Count - 1);
    }

    public void SkipTo(string id)
    {
        int i = main.FindIndex(x => x != null && x.id == id);
        if (i >= 0) index = i;
    }

    public void End()
    {
        if (Ended) return;
        Ended = true;
        Current = null;
        OnEnd?.Invoke();
    }
}