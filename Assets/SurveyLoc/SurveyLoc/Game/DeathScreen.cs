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
            //죽음 화면에선 캡차 같은거 없게
            runner.startOnAwake = false;
            runner.fastChance = 0f;
            runner.captchaAt = 0;
            runner.alarmOver = 9999;
            runner.roomStats.Clear();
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
        yield return new WaitForSeconds(delay);
        if (panel != null) panel.SetActive(true);
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;
        if (runner != null) runner.Begin();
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