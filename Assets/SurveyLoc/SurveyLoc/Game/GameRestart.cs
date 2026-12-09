using UnityEngine;
using UnityEngine.SceneManagement;

//엔딩 끝나면 씬 다시 불러서 메뉴 특정 질문부터~
public class GameRestart : MonoBehaviour
{
    public string startQuestionId = "ex_menu_005"; //크레딧을 보시겠습니까?
    public string[] flags = { "gate" };              //처음 질문 다시 안나오게

    public void Restart()
    {
        SurveyRunner.PendingStartId = startQuestionId;
        SurveyRunner.PendingFlags.Clear();
        foreach (var f in flags) SurveyRunner.PendingFlags.Add(f);
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
}
