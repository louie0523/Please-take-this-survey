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

    [Header("타이틀로")]
    public string menuSceneName = "";
    public string titleId = "menu_title";

    void Awake()
    {
        if (panel != null) panel.SetActive(false);

        if (runner != null)
        {
            if (runner.roomStats.Count > 0)
                Debug.LogWarning("[DeathScreen] runner에 MainRunner 넣은듯? DeathPannel에 따로 붙인 SurveyRunner(set=Main_Death) 넣어야됨", this);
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
        if (panel != null) panel.SetActive(true);
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;
        if (runner != null)
        {
            //죽음 화면에선 캡차 같은거 없게 (죽은 뒤라 본게임 영향 없음)
            runner.fastNeed = 0;
            runner.captchaAt = 0;
            runner.errorMax = 0;
            runner.Begin();
        }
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