using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

//괴물~ 모습 없음, 소리로만.
//방 배치: 10개씩 한 층 (72호 = 7층 2번째). 일의자리 = 복도 방향, 십의자리 = 층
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
    public Vector3 hallDir = Vector3.right;  //호수 일의자리 커지는 방향
    public float roomSpacing = 3f;          //방 하나 폭 (m)
    public float floorHeight = 3.5f;        //층 높이 (m)

    [Header("찾기")]
    public float walkSpeed = 0.5f;          //초당 칸
    public float walkSpeedLate = 1.2f;      //다급할때
    public float openTime = 3f;             //끼이익~쾅
    public float openRest = 10f;            //문 열고 이만큼 다른 문 안 엶
    public float blockTime = 60f;           //연 방 주변 3x3 이만큼 안 엶
    public float findThreshold = 60f;       //내 방 의심 이거 넘어야 내 방 문 공격
    public float rampTime = 600f;

    [Header("내 방 문앞 (의심 모자를때)")]
    public float listenTime = 5f;
    public float listenExtra = 5f;          //딸깍 들리면 이만큼 더 버팀
    public float clickAtDoor = 25f;         //문앞에서 딸깍 하면 내 방 의심 +

    [Header("딸깍 의심")]
    public float clickNear = 15f;           //바로 옆(3x3)
    public float clickClose = 3f;           //2칸 이내

    [Header("막판 방번호 질주")]
    public float rushSpeed = 6f;
    public float rushOpenTime = 1.1f;
    public int rushCount = 8;               //근처 몇개 열고 포기

    [Header("공격")]
    public Transform doorModel;             //흔들 문 (경첩 피벗)
    public Vector3 doorOpenEuler = new Vector3(0f, -100f, 0f);
    public AudioSource doorSource;          //내 방 문에 붙은 소리
    public AudioClip doorTry;               //문고리 덜컥덜컥
    public AudioClip[] bangs;               //쾅 (여러개면 랜덤)
    public int bangMin = 5;
    public int bangMax = 10;
    public AudioClip doorBurst;             //문 열리며 괴상한 소리
    public GameObject doorShadow;           //문 밑 그림자 (문앞에 있을때)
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
    Quaternion doorRot0;
    Vector3 doorPos0;

    int My => runner.MyRoom != null ? runner.MyRoom.number : 0;
    static Vector2 G(int n) => new Vector2(n % 10, n / 10);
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

        if (doorModel != null)
        {
            doorRot0 = doorModel.localRotation;
            doorPos0 = doorModel.localPosition;
        }
        SetDoorSigns(false);
    }

    void OnDestroy()
    {
        MonitorScreen.OnScreenClick -= OnClick;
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
        for (int i = 0; i < 60 && Cheb(G(n), G(My)) < 4; i++) n = Random.Range(1, Count + 1);
        Pos = G(n);

        loopCo = StartCoroutine(Loop());
        StartCoroutine(FakeLoop());
    }

    public void Stop()
    {
        if (attacking) return; //이미 문 두드리는중이면 못멈춤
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

    IEnumerator AlarmCo()
    {
        target = My;
        yield return Walk(G(My), rushSpeed, true);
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

    IEnumerator Walk(Vector2 to, float speed, bool run)
    {
        float stepT = 0f;
        while (Running && (Pos - to).sqrMagnitude > 0.0001f)
        {
            Pos = Vector2.MoveTowards(Pos, to, speed * Time.deltaTime);
            stepT -= Time.deltaTime;
            if (stepT <= 0f)
            {
                stepT = run ? runStepInterval : stepInterval;
                var arr = run && runSteps != null && runSteps.Length > 0 ? runSteps : steps;
                if (arr != null && arr.Length > 0) Play(hallSfx, arr[Random.Range(0, arr.Length)], run ? 1f : 0.7f);
            }
            yield return null;
        }
        Pos = to;
    }

    IEnumerator OpenRoom(int n, float time, bool block)
    {
        Play(hallSfx, creak, 0.9f);           //끼이익
        yield return new WaitForSeconds(time * 0.7f);
        Play(hallSfx, slam, 1f);              //쾅
        if (Cheb(G(n), G(My)) <= 1f)
        {
            if (roomSfx != null && wallThump != null) roomSfx.PlayOneShot(wallThump);
            spikeUntil = Time.time + 2f;
            Shake(0.3f);
        }
        yield return new WaitForSeconds(time * 0.3f);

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
        uisim[My] *= 0.5f;
        blockedUntil[My] = Time.time + blockTime;
    }

    void OnClick()
    {
        if (!Running || dead || attacking) return;

        if (AtMyDoor)
        {
            uisim[My] += clickAtDoor;
            doorTimer = Mathf.Max(doorTimer, listenExtra);
            return;
        }

        float c = Cheb(Pos, G(My));
        if (c <= 1f) uisim[My] += clickNear;
        else if (c <= 2f) uisim[My] += clickClose;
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
        yield return OpenRoom(r, rushOpenTime, false);

        //그 근처 안 연 방 무차별로 → 가까운 순, 같으면 내 방 쪽 먼저
        var list = new List<int>();
        for (int n = 1; n <= Count; n++) if (n != r && !opened[n]) list.Add(n);
        var rg = G(r);
        var myg = G(My);
        list.Sort((a, b) =>
        {
            int c = Cheb(G(a), rg).CompareTo(Cheb(G(b), rg));
            return c != 0 ? c : Vector2.Distance(G(a), myg).CompareTo(Vector2.Distance(G(b), myg));
        });

        for (int i = 0; i < list.Count && i < rushCount; i++)
        {
            int n = list[i];
            target = n;
            yield return Walk(G(n), rushSpeed, true);
            if (n == My) { yield return Attack(); yield break; }
            yield return OpenRoom(n, rushOpenTime, false);
        }

        rushing = false;
        loopCo = StartCoroutine(Loop());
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

        //불 꺼짐 → 문 열림 → 암전
        if (room != null) room.SetLights(false);
        yield return new WaitForSeconds(0.7f);

        if (doorSource != null && doorBurst != null) doorSource.PlayOneShot(doorBurst);
        if (doorModel != null)
        {
            shake = 0f;
            Quaternion a = doorModel.localRotation, b = doorRot0 * Quaternion.Euler(doorOpenEuler);
            float t = 0f;
            while (t < 1f)
            {
                t += Time.deltaTime / 0.25f;
                doorModel.localRotation = Quaternion.Slerp(a, b, t);
                yield return null;
            }
        }
        if (black != null) black.alpha = 1f; //BAKEMONDA!!

        dead = true;
        Running = false;
        onKill?.Invoke();
    }

    void Shake(float amount) => shake = Mathf.Max(shake, amount);

    void SetDoorSigns(bool on)
    {
        if (doorShadow != null) doorShadow.SetActive(on);
        if (doorEyes != null) doorEyes.SetActive(on);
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
            uisim[r.number] += amount;
            lastDelta.Add((r.number, amount));
        }
    }

    void Undo()
    {
        foreach (var (rm, amt) in lastDelta) uisim[rm] = Mathf.Max(0f, uisim[rm] - amt);
        lastDelta.Clear();
    }

    void Redo()
    {
        foreach (var (rm, amt) in lastDelta) uisim[rm] += amt;
    }

    //소리 들었다 = 괴물 근처
    void Near()
    {
        for (int n = 1; n <= Count; n++)
            if (Cheb(G(n), Pos) <= 2f) uisim[n] += 15f;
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
        return DoorPoint + hallDir.normalized * (g.x - my.x) * roomSpacing + Vector3.up * (g.y - my.y) * floorHeight;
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

    void Update()
    {
        if (!Running && !attacking) return;
        if (breathing == null || runner.MyRoom == null) return;
        float c = Cheb(Pos, G(My));
        float want = AtMyDoor || Time.time < spikeUntil ? 1f : Mathf.Clamp01(1f - c / 3f);
        breathing.gongpo = Mathf.MoveTowards(breathing.gongpo, want, Time.deltaTime * 0.6f);
    }

    void OnDrawGizmosSelected()
    {
        Vector3 p = DoorPoint;
        Vector3 d = hallDir.normalized * roomSpacing;
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(p, 0.4f);
        Gizmos.DrawLine(p - d * 9f, p + d * 9f);
        for (int i = -9; i <= 9; i++) Gizmos.DrawWireCube(p + d * i, Vector3.one * 0.25f);
        Gizmos.color = new Color(1f, 0.5f, 0.5f, 0.5f);
        Gizmos.DrawLine(p - d * 9f + Vector3.up * floorHeight, p + d * 9f + Vector3.up * floorHeight);
        Gizmos.DrawLine(p - d * 9f - Vector3.up * floorHeight, p + d * 9f - Vector3.up * floorHeight);
    }

    void OnGUI()
    {
        if (!debugView || runner.MyRoom == null) return;
        var top = new List<int>();
        for (int n = 1; n <= Count; n++) if (uisim[n] > 0f) top.Add(n);
        top.Sort((a, b) => uisim[b].CompareTo(uisim[a]));

        int pos = Mathf.RoundToInt(Pos.y) * 10 + Mathf.RoundToInt(Pos.x);
        string mode = attacking ? "공격" : rushing ? "질주" : alarm ? "경보" : AtMyDoor ? "문앞" : "찾는중";
        string s = $"괴물 {pos}호 근처  목표 {target}  내방 {My}({uisim[My]:0}/{findThreshold:0})  {mode}  급함 {Urgency:0.00} 단계 {Stage + 1}  쉬는중 {Mathf.Max(0f, nextOpenAt - Time.time):0}초\n";
        for (int i = 0; i < top.Count && i < 6; i++) s += $"{top[i]}번 {uisim[top[i]]:0}  ";
        GUI.Label(new Rect(10, 10, 900, 50), s);
    }
}
