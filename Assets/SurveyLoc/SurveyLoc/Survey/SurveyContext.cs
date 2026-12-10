using System;
using System.Collections.Generic;
using UnityEngine;

public class SurveyContext
{
    public const string GEOJIT = "geojit";
    public const string ISANG = "isang";

    public readonly HashSet<string> flags = new HashSet<string>();
    public readonly Dictionary<string, int> counters = new Dictionary<string, int>();
    public readonly Dictionary<string, int> answers = new Dictionary<string, int>(); //질문id -> 고른값
    public readonly Dictionary<string, int> truths = new Dictionary<string, int>();  //방 정보, 사건

    public SurveyFlow flow;

    public SurveyQuestion CurrentQuestion;
    public SurveyAnswer LastAnswer;
    public int LastValue;
    public bool LastWasLie;
    public bool PrevWasLie;
    public int AnsweredCount;
    public float LastAnswerSeconds = 99f; //문항 뜨고 답하기까지 걸린 시간
    public float HoldUntil;               //이 시간까지 다음 질문 안보여줌 (소리 끝날때까지)

    public void Hold(float seconds) => HoldUntil = Mathf.Max(HoldUntil, Time.time + seconds);

    public event Action<string, int, float, bool> OnUisim;      //truthKey, 값, 양, 반대(값이 아닌 방들)
    public event Action<string, int, float, string> OnGameEvent; //이름, i, f, s
    public event Action<AudioClip, float> OnSound;

    public int Geojit => Get(GEOJIT);
    public int Isang => Get(ISANG);

    public int Get(string counter) => counters.TryGetValue(counter, out int v) ? v : 0;
    public void Add(string counter, int n) => counters[counter] = Get(counter) + n;
    public bool HasFlag(string f) => flags.Contains(f);

    public void SetFlag(string f, bool on)
    {
        if (on) flags.Add(f);
        else flags.Remove(f);
    }

    public void RaiseUisim(string key, int value, float amount, bool not = false) => OnUisim?.Invoke(key, value, amount, not);
    public void Raise(string name, int i, float f, string s) => OnGameEvent?.Invoke(name, i, f, s);
    public void PlaySound(AudioClip clip, float volume) => OnSound?.Invoke(clip, volume);
}
