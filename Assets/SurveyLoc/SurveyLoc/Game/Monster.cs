using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

//괴물~ 모습 없음, 소리로만. 복도 1~99번 방 순서대로 있다고 침
public class Monster : MonoBehaviour
{
    public SurveyRunner runner;
    public ViewCameraController rig;
    public BreathingCam breathing;
    public ViewPoint turnView; //소리질문 강제 뒤돌기

    [Header("이동")]
    public float walkSpeed = 0.6f;    //초당 방 몇칸
    public float alarmSpeed = 2.5f;
    public float stepInterval = 0.55f;
    public float openTimeStart = 12f; //처음엔 문 여는데 오래
    public float openTimeEnd = 4f;    //시간 갈수록 빨라짐
    public float rampTime = 600f;
    public float roomCooldown = 45f;  //연 방 한동안 안감

    [Header("내 방 문앞")]
    public float listenTime = 5f;
    public float listenExtra = 5f;    //딸깍 들리면 이만큼 더 버팀
    public int clicksToKill = 3;
    public float leaveDecay = 0.5f;

    [Header("딸깍 의심")]
    public float clickNear = 15f;     //옆방일때
    public float clickClose = 3f;
    public int closeRange = 3;

    [Header("소리")]
    public AudioSource hallSfx;       //내 방 문 쪽 (복도 소리)
    public AudioLowPassFilter lowPass;//hallSfx에 같이 붙이면 멀수록 먹먹
    public AudioSource growlSource;   //문앞 그르릉 루프, 볼륨 작게
    public AudioSource roomSfx;       //벽 쿵, 내 방 문 (2D)
    public AudioClip[] steps;
    public AudioClip creak;
    public AudioClip slam;
    public AudioClip wallThump;
    public AudioClip myDoorOpen;
    public float hearRange = 20f;

    [Header("못찾을때 기습 질문")]
    public List<SurveyQuestion> surpriseQuestions = new List<SurveyQuestion>();
    public int surpriseAfterMiss = 3;

    public UnityEvent onKill;
    public UnityEvent onAtMyDoor;
    public UnityEvent onLeaveMyDoor;

    [Header("디버그")]
    public bool debugView;

    public float Pos { get; private set; }
    public bool Running { get; private set; }
    public bool AtMyDoor { get; private set; }
    public float[] Uisim => uisim;

    readonly float[] uisim = new float[101];
    readonly float[] cooldownUntil = new float[101];
    readonly List<(int room, float amt)> lastDelta = new List<(int, float)>();

    float startTime;
    float doorTimer;
    float spikeUntil;
    int doorNoise;
    int misses;
    int target;
    bool alarm;
    bool dead;

    int My => runner.MyRoom != null ? runner.MyRoom.number : 0;

    void Awake()
    {
        runner.UisimRaised += OnUisim;
        runner.On("uisim_undo", _ => Undo());
        runner.On("uisim_deep", _ => Redo());
        runner.On("uisim_near", _ => Near());
        runner.On("force_turn", _ => ForceTurn());
        MonitorScreen.OnScreenClick += OnClick;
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

        //내 방이랑 멀리서 시작
        int n = My;
        for (int i = 0; i < 50 && Mathf.Abs(n - My) < 25; i++) n = Random.Range(1, runner.Rooms.Count + 1);
        Pos = n;

        StartCoroutine(Loop());
    }

    public void Stop()
    {
        Running = false;
        StopAllCoroutines();
        if (growlSource != null) growlSource.Stop();
        AtMyDoor = false;
    }

    //거짓말 들킴 → 바로 옴 (못막음)
    public void Alarm()
    {
        alarm = true;
    }

    IEnumerator Loop()
    {
        while (Running && !dead)
        {
            target = alarm ? My : PickTarget();
            yield return Walk(target);
            if (!Running) yield break;

            if (target == My)
            {
                if (alarm) { Kill(); yield break; }
                yield return MyDoor();
            }
            else
            {
                yield return OpenRoom(target);
            }
        }
    }

    // ───────── 고르기 / 이동 ─────────
    int PickTarget()
    {
        int count = runner.Rooms.Count;
        float best = float.MinValue;
        var cands = new List<int>();

        for (int n = 1; n <= count; n++)
        {
            if (uisim[n] <= 0f || Time.time < cooldownUntil[n]) continue;
            float s = uisim[n] - Mathf.Abs(n - Pos) * 0.1f; //가까운거 살짝 선호
            if (s > best + 0.01f) { best = s; cands.Clear(); cands.Add(n); }
            else if (Mathf.Abs(s - best) <= 0.01f) cands.Add(n);
        }
        if (cands.Count > 0) return cands[Random.Range(0, cands.Count)];

        //아무 단서 없으면 근처 어슬렁~
        for (int i = 0; i < 30; i++)
        {
            int n = Mathf.Clamp(Mathf.RoundToInt(Pos) + Random.Range(-12, 13), 1, count);
            if (Time.time >= cooldownUntil[n] && n != Mathf.RoundToInt(Pos)) return n;
        }
        return Random.Range(1, count + 1);
    }

    IEnumerator Walk(int to)
    {
        float stepT = 0f;
        while (Running && Mathf.Abs(Pos - to) > 0.01f)
        {
            if (alarm && to != My) to = target = My;
            float spd = alarm ? alarmSpeed : walkSpeed;
            Pos = Mathf.MoveTowards(Pos, to, spd * Time.deltaTime);

            stepT -= Time.deltaTime;
            if (stepT <= 0f)
            {
                stepT = alarm ? stepInterval * 0.5f : stepInterval;
                if (steps != null && steps.Length > 0) PlayHall(steps[Random.Range(0, steps.Length)], 0.6f);
            }
            yield return null;
        }
        Pos = to;
    }

    // ───────── 다른 방 열기 ─────────
    IEnumerator OpenRoom(int n)
    {
        float k = Mathf.Clamp01((Time.time - startTime) / rampTime);
        float openTime = Mathf.Lerp(openTimeStart, openTimeEnd, k);

        PlayHall(creak, 0.8f); //끼이익...
        yield return new WaitForSeconds(openTime * 0.7f);

        PlayHall(slam, 1f);    //쾅
        if (Mathf.Abs(n - My) <= 1)
        {
            if (roomSfx != null && wallThump != null) roomSfx.PlayOneShot(wallThump); //벽 쿵
            spikeUntil = Time.time + 2f;
        }
        yield return new WaitForSeconds(openTime * 0.3f);

        bool hadClue = uisim[n] > 0f;
        uisim[n] = 0f;
        cooldownUntil[n] = Time.time + roomCooldown;

        if (hadClue && ++misses >= surpriseAfterMiss && surpriseQuestions.Count > 0)
        {
            runner.InsertQuestion(surpriseQuestions[Random.Range(0, surpriseQuestions.Count)]);
            misses = 0;
        }
    }

    // ───────── 내 방 문앞 ─────────
    IEnumerator MyDoor()
    {
        AtMyDoor = true;
        doorNoise = 0;
        doorTimer = listenTime;
        if (growlSource != null) growlSource.Play(); //그르릉...
        onAtMyDoor?.Invoke();

        while (doorTimer > 0f)
        {
            if (doorNoise >= clicksToKill) { Kill(); yield break; }
            doorTimer -= Time.deltaTime;
            yield return null;
        }

        if (growlSource != null) growlSource.Stop();
        AtMyDoor = false;
        uisim[My] *= leaveDecay;
        cooldownUntil[My] = Time.time + roomCooldown;
        onLeaveMyDoor?.Invoke();
    }

    void OnClick()
    {
        if (!Running || dead) return;

        if (AtMyDoor)
        {
            doorNoise++;
            doorTimer = Mathf.Max(doorTimer, listenExtra);
            return;
        }

        float d = Mathf.Abs(Pos - My);
        if (d <= 1.01f) uisim[My] += clickNear;
        else if (d <= closeRange) uisim[My] += clickClose;
    }

    void Kill()
    {
        if (dead) return;
        dead = true;
        Running = false;
        AtMyDoor = false;
        if (growlSource != null) growlSource.Stop();
        if (roomSfx != null && myDoorOpen != null) roomSfx.PlayOneShot(myDoorOpen); //BAKEMONDA!!
        if (rig != null) rig.Ipryeok_makgi = true;
        onKill?.Invoke();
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
        foreach (var (room, amt) in lastDelta) uisim[room] = Mathf.Max(0f, uisim[room] - amt);
        lastDelta.Clear();
    }

    void Redo()
    {
        foreach (var (room, amt) in lastDelta) uisim[room] += amt;
    }

    //소리 들었다 = 괴물 근처
    void Near()
    {
        int c = Mathf.RoundToInt(Pos);
        for (int n = c - 3; n <= c + 3; n++)
            if (n >= 1 && n <= runner.Rooms.Count) uisim[n] += 15f;
    }

    void ForceTurn()
    {
        if (rig != null && turnView != null) rig.Gangje_Dolgi(turnView, 0.25f);
    }

    // ───────── 소리 / 숨 ─────────
    void PlayHall(AudioClip c, float baseVol)
    {
        if (hallSfx == null || c == null || runner.MyRoom == null) return;
        float d = Mathf.Abs(Pos - My);
        float k = Mathf.Clamp01(1f - d / hearRange);
        if (k <= 0f) return;
        if (lowPass != null) lowPass.cutoffFrequency = Mathf.Lerp(700f, 22000f, k * k);
        hallSfx.PlayOneShot(c, baseVol * k * k);
    }

    void Update()
    {
        if (!Running || breathing == null || runner.MyRoom == null) return;
        float d = Mathf.Abs(Pos - My);
        float want = AtMyDoor || Time.time < spikeUntil ? 1f : Mathf.Clamp01(1f - d / 8f);
        breathing.gongpo = Mathf.MoveTowards(breathing.gongpo, want, Time.deltaTime * 0.5f);
    }

    void OnGUI()
    {
        if (!debugView || runner.MyRoom == null) return;
        var top = new List<int>();
        for (int n = 1; n <= runner.Rooms.Count; n++) if (uisim[n] > 0f) top.Add(n);
        top.Sort((a, b) => uisim[b].CompareTo(uisim[a]));
        string s = $"괴물 {Pos:0.0}  목표 {target}  내방 {My}  문앞 {AtMyDoor} 소음 {doorNoise}\n";
        for (int i = 0; i < top.Count && i < 6; i++) s += $"{top[i]}번 {uisim[top[i]]:0}  ";
        GUI.Label(new Rect(10, 10, 700, 50), s);
    }
}
