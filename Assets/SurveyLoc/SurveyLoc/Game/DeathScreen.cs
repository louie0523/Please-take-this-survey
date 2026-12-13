using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

//죽음 화면~ 모니터 설문처럼 토글 + 다음 (Main_Death 셋)
public class DeathScreen : MonoBehaviour
{
    public CanvasGroup black;       //HUD 검은화면
    public GameObject panel;        //DeathPannel (SurveyScreen 붙은거)
    public SurveyRunner runner;     //죽음용 Runner (set = Main_Death, startOnAwake 끔)
    public float delay = 2.5f;

    [Header("소리")]
    public AudioSource[] muteOnShow;        //죽음 화면 뜨면 끌 소리 (MISMATCH 알림음은 자동으로 꺼짐)
    public AudioSource deathSource;         //죽음 화면 동안 나올 소리 (2D 추천)
    public AudioClip deathClip;
    public bool deathLoop = true;
    public float deathFadeIn = 2f;
    [Range(0f, 1f)] public float deathVolume = 0.6f;

    [Header("타이틀로")]
    public string menuSceneName = "";
    public string titleId = "menu_title";

    void Awake()
    {
        if (panel != null) panel.SetActive(false);

        if (runner != null)
        {
            //괴물이 쓰는 runner랑 같으면 잘못 넣은거~
            var m = FindFirstObjectByType<Monster>();
            if (m != null && m.runner == runner)
                Debug.LogWarning("[DeathScreen] runner에 MainRunner 넣은듯? DeathPannel에 따로 붙인 SurveyRunner(set=Main_Death) 넣어야됨", this);
            else
                runner.roomStats.Clear(); //죽음 화면엔 방 필요없음
            runner.startOnAwake = false;
            runner.On("retry", _ => Retry());
            runner.On("title", _ => Title());
        }
    }

    //Monster onKill에 연결
    public void Show()
    {
        StartCoroutine(ShowCo());
    }

    IEnumerator ShowCo()
    {
        if (black != null) black.alpha = 1f;

        //왜 죽었는지 한줄~ (질문 글에 {cause})
        string c = Monster.LastCause;
        Loc.SetToken("cause", !string.IsNullOrEmpty(c) && Loc.Has(c) ? Loc.Get(c) + "\n\n" : "");
        yield return new WaitForSeconds(delay);

        //알림음 끄기~
        foreach (var e in FindObjectsByType<ErrorDisplay>(FindObjectsSortMode.None)) e.Mute();
        if (muteOnShow != null) foreach (var a in muteOnShow) if (a != null) a.Stop();
        if (deathSource != null && deathClip != null) StartCoroutine(DeathSound());

        if (panel != null) panel.SetActive(true);
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;
        if (runner != null)
        {
            //죽음 화면에선 캡차 같은거 없게 (죽은 뒤라 본게임 영향 없음)
            runner.captchaAt = 0;
            runner.errorMax = 0;
            runner.Begin();
        }
    }

    IEnumerator DeathSound()
    {
        deathSource.clip = deathClip;
        deathSource.loop = deathLoop;
        deathSource.volume = 0f;
        deathSource.Play();
        float t = 0f;
        while (t < deathFadeIn)
        {
            t += Time.deltaTime;
            deathSource.volume = Mathf.Lerp(0f, deathVolume, t / Mathf.Max(0.01f, deathFadeIn));
            yield return null;
        }
        deathSource.volume = deathVolume;
    }

    void Retry()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    void Title()
    {
        SurveyRunner.PendingStartId = titleId;
        SurveyRunner.PendingFlags.Clear();
        SurveyRunner.PendingFlags.Add("gate");
        if (!string.IsNullOrEmpty(menuSceneName)) SceneManager.LoadScene(menuSceneName);
        else SceneManager.LoadScene(0);
    }
}