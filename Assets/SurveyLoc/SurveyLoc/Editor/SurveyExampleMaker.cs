using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using static SurveyMake;

//Tools → 설문 예제 만들기~ 기능 테스트용 질문 다 들어있음
public static class SurveyExampleMaker
{
    const string Root = "Assets/SurveyExample";

    [MenuItem("Tools/설문 예제 만들기")]
    static void Make()
    {
        if (AssetDatabase.IsValidFolder(Root) &&
            !EditorUtility.DisplayDialog("설문 예제", Root + " 이미 있음. 예제 에셋이랑 문장 덮어쓸까?\n(폴더 지우고 새로 만드는게 깔끔함)", "덮어쓰기", "취소"))
            return;

        Folder("Assets", "SurveyExample");
        Folder(Root, "Main");
        Folder(Root, "Extra"); //셋에 안 들어가고 끼워넣기/풀로만 나오는 질문

        SurveyMake.Begin();

        T("answer.yes", "예", "Yes");
        T("answer.no", "아니오", "No");
        T("answer.dontknow", "모르겠습니다", "I don't know");
        T("q.progress", "문항 {now} / {total}", "Question {now} / {total}");
        T("end.thanks", "설문에 응해 주셔서 감사합니다.", "Thank you for completing the survey.");
        T("captcha.title", "인간이 맞습니까?", "Are you human?");
        T("captcha.verify", "확인", "Verify");
        T("captcha.p_eyes", "눈이 있는 사진을 모두 선택해 주십시오.", "Select all images with eyes.");

        var menu = MenuSetMaker.Build(Root, "ex_", "Menu_Ex");
        var main = MainSetMaker.Build(Root, "ex_", "Main_Ex");

        SurveyMake.End();
        Selection.activeObject = main;
        EditorGUIUtility.PingObject(main);
        Debug.Log("[설문] 예제 만듦: " + AssetDatabase.GetAssetPath(menu) + ", " + AssetDatabase.GetAssetPath(main));
    }
}
