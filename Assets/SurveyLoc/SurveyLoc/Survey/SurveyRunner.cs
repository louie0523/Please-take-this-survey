using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

//씬에 하나 두고 셋 돌리는애~
public class SurveyRunner : MonoBehaviour
{
    [Serializable]
    public class RoomStat
    {
        public string key = "light";
        public int min = 0;
        public int max = 3;
    }

    public class Room
    {
        public int number;
        public readonly Dictionary<string, int> stats = new Dictionary<string, int>();
    }

    [Serializable]
    public class NamedEvent
    {
        public string name;
        public UnityEvent<int> evt;
    }

    public SurveySet set;
    public SurveyScreen screen;
    public AudioSource sfx;
    public bool loop;               //메뉴용. 끝나면 처음부터 (플래그는 유지)
    public bool startOnAwake = true;

    [Header("방 (비우면 방 생성 안함)")]
    public int roomCount = 99;
    public List<RoomStat> roomStats = new List<RoomStat>();

    [Header("카운터")]
    public int captchaAt = 3;       //이상한 답 n번이면 캡차
    public int errorMax = 3;        //ERROR(거짓말+오답) 이만큼 차면 경보

    public int Errors => Flow != null ? Flow.ctx.Geojit : 0;
    public bool Alarmed => alarmed;

    [Header("너무 빨리 답하면 캡차")]
    public float fastAnswerTime = 0.6f;   //이거보다 빨리 Next 누르면
    [Range(0f, 1f)] public float fastChance = 0.2f;     //첫 확률
    [Range(0f, 1f)] public float fastChanceStep = 0.15f; //연속으로 빨리 누를때마다 +
    public bool skipFastOnRange = true;   //0~100 숫자 질문은 봐주기

    [Header("이벤트 (RaiseEvent 이름)")]
    public List<NamedEvent> events = new List<NamedEvent>();
    public UnityEvent onCaptcha;
    public UnityEvent onAlarm;
    public UnityEvent onEnd;

    //씬 다시 불러올때 여기서 시작 (엔딩 → 크레딧 질문)
    public static string PendingStartId;
    public static readonly HashSet<string> PendingFlags = new HashSet<string>();

    public SurveyFlow Flow { get; private set; }
    public readonly List<Room> Rooms = new List<Room>();
    public Room MyRoom { get; private set; }

    readonly Dictionary<string, List<Action<int>>> handlers = new Dictionary<string, List<Action<int>>>();

    bool alarmed;
    bool stopped;
    int fastStreak;

    void Reset()
    {
        roomStats = new List<RoomStat>
        {
            new RoomStat { key = "light", min = 0, max = 3 },  //빨 파 흰 초
            new RoomStat { key = "wall", min = 0, max = 3 },   //콘크리트 타일 철판 나무
        };
    }

    void Start()
    {
        Loc.LoadSavedLang();
        if (startOnAwake) Begin();
    }

    public void Begin()
    {
        if (set == null)
        {
            Debug.LogError($"[설문] {name} 의 SurveyRunner에 set(설문 셋)이 비어있음", this);
            return;
        }

        HashSet<string> keepFlags = Flow != null ? new HashSet<string>(Flow.ctx.flags) : null;

        Flow = new SurveyFlow(set);
        alarmed = false;
        stopped = false;
        fastStreak = 0;

        if (keepFlags != null) Flow.ctx.flags.UnionWith(keepFlags);

        if (!string.IsNullOrEmpty(PendingStartId) && set.questions.Exists(q => q != null && q.id == PendingStartId))
        {
            Flow.SkipTo(PendingStartId);
            Flow.ctx.flags.UnionWith(PendingFlags);
            PendingStartId = null;
            PendingFlags.Clear();
        }

        if (MyRoom == null && roomStats.Count > 0) MakeRooms();
        if (MyRoom != null)
            foreach (var kv in MyRoom.stats) Flow.ctx.truths[kv.Key] = kv.Value;

        Flow.ctx.OnGameEvent += OnGameEvent;
        Flow.ctx.OnUisim += OnUisim;
        Flow.ctx.OnSound += (clip, vol) => { if (sfx != null && clip != null) sfx.PlayOneShot(clip, vol); };
        Flow.OnQuestion += _ => CheckCounters();
        Flow.OnEnd += OnFlowEnd;

        if (screen != null) screen.Bind(Flow);
        Flow.Next();
    }

    //메뉴 끝내고 본게임 넘길때~
    public void Stop()
    {
        stopped = true;
        if (screen != null) screen.Unbind();
    }

    //코드에서 이벤트 이름으로 받기~ (MenuActions 같은거)
    public void On(string name, Action<int> a)
    {
        if (!handlers.TryGetValue(name, out var list)) handlers[name] = list = new List<Action<int>>();
        list.Add(a);
    }

    public void MakeRooms()
    {
        Rooms.Clear();
        for (int n = 1; n <= roomCount; n++)
        {
            var r = new Room { number = n };
            foreach (var s in roomStats) r.stats[s.key] = UnityEngine.Random.Range(s.min, s.max + 1);

            //방번호로 만드는 값들~
            r.stats["room"] = n;
            r.stats["room_odd"] = n % 2 == 1 ? 0 : 1; //예 0 아니오 1
            r.stats["room_tens"] = n / 10;
            r.stats["room_ones"] = n % 10;

            Rooms.Add(r);
        }
        MyRoom = Rooms[UnityEngine.Random.Range(0, Rooms.Count)];
    }

    void CheckCounters()
    {
        var ctx = Flow.ctx;

        bool captcha = false;

        if (captchaAt > 0 && ctx.Isang >= captchaAt)
        {
            ctx.counters[SurveyContext.ISANG] = 0;
            captcha = true;
        }

        //대충 찍는놈 잡기~
        bool rangeQ = ctx.LastAnswer != null && ctx.CurrentQuestion != null && skipFastOnRange && !string.IsNullOrEmpty(ctx.LastAnswer.rawText);
        if (fastChance > 0f && ctx.AnsweredCount > 0 && ctx.LastAnswerSeconds < fastAnswerTime && !rangeQ)
        {
            float p = Mathf.Clamp01(fastChance + fastChanceStep * fastStreak);
            fastStreak++;
            if (UnityEngine.Random.value < p)
            {
                captcha = true;
                fastStreak = 0;
            }
        }
        else if (ctx.LastAnswerSeconds >= fastAnswerTime)
        {
            fastStreak = 0;
        }

        if (captcha) onCaptcha?.Invoke();

        if (!alarmed && errorMax > 0 && ctx.Geojit >= errorMax)
        {
            alarmed = true;
            onAlarm?.Invoke(); //경보 BAKEMONDA!!
        }
    }

    void OnGameEvent(string name, int i, float f, string s)
    {
        if (stopped) return;
        bool found = false;
        if (handlers.TryGetValue(name, out var hs))
        {
            foreach (var h in hs) h?.Invoke(i);
            found = hs.Count > 0;
        }
        foreach (var e in events)
        {
            if (e.name != name) continue;
            e.evt?.Invoke(i);
            found = true;
        }
        if (!found) Debug.Log($"[설문] 이벤트 {name} i={i} f={f} s={s} (연결 안됨)");
    }

    public event Action<string, int, float, bool> UisimRaised; //괴물이 받음

    void OnUisim(string key, int value, float amount, bool not)
    {
        if (UisimRaised != null) UisimRaised.Invoke(key, value, amount, not);
        else Debug.Log($"[설문] 의심 {key}{(not ? "!=" : "==")}{value} +{amount} (괴물 없음)");
    }

    public void Hold(float seconds)
    {
        Flow?.ctx.Hold(seconds);
    }

    //괴물이 못찾았을때 기습 질문 같은거~
    public void InsertQuestion(SurveyQuestion q)
    {
        Flow?.Insert(q);
    }

    void OnFlowEnd()
    {
        if (stopped) return;
        onEnd?.Invoke();
        if (loop) Begin();
    }
}
