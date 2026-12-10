using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

//괴물~ 모습 없음, 소리로만.
//방 배치: 한 층에 10x10 격자 (72호 = 7번째 줄 2번째 칸). 일의자리 = hallDir, 십의자리 = rowDir
public class Monster : MonoBehaviour
{
    public SurveyRunner runner;
    public ViewCameraController rig;
    public BreathingCam breathing;
    public RoomVisuals room;
    public CanvasGroup black;               //죽을때 암전
    public ViewPoint turnView;              //강제 뒤돌기 (비우면 안돌림)

    [Header("복도 위치 (소리가 실제로 움직임)")]
    public Transform body;                  //괴물 소리 오브젝트. 발소리/목소리/그르릉 다 이 자식
    public Transform myDoor;                //비우면 myDoorPoint 씀
    public Vector3 myDoorPoint = new Vector3(0f, 1f, 4f);
    public Vector3 hallDir = Vector3.right;  //한 줄 안에서 번호 커지는 방향 (1→2, 11→12)
    public Vector3 rowDir = Vector3.forward; //다음 줄 방향 (1→11, 10→20)
    public float roomSpacing = 4f;          //옆방 간격 (m)
    public float rowSpacing = 4f;           //윗줄 간격 (m)

    [Header("모니터 지직 (문앞에서 듣는중 = 누르지마)")]
    public MonitorScreen monitor;

    [Header("찾기")]
    public float walkSpeed = 0.5f;          //초당 칸
    public float walkSpeedLate = 1.2f;      //다급할때
    public float openTime = 3f;             //끼이익~쾅
    public float openRest = 10f;            //문 열고 이만큼 다른 문 안 엶
    public float blockTime = 60f;           //연 방 주변 3x3 이만큼 안 엶
    public float findThreshold = 60f;       //내 방 의심 이거 넘어야 내 방 문 공격
    public float startMinDist = 4f;         //시작할때 내 방이랑 최소 몇칸 떨어짐
    public float rampTime = 600f;

    [Header("내 방 문앞 (의심 모자를때)")]
    public float listenTime = 5f;
    public float listenExtra = 5f;          //딸깍 들리면 이만큼 더 버팀
    public float clickAtDoor = 25f;         //문앞에서 딸깍 하면 내 방 의심 +

    [Header("의심 수치")]
    public float uisimMax = 100f;           //방 하나 의심 최대치~
    public float answerMul = 1f;            //설문 답으로 오르는 양 배율
    public float nearAmount = 15f;          //"소리 들었다" 답 → 괴물 근처 방들 +
    [Tooltip("초당 내려가는 양 (0이면 안 내려감)")]
    public float decayPerSec = 0.5f;
    public float decayDelay = 8f;           //마지막으로 오르고 이만큼은 안 내려감
    public float myDecayMul = 1f;           //내 방만 따로 (0.5면 반만 내려감)
    [Range(0f, 1f)] public float leaveKeep = 0.5f; //문앞에서 그냥 가면 내 방 의심 이만큼 남김

    [Header("딸깍 의심")]
    public float clickNear = 15f;           //바로 옆(3x3)
    public float clickClose = 3f;           //2칸 이내

    [Header("딩 의심 (MISMATCH 오를때 TV 소리)")]
    public float dingNear = 15f;
    public float dingClose = 3f;
    public float dingAtDoor = 25f;

    [Header("ERROR 다 참 → 쫓아옴 (못 막음)")]
    public float chaseSpeed = 0.9f;         //걷기보다 1.7배쯤, 질주보다 느림
    public float chaseStepInterval = 0.33f;

    [Header("막판 방번호 질주 (내 방까지 문 다 열면서 옴)")]
    public float rushSpeed = 3f;            //칸/초
    public float rushOpenTime = 0.6f;       //쾅 (칸 이동 + 이거 = 1초쯤)

    [Header("공격")]
    public Transform doorModel;             //흔들 문 (경첩 피벗)
    public Vector3 doorOpenEuler = new Vector3(0f, -100f, 0f);
    public AudioSource doorSource;          //내 방 문에 붙은 소리
    public AudioClip doorTry;               //문고리 덜컥덜컥
    public AudioClip[] bangs;               //쾅 (여러개면 랜덤)
    public int bangMin = 5;
    public int bangMax = 10;
    public AudioClip doorOpenClip;          //문 천천히 열리는 소리 (끼이이익)
    public float doorOpenTime = 1.8f;
    public AudioClip doorBurst;             //마지막 괴물 소리 (암전 순간)
    public ViewPoint deathView;             //문 쪽 보는 시점 (강제로 돌아봄)
    public Ambience ambience;               //배경음 (정적용)
    public float silenceTime = 3f;          //불 꺼지고 괴물 소리까지 정적
    public Transform doorShadow;            //문 밑 그림자 (문 밖 바닥, 지나갈때 미끄러짐)
    public float shadowSlide = 1.2f;        //한 칸 움직일때 그림자 이동 (m)
    public GameObject doorEyes;             //문틈 눈 (문앞에 있을때, 없어도 됨)

    [Header("소리 (body 자식)")]
    public AudioSource hallSfx;
    public AudioLowPassFilter lowPass;      //웹에선 안먹음
    public AudioSource growlSource;
    public AudioSource roomSfx;             //벽 쿵 (2D)
    public AudioClip[] steps;
    public AudioClip[] runSteps;
    public float stepInterval = 0.55f;
    public float runStepInterval = 0.22f;
    public AudioClip creak;
    public AudioClip slam;
    public AudioClip wallThump;
    public float hearRange = 6f;            //칸 (숨/먹먹함용)

    [Header("가짜 목소리")]
    public AudioSource fakeSource;
    public AudioClip[] fakeEarly;
    public AudioClip fakeMid;
    public AudioClip fakeLate1;
    public AudioClip fakeLate2;
    public float lateGap = 1.2f;
    public float fakeIntervalStart = 40f;
    public float fakeIntervalEnd = 15f;
    [Range(0f, 1f)] public float midAt = 0.35f;
    [Range(0f, 1f)] public float lateAt = 0.7f;
    public int missesForMax = 8;
    public SurveyQuestion fakeQuestion;     //"방금 소리를 들으셨습니까?" (뜨기 직전에 목소리 남)
    [Range(0f, 1f)] public float fakeQuestionChance = 0.3f;

    [Header("못찾을때 기습 질문")]
    public List<SurveyQuestion> surpriseQuestions = new List<SurveyQuestion>();
    public int surpriseAfterMiss = 3;

    public UnityEvent onKill;

    [Header("디버그")]
    public bool debugView;

    public Vector2 Pos { get; private set; }
    public bool Running { get; private set; }
    public bool AtMyDoor { get; private set; }
    public float[] Uisim => uisim;

    readonly float[] uisim = new float[101];
    readonly float[] blockedUntil = new float[101];
    readonly float[] lastRaise = new float[101];
    readonly bool[] opened = new bool[101];
    readonly List<(int room, float amt)> lastDelta = new List<(int, float)>();

    Coroutine loopCo;
    float startTime;
    float nextOpenAt;
    float doorTimer;
    float spikeUntil;
    float voiceEnd;
    float shake;
    int misses;
    int totalMisses;
    int target;
    bool alarm;
    bool rushing;
    bool attacking;
    bool dead;
    Vector3 shadowBase;
    Quaternion doorRot0;
    Vector3 doorPos0;

    int My => runner.MyRoom != null ? runner.MyRoom.number : 0;
    //1번방이 첫칸, 10번방이 첫줄 끝, 11번방이 둘째줄 첫칸~
    static Vector2 G(int n) => new Vector2((n - 1) % 10, (n - 1) / 10);
    static int N(Vector2 g) => Mathf.RoundToInt(g.y) * 10 + Mathf.RoundToInt(g.x) + 1;
    static float Cheb(Vector2 a, Vector2 b) => Mathf.Max(Mathf.Abs(a.x - b.x), Mathf.Abs(a.y - b.y));
    int Count => runner.Rooms.Count;
    bool Valid(int n) => n >= 1 && n <= Count;

    public float Urgency
    {
        get
        {
            float t = Running || dead ? Mathf.Clamp01((Time.time - startTime) / rampTime) : 0f;
            float m = missesForMax > 0 ? Mathf.Clamp01((float)totalMisses / missesForMax) : 0f;
            return Mathf.Max(t, m);
        }
    }

    public int Stage => Urgency < midAt ? 0 : Urgency < lateAt ? 1 : 2;

    void Awake()
    {
        runner.UisimRaised += OnUisim;
        runner.On("uisim_undo", _ => Undo());
        runner.On("uisim_deep", _ => Redo());
        runner.On("uisim_near", _ => Near());
        runner.On("force_turn", _ => ForceTurn());
        runner.On("fake_voice", _ => FakeVoiceNow());
        runner.On("rush_room", v => Rush(v));
        MonitorScreen.OnScreenClick += OnClick;
        ErrorDisplay.OnDing += OnDing;

        if (doorModel != null)
        {
            doorRot0 = doorModel.localRotation;
            doorPos0 = doorModel.localPosition;
        }
        SetDoorSigns(false);
        if (doorShadow != null)
        {
            shadowBase = doorShadow.position; //놓은 자리 기억
            doorShadow.gameObject.SetActive(false);
        }
    }

    void OnDestroy()
    {
        MonitorScreen.OnScreenClick -= OnClick;
        ErrorDisplay.OnDing -= OnDing;
    }

    // ───────── 시작 / 끝 ─────────
    public void Begin()
    {
        if (Running || dead || runner.MyRoom == null) return;
        Running = true;
        startTime = Time.time;
        nextOpenAt = Time.time + openRest;

        //내 방이랑 멀리서 시작
        int n = My;
        for (int i = 0; i < 60 && Cheb(G(n), G(My)) < startMinDist; i++) n = Random.Range(1, Count + 1);
        Pos = G(n);

        loopCo = StartCoroutine(Loop());
        StartCoroutine(FakeLoop());
    }

    public void Stop()
    {
        if (attacking || alarm) return; //문 두드리는중 / 에러로 쫓아오는중이면 못멈춤
        Running = false;
        StopAllCoroutines();
        if (growlSource != null) growlSource.Stop();
        AtMyDoor = false;
        SetDoorSigns(false);
    }

    //거짓말 들킴 → 바로 뛰어옴
    public void Alarm()
    {
        if (!Running || attacking || dead) return;
        alarm = true;
        Restart(AlarmCo());
    }

    void Restart(IEnumerator co)
    {
        if (loopCo != null) StopCoroutine(loopCo);
        AtMyDoor = false;
        if (growlSource != null) growlSource.Stop();
        SetDoorSigns(false);
        loopCo = StartCoroutine(co);
    }

    //에러 소리 듣고 옴 → 바로 옆방 한번 열어보고 → 내 방
    IEnumerator AlarmCo()
    {
        int nb = -1;
        float bd = float.MaxValue;
        for (int n = 1; n <= Count; n++)
        {
            if (n == My || Cheb(G(n), G(My)) != 1f) continue;
            float d = Vector2.Distance(G(n), Pos);
            if (d < bd) { bd = d; nb = n; }
        }

        if (nb > 0)
        {
            target = nb;
            yield return Walk(G(nb), chaseSpeed, false, chaseStepInterval);
            yield return OpenRoom(nb, openTime * 0.6f, false);
        }

        target = My;
        yield return Walk(G(My), chaseSpeed, false, chaseStepInterval);
        yield return Attack();
    }

    // ───────── 평소 ─────────
    IEnumerator Loop()
    {
        while (Running && !dead)
        {
            target = PickTarget();
            float spd = Mathf.Lerp(walkSpeed, walkSpeedLate, Urgency);
            yield return Walk(G(target), spd, false);

            while (Time.time < nextOpenAt) yield return null; //문 열고 10초는 쉼

            if (target == My)
            {
                if (uisim[My] >= findThreshold) { yield return Attack(); yield break; }
                yield return ListenAtMyDoor();
                if (attacking || dead) yield break;

                //내 방은 안 열고 옆방 엶 (가까이서 들림)
                int nb = NearestUnopened(My, My, 1);
                if (nb > 0)
                {
                    yield return Walk(G(nb), spd, false);
                    yield return OpenRoom(nb, openTime, true);
                }
            }
            else
            {
                yield return OpenRoom(target, openTime, true);
            }
        }
    }

    int PickTarget()
    {
        float best = float.MinValue;
        var cands = new List<int>();
        for (int n = 1; n <= Count; n++)
        {
            if (uisim[n] <= 0f || Time.time < blockedUntil[n]) continue;
            float s = uisim[n] - Vector2.Distance(G(n), Pos) * 0.5f;
            if (s > best + 0.01f) { best = s; cands.Clear(); cands.Add(n); }
            else if (Mathf.Abs(s - best) <= 0.01f) cands.Add(n);
        }
        if (cands.Count > 0) return cands[Random.Range(0, cands.Count)];

        //단서 없으면 근처 어슬렁
        for (int i = 0; i < 40; i++)
        {
            int n = Random.Range(1, Count + 1);
            if (Time.time >= blockedUntil[n] && Cheb(G(n), Pos) <= 3 && n != My) return n;
        }
        return Random.Range(1, Count + 1);
    }

    IEnumerator Walk(Vector2 to, float speed, bool run, float interval = -1f)
    {
        float stepT = 0f;
        while (Running && (Pos - to).sqrMagnitude > 0.0001f)
        {
            Pos = Vector2.MoveTowards(Pos, to, speed * Time.deltaTime);
            stepT -= Time.deltaTime;
            if (stepT <= 0f)
            {
                stepT = interval > 0f ? interval : run ? runStepInterval : stepInterval;
                var arr = run && runSteps != null && runSteps.Length > 0 ? runSteps : steps;
                if (arr != null && arr.Length > 0) Play(hallSfx, arr[Random.Range(0, arr.Length)], run ? 1f : 0.7f);
            }
            yield return null;
        }
        Pos = to;
    }

    IEnumerator OpenRoom(int n, float time, bool block, bool quick = false)
    {
        if (!quick)
        {
            Play(hallSfx, creak, 0.9f);       //끼이익
            yield return new WaitForSeconds(time * 0.7f);
        }
        Play(hallSfx, slam, 1f);              //쾅
        if (Cheb(G(n), G(My)) <= 1f)
        {
            if (roomSfx != null && wallThump != null) roomSfx.PlayOneShot(wallThump);
            spikeUntil = Time.time + 2f;
            Shake(0.3f);
        }
        yield return new WaitForSeconds(quick ? time : time * 0.3f);

        bool hadClue = uisim[n] > 0f;
        uisim[n] = 0f;
        opened[n] = true;
        nextOpenAt = Time.time + openRest;

        if (block)
        {
            //연 방 주변 3x3 한동안 안 엶
            var g = G(n);
            for (int m = 1; m <= Count; m++)
                if (Cheb(G(m), g) <= 1f) blockedUntil[m] = Time.time + blockTime;
        }

        if (hadClue)
        {
            totalMisses++;
            if (++misses >= surpriseAfterMiss && surpriseQuestions.Count > 0)
            {
                runner.InsertQuestion(surpriseQuestions[Random.Range(0, surpriseQuestions.Count)]);
                misses = 0;
            }
        }
    }

    int NearestUnopened(int center, int avoid, int maxCheb)
    {
        int best = -1;
        float bd = float.MaxValue;
        for (int n = 1; n <= Count; n++)
        {
            if (n == avoid || opened[n]) continue;
            float c = Cheb(G(n), G(center));
            if (c > maxCheb) continue;
            float d = Vector2.Distance(G(n), Pos);
            if (d < bd) { bd = d; best = n; }
        }
        return best;
    }

    // ───────── 내 방 문앞 (의심 모자람) ─────────
    IEnumerator ListenAtMyDoor()
    {
        AtMyDoor = true;
        SetDoorSigns(true);
        doorTimer = listenTime;
        if (growlSource != null) growlSource.Play(); //그르릉...

        while (doorTimer > 0f)
        {
            if (uisim[My] >= findThreshold)
            {
                if (growlSource != null) growlSource.Stop();
                yield return Attack();
                yield break;
            }
            doorTimer -= Time.deltaTime;
            yield return null;
        }

        if (growlSource != null) growlSource.Stop();
        AtMyDoor = false;
        SetDoorSigns(false);
        uisim[My] *= leaveKeep;
        blockedUntil[My] = Time.time + blockTime;
    }

    void OnClick() => Noise(clickNear, clickClose, clickAtDoor);
    void OnDing() => Noise(dingNear, dingClose, dingAtDoor);

    //내 방에서 소리남 → 가까우면 들킴
    void Noise(float near, float close, float atDoor)
    {
        if (!Running || dead || attacking) return;

        if (AtMyDoor)
        {
            Add(My, atDoor);
            doorTimer = Mathf.Max(doorTimer, listenExtra);
            return;
        }

        float c = Cheb(Pos, G(My));
        if (c <= 1f) Add(My, near);
        else if (c <= 2f) Add(My, close);
    }

    // ───────── 막판 방번호 질주 ─────────
    void Rush(int roomNo)
    {
        if (!Running || dead || attacking || !Valid(roomNo)) return;
        Restart(RushCo(roomNo));
    }

    IEnumerator RushCo(int r)
    {
        rushing = true;
        target = r;
        yield return Walk(G(r), rushSpeed, true);
        if (r == My) { yield return Attack(); yield break; }
        yield return OpenRoom(r, rushOpenTime, false, true);

        //찍은 방 → 내 방까지 한칸씩 오면서 문 다 열기 (시간 싸움)
        Vector2 cur = G(r);
        Vector2 my = G(My);
        while (Running && cur != my)
        {
            cur.x += Mathf.Sign(my.x - cur.x) * (cur.x != my.x ? 1 : 0);
            cur.y += Mathf.Sign(my.y - cur.y) * (cur.y != my.y ? 1 : 0);
            int n = N(cur);
            target = n;
            yield return Walk(cur, rushSpeed, true);
            if (n == My) { yield return Attack(); yield break; }
            if (Valid(n)) yield return OpenRoom(n, rushOpenTime, false, true); //쾅
        }
    }

    // ───────── 찾았다 → 공격 ─────────
    IEnumerator Attack()
    {
        if (attacking || dead) yield break;
        attacking = true;
        AtMyDoor = true;
        Pos = G(My);
        SetDoorSigns(true);
        if (rig != null) rig.Ipryeok_makgi = true;
        spikeUntil = float.MaxValue;

        //문고리 덜컥덜컥
        if (doorSource != null && doorTry != null)
        {
            doorSource.PlayOneShot(doorTry);
            float t = doorTry.length;
            while (t > 0f) { shake = Mathf.Max(shake, 0.25f); t -= Time.deltaTime; yield return null; }
        }

        //쾅 쾅 쾅
        int hits = Random.Range(bangMin, bangMax + 1);
        for (int i = 0; i < hits; i++)
        {
            if (doorSource != null && bangs != null && bangs.Length > 0)
                doorSource.PlayOneShot(bangs[Random.Range(0, bangs.Length)]);
            Shake(1f);
            yield return new WaitForSeconds(Random.Range(0.35f, 0.75f) * (1f - i * 0.04f));
        }

        //강제로 문 쪽 돌아봄 → 문이 천천히 열림
        shake = 0f;
        if (deathView != null && rig != null)
        {
            rig.Gangje_Dolgi(deathView, 0.35f);
            yield return new WaitForSeconds(0.45f);
        }
        if (doorSource != null && doorOpenClip != null) doorSource.PlayOneShot(doorOpenClip);
        if (doorModel != null) StartCoroutine(OpenDoorSlow());

        //2초 뒤 불 + 배경음 꺼짐 → 정적
        yield return new WaitForSeconds(2f);
        if (room != null) room.SetLights(false);
        if (ambience != null) ambience.Silence();
        if (growlSource != null) growlSource.Stop();
        if (monitor != null) monitor.SetGlitch(false);

        //3초 정적 → 괴물 소리 + 암전 (아무것도 안보여줌)
        yield return new WaitForSeconds(silenceTime);
        if (doorSource != null && doorBurst != null) doorSource.PlayOneShot(doorBurst);
        if (black != null) black.alpha = 1f; //BAKEMONDA!!

        dead = true;
        Running = false;
        onKill?.Invoke();
    }

    IEnumerator OpenDoorSlow()
    {
        Quaternion a = doorRot0, b = doorRot0 * Quaternion.Euler(doorOpenEuler);
        doorModel.localPosition = doorPos0;
        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / Mathf.Max(0.1f, doorOpenTime);
            doorModel.localRotation = Quaternion.Slerp(a, b, Mathf.SmoothStep(0f, 1f, t));
            yield return null;
        }
    }

    void Shake(float amount) => shake = Mathf.Max(shake, amount);

    void SetDoorSigns(bool on)
    {
        if (doorEyes != null) doorEyes.SetActive(on);
        if (monitor != null) monitor.SetGlitch(on);
    }

    // ───────── 가짜 목소리 ─────────
    IEnumerator FakeLoop()
    {
        while (Running && !dead)
        {
            float wait = Mathf.Lerp(fakeIntervalStart, fakeIntervalEnd, Urgency) * Random.Range(0.8f, 1.2f);
            yield return new WaitForSeconds(wait);
            if (!Running || dead || AtMyDoor || rushing || Time.time < voiceEnd) continue;

            //가끔은 바로 안내고 "들으셨습니까?" 질문 직전에 냄
            if (fakeQuestion != null && runner.Flow != null && Random.value < fakeQuestionChance)
            {
                runner.InsertQuestion(fakeQuestion);
                continue;
            }
            yield return PlayStage();
        }
    }

    IEnumerator PlayStage()
    {
        StartStageVoice();
        yield break;
    }

    //단계에 맞는 목소리 틀고 총 길이 돌려줌
    float StartStageVoice()
    {
        switch (Stage)
        {
            case 0:
                if (fakeEarly == null || fakeEarly.Length == 0) return 0f;
                var c = fakeEarly[Random.Range(0, fakeEarly.Length)];
                Voice(c);
                return c != null ? c.length : 0f;
            case 1:
                Voice(fakeMid);
                return fakeMid != null ? fakeMid.length : 0f;
            default:
                Voice(fakeLate1);
                float l1 = fakeLate1 != null ? fakeLate1.length : 0f;
                StartCoroutine(LateSecond(l1 + lateGap));
                return l1 + lateGap + (fakeLate2 != null ? fakeLate2.length : 0f);
        }
    }

    IEnumerator LateSecond(float wait)
    {
        yield return new WaitForSeconds(wait);
        if (!dead) Voice(fakeLate2);
    }

    //소리질문 뜨기 직전에 불림 → 다 들릴때까지 질문 대기
    void FakeVoiceNow()
    {
        if (Time.time < voiceEnd)
        {
            runner.Hold(voiceEnd - Time.time + 0.3f); //이미 말하는중이면 끝날때까지
            return;
        }
        float len = StartStageVoice();
        runner.Hold(len + 0.3f);
        ForceTurn();
    }

    void Voice(AudioClip c)
    {
        if (c == null) return;
        voiceEnd = Mathf.Max(voiceEnd, Time.time + c.length);
        Play(fakeSource, c, 1f);
    }

    // ───────── 설문에서 오는거 ─────────
    void OnUisim(string key, int value, float amount, bool not)
    {
        lastDelta.Clear();
        foreach (var r in runner.Rooms)
        {
            if (!r.stats.TryGetValue(key, out int v)) continue;
            if ((v == value) == not) continue;
            float got = Add(r.number, amount * answerMul);
            lastDelta.Add((r.number, got));
        }
    }

    void Undo()
    {
        foreach (var (rm, amt) in lastDelta) uisim[rm] = Mathf.Max(0f, uisim[rm] - amt);
        lastDelta.Clear();
    }

    void Redo()
    {
        foreach (var (rm, amt) in lastDelta) Add(rm, amt);
    }

    //소리 들었다 = 괴물 근처
    void Near()
    {
        for (int n = 1; n <= Count; n++)
            if (Cheb(G(n), Pos) <= 2f) Add(n, nearAmount);
    }

    void ForceTurn()
    {
        if (rig != null && turnView != null) rig.Gangje_Dolgi(turnView, 0.25f);
    }

    // ───────── 소리 / 위치 / 숨 ─────────
    Vector3 DoorPoint => myDoor != null ? myDoor.position : myDoorPoint;

    Vector3 WorldOf(Vector2 g)
    {
        var my = G(My);
        return DoorPoint + hallDir.normalized * (g.x - my.x) * roomSpacing + rowDir.normalized * (g.y - my.y) * rowSpacing;
    }

    void Play(AudioSource src, AudioClip c, float vol)
    {
        if (src == null || c == null || runner.MyRoom == null) return;
        if (lowPass != null) lowPass.cutoffFrequency = Mathf.Lerp(22000f, 900f, Mathf.Clamp01(Vector2.Distance(Pos, G(My)) / hearRange));
        src.PlayOneShot(c, vol);
    }

    void LateUpdate()
    {
        if (runner.MyRoom == null) return;
        if (body != null) body.position = WorldOf(Pos);

        //문 밑 그림자: 내 방 칸 지나갈때 휙
        if (doorShadow != null)
        {
            var my = G(My);
            bool near = Mathf.Abs(Pos.y - my.y) < 0.5f && Mathf.Abs(Pos.x - my.x) < 0.9f;
            bool show = near || AtMyDoor;
            if (doorShadow.gameObject.activeSelf != show) doorShadow.gameObject.SetActive(show);
            if (show) doorShadow.position = shadowBase + hallDir.normalized * (Pos.x - my.x) * shadowSlide;
        }

        //문 흔들림
        if (doorModel != null && shake > 0.001f)
        {
            float a = shake * 3f;
            doorModel.localRotation = doorRot0 * Quaternion.Euler(Random.Range(-a, a) * 0.3f, Random.Range(-a, a), 0f);
            doorModel.localPosition = doorPos0 + Random.insideUnitSphere * shake * 0.02f;
            shake = Mathf.MoveTowards(shake, 0f, Time.deltaTime * 2.5f);
            if (shake <= 0.001f) { doorModel.localRotation = doorRot0; doorModel.localPosition = doorPos0; }
        }
    }

    void OnValidate()
    {
        if (uisimMax < findThreshold) Debug.LogWarning($"[괴물] 의심 최대치({uisimMax})가 찾기 기준({findThreshold})보다 낮음 → 영원히 못 찾음");
    }

    //의심 올리기 (최대치 넘으면 자름), 실제로 오른 양 돌려줌~
    float Add(int n, float amt)
    {
        if (!Valid(n) || amt == 0f) return 0f;
        float before = uisim[n];
        uisim[n] = Mathf.Clamp(before + amt, 0f, uisimMax);
        if (amt > 0f) lastRaise[n] = Time.time;
        return uisim[n] - before;
    }

    //시간 지나면 의심 식음~
    void Decay()
    {
        if (decayPerSec <= 0f || attacking || alarm) return;
        for (int n = 1; n <= Count; n++)
        {
            if (uisim[n] <= 0f || Time.time - lastRaise[n] < decayDelay) continue;
            float d = decayPerSec * Time.deltaTime * (n == My ? myDecayMul : 1f);
            uisim[n] = Mathf.Max(0f, uisim[n] - d);
        }
    }

    void Update()
    {
        if (!Running && !attacking) return;
        if (Running && !AtMyDoor) Decay(); //문앞에서 듣는중엔 안 식음
        if (breathing == null || runner.MyRoom == null) return;
        float c = Cheb(Pos, G(My));
        float want = AtMyDoor || Time.time < spikeUntil ? 1f : Mathf.Clamp01(1f - c / 3f);
        breathing.gongpo = Mathf.MoveTowards(breathing.gongpo, want, Time.deltaTime * 0.6f);
    }

    void OnDrawGizmosSelected()
    {
        Vector3 p = DoorPoint;
        Vector3 h = hallDir.normalized * roomSpacing;
        Vector3 r = rowDir.normalized * rowSpacing;
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(p, 0.4f);
        for (int y = -3; y <= 3; y++)
            for (int x = -3; x <= 3; x++)
                Gizmos.DrawWireCube(p + h * x + r * y, Vector3.one * (x == 0 && y == 0 ? 0.6f : 0.25f));
    }

    GUIStyle dbgStyle;

    void OnGUI()
    {
        if (!debugView || runner.MyRoom == null) return;
        if (dbgStyle == null) dbgStyle = new GUIStyle(GUI.skin.label) { fontSize = 16, richText = true };

        int pos = N(Pos);
        float dist = Cheb(Pos, G(My));
        float mine = uisim[My];
        float rest = Mathf.Max(0f, nextOpenAt - Time.time);

        //지금 뭐하는지 말로~
        string doing =
            attacking ? "<color=red>문 부수는 중!!</color>" :
            rushing ? $"<color=orange>{target}호로 뛰어가는 중</color>" :
            alarm ? "<color=orange>들켰음, 쫓아오는 중</color>" :
            AtMyDoor ? "<color=yellow>내 방 문앞에서 듣는 중... 클릭 ㄴㄴ</color>" :
            rest > 0f ? $"쉬는 중 ({rest:0}초 남음)" :
            $"{target}호 보러 가는 중";

        string near = dist <= 1f ? "<color=red>바로 옆</color>" : dist <= 2f ? "<color=yellow>가까움</color>" : $"{dist:0}칸 떨어짐";

        //내 방 의심 막대~
        int fill = Mathf.Clamp(Mathf.RoundToInt(mine / findThreshold * 20f), 0, 20);
        string bar = new string('|', fill) + "<color=#555>" + new string('|', 20 - fill) + "</color>";
        string mineCol = mine >= findThreshold * 0.7f ? "red" : mine >= findThreshold * 0.35f ? "yellow" : "white";

        string s =
            $"괴물: {pos}호 근처 ({near})\n" +
            $"현재 행동: {doing}\n" +
            $"내 방({My}호) 의심: <color={mineCol}>{mine:0}</color> / {findThreshold:0}  {bar}\n" +
            $"<size=13><color=#aaa>급함 {Urgency * 100f:0}% | {Stage + 1}단계 | 최대치 {uisimMax:0}</color></size>";

        var top = new List<int>();
        for (int n = 1; n <= Count; n++) if (uisim[n] >= 1f && n != My) top.Add(n);
        top.Sort((a, b) => uisim[b].CompareTo(uisim[a]));
        if (top.Count > 0)
        {
            s += "\n<size=13>의심하는 방: ";
            for (int i = 0; i < top.Count && i < 5; i++) s += $"{top[i]}호({uisim[top[i]]:0})  ";
            s += "</size>";
        }
        else s += "\n<size=13><color=#aaa>아직 아무 곳도 의심하지 않습니다.</color></size>";

        var r = new Rect(10, 10, 460, 118);
        GUI.color = new Color(0f, 0f, 0f, 0.6f);
        GUI.DrawTexture(r, Texture2D.whiteTexture);
        GUI.color = Color.white;
        GUI.Label(new Rect(r.x + 8, r.y + 4, r.width - 16, r.height - 8), s, dbgStyle);
    }
}