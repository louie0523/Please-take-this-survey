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
        var main = MakeMain();

        SurveyMake.End();
        Selection.activeObject = main;
        EditorGUIUtility.PingObject(main);
        Debug.Log("[설문] 예제 만듦: " + AssetDatabase.GetAssetPath(menu) + ", " + AssetDatabase.GetAssetPath(main));
    }

    // ───────── 본 설문 ─────────
    static SurveySet MakeMain()
    {
        string M = Root + "/Main", X = Root + "/Extra";

        // ── 끼워넣기 전용 ──
        //[테스트] 거짓확인 (PrevWasLie, IfThen)
        var lie = Q(X, "ex_q_lie", QType.LieCheck, "혹시 방금 질문을 거짓으로 작성하지 않으셨습니까?", "Did you perhaps answer the previous question falsely?");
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

            var dk = Ans(lie, "answer.dontknow", 2);
            dk.isang = true;
        }

        //[테스트] 사건 진실값 (SetTruth로 들어감, 아니오면 거짓말)
        var sori = Q(X, "ex_q_sori", QType.Event, "방금 소리를 들으셨습니까?", "Did you just hear something?", "sori");
        Yes(sori, 0, new RaiseEvent { name = "uisim_near" });
        No(sori, 1);

        // ── 예/아니오 하나씩 검증 풀 ──
        var lightPool = new List<SurveyQuestion>
        {
            AskIs(X, "ex_q_light_0", "light", 0, "현재 계신 방의 조명은 빨간색입니까?", "Is the light in your room red?", lie),
            AskIs(X, "ex_q_light_1", "light", 1, "현재 계신 방의 조명은 파란색입니까?", "Is the light in your room blue?", lie),
            AskIs(X, "ex_q_light_2", "light", 2, "현재 계신 방의 조명은 흰색입니까?", "Is the light in your room white?", lie),
            AskIs(X, "ex_q_light_3", "light", 3, "현재 계신 방의 조명은 초록색입니까?", "Is the light in your room green?", lie),
        };
        var wallPool = new List<SurveyQuestion>
        {
            AskIs(X, "ex_q_wall_0", "wall", 0, "방의 벽은 타일입니까?", "Are the walls of your room tiled?", lie),
            AskIs(X, "ex_q_wall_1", "wall", 1, "방의 벽에 벽지가 발려 있습니까?", "Do the walls of your room have wallpaper?", lie),
            AskIs(X, "ex_q_wall_2", "wall", 2, "방의 벽은 콘크리트입니까?", "Are the walls of your room concrete?", lie),
            AskIs(X, "ex_q_wall_3", "wall", 3, "방의 벽은 나무입니까?", "Are the walls of your room wooden?", lie),
        };
        var onesPool = new List<SurveyQuestion>();
        for (int d = 0; d <= 9; d++)
            onesPool.Add(AskIs(X, "ex_q_ones_" + d, "room_ones", d,
                $"현재 계신 방 번호의 끝자리는 {d}입니까?", $"Does your room number end in {d}?", lie));

        // ── 본 순서 ──
        var list = new List<SurveyQuestion>();

        //평범
        var q1 = Q(M, "ex_q_001", QType.Normal, "귀하의 성별은 무엇입니까?", "What is your gender?");
        A(q1, "남성", "Male", 0);
        A(q1, "여성", "Female", 1);
        A(q1, "응답하지 않음", "Prefer not to say", 2);
        list.Add(q1);

        //[테스트] rawText + SetToken → 나중 질문에 {name}
        var q2 = Q(M, "ex_q_002", QType.Normal, "다음 중 가장 마음에 드는 이름을 선택해 주십시오.", "Please choose the name you like the most.");
        Raw(q2, "민준", 0, new SetToken { token = "name", value = "민준" });
        Raw(q2, "서연", 1, new SetToken { token = "name", value = "서연" });
        Raw(q2, "Alex", 2, new SetToken { token = "name", value = "Alex" });
        list.Add(q2);

        //[테스트] 풀 (조명)
        list.Add(Pool(M, "ex_q_003", lightPool));

        //[테스트] 문장 변형 랜덤
        var q4 = Q(M, "ex_q_004", QType.Normal, "하루 평균 수면 시간은 어느 정도입니까?", "On average, how many hours do you sleep per day?");
        Variant(q4, "평소 하루에 몇 시간 주무십니까?", "How many hours do you usually sleep a day?");
        A(q4, "4시간 이하", "4 hours or less", 0);
        A(q4, "5~7시간", "5-7 hours", 1);
        A(q4, "8시간 이상", "8 hours or more", 2);
        list.Add(q4);

        list.Add(Pool(M, "ex_q_005", wallPool));

        //[테스트] 이상한 답 → 캡차 카운트
        var q6 = Q(M, "ex_q_006", QType.Creepy, "불이 꺼진 방에서 침대 아래의 손을 본 적이 있습니까?", "Have you ever seen a hand under the bed in a dark room?");
        A(q6, "빨간색 손톱", "Red fingernails", 0);
        A(q6, "검지가 없었다", "It had no index finger", 1);
        A(q6, "눈이 보였다", "I saw eyes", 2, true);
        list.Add(q6);

        //[테스트] AnsweredWith: 6번에서 눈 골랐을때만
        var q7 = Q(M, "ex_q_007", QType.Creepy, "그 눈은 지금도 보입니까?", "Can you still see those eyes?");
        q7.showIf.Add(new AnsweredWith { questionId = "ex_q_006", value = 2 });
        var q7y = Yes(q7, 0);
        q7y.isang = true;
        No(q7, 1);
        list.Add(q7);

        list.Add(Pool(M, "ex_q_008", onesPool));

        //[테스트] 소리 이벤트: 답하면 소리 + 강제 뒤돌기 + 소리질문 끼움
        var q9 = Q(M, "ex_q_009", QType.Normal, "최근 이사를 고려한 적이 있습니까?", "Have you recently considered moving?");
        Yes(q9, 0);
        No(q9, 1);
        q9.afterAny.Add(new PlaySound { clip = null, volume = 1f });
        q9.afterAny.Add(new SetTruth { truthKey = "sori", value = 0 });
        q9.afterAny.Add(new RaiseEvent { name = "force_turn" });
        q9.afterAny.Add(new InsertQuestion { question = sori });
        list.Add(q9);

        //[테스트] 예/아니오 단일 (풀 아님)
        var q10 = AskIs(M, "ex_q_010", "room_odd", 0, "현재 계신 방의 번호는 홀수입니까?", "Is your room number odd?", lie);
        list.Add(q10);

        //[테스트] chance 50%: 나올때도 있고 안나올때도 있음
        var q11 = Q(M, "ex_q_011", QType.Normal, "최근 악몽을 꾸신 적이 있습니까?", "Have you had any nightmares recently?");
        q11.chance = 0.5f;
        Yes(q11, 0);
        No(q11, 1);
        list.Add(q11);

        //[테스트] 토큰 {name}
        var q12 = Q(M, "ex_q_012", QType.Creepy, "{name}님, 지금 이 설문을 혼자 하고 계십니까?", "{name}, are you taking this survey alone right now?");
        Yes(q12, 0);
        var q12n = No(q12, 1);
        q12n.isang = true;
        A(q12, "누군가 보고 있습니다", "Someone is watching", 2, true);
        list.Add(q12);

        //[테스트] 같은 풀 또 → 아직 안물어본 값만
        list.Add(Pool(M, "ex_q_013", lightPool));

        //[테스트] CounterAtLeast: 거짓말 1번 이상 했을때만
        var q14 = Q(M, "ex_q_014", QType.Creepy, "혹시 지금 거짓말을 하고 계십니까?", "Are you lying right now?");
        q14.showIf.Add(new CounterAtLeast { counter = SurveyContext.GEOJIT, value = 1 });
        var q14y = Yes(q14, 0);
        q14y.isang = true;
        No(q14, 1);
        list.Add(q14);

        //[테스트] 풀 10개 (끝자리)
        list.Add(Pool(M, "ex_q_015", onesPool));

        //[테스트] onlyLangs: 언어마다 다른 답
        var q16 = Q(M, "ex_q_016", QType.Normal, "가장 좋아하는 음식은 무엇입니까?", "What is your favorite food?");
        A(q16, "김치찌개", "Kimchi stew", 0).onlyLangs = new[] { Lang.KO };
        A(q16, "떡볶이", "Tteokbokki", 1).onlyLangs = new[] { Lang.KO };
        A(q16, "피자", "Pizza", 2).onlyLangs = new[] { Lang.EN };
        A(q16, "햄버거", "Burger", 3).onlyLangs = new[] { Lang.EN };
        A(q16, "아무거나", "Anything", 4);
        list.Add(q16);

        //[테스트] ProgressAtLeast: 많이 진행한 뒤에만, 말투 무너짐
        var q17 = Q(M, "ex_q_017", QType.Creepy, "거기 있지?", "You're there, aren't you?");
        q17.showIf.Add(new ProgressAtLeast { count = 12 });
        var q17y = Yes(q17, 0);
        q17y.isang = true;
        No(q17, 1);
        list.Add(q17);

        list.Add(Pool(M, "ex_q_018", wallPool));

        //[테스트] TruthIs(조명 빨강일때만) + Chance 효과 + RaiseEvent
        var q19 = Q(M, "ex_q_019", QType.Creepy, "조명이 잠깐 꺼졌던 것을 눈치채셨습니까?", "Did you notice the light went out for a moment?");
        q19.showIf.Add(new TruthIs { truthKey = "light", value = 0 });
        var ch = new Chance { p = 0.5f };
        ch.then.Add(new RaiseEvent { name = "light_flicker" });
        Yes(q19, 0, ch);
        No(q19, 1);
        list.Add(q19);

        list.Add(Pool(M, "ex_q_020", lightPool));

        var q21 = Q(M, "ex_q_021", QType.Normal, "본 설문에 성실히 응답하셨습니까?", "Did you answer this survey honestly?");
        Yes(q21, 0);
        No(q21, 1);
        list.Add(q21);

        return Set(Root + "/Main_Ex.asset", list.ToArray());
    }

}
