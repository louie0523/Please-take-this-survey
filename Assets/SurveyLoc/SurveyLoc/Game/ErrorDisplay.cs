using System.Text;
using TMPro;
using UnityEngine;

//TV 하단 "MISMATCH: 0 / 3" → 다 차면 글자 깨지면서 에러음 루프 (괴물이 듣고 옴)
public class ErrorDisplay : MonoBehaviour
{
    public SurveyRunner runner;
    public TMP_Text text;
    public string label = "MISMATCH";
    public string format = "{0}: {1} / {2}";
    public Color normalColor = Color.white;
    public Color brokenColor = new Color(1f, 0.15f, 0.15f);

    [Header("하나 오를때 딩")]
    public AudioSource dingSource;      //TV 쪽, 2D로 해도 됨
    public AudioClip dingClip;
    public static event System.Action OnDing; //괴물이 들음~

    [Header("다 찼을때")]
    public SurveyScreen screen;         //모니터 설문 막기
    public MonitorScreen monitor;       //모니터 지직
    public string blockedKey = "alarm.rnd";
    public AudioSource loopSource;      //TV에 붙은 에러음 소스 (딩이랑 따로)
    public AudioClip loopClip;          //계속 울릴 에러음 (비우면 소스에 넣은 클립)
    public AudioClip hitClip;           //깨지는 순간 한번 (없어도 됨)
    public float corruptPerSec = 14f;

    const string Junk = "!@#$%^&*?<>/\\|=+~_ERROR0123456789";
    bool broken;
    float t;
    int last = -1;

    void Update()
    {
        if (runner == null || text == null) return;
        int e = Mathf.Min(runner.Errors, runner.errorMax);
        int max = runner.errorMax;

        if (!broken && max > 0 && e >= max) Break();

        if (!broken)
        {
            if (e != last)
            {
                if (last >= 0 && e > last)
                {
                    if (dingSource != null && dingClip != null) dingSource.PlayOneShot(dingClip);
                    OnDing?.Invoke();
                }
                last = e;
                text.color = normalColor;
                text.text = string.Format(format, label, e, max);
            }
            return;
        }

        t -= Time.deltaTime;
        if (t > 0f) return;
        t = 1f / corruptPerSec;
        text.color = Random.value < 0.85f ? brokenColor : normalColor;
        text.text = Corrupt(string.Format(format, label, max, max));
    }

    //죽음 화면 나오면 끄기~
    public void Mute()
    {
        if (loopSource != null) loopSource.Stop();
        if (dingSource != null) dingSource.Stop();
        enabled = false; //글자 깨지는것도 멈춤
    }

    void Break()
    {
        broken = true;
        if (screen != null) screen.ShowMessage(runner != null && !string.IsNullOrEmpty(runner.AlarmMessageKey) ? runner.AlarmMessageKey : blockedKey); //설문 막아버림
        if (monitor != null) monitor.ForceGlitch(true);
        if (loopSource != null)
        {
            if (hitClip != null) loopSource.PlayOneShot(hitClip);
            if (loopClip != null) loopSource.clip = loopClip;
            loopSource.loop = true;
            if (loopSource.clip != null) loopSource.Play();
            else Debug.LogWarning("[ErrorDisplay] 에러음 클립 없음 (loopClip 넣기)");
        }
    }

    //원래 글자 일부 남기고 나머지 깨짐
    static string Corrupt(string src)
    {
        var sb = new StringBuilder(src.Length + 4);
        foreach (char c in src)
        {
            if (c == ' ' && Random.value < 0.7f) { sb.Append(' '); continue; }
            sb.Append(Random.value < 0.35f ? c : Junk[Random.Range(0, Junk.Length)]);
        }
        if (Random.value < 0.3f) sb.Append(Junk[Random.Range(0, Junk.Length)]);
        return sb.ToString();
    }
}