using System;
using System.Collections.Generic;
using UnityEngine;

public enum QType { Normal, Creepy, Tracking, Event, LieCheck, Menu }

public class SubclassPickerAttribute : PropertyAttribute { }

[CreateAssetMenu(menuName = "Survey/Question")]
public class SurveyQuestion : ScriptableObject
{
    public string id;
    public QType type;

    public string[] textKeys; //여러개면 랜덤~
    public string truthKey;   //비우면 거짓말 판정 안함
    [Range(0f, 1f)] public float chance = 1f;

    //"조명이 빨간색입니까?" 식. 답 value 0 예 / 1 아니오
    public bool askIs;
    public int askValue;

    //비어있지 않으면 자리만 차지하고 여기서 하나 뽑아서 나옴~
    public List<SurveyQuestion> pool = new List<SurveyQuestion>();

    [SerializeReference, SubclassPicker] public List<SurveyCondition> showIf = new List<SurveyCondition>();

    public List<SurveyAnswer> answers = new List<SurveyAnswer>();

    //0~100 볼륨 같은거
    public bool useRange;
    public int rangeFrom = 0;
    public int rangeTo = 100;
    public int rangeStep = 1;
    [SerializeReference, SubclassPicker] public List<SurveyEffect> rangeEffects = new List<SurveyEffect>();

    [SerializeReference, SubclassPicker] public List<SurveyEffect> afterAny = new List<SurveyEffect>();

    //질문 뜨기 직전 (소리 먼저 나게 할때)
    [SerializeReference, SubclassPicker] public List<SurveyEffect> beforeShow = new List<SurveyEffect>();

    [NonSerialized] List<SurveyAnswer> rangeCache;

    void OnValidate()
    {
        rangeCache = null;
    }

    public string PickTextKey()
    {
        if (textKeys == null || textKeys.Length == 0) return "";
        return textKeys[UnityEngine.Random.Range(0, textKeys.Length)];
    }

    public List<SurveyAnswer> GetAnswers()
    {
        if (!useRange) return answers;

        if (rangeCache == null)
        {
            rangeCache = new List<SurveyAnswer>();
            int step = Mathf.Max(1, rangeStep);
            for (int i = rangeFrom; i <= rangeTo; i += step)
                rangeCache.Add(new SurveyAnswer { rawText = i.ToString(), value = i, effects = rangeEffects });
        }
        return rangeCache;
    }
}

[Serializable]
public class SurveyAnswer
{
    public string textKey;
    public string rawText;   //번역 안하는 글자 (숫자 같은거)
    public int value;        //진실이랑 비교하는 값
    public bool isang;       //이상한 답
    public Lang[] onlyLangs; //비우면 전부

    [SerializeReference, SubclassPicker] public List<SurveyCondition> showIf = new List<SurveyCondition>();
    [SerializeReference, SubclassPicker] public List<SurveyEffect> effects = new List<SurveyEffect>();

    public string DisplayText => !string.IsNullOrEmpty(rawText) ? rawText : Loc.Get(textKey);

    public bool VisibleIn(Lang l)
    {
        return onlyLangs == null || onlyLangs.Length == 0 || Array.IndexOf(onlyLangs, l) >= 0;
    }
}
