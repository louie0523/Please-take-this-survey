using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

//테스트용 치트~ (키는 인스펙터에서 바꿀수있음)
//F10은 윈도우가 메뉴키로 먹어버려서 안씀!!
public class SurveyCheat : MonoBehaviour
{
    public SurveyRunner runner;
    public Monster monster;
    public bool cheatOn = true;
    public bool allowInBuild = false;       //빌드(웹)에서도 되게 (제출할땐 끄기)

#if ENABLE_INPUT_SYSTEM
    public Key toggleKey = Key.F8;          //치트 켜기/끄기
    public Key skipKey = Key.F9;            //이번 문항 넘기기
    public Key lastKey = Key.F7;            //마지막 문항으로
    public Key stageKey = Key.F6;           //괴물 다음 단계
#else
    public KeyCode toggleKey = KeyCode.F8;
    public KeyCode skipKey = KeyCode.F9;
    public KeyCode lastKey = KeyCode.F7;
    public KeyCode stageKey = KeyCode.F6;
#endif

    void Update()
    {
        if (!Debug.isDebugBuild && !Application.isEditor && !allowInBuild) return;

        if (Pressed(toggleKey))
        {
            cheatOn = !cheatOn;
            Debug.Log("[치트] " + (cheatOn ? "켬" : "끔"));
        }
        if (!cheatOn) return;

        if (Pressed(stageKey) && monster != null) monster.CheatNextStage();

        if (runner == null || runner.Flow == null || runner.Flow.Ended) return;

        if (Pressed(skipKey))
        {
            Debug.Log("[치트] 문항 넘김: " + (runner.Flow.Current != null ? runner.Flow.Current.id : "-"));
            runner.Flow.ctx.AnsweredCount++; //푼 문항수도 +1
            runner.Flow.Next();
        }
        if (Pressed(lastKey))
        {
            runner.Flow.ctx.AnsweredCount = Mathf.Max(runner.Flow.ctx.AnsweredCount, runner.Flow.MainCount - 1);
            runner.Flow.SkipToLast();
            var q = runner.Flow.Next();
            Debug.Log("[치트] 마지막 문항으로~ " + (q != null ? q.id : "(끝)"));
        }
    }

#if ENABLE_INPUT_SYSTEM
    static bool Pressed(Key k) => Keyboard.current != null && k != Key.None && Keyboard.current[k].wasPressedThisFrame;
#else
    static bool Pressed(KeyCode k) => Input.GetKeyDown(k);
#endif
}