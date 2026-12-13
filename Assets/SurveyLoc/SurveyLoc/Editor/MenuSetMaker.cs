using UnityEditor;
using UnityEngine;
using static SurveyMake;

//Tools → 메뉴 셋 만들기~ 언어 → 타이틀(5개 답) → 설정(3개 답)
public static class MenuSetMaker
{
    const string RealRoot = "Assets/Survey";

    [MenuItem("Tools/메뉴 셋 만들기")]
    static void MakeReal()
    {
        if (AssetDatabase.LoadAssetAtPath<SurveySet>(RealRoot + "/Menu.asset") != null &&
            !EditorUtility.DisplayDialog("메뉴 셋", RealRoot + "/Menu.asset 이미 있음. 덮어쓸까?\n(문장도 기본값으로 돌아감)", "덮어쓰기", "취소"))
            return;

        SurveyMake.Begin();
        var set = Build(RealRoot, "", "Menu");
        SurveyMake.End();

        Selection.activeObject = set;
        EditorGUIUtility.PingObject(set);
        Debug.Log("[설문] 메뉴 셋 만듦: " + AssetDatabase.GetAssetPath(set));
    }

    //SurveyMake.Begin() 한 상태에서 불러야됨
    public static SurveySet Build(string root, string pre, string setName)
    {
        if (!AssetDatabase.IsValidFolder(root))
        {
            int slash = root.LastIndexOf('/');
            Folder(root.Substring(0, slash), root.Substring(slash + 1));
        }
        Folder(root, "Menu");
        Folder(root, "Extra");
        string M = root + "/Menu", X = root + "/Extra";

        T("answer.yes", "예", "Yes");
        T("answer.no", "아니오", "No");
        T("answer.ok", "확인", "OK");
        T("menu.quit_web", "브라우저 탭을 닫아 주십시오.", "Please close the browser tab.");
        T("end.thanks", "설문에 응해 주셔서 감사합니다.", "Thank you for completing the survey.");

        //컷씬 자막 + 값 이름
        T("cut.wall", "벽... {wall}...", "The walls... {wall}...");
        T("cut.room", "방 번호... {room}번...", "Room number... {room}...");
        T("cut.light", "조명... {light}...", "The light... {light}...");
        T("cut.skip", "SPACE / 클릭: 다음    ESC: 건너뛰기", "SPACE / Click: Next    ESC: Skip");
        T("wall.0", "콘크리트", "concrete");
        T("wall.1", "타일", "tile");
        T("wall.2", "철판", "steel plate");
        T("wall.3", "나무", "wood");
        T("light.0", "빨간색", "red");
        T("light.1", "파란색", "blue");
        T("light.2", "흰색", "white");
        T("light.3", "초록색", "green");

        // ── 설정 하위 ──
        var bgm = Q(X, pre + "menu_bgm", QType.Menu, "배경음 소리를 어느 정도로 조절하시겠습니까?", "How loud would you like the background music?");
        Range(bgm, 0, 100, new RaiseEvent { name = "volume_bgm" });

        var sfx = Q(X, pre + "menu_sfx", QType.Menu, "효과음 소리를 어느 정도로 조절하시겠습니까?", "How loud would you like the sound effects?");
        Range(sfx, 0, 100, new RaiseEvent { name = "volume_sfx" });

        var screen = Q(X, pre + "menu_screen", QType.Menu, "화면 모드를 선택해 주십시오.", "Please select a display mode.");
        A(screen, "전체 화면", "Fullscreen", 0, false, new RaiseEvent { name = "screen" });
        A(screen, "창 화면", "Windowed", 1, false, new RaiseEvent { name = "screen" });

        var lang = Q(X, pre + "menu_lang", QType.Menu, "사용할 언어를 선택해 주십시오.", "Please select a language.");
        Raw(lang, "한국어", 0, new SetLanguage { lang = Lang.KO });
        Raw(lang, "English", 1, new SetLanguage { lang = Lang.EN });

        var settings = Q(X, pre + "menu_settings", QType.Menu, "변경할 설정을 선택해 주십시오.", "Please select a setting to change.");
        A(settings, "사운드", "Sound", 0, false, new InsertQuestion { question = bgm }, new InsertQuestion { question = sfx });
        A(settings, "화면", "Display", 1, false, new InsertQuestion { question = screen });
        A(settings, "언어", "Language", 2, false, new InsertQuestion { question = lang });

        //크레딧도 설문 한 문항 (답은 확인 하나)
        var credits = Q(X, pre + "menu_credits", QType.Menu,
            "제작: bellow\\nVoice/SFX by elevenlabs.io\\n에셋 : 링크 참조(itch.io)에 개시함.\\n\\n플레이해 주셔서 감사합니다.",
            "Made by: bellow\\nVoice/SFX by elevenlabs.io\\nAssets: see the link (posted on itch.io).\\n\\nThank you for playing.");
        Ans(credits, "answer.ok", 0);

        // ── 본 순서 ──
        //처음 한번만: 언어 (둘다 같은 문장)
        var first = Q(M, pre + "menu_lang_first", QType.Menu, "언어를 선택해 주십시오.\\nSelect Language", "언어를 선택해 주십시오.\\nSelect Language");
        first.showIf.Add(new FlagSet { flag = "gate", not = true });
        Raw(first, "한국어", 0, new SetLanguage { lang = Lang.KO }, new SetFlag { flag = "gate" });
        Raw(first, "English", 1, new SetLanguage { lang = Lang.EN }, new SetFlag { flag = "gate" });

        //엔딩 보고 돌아왔을때만
        var afterEnd = Q(M, pre + "menu_after_end", QType.Menu, "크레딧을 보시겠습니까?", "Would you like to view the credits?");
        afterEnd.showIf.Add(new FlagSet { flag = "after_ending" });
        Yes(afterEnd, 0, new InsertQuestion { question = credits }, new SetFlag { flag = "after_ending", on = false });
        No(afterEnd, 1, new SetFlag { flag = "after_ending", on = false });

        //타이틀: 질문 = 게임 이름, 답 5개
        var title = Q(M, pre + "menu_title", QType.Menu, "이 설문조사에 응해 주십시오", "Please take this survey");
        A(title, "게임 시작", "Start Game", 0, false, new RaiseEvent { name = "play" });
        A(title, "게임 규칙", "How to Play", 1, false, new RaiseEvent { name = "rules" });
        A(title, "설정", "Settings", 2, false, new InsertQuestion { question = settings });
        A(title, "크레딧", "Credits", 3, false, new InsertQuestion { question = credits });
        A(title, "게임 종료", "Quit", 4, false, new RaiseEvent { name = "quit" });

        return Set(root + "/" + setName + ".asset", first, afterEnd, title);
    }
}