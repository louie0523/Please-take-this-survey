using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

//엔딩에서 답한거 따라 바꾸기~ (침대 밑 손 같은거)
public class EndingVariants : MonoBehaviour
{
    [Serializable]
    public class Variant
    {
        public string memo;
        [SerializeReference, SubclassPicker] public List<SurveyCondition> conditions = new List<SurveyCondition>();
        public GameObject[] show;
        public GameObject[] hide;
        public UnityEvent onMatch;
    }

    public SurveyRunner runner;
    public bool firstMatchOnly = false; //켜면 위에서부터 처음 맞는 하나만
    public List<Variant> variants = new List<Variant>();

    public void Apply()
    {
        if (runner == null || runner.Flow == null)
        {
            Debug.LogWarning("[엔딩] runner 없음");
            return;
        }

        var ctx = runner.Flow.ctx;
        foreach (var v in variants)
        {
            bool ok = true;
            foreach (var c in v.conditions)
                if (c != null && !c.Check(ctx)) { ok = false; break; }
            if (!ok) continue;

            if (v.show != null) foreach (var g in v.show) if (g != null) g.SetActive(true);
            if (v.hide != null) foreach (var g in v.hide) if (g != null) g.SetActive(false);
            v.onMatch?.Invoke();

            if (firstMatchOnly) break;
        }
    }
}
