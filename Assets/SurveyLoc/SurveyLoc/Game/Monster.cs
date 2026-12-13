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
    public float roomSpacing = 6f;          //옆방 간격 (m) 방 6x6 기준
    public float rowSpacing = 6f;           //다음 줄 간격 (m)
    public Vector3 hallOffset;              //문앞에서 복도 가운데까지 (몸이 여기로 다님)
    public PathMode pathMode = PathMode.HallFirst;

    //벽 뚫고 대각선으로 안 가게~
    public enum PathMode { Straight, HallFirst, RowFirst }

    [Header("모니터 지직 (문앞에서 듣는중 = 누르지마)")]
    public MonitorScreen monitor;
    public SurveyScreen screen;             //문 부술때 모니터에 메시지 (메인 모니터 SurveyScreen)
    public string attackMessageKey = "attack.msg";

    [Header("찾기 (처음값 → 막바지값, rampTime 동안 바뀜)")]
    public float rampTime = 300f;           //이 시간(초)쯤 거의 막바지
    public float walkSpeed = 0.5f;          //초당 칸
    public float walkSpeedLate = 1.2f;
    public float openTime = 3f;             //끼이익~쾅
    public float openTimeLate = 1.2f;
    public float openRest = 10f;            //문 열고 이만큼 다른 문 안 엶
    public float openRestLate = 3f;
    public float blockTime = 60f;           //연 방 주변 3x3 이만큼 안 엶
    public float blockTimeLate = 20f;
    public float findThreshold = 60f;       //내 방 의심 이거 넘어야 내 방 문 공격
    public float findThresholdLate = 10f;
    [Range(0f, 1f)] public float timeWeight = 0.6f; //막바지 = 시간 이만큼 + 푼 질문수 나머지

    [Header("처음 봐주기")]
    public float graceTime = 60f;           //처음 이 초 동안은 의심 덜 쌓임
    [Range(0f, 1f)] public float graceMul = 0.4f; //봐주는 동안 의심 오르는 배율
    public bool graceKeepAway = true;       //봐주는 동안 내 방 근처 안 옴 (의심 최대치면 그래도 옴)
    public bool maxRush = true;             //방 하나 의심 최대치 찍으면 바로 뛰어감
    public bool startFar = true;            //내 방에서 제일 먼 방에서 시작

    [Header("구역 고르기 (3x3 의심 합)")]
    public float farDist = 7f;              //이거보다 먼 구역은 가까운데보다 확실히 높을때만 감
    public float farBeat = 10f;             //먼 구역이 가까운 구역보다 이만큼 높으면 먼데도 감
    public float minClue = 2f;              //이거보다 작은 의심은 단서로 안 침 (식다 남은 찌꺼기)
    public float tieRange = 5f;             //합 차이가 이 이하면 비슷하다 침 → 나 없는 구역 먼저
    public float distPenalty = 1f;          //칸당 점수 깎기 (가까운데 살짝 선호)

    [Header("멈춰서 듣기 (가까이 와서 발소리 뚝 = 숨죽이고 들음)")]
    public float stopRange = 3f;            //내 방이랑 이 칸 안으로 들어오면 멈춤
    public float stopTime = 3.5f;
    public float stopCooldown = 25f;        //한번 멈추면 이만큼은 안 멈춤
    public float stopHear = 20f;            //멈춘 동안 딸깍 → 내 방 의심 + (거리 따라 줄어듦)

    [Header("되돌아오기 (문앞에서 소리 들었으면 간 척하고 다시 옴)")]
    public float backWait = 6f;
    public float backListen = 4f;

    [Header("마지막 경고 (기준 넘으면 바로 안 죽이고 문고리 덜컥)")]
    public bool lastWarning = false;        //내 방 덜컥이 이미 경고라 기본 끔
    public float warnTime = 2f;
    public float warnCooldown = 60f;        //한번 봐주면 이만큼은 바로 공격
    [Range(0f, 1f)] public float warnKeep = 0.5f; //조용히 버티면 내 방 의심 이만큼 남김

    [Header("스트레스 (안보임, 긴장 → 휴식)")]
    public float stressNear = 4f;           //2칸 안에 있으면 초당 +
    public float stressDoor = 10f;          //문앞이면 초당 +
    public float stressVoice = 10f;         //가짜 목소리 한번
    public float stressDing = 15f;          //MISMATCH 딩
    public float stressDown = 3f;           //멀리 있으면 초당 -
    public float peakStress = 70f;          //이거 넘으면 휴식
    public float relaxTime = 25f;           //휴식 동안 멀리 감 + 목소리 없음
    public float relaxAway = 4f;            //휴식때 내 방에서 이만큼 떨어진데만 감
    public float calmStress = 15f;          //이거 밑으로
    public float calmTooLong = 45f;         //이만큼 조용하면 일부러 근처 지나감
    public float passByDist = 2f;

    [Header("조명 + 벽 둘다 알면 그 방들 빠르게 열어봄")]
    public int huntMin = 3;
    public int huntMax = 5;
    public float huntSpeed = 1.6f;          //칸/초 (뜀)

    [Header("분노 (막바지)")]
    [Header("분노 (막바지)")]
    [Range(0f, 1f)] public float rageAtProgress = 0.9f; //막바지 수치 이만큼이면 분노
    public float rageHardTime = 420f;       //질문 안 풀어도 이 초 지나면 분노
    public float rageSpeedMul = 0.75f;      //막판 질주 속도의 몇배로 뜀
    [Range(0f, 1f)] public float rageSlamChance = 0.5f; //한칸 갈때마다 옆방 닥치는대로 쾅
    public float rageRest = 1f;
    public AudioClip rageRoar;              //분노 시작 포효 (없어도 됨)
    public float scentPerSec = 0.2f;        //분노 후 내 방 근처 냄새 (안 숨어지게)
    public float voicePitchLate = 1.15f;    //말 빨라짐
    public float ragePitch = 1.3f;

    [Header("내 방 문앞 (의심 모자를때)")]
    public float listenTime = 5f;
    public float listenExtra = 5f;          //딸깍 들리면 이만큼 더 버팀
    public float clickAtDoor = 25f;         //문앞에서 딸깍 하면 내 방 의심 +

    [Header("속였다 피드백 (단서 있던 먼 방 열때 살짝 크게)")]
    public AudioClip clueSlam;              //비우면 slam
    [Range(0f, 1f)] public float clueSlamVol = 0.3f;

    [Header("문앞 숨소리 (숨소리 + 발소리 없음 = 문앞에서 듣는중)")]
    public AudioSource doorBreath;          //루프, 문쪽에 붙이기
    public float heardBreathPitch = 1.25f;  //들었을때 숨 빨라짐 (그르릉이랑 같은 클립이면 이걸로 대신)
    public float heardBreathVol = 1.5f;     //들었을때 숨 커짐 배율
    float breathVol0 = -1f;
    bool heardBreath;

    [Header("의심 수치")]
    public float uisimMax = 100f;           //방 하나 의심 최대치~
    public float answerMul = 1f;            //설문 답으로 오르는 양 배율
    [Range(0f, 1f)] public float clueKeep = 1f;   //설문 답으로 오른거 중 안 식는 비율 (1 = 다 남음)
    [Range(0f, 1f)] public float contraCut = 0.6f; //답이랑 안 맞는 방 의심 이만큼만 남김
    public float nearAmount = 15f;          //"소리 들었다" 답 → 괴물 근처 방들 +
    public float heardRadius = 3f;          //그 소리 들릴만한 칸 (멀수록 반까지 줄어듦)
    [Tooltip("초당 내려가는 양 (0이면 안 내려감)")]
    public float decayPerSec = 0.5f;
    public float decayDelay = 8f;           //마지막으로 오르고 이만큼은 안 내려감
    public float myDecayMul = 1f;           //내 방만 따로 (0.5면 반만 내려감)
    [Range(0f, 1f)] public float leaveKeep = 0.5f; //문앞에서 그냥 가면 내 방 의심 이만큼 남김

    [Header("딸깍 의심 (괴물이랑 내 방 거리별)")]
    public float clickNear = 15f;           //1칸
    public float clickClose = 6f;           //2칸
    public float clickFar = 2f;             //3칸 (그 밖은 못들음)

    [Header("딩 의심 (MISMATCH 오를때 TV 소리)")]
    public float dingNear = 15f;
    public float dingClose = 6f;
    public float dingFar = 2f;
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

    [Header("쾅쾅 한 클립 (넣으면 위에 bangs 대신 이걸로)")]
    public AudioClip bangSeq;               //쾅쾅쾅쾅 통으로 된 클립
    public int bangSeqRepeat = 1;           //몇번 재생
    [Tooltip("클립 안에서 쾅 하는 시간(초). 넣으면 딱 그때 흔들림, 비우면 아래 랜덤 간격")]
    public float[] bangTimes;
    public float shakeEveryMin = 0.1f;      //재생중 흔들림 간격
    public float shakeEveryMax = 0.3f;
    public float bangShake = 1f;            //쾅 한번 세기

    [Header("문 흔들림 세기")]
    public float doorShakeAngle = 3f;       //도
    public float doorShakeMove = 0.02f;     //m
    public float doorShakeFade = 2.5f;      //초당 줄어듦

    [Header("문 열림 (쾅 열어제낌)")]
    public float doorSlamTime = 0.45f;      //열리는 시간 (짧을수록 세게)
    public AnimationCurve doorOpenCurve = new AnimationCurve(
        new Keyframe(0f, 0f, 0f, 6f),
        new Keyframe(0.35f, 1.08f),         //확 열리고 살짝 넘어감
        new Keyframe(0.55f, 0.95f),         //벽 맞고 튕김
        new Keyframe(0.75f, 1.02f),
        new Keyframe(1f, 1f));

    public AudioClip doorOpenClip;          //문 천천히 열리는 소리 (끼이이익)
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

    [Header("잠긴 방 (내 방은 항상 잠김)")]
    [Range(0f, 1f)] public float lockedRatio = 0.75f;
    [Tooltip("문열기시도(Door Try) 소리 끝날때까지 기다림. 끄면 아래 시간만큼만")]
    public bool waitRattleEnd = true;
    public float lockedTime = 2.5f;         //소리 안 기다릴때 (처음)
    public float lockedTimeLate = 1.2f;     //막바지
    public AudioClip lockBreak;             //덜컥 다음에 추가로 날 소리 (비우면 없음)
    public float lockedOpenMin = 10f;       //잠긴 방은 의심 이만큼 있어야 염
    public bool rattleMyDoor = false;       //내 방 와서 듣기 전에 덜컥 (끄면 바로 숨소리)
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
    readonly bool[] locked = new bool[101];
    readonly float[] clueFloor = new float[101]; //설문 답으로 쌓인건 안 식음
    public bool IsLocked(int n) => Valid(n) && locked[n];
    //잠긴 방은 의심 충분할때만~
    bool CanOpen(int n) => Valid(n) && n != My && (!locked[n] || uisim[n] >= lockedOpenMin);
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
    bool rage;
    float hallListenUntil;
    bool rattlingMine;
    bool hushed;
    float nextStopAt;
    bool stopArmed;
    bool heardAtDoor;
    float lastDoorNoise = -99f;
    bool warning;
    bool warnHeard;
    float nextWarnAt;
    float stress;
    float relaxUntil;
    float calmFor;
    int knownLight = -1, knownWall = -1;
    bool huntDone;
    int huntLeft;

    public static string LastCause; //죽은 이유 (Loc 키)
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
            float m = missesForMax > 0 ? Mathf.Clamp01((float)totalMisses / missesForMax) : 0f;
            return Mathf.Max(Progress, m);
        }
    }

    public int Stage => rage ? 2 : Urgency < midAt ? 0 : Urgency < lateAt ? 1 : 2;

    public float Elapsed => Running || dead ? Time.time - startTime : 0f;
    float QuestionT => runner.Flow != null && runner.Flow.MainCount > 0 ? Mathf.Clamp01((float)runner.Flow.ctx.AnsweredCount / runner.Flow.MainCount) : 0f;
    //시간 + 푼 질문수 섞은 막바지 정도~
    public float Progress => Mathf.Clamp01(Elapsed / Mathf.Max(1f, rampTime) * timeWeight + QuestionT * (1f - timeWeight) + cheatProgress);
    float cheatProgress;

    //치트: 다음 단계로~ (1→2→3→분노)
    public void CheatNextStage()
    {
        if (!Running) return;
        if (rage) { Debug.Log("[치트] 이미 분노"); return; }
        float target = Stage == 0 ? midAt : Stage == 1 ? lateAt : rageAtProgress;
        cheatProgress += Mathf.Max(0f, target - Urgency) + 0.01f;
        if (Stage == 2 && Progress >= rageAtProgress) StartRage();
        Debug.Log($"[치트] 괴물 {Stage + 1}단계 (막바지 {Progress * 100f:0}%)" + (rage ? " 분노!!" : ""));
    }
    public bool InGrace => Elapsed < graceTime;
    public bool Relaxing => Time.time < relaxUntil;
    public float Stress => stress;
    public float Threshold => Mathf.Lerp(findThreshold, findThresholdLate, Urgency);
    public bool Raging => rage;
    public bool Attacking => attacking;
    public bool Alarmed => alarm;
    public int MyRoomNo => My;
    public static Vector2 Grid(int n) => G(n);
    float OpenNow => rage ? rushOpenTime : Mathf.Lerp(openTime, openTimeLate, Urgency);
    float RestNow => rage ? rageRest : Mathf.Lerp(openRest, openRestLate, Urgency);
    float BlockNow => Mathf.Lerp(blockTime, blockTimeLate, Urgency);
    float VoicePitch => rage ? ragePitch : Mathf.Lerp(1f, voicePitchLate, Urgency);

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
        rage = false;
        LastCause = null;
        startTime = Time.time;
        nextOpenAt = Time.time + RestNow;

        //잠긴 방 정하기 (내 방은 무조건 잠김)~
        var others = new List<int>();
        for (int n = 1; n <= Count; n++) { locked[n] = false; clueFloor[n] = 0f; if (n != My) others.Add(n); }
        for (int i = others.Count - 1; i > 0; i--) { int j = Random.Range(0, i + 1); (others[i], others[j]) = (others[j], others[i]); }
        int lockN = Mathf.RoundToInt(others.Count * lockedRatio);
        for (int i = 0; i < lockN; i++) locked[others[i]] = true;
        locked[My] = true;

        //내 방에서 제일 먼 방에서 시작~
        Pos = G(startFar ? Farthest() : Random.Range(1, Count + 1));

        loopCo = StartCoroutine(Loop());
        StartCoroutine(FakeLoop());
    }

    int Farthest()
    {
        var list = new List<int>();
        float best = -1f;
        for (int n = 1; n <= Count; n++)
        {
            float d = Cheb(G(n), G(My));
            if (d > best + 0.01f) { best = d; list.Clear(); }
            if (Mathf.Abs(d - best) <= 0.01f) list.Add(n);
        }
        return list[Random.Range(0, list.Count)];
    }

    public void Stop()
    {
        if (attacking || alarm) return; //문 두드리는중 / 에러로 쫓아오는중이면 못멈춤
        Running = false;
        StopAllCoroutines();
        DoorSoundsOff();
        AtMyDoor = false;
        SetDoorSigns(false);
    }

    //의심 최대치 → 그 방으로 바로 뜀
    bool maxRunning;
    IEnumerator MaxRushCo(int n)
    {
        maxRunning = true;
        target = n;
        Play(hallSfx, rageRoar, 0.8f);
        yield return RageWalk(G(n));
        maxRunning = false;
        if (attacking || dead) yield break;

        if (n == My) yield return ListenAtMyDoor(listenTime); //최대치라 바로 들킴
        else yield return OpenRoom(n, rushOpenTime, true, true);
        if (attacking || dead) yield break;
        yield return Loop();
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
        maxRunning = false;
        AtMyDoor = false;
        warning = false;
        DoorSoundsOff();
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
        yield return Attack(runner != null ? runner.AlarmCause : "mismatch");
    }

    // ───────── 평소 ─────────
    IEnumerator Loop()
    {
        while (Running && !dead)
        {
            if (!rage && (Progress >= rageAtProgress || Elapsed >= rageHardTime)) StartRage();

            bool hunt = false;
            target = -1;
            if (huntLeft > 0 && !rage && !Relaxing) { target = NextHuntRoom(); hunt = target > 0; huntLeft--; }
            if (target <= 0) target = PickTarget();

            if (rage) yield return RageWalk(G(target));
            else if (hunt) yield return Walk(G(target), huntSpeed, true);
            else
            {
                stopArmed = true; //가까이 오면 멈춰서 들음
                yield return Walk(G(target), Mathf.Lerp(walkSpeed, walkSpeedLate, Urgency), false);
                stopArmed = false;
            }
            if (attacking || dead) yield break;

            if (!hunt) while (Time.time < nextOpenAt) yield return null; //문 열고 좀 쉼

            if (target == My)
            {
                yield return ListenAtMyDoor(listenTime);
                if (attacking || dead) yield break;

                //문앞에서 뭔가 들었음 → 간 척하고 몰래 다시 옴
                if (!rage && heardAtDoor)
                {
                    yield return DoubleBack();
                    if (attacking || dead) yield break;
                }

                //내 방은 안 열고 옆방 엶 (가까이서 들림)
                int nb = NearestUnopened(My, My, 1);
                if (nb > 0)
                {
                    if (rage) yield return RageWalk(G(nb));
                    else yield return Walk(G(nb), Mathf.Lerp(walkSpeed, walkSpeedLate, Urgency), false);
                    yield return OpenRoom(nb, OpenNow, true, rage);
                }
            }
            else
            {
                if (CanOpen(target))
                    yield return OpenRoom(target, hunt ? OpenNow * 0.5f : OpenNow, true, rage || hunt);
                else
                    blockedUntil[target] = Time.time + BlockNow * 0.5f; //잠겼고 별로 안 수상함 → 지나감
            }
        }
    }

    //조명 + 벽 맞는 방 중 의심 높은순~
    int NextHuntRoom()
    {
        int best = -1;
        float bu = -1f;
        foreach (var r in runner.Rooms)
        {
            int n = r.number;
            if (opened[n] || (n != My && !CanOpen(n)) || (n == My && graceKeepAway && InGrace)) continue;
            if (!r.stats.TryGetValue("light", out int l) || l != knownLight) continue;
            if (!r.stats.TryGetValue("wall", out int w) || w != knownWall) continue;
            if (uisim[n] > bu) { bu = uisim[n]; best = n; }
        }
        return best;
    }

    //3x3 구역 의심 합 제일 높은데 → 그 안에서 제일 의심가는 방
    int PickTarget()
    {
        var my = G(My);
        bool relax = Relaxing;
        bool keepAway = relax || (graceKeepAway && InGrace);

        //너무 오래 조용함 → 일부러 근처 지나감~
        if (!keepAway && calmFor >= calmTooLong)
        {
            calmFor = 0f;
            int pass = -1;
            float pd = float.MaxValue;
            for (int n = 1; n <= Count; n++)
            {
                if (n == My || Cheb(G(n), my) != passByDist) continue;
                float d = Vector2.Distance(G(n), Pos);
                if (d < pd) { pd = d; pass = n; }
            }
            if (pass > 0) return pass;
        }

        var zones = new List<(int c, float score, float dist, bool hasMe)>();
        for (int c = 1; c <= Count; c++)
        {
            var gc = G(c);
            if (keepAway && Cheb(gc, my) < (relax ? relaxAway : 2f)) continue;
            float sum = 0f;
            for (int m = 1; m <= Count; m++)
                if (Cheb(G(m), gc) <= 1f && Time.time >= blockedUntil[m] && uisim[m] >= minClue) sum += uisim[m];
            if (sum <= 0f) continue;
            float d = Cheb(gc, Pos);
            zones.Add((c, sum - d * distPenalty, d, Cheb(gc, my) <= 1f));
        }

        if (zones.Count > 0)
        {
            //먼 구역은 가까운데보다 확실히 높을때만~ (분노하면 상관없음)
            float nearBest = float.MinValue;
            foreach (var z in zones) if (z.dist < farDist && z.score > nearBest) nearBest = z.score;
            if (!rage && nearBest > float.MinValue)
                zones.RemoveAll(z => z.dist >= farDist && z.score < nearBest + farBeat);
            zones.Sort((a, b) => b.score.CompareTo(a.score));

            //비슷하면 나 없는 구역 먼저 (속았다~)
            float top = zones[0].score;
            var pick = zones[0];
            foreach (var z in zones)
            {
                if (z.score < top - tieRange) break;
                if (!z.hasMe) { pick = z; break; }
            }

            //구역 안에서 제일 의심가는 방
            int best = pick.c;
            float bu = -1f;
            var pc = G(pick.c);
            for (int m = 1; m <= Count; m++)
            {
                if (Cheb(G(m), pc) > 1f || Time.time < blockedUntil[m] || uisim[m] < minClue) continue;
                if (keepAway && m == My) continue;
                if (m != My && !CanOpen(m)) continue;
                if (uisim[m] > bu) { bu = uisim[m]; best = m; }
            }
            return best;
        }

        //단서 없으면 어슬렁 (휴식중이면 멀리)
        for (int i = 0; i < 60; i++)
        {
            int n = Random.Range(1, Count + 1);
            if (n == My || Time.time < blockedUntil[n] || !CanOpen(n)) continue;
            float dm = Cheb(G(n), my);
            if (keepAway ? dm >= (relax ? relaxAway : 2f) : Cheb(G(n), Pos) <= 3) return n;
        }
        return Farthest();
    }

    //두칸 멀어짐 → 조용히 기다림 → 살금살금 다시 문앞
    IEnumerator DoubleBack()
    {
        var my = G(My);
        Vector2 away = Pos;
        for (int i = 0; i < 40; i++)
        {
            int n = Random.Range(1, Count + 1);
            if (Cheb(G(n), my) == 2f) { away = G(n); break; }
        }
        yield return Walk(away, walkSpeedLate, false);
        yield return new WaitForSeconds(backWait);
        yield return Walk(my, walkSpeed * 0.6f, false, stepInterval * 1.8f, 0.25f); //살금살금
        yield return ListenAtMyDoor(backListen);
    }

    // ───────── 분노 ─────────
    void StartRage()
    {
        rage = true;
        Play(hallSfx, rageRoar, 1f);
        spikeUntil = Time.time + 2.5f;
        Shake(0.4f);
        //막힌거 다 풀림, 닥치는대로~
        for (int n = 1; n <= Count; n++) blockedUntil[n] = 0f;
    }

    //한칸씩 뛰면서 옆방 닥치는대로 쾅
    IEnumerator RageWalk(Vector2 to)
    {
        float spd = rushSpeed * rageSpeedMul;
        Vector2 cur = new Vector2(Mathf.Round(Pos.x), Mathf.Round(Pos.y));
        while (Running && !attacking && cur != to)
        {
            cur.x += Mathf.Sign(to.x - cur.x) * (cur.x != to.x ? 1 : 0);
            cur.y += Mathf.Sign(to.y - cur.y) * (cur.y != to.y ? 1 : 0);
            yield return Walk(cur, spd, true);
            if (cur == to || Random.value >= rageSlamChance) continue;

            int n = RandomNear(cur);
            if (n > 0) yield return OpenRoom(n, rushOpenTime, false, true);
        }
        if (Running && !attacking) yield return Walk(to, spd, true);
    }

    int RandomNear(Vector2 g)
    {
        var list = new List<int>();
        for (int n = 1; n <= Count; n++)
            if (CanOpen(n) && Cheb(G(n), g) <= 1f) list.Add(n);
        return list.Count > 0 ? list[Random.Range(0, list.Count)] : -1;
    }

    //복도 따라 꺾어서 감 (한 줄 먼저 or 다음줄 먼저)
    IEnumerator Walk(Vector2 to, float speed, bool run, float interval = -1f, float vol = -1f)
    {
        bool bent = Mathf.Abs(Pos.x - to.x) > 0.01f && Mathf.Abs(Pos.y - to.y) > 0.01f;
        if (bent && pathMode != PathMode.Straight)
        {
            Vector2 corner = pathMode == PathMode.HallFirst ? new Vector2(to.x, Pos.y) : new Vector2(Pos.x, to.y);
            yield return Leg(corner, speed, run, interval, vol);
        }
        yield return Leg(to, speed, run, interval, vol);
    }

    IEnumerator Leg(Vector2 to, float speed, bool run, float interval, float vol)
    {
        float stepT = 0f;
        while (Running && (Pos - to).sqrMagnitude > 0.0001f)
        {
            //가까이 왔다 → 발소리 뚝, 숨죽이고 들음
            float cm = Cheb(Pos, G(My));
            if (stopArmed && !run && Time.time >= nextStopAt && cm <= stopRange && cm >= 1f)
            {
                stopArmed = false;
                nextStopAt = Time.time + stopCooldown;
                hallListenUntil = Time.time + stopTime;
                while (Time.time < hallListenUntil && !attacking) yield return null; //쉿...
                if (attacking || dead) yield break;
            }
            Pos = Vector2.MoveTowards(Pos, to, speed * Time.deltaTime);
            stepT -= Time.deltaTime;
            if (stepT <= 0f)
            {
                stepT = interval > 0f ? interval : run ? runStepInterval : stepInterval;
                var arr = run && runSteps != null && runSteps.Length > 0 ? runSteps : steps;
                if (arr != null && arr.Length > 0) Play(hallSfx, arr[Random.Range(0, arr.Length)], vol >= 0f ? vol : run ? 1f : 0.7f);
            }
            yield return null;
        }
        Pos = to;
    }

    IEnumerator OpenRoom(int n, float time, bool block, bool quick = false)
    {
        bool lk = locked[n];
        if (lk)
        {
            //잠겼네~ 덜컥덜컥 → 억지로 엶
            Play(hallSfx, doorTry, 1f);
            float lt = waitRattleEnd && doorTry != null ? doorTry.length
                     : Mathf.Lerp(lockedTime, lockedTimeLate, Urgency) * (quick ? 0.5f : 1f);
            yield return new WaitForSeconds(lt); //소리 다 끝나고 움직임
            if (lockBreak != null) Play(hallSfx, lockBreak, 1f);
            locked[n] = false;
        }
        else
        {
            if (!quick)
            {
                Play(hallSfx, creak, 0.9f);       //끼이익
                yield return new WaitForSeconds(time * 0.7f);
            }
            Play(hallSfx, slam, 1f);              //쾅
        }
        bool clue = uisim[n] >= minClue;
        if (clue && Cheb(G(n), G(My)) >= 3f && roomSfx != null)
        {
            var cs = clueSlam != null ? clueSlam : slam;
            if (cs != null) roomSfx.PlayOneShot(cs, clueSlamVol); //저기 열었다~ 속았네
        }
        if (Cheb(G(n), G(My)) <= 1f)
        {
            if (roomSfx != null && wallThump != null) roomSfx.PlayOneShot(wallThump);
            spikeUntil = Time.time + 2f;
            Shake(0.3f);
        }
        yield return new WaitForSeconds(quick ? time : time * 0.3f);

        bool hadClue = uisim[n] > 0f;
        uisim[n] = 0f;
        clueFloor[n] = 0f;
        opened[n] = true;
        nextOpenAt = Time.time + RestNow;

        if (block)
        {
            //연 방 주변 3x3 한동안 안 엶
            var g = G(n);
            for (int m = 1; m <= Count; m++)
                if (Cheb(G(m), g) <= 1f) blockedUntil[m] = Time.time + BlockNow;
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
            if (n == avoid || opened[n] || !CanOpen(n)) continue;
            float c = Cheb(G(n), G(center));
            if (c > maxCheb) continue;
            float d = Vector2.Distance(G(n), Pos);
            if (d < bd) { bd = d; best = n; }
        }
        return best;
    }

    // ───────── 내 방 문앞 ─────────
    IEnumerator ListenAtMyDoor(float time)
    {
        AtMyDoor = true;
        heardAtDoor = false;
        SetDoorSigns(true);

        //덜컥... 잠겼네 (다른 잠긴 방이랑 똑같이)
        if (rattleMyDoor && doorSource != null && doorTry != null)
        {
            doorSource.PlayOneShot(doorTry);
            rattlingMine = true;
            float rt = doorTry.length;
            while (rt > 0f) { shake = Mathf.Max(shake, 0.2f); rt -= Time.deltaTime; yield return null; }
            rattlingMine = false;
        }
        doorTimer = time;
        if (doorBreath != null) doorBreath.Play(); //하아... (발소리 없음 + 숨소리 = 문앞)
        else if (growlSource != null) growlSource.Play();

        while (doorTimer > 0f)
        {
            if (uisim[My] >= Threshold)
            {
                yield return Confront(Time.time - lastDoorNoise < 1.5f);
                if (attacking || dead) yield break;
                break; //조용히 버팀 → 감
            }
            doorTimer -= Time.deltaTime;
            yield return null;
        }

        DoorSoundsOff();
        AtMyDoor = false;
        SetDoorSigns(false);
        uisim[My] *= leaveKeep;
        blockedUntil[My] = Time.time + BlockNow;
    }

    //기준 넘음 → 문고리 덜컥 (마지막 경고) → 소리내면 공격, 버티면 감
    IEnumerator Confront(bool byNoise)
    {
        string cause = byNoise ? "door" : "found";
        if (!lastWarning || Time.time < nextWarnAt)
        {
            yield return Attack(cause);
            yield break;
        }

        nextWarnAt = Time.time + warnCooldown;
        warning = true;
        warnHeard = false;
        if (doorSource != null && doorTry != null) doorSource.PlayOneShot(doorTry);
        float t = warnTime;
        while (t > 0f)
        {
            shake = Mathf.Max(shake, 0.25f);
            if (warnHeard)
            {
                warning = false;
                yield return Attack("door", true);
                yield break;
            }
            t -= Time.deltaTime;
            yield return null;
        }
        warning = false;
        uisim[My] *= warnKeep; //...그냥 감
        stress = Mathf.Max(stress, peakStress); //버텼으니 쉬는 시간~
    }

    //숨이랑 그르릉 같은 클립이면 겹치지 말고 숨만 거칠게~
    bool SameClip => doorBreath != null && growlSource != null && doorBreath.clip == growlSource.clip;

    void HeardReaction()
    {
        if (doorBreath != null && (growlSource == null || SameClip))
        {
            if (breathVol0 < 0f) breathVol0 = doorBreath.volume;
            heardBreath = true;
            doorBreath.volume = Mathf.Min(1f, breathVol0 * heardBreathVol);
            return;
        }
        if (growlSource != null && !growlSource.isPlaying) growlSource.Play();
    }

    void DoorSoundsOff()
    {
        if (growlSource != null) growlSource.Stop();
        if (doorBreath != null)
        {
            doorBreath.Stop();
            if (breathVol0 >= 0f) doorBreath.volume = breathVol0;
            doorBreath.pitch = 1f;
        }
        heardBreath = false;
    }

    void OnClick() => Noise(clickNear, clickClose, clickFar, clickAtDoor);
    void OnDing()
    {
        stress += stressDing;
        Noise(dingNear, dingClose, dingFar, dingAtDoor);
    }

    //내 방에서 소리남 → 가까우면 들킴
    void Noise(float near, float close, float far, float atDoor)
    {
        if (!Running || dead || attacking) return;

        if (warning) { warnHeard = true; return; } //덜컥 중에 소리냄 = 끝

        if (AtMyDoor)
        {
            Add(My, atDoor);
            heardAtDoor = true;
            lastDoorNoise = Time.time;
            doorTimer = Mathf.Max(doorTimer, listenExtra);
            HeardReaction(); //그르릉 or 숨 거칠어짐 = 들었다
            return;
        }

        float c = Cheb(Pos, G(My));
        if (Time.time < hallListenUntil && c <= 3f)
        {
            Add(My, stopHear * (1f - (Mathf.Max(1f, c) - 1f) / 3f)); //들었다!!
            hallListenUntil = 0f;                                   //바로 움직임
            return;
        }
        if (c <= 1f) Add(My, near);
        else if (c <= 2f) Add(My, close);
        else if (c <= 3f) Add(My, far);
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
        if (r == My) { yield return Attack("room"); yield break; }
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
            if (n == My) { yield return Attack("room"); yield break; }
            if (Valid(n)) yield return OpenRoom(n, rushOpenTime, false, true); //쾅
        }
    }

    // ───────── 찾았다 → 공격 ─────────
    IEnumerator Attack(string cause, bool skipTry = false)
    {
        if (attacking || dead) yield break;
        attacking = true;
        LastCause = "death.cause." + cause;
        if (screen != null && !string.IsNullOrEmpty(attackMessageKey)) screen.ShowMessage(attackMessageKey); //다 네가 자초한거야~
        DoorSoundsOff();
        AtMyDoor = true;
        Pos = G(My);
        SetDoorSigns(true);
        spikeUntil = float.MaxValue; //쾅쾅 동안은 시점 맘대로~

        //문고리 덜컥덜컥
        if (!skipTry && doorSource != null && doorTry != null)
        {
            doorSource.PlayOneShot(doorTry);
            float t = doorTry.length;
            while (t > 0f) { shake = Mathf.Max(shake, 0.25f); t -= Time.deltaTime; yield return null; }
        }

        //쾅 쾅 쾅
        if (bangSeq != null) yield return BangSeq();
        else
        {
            int hits = Random.Range(bangMin, bangMax + 1);
            for (int i = 0; i < hits; i++)
            {
                if (doorSource != null && bangs != null && bangs.Length > 0)
                    doorSource.PlayOneShot(bangs[Random.Range(0, bangs.Length)]);
                Shake(bangShake);
                yield return new WaitForSeconds(Random.Range(0.35f, 0.75f) * (1f - i * 0.04f));
            }
        }

        //강제로 문 쪽 돌아봄 → 문이 천천히 열림
        shake = 0f;
        if (rig != null) rig.Ipryeok_makgi = true;
        if (deathView != null && rig != null)
        {
            rig.Gangje_Dolgi(deathView, 0.35f);
            yield return new WaitForSeconds(0.45f);
        }
        if (doorSource != null && doorOpenClip != null) doorSource.PlayOneShot(doorOpenClip);
        if (doorModel != null) StartCoroutine(OpenDoorSlam());

        //2초 뒤 불 + 배경음 꺼짐 → 정적
        yield return new WaitForSeconds(2f);
        if (room != null) room.SetLights(false);
        if (ambience != null) ambience.Silence();
        if (breathing != null) breathing.Hush(); //헙... 숨 멈춤
        hushed = true;
        DoorSoundsOff();
        if (monitor != null) monitor.SetGlitch(false);

        //3초 정적 → 괴물 소리 + 암전 (아무것도 안보여줌)
        yield return new WaitForSeconds(silenceTime);
        if (doorSource != null && doorBurst != null) doorSource.PlayOneShot(doorBurst);
        if (black != null) black.alpha = 1f; //BAKEMONDA!!

        dead = true;
        Running = false;
        onKill?.Invoke();
    }

    //쾅쾅쾅쾅 한 클립: 재생중에 계속 흔들~
    IEnumerator BangSeq()
    {
        for (int r = 0; r < Mathf.Max(1, bangSeqRepeat); r++)
        {
            if (doorSource != null) doorSource.PlayOneShot(bangSeq);
            float len = bangSeq.length;
            float t = 0f;

            if (bangTimes != null && bangTimes.Length > 0)
            {
                //쾅 타이밍에 딱 맞춰서
                foreach (float bt in bangTimes)
                {
                    while (t < bt) { t += Time.deltaTime; yield return null; }
                    Shake(bangShake);
                }
            }
            else
            {
                //랜덤 간격으로 흔들
                float next = 0f;
                while (t < len)
                {
                    if (t >= next)
                    {
                        Shake(bangShake * Random.Range(0.6f, 1f));
                        next = t + Random.Range(shakeEveryMin, shakeEveryMax);
                    }
                    t += Time.deltaTime;
                    yield return null;
                }
            }
            while (t < len) { t += Time.deltaTime; yield return null; } //클립 끝까지
        }
    }

    //문 쾅 열어제낌
    IEnumerator OpenDoorSlam()
    {
        shake = 0f;
        Quaternion a = doorRot0, b = doorRot0 * Quaternion.Euler(doorOpenEuler);
        doorModel.localPosition = doorPos0;
        spikeUntil = Time.time + 1f;
        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / Mathf.Max(0.05f, doorSlamTime);
            float k = doorOpenCurve.Evaluate(Mathf.Clamp01(t));
            doorModel.localRotation = Quaternion.SlerpUnclamped(a, b, k);
            yield return null;
        }
        doorModel.localRotation = b;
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
            if (rage) wait *= 0.6f;
            yield return new WaitForSeconds(wait);
            if (!Running || dead || AtMyDoor || rushing || Relaxing || Time.time < voiceEnd) continue;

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
                return c != null ? c.length / VoicePitch : 0f;
            case 1:
                Voice(fakeMid);
                return fakeMid != null ? fakeMid.length / VoicePitch : 0f;
            default:
                Voice(fakeLate1);
                float l1 = fakeLate1 != null ? fakeLate1.length / VoicePitch : 0f;
                float gap = rage ? lateGap * 0.5f : lateGap;
                StartCoroutine(LateSecond(l1 + gap));
                return l1 + gap + (fakeLate2 != null ? fakeLate2.length / VoicePitch : 0f);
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
        stress += stressVoice;
        if (fakeSource != null) fakeSource.pitch = VoicePitch;
        voiceEnd = Mathf.Max(voiceEnd, Time.time + c.length / VoicePitch);
        Play(fakeSource, c, 1f);
    }

    // ───────── 설문에서 오는거 ─────────
    void OnUisim(string key, int value, float amount, bool not)
    {
        lastDelta.Clear();
        foreach (var r in runner.Rooms)
        {
            if (!r.stats.TryGetValue(key, out int v)) continue;
            int n = r.number;
            if ((v == value) == not)
            {
                //답이랑 안 맞는 방 = 아니겠네~ 깎음
                if (contraCut < 1f)
                {
                    float before = uisim[n];
                    uisim[n] *= contraCut;
                    clueFloor[n] *= contraCut;
                    lastDelta.Add((n, uisim[n] - before));
                }
                continue;
            }
            float got = Add(n, amount * answerMul);
            clueFloor[n] = Mathf.Min(uisimMax, clueFloor[n] + got * clueKeep);
            lastDelta.Add((n, got));
        }

        //조명 + 벽 둘다 알았다 (거짓말이든 진짜든) → 그 방들 빠르게 털기
        if (!not)
        {
            if (key == "light") knownLight = value;
            if (key == "wall") knownWall = value;
        }
        if (!huntDone && knownLight >= 0 && knownWall >= 0)
        {
            huntDone = true;
            huntLeft = Random.Range(huntMin, huntMax + 1);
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

    //소리 들었다 = 그 소리 들릴만한 방들 쫙~
    void Near()
    {
        for (int n = 1; n <= Count; n++)
        {
            float c = Cheb(G(n), Pos);
            if (c <= heardRadius) Add(n, nearAmount * Mathf.Lerp(1f, 0.5f, c / Mathf.Max(1f, heardRadius)));
        }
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
        if (body != null) body.position = WorldOf(Pos) + (AtMyDoor || attacking ? Vector3.zero : hallOffset);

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
            float a = shake * doorShakeAngle;
            doorModel.localRotation = doorRot0 * Quaternion.Euler(Random.Range(-a, a) * 0.3f, Random.Range(-a, a), 0f);
            doorModel.localPosition = doorPos0 + Random.insideUnitSphere * shake * doorShakeMove;
            shake = Mathf.MoveTowards(shake, 0f, Time.deltaTime * doorShakeFade);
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
        if (amt > 0f && InGrace) amt *= graceMul; //처음엔 덜 쌓임~
        float before = uisim[n];
        uisim[n] = Mathf.Clamp(before + amt, 0f, uisimMax);
        if (amt > 0f) lastRaise[n] = Time.time;

        //최대치 찍음 → 바로 뛰어감!!
        if (maxRush && amt > 0f && before < uisimMax && uisim[n] >= uisimMax && Running && !attacking && !alarm && !rushing && !dead && !maxRunning)
            Restart(MaxRushCo(n));
        return uisim[n] - before;
    }

    //스트레스 = 긴장 쌓이면 쉬게 해줌, 너무 조용하면 근처 지나감
    void Director(float c)
    {
        float dt = Time.deltaTime;
        if (AtMyDoor) stress += stressDoor * dt;
        else if (c <= 2f) stress += stressNear * dt;
        else stress -= stressDown * dt;
        stress = Mathf.Clamp(stress, 0f, 100f);

        bool busy = alarm || rushing || AtMyDoor || warning;
        if (!busy && !Relaxing && stress >= peakStress)
        {
            relaxUntil = Time.time + relaxTime * (rage ? 0.4f : 1f);
            stress = peakStress * 0.5f;
        }

        calmFor = stress < calmStress && !Relaxing ? calmFor + dt : 0f;
    }

    //분노하면 냄새로 내 방 근처 좁혀옴~
    void Scent()
    {
        if (scentPerSec <= 0f) return;
        var my = G(My);
        for (int n = 1; n <= Count; n++)
        {
            float c = Cheb(G(n), my);
            if (c <= 2f) Add(n, scentPerSec * Time.deltaTime * (c == 0f ? 1f : 0.4f));
        }
    }

    //시간 지나면 의심 식음~
    void Decay()
    {
        if (decayPerSec <= 0f || attacking || alarm) return;
        for (int n = 1; n <= Count; n++)
        {
            clueFloor[n] = Mathf.Min(clueFloor[n], uisim[n]);
            if (uisim[n] <= clueFloor[n] || Time.time - lastRaise[n] < decayDelay) continue;
            float d = decayPerSec * Time.deltaTime * (n == My ? myDecayMul : 1f);
            uisim[n] = Mathf.Max(clueFloor[n], uisim[n] - d); //소리로 오른것만 식음
        }
    }

    void Update()
    {
        if (!Running && !attacking) return;
        if (Running && !AtMyDoor) Decay(); //문앞에서 듣는중엔 안 식음
        if (Running && rage && !attacking) Scent();
        if (growlSource != null) growlSource.pitch = Mathf.Lerp(1f, VoicePitch, 0.6f);

        //내 문 덜컥일때 숨 거칠게~
        if (breathing != null && !dead && !hushed)
        {
            float panicWant = attacking || warning || rattlingMine ? 1f : AtMyDoor ? 0.45f : 0f;
            breathing.panic = Mathf.MoveTowards(breathing.panic, panicWant, Time.deltaTime * (panicWant > breathing.panic ? 4f : 0.4f));
        }
        if (doorBreath != null && doorBreath.isPlaying) doorBreath.pitch = heardBreath ? heardBreathPitch : 1f;
        if (runner.MyRoom == null) return;
        float c = Cheb(Pos, G(My));
        if (Running && !attacking) Director(c);
        if (breathing == null) return;

        //내 숨: 가까움 + 내 방 의심 섞음
        float near = Mathf.Clamp01(1f - c / 3f);
        float sus = Mathf.Clamp01(uisim[My] / Mathf.Max(1f, Threshold));
        float want = AtMyDoor || Time.time < spikeUntil ? 1f : Mathf.Max(near, sus * 0.8f);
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
            {
                Vector3 c = p + h * x + r * y;
                //방 한칸 (6x6) 테두리
                Gizmos.color = x == 0 && y == 0 ? Color.red : new Color(1f, 0.5f, 0.5f, 0.4f);
                Vector3 hh = h * 0.5f, rr = r * 0.5f;
                Gizmos.DrawLine(c - hh - rr, c + hh - rr);
                Gizmos.DrawLine(c + hh - rr, c + hh + rr);
                Gizmos.DrawLine(c + hh + rr, c - hh + rr);
                Gizmos.DrawLine(c - hh + rr, c - hh - rr);
                //괴물 다니는 자리
                Gizmos.color = Color.yellow;
                Gizmos.DrawWireCube(c + hallOffset, Vector3.one * 0.2f);
            }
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
            warning ? "<color=red>문고리 덜컥... 가만히 있어</color>" :
            AtMyDoor ? "<color=yellow>내 방 문앞에서 듣는 중... 클릭 ㄴㄴ</color>" :
            Time.time < hallListenUntil ? "<color=yellow>멈춰서 듣는 중... 쉿</color>" :
            rest > 0f ? $"쉬는 중 ({rest:0}초 남음)" :
            huntLeft > 0 ? $"조명+벽 맞는 방 터는 중 ({target}호)" :
            Relaxing ? $"쉬러 멀리 가는 중 ({target}호)" :
            InGrace ? $"{target}호 보러 가는 중 (봐주는 중: 의심 덜 쌓임)" :
            $"{target}호 보러 가는 중";

        string near = dist <= 1f ? "<color=red>바로 옆</color>" : dist <= 2f ? "<color=yellow>가까움</color>" : $"{dist:0}칸 떨어짐";

        //내 방 의심 막대~
        float th = Threshold;
        int fill = Mathf.Clamp(Mathf.RoundToInt(mine / th * 20f), 0, 20);
        string bar = new string('|', fill) + "<color=#555>" + new string('|', 20 - fill) + "</color>";
        string mineCol = mine >= th * 0.7f ? "red" : mine >= th * 0.35f ? "yellow" : "white";

        string s =
            $"괴물: {pos}호 근처 ({near})\n" +
            $"하는 거: {doing}\n" +
            $"내 방({My}호) 의심: <color={mineCol}>{mine:0}</color> / {th:0}  {bar}\n" +
            (rage ? "<color=red>분노함!!</color>  " : "") +
            $"<size=13><color=#aaa>{Mathf.FloorToInt(Elapsed / 60f)}분 {Mathf.FloorToInt(Elapsed % 60f):00}초 · 막바지 {Progress * 100f:0}% · 스트레스 {stress:0}" +
            (rage ? "" : $" · 분노 {rageAtProgress * 100f:0}%에서") + "</color></size>";

        var top = new List<int>();
        for (int n = 1; n <= Count; n++) if (uisim[n] >= 1f && n != My) top.Add(n);
        top.Sort((a, b) => uisim[b].CompareTo(uisim[a]));
        if (top.Count > 0)
        {
            s += "\n<size=13>의심하는 방: ";
            for (int i = 0; i < top.Count && i < 5; i++) s += $"{top[i]}호({uisim[top[i]]:0})  ";
            s += "</size>";
        }
        else s += "\n<size=13><color=#aaa>아직 아무 데도 의심 안 함</color></size>";

        var r = new Rect(10, 10, 560, 140);
        GUI.color = new Color(0f, 0f, 0f, 0.6f);
        GUI.DrawTexture(r, Texture2D.whiteTexture);
        GUI.color = Color.white;
        GUI.Label(new Rect(r.x + 8, r.y + 4, r.width - 16, r.height - 8), s, dbgStyle);
    }
}