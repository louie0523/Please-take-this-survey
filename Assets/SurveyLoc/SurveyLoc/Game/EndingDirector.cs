using System.Collections;
using UnityEngine;
using UnityEngine.Events;

//약 먹고 → 침대에서 깨고 → 두리번 → 다시 잠 → 마지막에 손~
public class EndingDirector : MonoBehaviour
{
    public ViewCameraController rig;
    public BreathingCam breathing;

    [Header("먹기")]
    public ViewPoint pillView;     //약 바로 앞
    public ViewPoint swallowView;  //고개 젖힌 시점
    public GameObject pill;
    public AudioClip gulpClip;

    [Header("눈꺼풀 = CRT 비네트")]
    public VolumeFloat vignette;
    public float openValue = 1f;    //눈 뜬 상태 값
    public float closedValue = 0f;  //눈 감은 상태 값
    public CanvasGroup black;       //완전 암전용 (비워도 됨)

    [Header("침대 (다른 방)")]
    public ViewPoint bedView;
    public ViewPoint[] lookViews;
    public float lookHold = 1.2f;           //안 씀 (아래 랜덤으로)
    [Header("두리번 (긴박하게)")]
    public float lookTimeMin = 0.3f;        //휙 돌리는 시간
    public float lookTimeMax = 0.55f;
    public float lookHoldMin = 0.35f;       //멈칫
    public float lookHoldMax = 1.1f;
    [Range(0f, 1f)] public float lookPanic = 0.8f; //두리번 동안 숨 거칠게
    public float calmTime = 5f;             //침대로 돌아와서 가라앉는 시간
    [Range(0f, 1f)] public float calmGongpo = 0.15f; //다 가라앉은 뒤 남는 공포
    public AnimationCurve lookCurve = new AnimationCurve(
        new Keyframe(0f, 0f, 0f, 4.5f),     //확 돌아감
        new Keyframe(0.55f, 1.07f),         //살짝 지나침
        new Keyframe(0.8f, 0.98f),
        new Keyframe(1f, 1f));

    [Header("마지막")]
    public EndingVariants variants;
    public GameObject[] revealObjects;     //손 같은거, 시작할때 꺼둠
    [Range(0f, 1f)] public float revealLid = 0.55f; //이만큼 감겼을때 보여줌
    public float revealTime = 1.8f;
    public AudioClip wakeClip;
    public AudioClip revealClip;

    public AudioSource sfx;
    public UnityEvent onFinish;

    bool playing;

    void Start()
    {
        SetLid(0f);
        if (revealObjects != null) foreach (var g in revealObjects) if (g != null) g.SetActive(false);
    }

    public void Play()
    {
        if (playing) return;
        if (rig == null) { Debug.LogError("[엔딩] Rig 비었음", this); return; }
        Debug.Log("[엔딩] 시작~", this);
        playing = true;
        StartCoroutine(Run());
    }

    IEnumerator Run()
    {
        rig.Ipryeok_makgi = true;

        //1. 약 먹기
        if (pillView != null)
        {
            rig.Gangje_Dolgi(pillView, 0.8f);
            yield return new WaitForSeconds(0.9f);
        }
        if (pill != null) pill.SetActive(false);
        PlaySfx(gulpClip);
        if (swallowView != null)
        {
            rig.Gangje_Dolgi(swallowView, 0.5f);
            yield return new WaitForSeconds(0.7f);
        }

        //2. 흐려지면서 감김
        if (breathing != null) breathing.gongpo = 0.6f;
        yield return Lid(0f, 1f, 1.6f);
        yield return new WaitForSeconds(2f);

        //3. 다른 방 침대에서 깸
        rig.Snap(bedView);
        if (breathing != null) breathing.gongpo = 0f;
        PlaySfx(wakeClip);
        yield return Lid(1f, 0.5f, 0.9f);
        yield return Lid(0.5f, 0.9f, 0.25f); //깜빡
        yield return Lid(0.9f, 0f, 1.3f);

        //4. 두리번
        if (lookViews != null)
        {
            if (breathing != null) { breathing.gongpo = 0.7f; breathing.panic = lookPanic; }
            foreach (var v in lookViews)
            {
                if (v == null) continue;
                float t = Random.Range(lookTimeMin, lookTimeMax);
                rig.Gangje_Dolgi(v, t, lookCurve); //휙
                yield return new WaitForSeconds(t + Random.Range(lookHoldMin, lookHoldMax)); //멈칫
            }
        }
        rig.Gangje_Dolgi(bedView, 0.9f, lookCurve);
        yield return new WaitForSeconds(1.2f);
        if (breathing != null) StartCoroutine(Calm()); //...서서히 진정

        //5. 다시 잠 → 마지막에 보여주기
        yield return Lid(0f, revealLid, 2.5f);
        if (variants != null) variants.Apply();
        if (revealObjects != null) foreach (var g in revealObjects) if (g != null) g.SetActive(true);
        PlaySfx(revealClip);
        yield return new WaitForSeconds(revealTime);
        yield return Lid(revealLid, 1f, 0.25f);

        yield return new WaitForSeconds(1.5f);
        onFinish?.Invoke();
    }

    //숨 천천히 가라앉음~ (처음엔 거의 그대로, 뒤로 갈수록 풀림)
    IEnumerator Calm()
    {
        float p0 = breathing.panic, g0 = breathing.gongpo;
        float t = 0f;
        while (t < calmTime)
        {
            t += Time.deltaTime;
            float k = Mathf.SmoothStep(0f, 1f, t / calmTime);
            breathing.panic = Mathf.Lerp(p0, 0f, k);
            breathing.gongpo = Mathf.Lerp(g0, calmGongpo, k);
            yield return null;
        }
        breathing.panic = 0f;
        breathing.gongpo = calmGongpo;
    }

    IEnumerator Lid(float from, float to, float time)
    {
        float g = 0f;
        while (g < time)
        {
            g += Time.deltaTime;
            SetLid(Mathf.Lerp(from, to, Mathf.SmoothStep(0f, 1f, g / time)));
            yield return null;
        }
        SetLid(to);
    }

    void SetLid(float closed)
    {
        if (vignette != null) vignette.Set(Mathf.Lerp(openValue, closedValue, closed));
        //비네트로 다 안가려지면 마지막 20%는 검은화면으로~
        if (black != null) black.alpha = Mathf.InverseLerp(0.8f, 1f, closed);
    }

    void PlaySfx(AudioClip c)
    {
        if (sfx != null && c != null) sfx.PlayOneShot(c);
    }
}