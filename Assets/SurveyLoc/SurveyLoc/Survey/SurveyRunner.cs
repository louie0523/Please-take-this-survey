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
    public string endMessageKey;    //끝나면 화면에 이 글 띄우고 설문 닫음 (메인: end.main)
    public bool startOnAwake = true;

    [Header("방 (비우면 방 생성 안함)")]
    public int roomCount = 99;
    public List<RoomStat> roomStats = new List<RoomStat>();

    [Header("카운터")]
    public int errorMax = 3;        //MISMATCH(거짓말+오답) 이만큼 차면 경보
    [Tooltip("MISMATCH 없이 이만큼 연속 답하면 MISMATCH -1 (0이면 안 깎음)")]
    public int recoverEvery = 8;
    public bool balanceStats = true;  //방 조명/벽 골고루

    public int Errors => Flow != null ? Flow.ctx.Geojit : 0;
    public bool Alarmed => alarmed;
    public string AlarmCause { get; private set; } = "mismatch"; //죽은 이유 키 (death.cause.이거)
    public string AlarmMessageKey { get; private set; }          //비면 ErrorDisplay 기본 문구

    //강제 경보~ (캡차 다 끝남 같은거)
    public void ForceAlarm(string cause, string messageKey = null)
    {
        if (alarmed) return;
        AlarmCause = cause;
        AlarmMessageKey = messageKey;
        if (Flow != null) Flow.ctx.counters[SurveyContext.GEOJIT] = Mathf.Max(errorMax, 1);
        alarmed = true;
        onAlarm?.Invoke();
    }

    [Header("캡차 스택 (이상한 답 or 너무 빠른 답 → +1, 다 차면 캡차 뜨고 0)")]
    public int captchaAt = 3;             //스택 이만큼이면 캡차 (0이면 끔)
    public bool stackCreepy = true;       //이상한 답(isang) +1
    public bool stackFast = true;         //너무 빠른 답 +1
    public float fastAnswerTime = 0.6f;   //이거보다 빨리 Next 누르면 빠른 답
    public bool skipFastOnRange = true;   //1~99 숫자 질문은 봐주기
    public int CaptchaStack => fastStreak;
    public bool logCaptcha = true;        //콘솔에 스택 찍기 (다 맞추면 끄기)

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
    int fastStreak;   //캡차 스택
    int lastIsang;
    int lastGeojit, cleanStreak;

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
        AlarmCause = "mismatch";
        AlarmMessageKey = null;
        stopped = false;
        fastStreak = 0;
        lastIsang = 0;
        lastGeojit = 0;
        cleanStreak = 0;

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

        //값 골고루 나눠주기 (조명 4종이면 각각 1/4씩)~
        var bags = new Dictionary<string, List<int>>();
        foreach (var s in roomStats)
        {
            var bag = new List<int>();
            int span = s.max - s.min + 1;
            for (int i = 0; i < roomCount; i++) bag.Add(s.min + i % Mathf.Max(1, span));
            for (int i = bag.Count - 1; i > 0; i--) { int j = UnityEngine.Random.Range(0, i + 1); (bag[i], bag[j]) = (bag[j], bag[i]); }
            bags[s.key] = bag;
        }

        for (int n = 1; n <= roomCount; n++)
        {
            var r = new Room { number = n };
            foreach (var s in roomStats)
                r.stats[s.key] = balanceStats ? bags[s.key][n - 1] : UnityEngine.Random.Range(s.min, s.max + 1);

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

        //이상한 답 +1~
        int isangNow = ctx.Isang;
        if (stackCreepy && isangNow > lastIsang) fastStreak += isangNow - lastIsang;
        lastIsang = isangNow;

        //대충 찍는놈 +1~
        bool rangeQ = ctx.LastAnswer != null && ctx.CurrentQuestion != null && skipFastOnRange && !string.IsNullOrEmpty(ctx.LastAnswer.rawText);
        if (stackFast && ctx.AnsweredCount > 0 && ctx.LastAnswerSeconds < fastAnswerTime && !rangeQ)
            fastStreak++;

        if (logCaptcha && fastStreak > 0) Debug.Log($"[캡차] 스택 {fastStreak}/{captchaAt}", this);
        if (captchaAt > 0 && fastStreak >= captchaAt)
        {
            captcha = true;
            fastStreak = 0; //뜨면 초기화
            if (onCaptcha == null || onCaptcha.GetPersistentEventCount() == 0)
                Debug.LogWarning("[캡차] 스택 다 찼는데 On Captcha 비어있음 → CaptchaScreen.Open 연결하기", this);
        }

        if (captcha) onCaptcha?.Invoke();

        //한동안 안 틀리면 MISMATCH 하나 회복~
        if (ctx.Geojit > lastGeojit) cleanStreak = 0;
        else if (recoverEvery > 0 && ctx.Geojit > 0 && !alarmed && ++cleanStreak >= recoverEvery)
        {
            ctx.counters[SurveyContext.GEOJIT] = ctx.Geojit - 1;
            cleanStreak = 0;
        }
        lastGeojit = ctx.Geojit;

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
        if (loop) { Begin(); return; }
        if (!string.IsNullOrEmpty(endMessageKey) && screen != null) screen.ShowMessage(endMessageKey);
    }
}