using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

//Tools → 설문 예제 만들기~
public static class SurveyExampleMaker
{
    const string Root = "Assets/SurveyExample";
    static LocCsvFile csv;

    [MenuItem("Tools/설문 예제 만들기")]
    static void Make()
    {
        if (AssetDatabase.IsValidFolder(Root) &&
            !EditorUtility.DisplayDialog("설문 예제", Root + " 이미 있음. 예제 에셋이랑 문장 덮어쓸까?", "덮어쓰기", "취소"))
            return;

        Folder("Assets", "SurveyExample");
        Folder(Root, "Menu");
        Folder(Root, "Main");
        Folder(Root, "Extra"); //셋에 안 들어가고 끼워넣기로만 나오는 질문

        csv = LocCsvFile.Open();

        T("answer.yes", "예", "Yes");
        T("answer.no", "아니오", "No");
        T("answer.dontknow", "모르겠습니다", "I don't know");
        T("q.progress", "문항 {now} / {total}", "Question {now} / {total}");
        T("end.done", "설문이 완료되었습니다.", "The survey is complete.");
        T("captcha.title", "인간이 맞습니까?", "Are you human?");
        T("captcha.verify", "확인", "Verify");
        T("captcha.p_eyes", "눈이 있는 사진을 모두 선택해 주십시오.", "Select all images with eyes.");

        var menu = MakeMenu();
        var main = MakeMain();

        csv.Save();
        AssetDatabase.SaveAssets();
        Selection.activeObject = main;
        EditorGUIUtility.PingObject(main);
        Debug.Log("[설문] 예제 만듦: " + AssetDatabase.GetAssetPath(menu) + ", " + AssetDatabase.GetAssetPath(main));
    }

    // ───────── 메뉴 ─────────
    static SurveySet MakeMenu()
    {
        string M = Root + "/Menu", X = Root + "/Extra";

        var bgm = Q(X, "ex_menu_bgm", QType.Menu,
            "배경음 소리를 어느 정도로 조절하시겠습니까?", "How loud would you like the background music?");
        Range(bgm, 0, 100, new RaiseEvent { name = "volume_bgm" });

        var sfx = Q(X, "ex_menu_sfx", QType.Menu,
            "효과음 소리를 어느 정도로 조절하시겠습니까?", "How loud would you like the sound effects?");
        Range(sfx, 0, 100, new RaiseEvent { name = "volume_sfx" });

        var screen = Q(X, "ex_menu_screen", QType.Menu,
            "화면 모드를 선택해 주십시오.", "Please select a display mode.");
        A(screen, "전체 화면", "Fullscreen", 0, false, new RaiseEvent { name = "screen" });
        A(screen, "창 화면", "Windowed", 1, false, new RaiseEvent { name = "screen" });

        var lang = Q(X, "ex_menu_lang", QType.Menu,
            "사용할 언어를 선택해 주십시오.", "Please select a language.");
        Raw(lang, "한국어", 0, new SetLanguage { lang = Lang.KO });
        Raw(lang, "English", 1, new SetLanguage { lang = Lang.EN });

        var gate = Q(M, "ex_menu_000", QType.Menu,
            "이 게임을 플레이하시겠습니까?", "Would you like to play this game?");
        gate.showIf.Add(new FlagSet { flag = "gate", not = true });
        Yes(gate, 0, new SetFlag { flag = "gate" }, new RaiseEvent { name = "show_title" });
        No(gate, 1, new RaiseEvent { name = "quit" });

        var start = Q(M, "ex_menu_001", QType.Menu, "게임을 시작하시겠습니까?", "Would you like to start the game?");
        Yes(start, 0, new RaiseEvent { name = "play" });
        No(start, 1);

        var sound = Q(M, "ex_menu_002", QType.Menu, "사운드 설정을 조작하시겠습니까?", "Would you like to adjust the sound settings?");
        Yes(sound, 0, new InsertQuestion { question = bgm }, new InsertQuestion { question = sfx });
        No(sound, 1);

        var disp = Q(M, "ex_menu_003", QType.Menu, "화면 설정을 변경하시겠습니까?", "Would you like to change the display settings?");
        Yes(disp, 0, new InsertQuestion { question = screen });
        No(disp, 1);

        var lg = Q(M, "ex_menu_004", QType.Menu, "언어를 변경하시겠습니까?", "Would you like to change the language?");
        Yes(lg, 0, new InsertQuestion { question = lang });
        No(lg, 1);

        var credit = Q(M, "ex_menu_005", QType.Menu, "크레딧을 보시겠습니까?", "Would you like to view the credits?");
        Yes(credit, 0, new RaiseEvent { name = "credits" });
        No(credit, 1);

        var quit = Q(M, "ex_menu_006", QType.Menu, "게임을 종료하시겠습니까?", "Would you like to quit the game?");
        Yes(quit, 0, new RaiseEvent { name = "quit" });
        No(quit, 1);

        return Set(Root + "/Menu_Ex.asset", gate, start, sound, disp, lg, credit, quit);
    }

    // ───────── 본 설문 ─────────
    static SurveySet MakeMain()
    {
        string M = Root + "/Main", X = Root + "/Extra";

        //끼워넣기 전용
        var lie = Q(X, "ex_q_lie", QType.LieCheck,
            "혹시 방금 질문을 거짓으로 작성하지 않으셨습니까?", "Did you perhaps answer the previous question falsely?");
        {
            var yes = Yes(lie, 0);
            var notLie = new IfThen();
            notLie.conditions.Add(new PrevWasLie { not = true });
            notLie.then.Add(new AddCounter { counter = SurveyContext.GEOJIT, amount = 1 });
            yes.effects.Add(notLie);
            yes.effects.Add(new RaiseEvent { name = "uisim_undo" });

            var no = No(lie, 1);
            var wasLie = new IfThen();
            wasLie.conditions.Add(new PrevWasLie());
            wasLie.then.Add(new AddCounter { counter = SurveyContext.GEOJIT, amount = 1 });
            wasLie.otherwise.Add(new RaiseEvent { name = "uisim_deep" });
            no.effects.Add(wasLie);

            DontKnow(lie, 2, true);
        }

        var sori = Q(X, "ex_q_sori", QType.Event, "방금 소리를 들으셨습니까?", "Did you just hear something?", "sori");
        Yes(sori, 0, new RaiseEvent { name = "uisim_near" });
        No(sori, 1);

        var q1 = Q(M, "ex_q_001", QType.Normal, "귀하의 성별은 무엇입니까?", "What is your gender?");
        A(q1, "남성", "Male", 0);
        A(q1, "여성", "Female", 1);
        A(q1, "응답하지 않음", "Prefer not to say", 2);

        var q2 = Q(M, "ex_q_002", QType.Normal, "자가 혹은 부모님 소유의 집이 있습니까?", "Do you or your parents own a home?");
        Yes(q2, 0);
        No(q2, 1);

        //조명: 예/아니오로 하나씩, 풀에서 뽑힘
        var lightPool = new List<SurveyQuestion>
        {
            AskIs(X, "ex_q_light_0", "light", 0, "현재 계신 방의 조명은 빨간색입니까?", "Is the light in your room red?", lie),
            AskIs(X, "ex_q_light_1", "light", 1, "현재 계신 방의 조명은 파란색입니까?", "Is the light in your room blue?", lie),
            AskIs(X, "ex_q_light_2", "light", 2, "현재 계신 방의 조명은 흰색입니까?", "Is the light in your room white?", lie),
            AskIs(X, "ex_q_light_3", "light", 3, "현재 계신 방의 조명은 초록색입니까?", "Is the light in your room green?", lie),
        };
        var q3 = Pool(M, "ex_q_003", lightPool);

        var q4 = Q(M, "ex_q_004", QType.Normal, "하루 평균 수면 시간은 어느 정도입니까?", "On average, how many hours do you sleep per day?");
        A(q4, "4시간 이하", "4 hours or less", 0);
        A(q4, "5~7시간", "5-7 hours", 1);
        A(q4, "8시간 이상", "8 hours or more", 2);

        var q5 = Q(M, "ex_q_005", QType.Tracking, "방 안에 창문은 몇 개 있습니까?", "How many windows are in your room?", "window");
        A(q5, "없음", "None", 0);
        A(q5, "1개", "One", 1);
        A(q5, "2개", "Two", 2);
        A(q5, "3개", "Three", 3);
        Tracking(q5, lie);

        var q6 = Q(M, "ex_q_006", QType.Creepy, "불이 꺼진 방에서 침대 아래의 손을 본 적이 있습니까?", "Have you ever seen a hand under the bed in a dark room?");
        A(q6, "빨간색 손톱", "Red fingernails", 0);
        A(q6, "검지가 없었다", "It had no index finger", 1);
        A(q6, "눈이 보였다", "I saw eyes", 2, true);

        var wallPool = new List<SurveyQuestion>
        {
            AskIs(X, "ex_q_wall_0", "wall", 0, "방의 벽은 타일입니까?", "Are the walls of your room tiled?", lie),
            AskIs(X, "ex_q_wall_1", "wall", 1, "방의 벽에 벽지가 발려 있습니까?", "Do the walls of your room have wallpaper?", lie),
            AskIs(X, "ex_q_wall_2", "wall", 2, "방의 벽은 콘크리트입니까?", "Are the walls of your room concrete?", lie),
            AskIs(X, "ex_q_wall_3", "wall", 3, "방의 벽은 나무입니까?", "Are the walls of your room wooden?", lie),
        };
        var q7 = Pool(M, "ex_q_007", wallPool);

        //답하고 나면 밖에서 소리~
        var q8 = Q(M, "ex_q_008", QType.Normal, "최근 이사를 고려한 적이 있습니까?", "Have you recently considered moving?");
        Yes(q8, 0);
        No(q8, 1);
        q8.afterAny.Add(new PlaySound { clip = null, volume = 1f });
        q8.afterAny.Add(new SetTruth { truthKey = "sori", value = 0 });
        q8.afterAny.Add(new RaiseEvent { name = "force_turn" });
        q8.afterAny.Add(new InsertQuestion { question = sori });

        var q9 = Q(M, "ex_q_009", QType.Tracking, "현재 계신 방의 번호는 홀수입니까?", "Is your room number odd?", "room_odd");
        Yes(q9, 0);
        No(q9, 1);
        Tracking(q9, lie);

        var q10 = Q(M, "ex_q_010", QType.Creepy, "지금 이 설문을 혼자 하고 계십니까?", "Are you taking this survey alone right now?");
        Yes(q10, 0);
        No(q10, 1, true);
        A(q10, "누군가 보고 있습니다", "Someone is watching", 2, true);

        var q11 = Q(M, "ex_q_011", QType.Tracking, "방 번호의 끝자리를 선택해 주십시오.", "Please select the last digit of your room number.", "room_ones");
        Range(q11, 0, 9);
        Tracking(q11, lie);

        //같은 풀 자리 또 넣으면 아직 안물어본 값으로 또 나옴
        var q3b = Pool(M, "ex_q_013", lightPool);
        var q7b = Pool(M, "ex_q_014", wallPool);

        var q12 = Q(M, "ex_q_012", QType.Normal, "본 설문에 성실히 응답하셨습니까?", "Did you answer this survey honestly?");
        Yes(q12, 0);
        No(q12, 1);

        return Set(Root + "/Main_Ex.asset", q1, q2, q3, q4, q5, q6, q7, q3b, q8, q9, q10, q7b, q11, q12);
    }

    //위치질문 공통: 의심 + 거짓확인 50% (최대 2번)
    static void Tracking(SurveyQuestion q, SurveyQuestion lie)
    {
        q.afterAny.Add(new UisimByAnswer { amount = 10f });

        var ch = new Chance { p = 0.5f };
        ch.then.Add(new InsertQuestion { question = lie });
        ch.then.Add(new AddCounter { counter = "liecheck", amount = 1 });

        var it = new IfThen();
        it.conditions.Add(new CounterAtLeast { counter = "liecheck", value = 2, not = true });
        it.then.Add(ch);
        q.afterAny.Add(it);
    }

    static SurveyQuestion AskIs(string folder, string id, string key, int value, string ko, string en, SurveyQuestion lie)
    {
        var q = Q(folder, id, QType.Tracking, ko, en, key);
        q.askIs = true;
        q.askValue = value;
        Yes(q, 0);
        No(q, 1);
        Tracking(q, lie);
        return q;
    }

    static SurveyQuestion Pool(string folder, string id, List<SurveyQuestion> list)
    {
        string path = folder + "/" + id + ".asset";
        var q = AssetDatabase.LoadAssetAtPath<SurveyQuestion>(path);
        if (q == null)
        {
            q = ScriptableObject.CreateInstance<SurveyQuestion>();
            AssetDatabase.CreateAsset(q, path);
        }
        q.id = id;
        q.type = QType.Tracking;
        q.truthKey = "";
        q.textKeys = new string[0];
        q.answers = new List<SurveyAnswer>();
        q.showIf = new List<SurveyCondition>();
        q.afterAny = new List<SurveyEffect>();
        q.useRange = false;
        q.askIs = false;
        q.pool = new List<SurveyQuestion>(list);
        EditorUtility.SetDirty(q);
        return q;
    }

    // ───────── 도우미 ─────────
    static void Folder(string parent, string name)
    {
        if (!AssetDatabase.IsValidFolder(parent + "/" + name)) AssetDatabase.CreateFolder(parent, name);
    }

    static void T(string key, string ko, string en)
    {
        csv.Set(key, "ko", ko);
        csv.Set(key, "en", en);
    }

    static SurveyQuestion Q(string folder, string id, QType type, string ko, string en, string truthKey = "")
    {
        string path = folder + "/" + id + ".asset";
        var q = AssetDatabase.LoadAssetAtPath<SurveyQuestion>(path);
        if (q == null)
        {
            q = ScriptableObject.CreateInstance<SurveyQuestion>();
            AssetDatabase.CreateAsset(q, path);
        }

        q.id = id;
        q.type = type;
        q.truthKey = truthKey;
        q.chance = 1f;
        q.textKeys = new[] { id + ".text" };
        q.answers = new List<SurveyAnswer>();
        q.showIf = new List<SurveyCondition>();
        q.afterAny = new List<SurveyEffect>();
        q.useRange = false;
        q.rangeEffects = new List<SurveyEffect>();
        q.askIs = false;
        q.askValue = 0;
        q.pool = new List<SurveyQuestion>();

        T(id + ".text", ko, en);
        EditorUtility.SetDirty(q);
        return q;
    }

    static SurveyAnswer Add(SurveyQuestion q, SurveyAnswer a, SurveyEffect[] fx)
    {
        if (fx != null) a.effects.AddRange(fx);
        q.answers.Add(a);
        return a;
    }

    static SurveyAnswer A(SurveyQuestion q, string ko, string en, int value, bool isang = false, params SurveyEffect[] fx)
    {
        string key = q.id + ".a" + q.answers.Count;
        T(key, ko, en);
        return Add(q, new SurveyAnswer { textKey = key, value = value, isang = isang }, fx);
    }

    static SurveyAnswer Raw(SurveyQuestion q, string text, int value, params SurveyEffect[] fx)
    {
        return Add(q, new SurveyAnswer { rawText = text, value = value }, fx);
    }

    static SurveyAnswer Yes(SurveyQuestion q, int value, params SurveyEffect[] fx)
        => Add(q, new SurveyAnswer { textKey = "answer.yes", value = value }, fx);

    static SurveyAnswer No(SurveyQuestion q, int value, params SurveyEffect[] fx)
        => Add(q, new SurveyAnswer { textKey = "answer.no", value = value }, fx);

    static SurveyAnswer No(SurveyQuestion q, int value, bool isang)
        => Add(q, new SurveyAnswer { textKey = "answer.no", value = value, isang = isang }, null);

    static SurveyAnswer DontKnow(SurveyQuestion q, int value, bool isang)
        => Add(q, new SurveyAnswer { textKey = "answer.dontknow", value = value, isang = isang }, null);

    static void Range(SurveyQuestion q, int from, int to, params SurveyEffect[] fx)
    {
        q.useRange = true;
        q.rangeFrom = from;
        q.rangeTo = to;
        q.rangeStep = 1;
        q.rangeEffects = new List<SurveyEffect>(fx);
    }

    static SurveySet Set(string path, params SurveyQuestion[] qs)
    {
        var s = AssetDatabase.LoadAssetAtPath<SurveySet>(path);
        if (s == null)
        {
            s = ScriptableObject.CreateInstance<SurveySet>();
            AssetDatabase.CreateAsset(s, path);
        }
        s.questions = new List<SurveyQuestion>(qs);
        EditorUtility.SetDirty(s);
        return s;
    }
}
