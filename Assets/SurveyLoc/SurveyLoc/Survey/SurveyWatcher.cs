using UnityEngine;

//설문이 나를 보고 있는 것 같은 질문 끼우기~ (답은 상관없음)
public class SurveyWatcher : MonoBehaviour
{
    public SurveyRunner runner;
    public SurveyScreen screen;

    [Header("방금 뒤를 돌아보셨습니까?")]
    public SurveyQuestion lookedBackQuestion;
    public int lookedBackMax = 1;           //한 판에 몇번까지

    [Header("응답을 망설이고 계십니까?")]
    public SurveyQuestion hesitateQuestion;
    public float hesitateSeconds = 25f;     //이만큼 안 누르면
    public int hesitateMax = 1;

    int lookedBackCount;
    int hesitateCount;
    bool hesitateQueued;

    //VP_뒤 onArrive 에 연결
    public void LookedBack()
    {
        if (runner == null || runner.Flow == null || lookedBackQuestion == null) return;
        if (lookedBackCount >= lookedBackMax) return;
        lookedBackCount++;
        runner.InsertQuestion(lookedBackQuestion);
    }

    void Update()
    {
        if (runner == null || screen == null || hesitateQuestion == null || runner.Flow == null) return;
        if (hesitateCount >= hesitateMax) return;

        //질문 바뀌면 다시 셀수있게
        if (runner.Flow.Current == hesitateQuestion) { hesitateQueued = false; return; }
        if (hesitateQueued || !screen.Showing) return;

        if (screen.ShownFor > hesitateSeconds)
        {
            hesitateQueued = true;
            hesitateCount++;
            runner.InsertQuestion(hesitateQuestion);
        }
    }
}
