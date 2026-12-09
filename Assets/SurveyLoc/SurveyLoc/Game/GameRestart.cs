using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

//엔딩/죽음 뒤 씬 다시 불러서 메뉴 특정 질문부터~
public class GameRestart : MonoBehaviour
{
    public string menuSceneName = "";  //메뉴 씬 따로면 이름 (비우면 지금 씬 다시)

    [Header("엔딩 끝")]
    public string startQuestionId = "menu_after_end";     //크레딧을 보시겠습니까?
    public string[] flags = { "gate", "after_ending" };

    [Header("죽음")]
    public string deathStartId = "menu_title";
    public string[] deathFlags = { "gate" };
    public CanvasGroup black;
    public float deathDelay = 3f;

    public void Restart()
    {
        Load(startQuestionId, flags);
    }

    //괴물 onKill에 연결
    public void Death()
    {
        StartCoroutine(DeathCo());
    }

    IEnumerator DeathCo()
    {
        if (black != null) black.alpha = 1f; //바로 암전
        yield return new WaitForSeconds(deathDelay);
        Load(deathStartId, deathFlags);
    }

    void Load(string id, string[] fl)
    {
        SurveyRunner.PendingStartId = id;
        SurveyRunner.PendingFlags.Clear();
        foreach (var f in fl) SurveyRunner.PendingFlags.Add(f);
        if (!string.IsNullOrEmpty(menuSceneName)) SceneManager.LoadScene(menuSceneName);
        else SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
}
