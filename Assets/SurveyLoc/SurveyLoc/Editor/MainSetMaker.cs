using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using static SurveyMake;

//Tools → 메인 셋 만들기~ 본 설문 예제 (기능 테스트 질문 전부 + 평범한 질문들)
public static class MainSetMaker
{
    const string RealRoot = "Assets/Survey";

    [MenuItem("Tools/메인 셋 만들기")]
    static void MakeReal()
    {
        if (AssetDatabase.LoadAssetAtPath<SurveySet>(RealRoot + "/Main.asset") != null &&
            !EditorUtility.DisplayDialog("메인 셋", RealRoot + "/Main.asset 이미 있음. 덮어쓸까?\n(문장도 기본값으로 돌아감)", "덮어쓰기", "취소"))
            return;

        SurveyMake.Begin();
        var set = Build(RealRoot, "", "Main");
        SurveyMake.End();

        Selection.activeObject = set;
        EditorGUIUtility.PingObject(set);
        Debug.Log("[설문] 메인 셋 만듦: " + AssetDatabase.GetAssetPath(set));
    }

    //SurveyMake.Begin() 한 상태에서 불러야됨
    public static SurveySet Build(string root, string pre, string setName)
    {
        if (!AssetDatabase.IsValidFolder(root))
        {
            int slash = root.LastIndexOf('/');
            Folder(root.Substring(0, slash), root.Substring(slash + 1));
        }
        Folder(root, "Main");
        Folder(root, "Extra");
        string M = root + "/Main", X = root + "/Extra";

        T("answer.yes", "예", "Yes");
        T("answer.no", "아니오", "No");
        T("answer.dontknow", "모르겠습니다", "I don't know");
        T("q.progress", "문항 {now} / {total}", "Question {now} / {total}");
        T("end.thanks", "설문에 응해 주셔서 감사합니다.", "Thank you for completing the survey.");
        T("captcha.title", "인간이 맞습니까?", "Are you human?");
        T("alarm.rnd", "귀하의 응답은 사내 R&D 부서에게 전달됩니다.\n감사합니다.", "Your responses will be forwarded to our R&D department.\nThank you.");
        T("captcha.verify", "확인", "Verify");
        T("captcha.p_eyes", "눈이 있는 사진을 모두 선택해 주십시오.", "Select all images with eyes.");
        //죽은 이유 (DeathScreen이 {cause}에 넣음)
        T("death.cause.door", "귀하는 조사원이 문 앞에 있을 때 응답하셨습니다.\n감사합니다.",
            "You responded while the surveyor was at your door.\nThank you.");
        T("death.cause.mismatch", "귀하의 응답이 3회 불일치했습니다.\n좀 더 좋은 품질의 설문조사를 이끌어 주시길 바랍니다.",
            "Your responses did not match 3 times.\nPlease help us conduct a survey of better quality.");
        T("death.cause.found", "귀하의 응답으로 귀하의 위치가 확인되었습니다.\n협조에 감사드립니다.",
            "Your location was confirmed by your responses.\nThank you for your cooperation.");
        T("death.cause.room", "조사원이 귀하의 호실에 먼저 도착하였습니다.\n감사합니다.",
            "The surveyor reached your room first.\nThank you.");

        //죽음 화면도 설문 한 문항 (Death 셋)
        var death = Q(X, pre + "q_death", QType.Menu,
            "{cause}귀하는 설문조사를 완료하지 못하셨습니다.\n다시 설문조사를 해 주시겠습니까?",
            "{cause}You were unable to complete the survey.\nWould you like to take the survey again?");
        Yes(death, 0, new RaiseEvent { name = "retry" });
        No(death, 1, new RaiseEvent { name = "title" });
        Set(root + "/" + setName + "_Death.asset", death);

        //나를 아는 것 같은 질문 (SurveyWatcher가 끼움, 답 상관없음)
        var lookedBack = Q(X, pre + "q_looked_back", QType.Creepy, "방금 뒤를 돌아보셨습니까?", "Did you just look behind you?");
        Yes(lookedBack, 0);
        No(lookedBack, 1);
        var hesitate = Q(X, pre + "q_hesitate", QType.Creepy, "응답을 망설이고 계십니까?", "Are you hesitating to answer?");
        Yes(hesitate, 0);
        No(hesitate, 1);

        // ── 끼워넣기 전용 ──
        //[테스트] 거짓확인 (PrevWasLie, IfThen)
        var lie = Q(X, pre + "q_lie", QType.LieCheck, "혹시 방금 질문을 거짓으로 작성하지 않으셨습니까?", "Did you perhaps answer the previous question falsely?");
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
        //뜨기 직전에 괴물 목소리 → 다 들리면 질문 (괴물이 말하는 중이면 끝날때까지 대기)
        var sori = Q(X, pre + "q_sori", QType.Event, "방금 소리를 들으셨습니까?", "Did you just hear something?", "sori");
        sori.beforeShow.Add(new RaiseEvent { name = "fake_voice" });
        sori.beforeShow.Add(new SetTruth { truthKey = "sori", value = 0 });
        Yes(sori, 0, new RaiseEvent { name = "uisim_near" });
        No(sori, 1);

        // ── 예/아니오 하나씩 검증 풀 ──
        var lightPool = new List<SurveyQuestion>
        {
            AskIs(X, pre + "q_light_0", "light", 0, "현재 계신 방의 조명은 빨간색입니까?", "Is the light in your room red?", lie),
            AskIs(X, pre + "q_light_1", "light", 1, "현재 계신 방의 조명은 파란색입니까?", "Is the light in your room blue?", lie),
            AskIs(X, pre + "q_light_2", "light", 2, "현재 계신 방의 조명은 흰색입니까?", "Is the light in your room white?", lie),
            AskIs(X, pre + "q_light_3", "light", 3, "현재 계신 방의 조명은 초록색입니까?", "Is the light in your room green?", lie),
        };
        var wallPool = new List<SurveyQuestion>
        {
            AskIs(X, pre + "q_wall_0", "wall", 0, "방의 벽은 콘크리트입니까?", "Are the walls of your room concrete?", lie),
            AskIs(X, pre + "q_wall_1", "wall", 1, "방의 벽은 타일입니까?", "Are the walls of your room tiled?", lie),
            AskIs(X, pre + "q_wall_2", "wall", 2, "방의 벽은 철판입니까?", "Are the walls of your room steel plates?", lie),
            AskIs(X, pre + "q_wall_3", "wall", 3, "방의 벽은 나무입니까?", "Are the walls of your room wooden?", lie),
        };
        var onesPool = new List<SurveyQuestion>();
        for (int d = 0; d <= 9; d++)
            onesPool.Add(AskIs(X, pre + "q_ones_" + d, "room_ones", d,
                $"현재 계신 방 번호의 끝자리는 {d}입니까?", $"Does your room number end in {d}?", lie));

        // ── 본 순서 ──
        var list = new List<SurveyQuestion>();

        //평범
        var q1 = Q(M, pre + "q_001", QType.Normal, "귀하의 성별은 무엇입니까?", "What is your gender?");
        A(q1, "남성", "Male", 0);
        A(q1, "여성", "Female", 1);
        A(q1, "응답하지 않음", "Prefer not to say", 2);
        list.Add(q1);


        //[테스트] 풀 (조명)
        list.Add(Pool(M, pre + "q_003", lightPool));

        //[테스트] 문장 변형 랜덤
        var q4 = Q(M, pre + "q_004", QType.Normal, "하루 평균 수면 시간은 어느 정도입니까?", "On average, how many hours do you sleep per day?");
        Variant(q4, "평소 하루에 몇 시간 주무십니까?", "How many hours do you usually sleep a day?");
        A(q4, "4시간 이하", "4 hours or less", 0);
        A(q4, "5~7시간", "5-7 hours", 1);
        A(q4, "8시간 이상", "8 hours or more", 2);
        list.Add(q4);

        //평범한 질문들
        var q22 = Q(M, pre + "q_022", QType.Normal, "현재 직업을 선택해 주십시오.", "Please select your current occupation.");
        A(q22, "학생", "Student", 0);
        A(q22, "직장인", "Office worker", 1);
        A(q22, "자영업", "Self-employed", 2);
        A(q22, "무직", "Unemployed", 3);
        A(q22, "응답하지 않음", "Prefer not to say", 4);
        list.Add(q22);

        var q23 = Q(M, pre + "q_023", QType.Normal, "하루에 커피를 몇 잔 마십니까?", "How many cups of coffee do you drink a day?");
        A(q23, "마시지 않음", "None", 0);
        A(q23, "1잔", "One", 1);
        A(q23, "2잔", "Two", 2);
        A(q23, "3잔 이상", "Three or more", 3);
        list.Add(q23);

        var q24 = Q(M, pre + "q_024", QType.Normal, "혼자 거주하고 계십니까?", "Do you live alone?");
        Yes(q24, 0);
        No(q24, 1);
        list.Add(q24);

        list.Add(Pool(M, pre + "q_005", wallPool));

        //[테스트] 이상한 답 → 캡차 카운트
        var q6 = Q(M, pre + "q_006", QType.Creepy, "불이 꺼진 방에서 침대 아래의 손을 본 적이 있습니까?", "Have you ever seen a hand under the bed in a dark room?");
        A(q6, "빨간색 손톱", "Red fingernails", 0);
        A(q6, "검지가 없었다", "It had no index finger", 1);
        A(q6, "눈이 보였다", "I saw eyes", 2, true);
        list.Add(q6);

        //[테스트] AnsweredWith: 6번에서 눈 골랐을때만
        var q7 = Q(M, pre + "q_007", QType.Creepy, "그 눈은 지금도 보입니까?", "Can you still see those eyes?");
        q7.showIf.Add(new AnsweredWith { questionId = pre + "q_006", value = 2 });
        var q7y = Yes(q7, 0);
        q7y.isang = true;
        No(q7, 1);
        list.Add(q7);

        list.Add(Pool(M, pre + "q_008", onesPool));

        //[테스트] 소리 이벤트: 답하면 소리 + 강제 뒤돌기 + 소리질문 끼움
        var q9 = Q(M, pre + "q_009", QType.Normal, "최근 이사를 고려한 적이 있습니까?", "Have you recently considered moving?");
        Yes(q9, 0);
        No(q9, 1);
        q9.afterAny.Add(new InsertQuestion { question = sori });
        list.Add(q9);

        //[테스트] 예/아니오 단일 (풀 아님)
        var q10 = AskIs(M, pre + "q_010", "room_odd", 0, "현재 계신 방의 번호는 홀수입니까?", "Is your room number odd?", lie);
        list.Add(q10);

        //[테스트] chance 50%: 나올때도 있고 안나올때도 있음
        var q11 = Q(M, pre + "q_011", QType.Normal, "최근 악몽을 꾸신 적이 있습니까?", "Have you had any nightmares recently?");
        q11.chance = 0.5f;
        Yes(q11, 0);
        No(q11, 1);
        list.Add(q11);

        var q12 = Q(M, pre + "q_012", QType.Creepy, "귀하는 지금 이 설문을 혼자 하고 계십니까?", "Are you taking this survey alone right now?");
        Yes(q12, 0);
        var q12n = No(q12, 1);
        q12n.isang = true;
        A(q12, "누군가 보고 있습니다", "Someone is watching", 2, true);
        list.Add(q12);

        var q25 = Q(M, pre + "q_025", QType.Normal, "잠들기 전 문단속을 확인하십니까?", "Do you check that the doors are locked before going to sleep?");
        Yes(q25, 0);
        No(q25, 1);
        list.Add(q25);

        var q26 = Q(M, pre + "q_026", QType.Creepy, "옷장 문이 저절로 열린 적이 있습니까?", "Has your closet door ever opened by itself?");
        A(q26, "없다", "Never", 0);
        A(q26, "한 번 있다", "Once", 1);
        A(q26, "지금 열려 있다", "It is open right now", 2, true);
        list.Add(q26);

        var q27 = Q(M, pre + "q_027", QType.Normal, "가장 최근에 다른 사람과 대화한 것은 언제입니까?", "When did you last talk to another person?");
        A(q27, "오늘", "Today", 0);
        A(q27, "이번 주", "This week", 1);
        A(q27, "한 달 전", "A month ago", 2);
        A(q27, "기억나지 않는다", "I don't remember", 3);
        list.Add(q27);

        //[테스트] 같은 풀 또 → 아직 안물어본 값만
        list.Add(Pool(M, pre + "q_013", lightPool));

        //[테스트] CounterAtLeast: 거짓말 1번 이상 했을때만
        var q14 = Q(M, pre + "q_014", QType.Creepy, "혹시 지금 거짓말을 하고 계십니까?", "Are you lying right now?");
        q14.showIf.Add(new CounterAtLeast { counter = SurveyContext.GEOJIT, value = 1 });
        var q14y = Yes(q14, 0);
        q14y.isang = true;
        No(q14, 1);
        list.Add(q14);

        //[테스트] 풀 10개 (끝자리)
        list.Add(Pool(M, pre + "q_015", onesPool));

        //[테스트] onlyLangs: 언어마다 다른 답
        var q16 = Q(M, pre + "q_016", QType.Normal, "가장 좋아하는 음식은 무엇입니까?", "What is your favorite food?");
        A(q16, "김치찌개", "Kimchi stew", 0).onlyLangs = new[] { Lang.KO };
        A(q16, "떡볶이", "Tteokbokki", 1).onlyLangs = new[] { Lang.KO };
        A(q16, "피자", "Pizza", 2).onlyLangs = new[] { Lang.EN };
        A(q16, "햄버거", "Burger", 3).onlyLangs = new[] { Lang.EN };
        A(q16, "아무거나", "Anything", 4);
        //[테스트] 50%로 진짜 조명 꺼짐 → 다음 질문에서 물어봄. 안꺼졌는데 예 해도 거짓말
        var flick = new Chance { p = 0.5f };
        flick.then.Add(new RaiseEvent { name = "light_flicker" });
        flick.then.Add(new SetTruth { truthKey = "flicker", value = 0 });
        flick.otherwise.Add(new SetTruth { truthKey = "flicker", value = 1 });
        q16.afterAny.Add(flick);
        list.Add(q16);

        var q19 = Q(M, pre + "q_019", QType.Event, "방금 조명이 잠깐 꺼졌던 것을 눈치채셨습니까?", "Did you notice the light went out for a moment just now?", "flicker");
        Yes(q19, 0);
        No(q19, 1);
        list.Add(q19);

        //[테스트] ProgressAtLeast: 많이 진행한 뒤에만, 말투 무너짐
        var q17 = Q(M, pre + "q_017", QType.Creepy, "거기 있지?", "You're there, aren't you?");
        q17.showIf.Add(new ProgressAtLeast { count = 12 });
        var q17y = Yes(q17, 0);
        q17y.isang = true;
        No(q17, 1);
        list.Add(q17);

        list.Add(Pool(M, pre + "q_018", wallPool));


        list.Add(Pool(M, pre + "q_020", lightPool));

        //[테스트] 강제 뒤돌기 (괴물 force_turn)
        var q28 = Q(M, pre + "q_028", QType.Creepy, "지금 등 뒤를 확인해 주시겠습니까?", "Could you check behind you right now?");
        Yes(q28, 0, new RaiseEvent { name = "force_turn" });
        No(q28, 1);
        list.Add(q28);

        var q29 = Q(M, pre + "q_029", QType.Normal, "이 설문이 길다고 느끼십니까?", "Do you feel this survey is long?");
        Yes(q29, 0);
        No(q29, 1);
        list.Add(q29);

        //[테스트] 방 번호 직접 (1~99 숫자 그리드). 사실대로면 괴물 직행
        var q30 = Q(M, pre + "q_030", QType.Tracking, "현재 계신 방은 몇 호실입니까?", "What is your room number?", "room");
        Range(q30, 1, 99);
        q30.afterAny.Add(new RaiseEvent { name = "rush_room" }); //괴물이 그 방으로 뜀
        q30.afterAny.Add(new LieCheckChance { question = lie });
        list.Add(q30);

        var q21 = Q(M, pre + "q_021", QType.Normal, "본 설문에 성실히 응답하셨습니까?", "Did you answer this survey honestly?");
        Yes(q21, 0);
        No(q21, 1);
        list.Add(q21);

        return Set(root + "/" + setName + ".asset", list.ToArray());
    }

}