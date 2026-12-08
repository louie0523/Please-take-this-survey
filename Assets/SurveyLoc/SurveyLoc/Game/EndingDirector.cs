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

    [Header("눈꺼풀 (Overlay 캔버스 검은 이미지 위아래)")]
    public RectTransform lidTop;    //앵커 위쪽 가로꽉, 피벗 y 1
    public RectTransform lidBottom; //앵커 아래쪽 가로꽉, 피벗 y 0

    [Header("침대 (다른 방)")]
    public ViewPoint bedView;
    public ViewPoint[] lookViews;
    public float lookHold = 1.2f;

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

    void Awake()
    {
        SetLid(0f);
        if (revealObjects != null) foreach (var g in revealObjects) if (g != null) g.SetActive(false);
    }

    public void Play()
    {
        if (playing) return;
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
            foreach (var v in lookViews)
            {
                if (v == null) continue;
                float t = v.moveTime > 0f ? v.moveTime : 1f;
                rig.Gangje_Dolgi(v, t);
                yield return new WaitForSeconds(t + lookHold);
            }
        }
        rig.Gangje_Dolgi(bedView, 1.2f);
        yield return new WaitForSeconds(1.4f);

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
        if (lidTop == null || lidBottom == null) return;
        var parent = lidTop.parent as RectTransform;
        float h = (parent != null ? parent.rect.height : Screen.height) * 0.5f * closed * 1.02f;
        lidTop.sizeDelta = new Vector2(lidTop.sizeDelta.x, h);
        lidBottom.sizeDelta = new Vector2(lidBottom.sizeDelta.x, h);
    }

    void PlaySfx(AudioClip c)
    {
        if (sfx != null && c != null) sfx.PlayOneShot(c);
    }
}
