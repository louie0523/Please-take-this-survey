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

            Current = q;
            ctx.CurrentQuestion = q;
            CurrentTextKey = q.PickTextKey();
            BuildAnswers(q);
            OnQuestion?.Invoke(q);
            return q;
        }
        return null;
    }

    bool CanShow(SurveyQuestion q)
    {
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
        return ctx.truths.TryGetValue(q.truthKey, out int t) && t != a.value;
    }

    public void Insert(SurveyQuestion q)
    {
        if (q == null) return;
        if (answering) pendingInsert.Add(q);
        else inserted.AddFirst(q);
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
