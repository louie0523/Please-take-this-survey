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
        T("end.main", "설문에 응해 주셔서 감사합니다.\n우측 보관함에 비치된 약을 복용하신 후 퇴실하실 수 있습니다.",
            "Thank you for completing the survey.\nYou may leave after taking the medication provided in the cabinet to your right.");
        T("captcha.title", "인간이 맞습니까?", "Are you human?");
        T("alarm.rnd", "귀하의 응답은 사내 R&D 부서에게 전달됩니다.\n감사합니다.", "Your responses will be forwarded to our R&D department.\nThank you.");
        T("captcha.verify", "확인", "Verify");
        T("captcha.p", "이상한 부분을 모두 선택해 주십시오.", "Select all the strange parts.");
        T("captcha.fail", "확인 결과: 귀하가 사람인지 무엇인지 불분명합니다.\n설문을 종료합니다.",
            "Verification result: It is unclear whether you are human or something else.\nThe survey will now end.");
        T("attack.msg", "전부 당신이 자초한 일이에요.\n행운을 빌게요.",
            "You brought all of this on yourself.\nGood luck.");
        T("death.cause.captcha", "귀하의 신원이 대체되었을 가능성이 확인되어\n본 설문을 종료하였습니다.",
            "We have identified a possibility that you have been replaced.\nThis survey has therefore been terminated.");
        T("captcha.p_eyes", "눈이 있는 사진을 모두 선택해 주십시오.", "Select all images with eyes.");
        //죽은 이유 (DeathScreen이 {cause}에 넣음)
        T("death.cause.door", "귀하는 인사담당부 직원이 문 앞에 있을 때 응답하셨습니다.\n감사합니다.",
            "You responded while an HR staff member was at your door.\nThank you.");
        T("death.cause.mismatch", "귀하의 응답이 3회 불일치했습니다.\n좀 더 좋은 품질의 설문조사를 이끌어 주시길 바랍니다.",
            "Your responses did not match 3 times.\nPlease help us conduct a survey of better quality.");
        T("death.cause.found", "귀하의 응답으로 귀하의 위치가 확인되었습니다.\n협조에 감사드립니다.",
            "Your location was confirmed by your responses.\nThank you for your cooperation.");
        T("death.cause.room", "인사담당부 직원이 귀하의 호실에 먼저 도착하였습니다.\n감사합니다.",
            "An HR staff member reached your room first.\nThank you.");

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
        var lie = Q(X, pre + "q_lie", QType.LieCheck, "방금 질문에 거짓으로 응답하셨습니까?", "Did you answer the previous question falsely?");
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

        // ── 십의 자리 풀 ──
        var tensPool = new List<SurveyQuestion>();
        for (int d = 0; d <= 9; d++)
            tensPool.Add(AskIs(X, pre + "q_tens_" + d, "room_tens", d,
                $"현재 계신 방 번호의 십의 자리는 {d}입니까?", $"Is the tens digit of your room number {d}?", lie));

        // ── 본 순서 ──
        var list = new List<SurveyQuestion>();

        // ━━━━━━━━━━ 1. 평범한 시작 ━━━━━━━━━━
        var q1 = Q(M, pre + "q_001", QType.Normal, "귀하의 성별은 무엇입니까?", "What is your gender?");
        A(q1, "남성", "Male", 0);
        A(q1, "여성", "Female", 1);
        A(q1, "응답하지 않음", "Prefer not to say", 2);
        list.Add(q1);

        var q31 = Q(M, pre + "q_031", QType.Normal, "귀하의 연령대를 선택해 주십시오.", "Please select your age group.");
        A(q31, "10대", "Teens", 0);
        A(q31, "20대", "20s", 1);
        A(q31, "30대", "30s", 2);
        A(q31, "40대 이상", "40s or older", 3);
        list.Add(q31);

        var q22 = Q(M, pre + "q_022", QType.Normal, "현재 직업을 선택해 주십시오.", "Please select your current occupation.");
        A(q22, "학생", "Student", 0);
        A(q22, "직장인", "Office worker", 1);
        A(q22, "자영업", "Self-employed", 2);
        A(q22, "무직", "Unemployed", 3);
        A(q22, "응답하지 않음", "Prefer not to say", 4);
        list.Add(q22);

        var q4 = Q(M, pre + "q_004", QType.Normal, "하루 평균 수면 시간은 어느 정도입니까?", "On average, how many hours do you sleep per day?");
        Variant(q4, "평소 하루에 몇 시간 주무십니까?", "How many hours do you usually sleep a day?");
        A(q4, "4시간 이하", "4 hours or less", 0);
        A(q4, "5~7시간", "5-7 hours", 1);
        A(q4, "8시간 이상", "8 hours or more", 2);
        list.Add(q4);

        var q32 = Q(M, pre + "q_032", QType.Normal, "현재 거주하시는 주거 형태는 무엇입니까?", "What type of home do you live in?");
        A(q32, "아파트", "Apartment", 0);
        A(q32, "단독주택", "House", 1);
        A(q32, "원룸", "Studio", 2);
        A(q32, "기숙사", "Dormitory", 3);
        list.Add(q32);

        list.Add(Pool(M, pre + "q_003", lightPool));

        var q23 = Q(M, pre + "q_023", QType.Normal, "하루에 커피를 몇 잔 마십니까?", "How many cups of coffee do you drink a day?");
        A(q23, "마시지 않음", "None", 0);
        A(q23, "1잔", "One", 1);
        A(q23, "2잔", "Two", 2);
        A(q23, "거울 속 나의 손 개수만큼", "As many as the hands of the me in the mirror", 3, true);
        list.Add(q23);

        var q24 = Q(M, pre + "q_024", QType.Normal, "혼자 거주하고 계십니까?", "Do you live alone?");
        Yes(q24, 0);
        No(q24, 1);
        A(q24, "아닐겁니다.", "Probably not.", 2, true);
        list.Add(q24);

        var q33 = Q(M, pre + "q_033", QType.Normal, "아침 식사를 하십니까?", "Do you eat breakfast?");
        Yes(q33, 0);
        No(q33, 1);
        list.Add(q33);

        var q34 = Q(M, pre + "q_034", QType.Normal, "반려동물을 키우고 계십니까?", "Do you have a pet?");
        Yes(q34, 0);
        No(q34, 1);
        A(q34, "인육을 잘 먹습니다.", "It eats human flesh well.", 2, true);
        list.Add(q34);

        list.Add(Pool(M, pre + "q_005", wallPool));

        var q35 = Q(M, pre + "q_035", QType.Normal, "하루 평균 스마트폰 사용 시간은 어느 정도입니까?", "How long do you use your smartphone per day?");
        A(q35, "2시간 이하", "2 hours or less", 0);
        A(q35, "2~5시간", "2-5 hours", 1);
        A(q35, "5시간 이상", "5 hours or more", 2);
        list.Add(q35);

        var q36 = Q(M, pre + "q_036", QType.Normal, "일주일에 운동을 몇 번 하십니까?", "How many times a week do you exercise?");
        A(q36, "하지 않음", "Never", 0);
        A(q36, "1~2회", "1-2 times", 1);
        A(q36, "3회 이상", "3 or more times", 2);
        list.Add(q36);

        var q37 = Q(M, pre + "q_037", QType.Normal, "가장 좋아하는 계절은 무엇입니까?", "What is your favorite season?");
        A(q37, "봄", "Spring", 0);
        A(q37, "여름", "Summer", 1);
        A(q37, "가을", "Autumn", 2);
        A(q37, "겨울", "Winter", 3);
        A(q37, "탈피기", "Molting season", 4, true);
        list.Add(q37);

        list.Add(Pool(M, pre + "q_008", onesPool));

        //답하면 소리 + 소리질문 끼움
        var q9 = Q(M, pre + "q_009", QType.Normal, "최근 이사를 고려한 적이 있습니까?", "Have you recently considered moving?");
        Yes(q9, 0);
        No(q9, 1);
        q9.afterAny.Add(new InsertQuestion { question = sori });
        A(q9, "집에 있는 나 때문에", "Because of the me who lives in my house", 2, true);
        list.Add(q9);

        var q10 = AskIs(M, pre + "q_010", "room_odd", 0, "현재 계신 방의 번호는 홀수입니까?", "Is your room number odd?", lie);
        list.Add(q10);

        var q38 = Q(M, pre + "q_038", QType.Normal, "주로 이용하시는 이동 수단은 무엇입니까?", "What is your main means of transportation?");
        A(q38, "대중교통", "Public transport", 0);
        A(q38, "자가용", "Car", 1);
        A(q38, "도보", "Walking", 2);
        A(q38, "해당 없음", "Not applicable", 3);
        list.Add(q38);

        var q11 = Q(M, pre + "q_011", QType.Normal, "최근 악몽을 꾸신 적이 있습니까?", "Have you had any nightmares recently?");
        q11.chance = 0.5f;
        Yes(q11, 0);
        No(q11, 1);
        A(q11, "악몽보다 더 심한 것이 있습니다.", "There is something worse than nightmares.", 2, true);
        list.Add(q11);

        var q39 = Q(M, pre + "q_039", QType.Normal, "잠들 때 불을 켜 두십니까?", "Do you sleep with the lights on?");
        Yes(q39, 0);
        No(q39, 1);
        A(q39, "거울 속 나와 눈이 마주칠 것 같습니다.", "I feel like I'll meet the eyes of the me in the mirror.", 2, true);
        list.Add(q39);

        // ━━━━━━━━━━ 2. 조금씩 이상해짐 ━━━━━━━━━━
        var q25 = Q(M, pre + "q_025", QType.Normal, "잠들기 전 문단속을 확인하십니까?", "Do you check that the doors are locked before going to sleep?");
        Yes(q25, 0);
        No(q25, 1);
        list.Add(q25);

        var q6 = Q(M, pre + "q_006", QType.Creepy, "불이 꺼진 방에서 침대 아래의 손을 본 적이 있습니까?", "Have you ever seen a hand under the bed in a dark room?");
        A(q6, "빨간색 손톱", "Red fingernails", 0);
        A(q6, "검지가 없었다", "It had no index finger", 1);
        A(q6, "눈이 보였다", "I saw eyes", 2, true);
        list.Add(q6);

        var q7 = Q(M, pre + "q_007", QType.Creepy, "그 눈은 지금도 보입니까?", "Can you still see those eyes?");
        q7.showIf.Add(new AnsweredWith { questionId = pre + "q_006", value = 2 });
        var q7y = Yes(q7, 0);
        q7y.isang = true;
        No(q7, 1);
        list.Add(q7);

        var q12 = Q(M, pre + "q_012", QType.Creepy, "귀하는 지금 이 설문을 혼자 하고 계십니까?", "Are you taking this survey alone right now?");
        Yes(q12, 0);
        var q12n = No(q12, 1);
        q12n.isang = true;
        A(q12, "누군가 보고 있습니다", "Someone is watching", 2, true);
        list.Add(q12);

        var q40 = Q(M, pre + "q_040", QType.Normal, "이웃과 인사를 나누십니까?", "Do you greet your neighbors?");
        Yes(q40, 0);
        No(q40, 1);
        A(q40, "하루 아침에 점의 위치가 뒤바뀌었습니다.", "Overnight, my moles switched places.", 2, true);
        list.Add(q40);

        var q41 = Q(M, pre + "q_041", QType.Normal, "귀하는 신의 존재를 믿습니까?", "Do you believe in God?");
        Yes(q41, 0);
        No(q41, 1);
        Ans(q41, "answer.dontknow", 2);
        A(q41, "본 적 있습니다.", "I have seen it.", 3, true);
        list.Add(q41);

        var q42 = Q(M, pre + "q_042", QType.Normal, "최근 느끼시는 스트레스 정도는 어떻습니까?", "How stressed have you felt recently?");
        A(q42, "낮음", "Low", 0);
        A(q42, "보통", "Moderate", 1);
        A(q42, "높음", "High", 2);
        A(q42, "미안합니다", "I'm sorry", 3, true);
        list.Add(q42);

        var q26 = Q(M, pre + "q_026", QType.Creepy, "옷장 문이 저절로 열린 적이 있습니까?", "Has your closet door ever opened by itself?");
        A(q26, "없다", "Never", 0);
        A(q26, "한 번 있다", "Once", 1);
        A(q26, "지금 열려 있다", "It is open right now", 2, true);
        list.Add(q26);

        var q27 = Q(M, pre + "q_027", QType.Normal, "가장 최근에 다른 사람과 대화한 것은 언제입니까?", "When did you last talk to another person?");
        A(q27, "오늘", "Today", 0);
        A(q27, "이번 주", "This week", 1);
        A(q27, "한 달 전", "A month ago", 2);
        A(q27, "기억이 나지 않습니다", "I can't remember", 3);
        list.Add(q27);

        list.Add(Pool(M, pre + "q_013", lightPool));

        var q43 = Q(M, pre + "q_043", QType.Creepy, "지금 무서우십니까?", "Are you scared right now?");
        Yes(q43, 0);
        No(q43, 1);
        A(q43, "흥분됩니다", "I'm excited", 2, true);
        list.Add(q43);

        list.Add(Pool(M, pre + "q_044", tensPool));

        var q45 = Q(M, pre + "q_045", QType.Normal, "같은 꿈을 반복해서 꾸신 적이 있습니까?", "Have you ever had the same dream over and over?");
        Yes(q45, 0);
        No(q45, 1);
        A(q45, "꿈 속에서 자꾸 그 남자와 마주칩니다", "I keep running into that man in my dreams", 2, true);
        list.Add(q45);

        var q14 = Q(M, pre + "q_014", QType.Creepy, "혹시 지금 거짓말을 하고 계십니까?", "Are you lying right now?");
        q14.showIf.Add(new CounterAtLeast { counter = SurveyContext.GEOJIT, value = 1 });
        var q14y = Yes(q14, 0);
        q14y.isang = true;
        No(q14, 1);
        list.Add(q14);

        var q46 = Q(M, pre + "q_046", QType.Creepy, "마지막으로 거울을 본 것은 언제입니까?", "When did you last look in a mirror?");
        A(q46, "오늘", "Today", 0);
        A(q46, "어제", "Yesterday", 1);
        A(q46, "기억나지 않습니다", "I don't remember", 2);
        A(q46, "거울에서 비칩니다", "It's showing in the mirror", 3, true);
        list.Add(q46);

        //50%로 진짜 조명 꺼짐 → 다음 질문에서 물어봄
        var q16 = Q(M, pre + "q_016", QType.Normal, "가장 좋아하는 음식은 무엇입니까?", "What is your favorite food?");
        A(q16, "햄버거", "Burger", 0);
        A(q16, "피자", "Pizza", 1);
        A(q16, "스테이크", "Steak", 2);
        A(q16, "싱싱한 손가락", "Fresh fingers", 3, true);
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

        var q47 = Q(M, pre + "q_047", QType.Creepy, "본 설문 진행 중 창문에서 인기척이 느껴지더라도 보지 마십시오.\n이해하셨습니까?", "Even if you sense someone at the window during this survey, do not look.\nDo you understand?");
        Yes(q47, 0);
        No(q47, 1);
        A(q47, "방금 보았습니다.", "I just looked.", 2, true);
        list.Add(q47);

        var q48 = Q(M, pre + "q_048", QType.Creepy, "집에 최소 2명 이상의 귀하가 존재한다는 사실을 인지하고 계십니까?", "Are you aware that there are at least two of you in your home?");
        var q48y = Yes(q48, 0);
        q48y.isang = true;
        No(q48, 1);
        list.Add(q48);

        var q49 = Q(M, pre + "q_049", QType.Creepy, "집 모퉁이에서 귀하와 똑같은 얼굴을 마주친 적이 있습니까?", "Have you ever met a face identical to yours around a corner of your home?");
        var q49y = Yes(q49, 0);
        q49y.isang = true;
        No(q49, 1);
        list.Add(q49);

        var q50 = Q(M, pre + "q_050", QType.Creepy, "귀하의 집 계단은 몇 칸입니까?", "How many steps are there on your stairs?");
        A(q50, "13칸", "13", 0);
        A(q50, "14칸", "14", 1);
        A(q50, "셀 때마다 다릅니다", "It changes every time I count", 2, true);
        A(q50, "계단이 없습니다", "There are no stairs", 3);
        list.Add(q50);

        list.Add(Pool(M, pre + "q_015", onesPool));

        // ━━━━━━━━━━ 3. 본격적으로 ━━━━━━━━━━
        var q51 = Q(M, pre + "q_051", QType.Creepy, "자주 입는 셔츠의 색은 무슨 색입니까?", "What color is the shirt you often wear?");
        A(q51, "파란색", "Blue", 0);
        A(q51, "하얀색", "White", 1);
        A(q51, "땅에서 굳어가는 혈액 색", "The color of blood drying on the ground", 2, true);
        list.Add(q51);

        //답하면 책상 밑에서 소리 (MainRunner Events에 under_desk 연결)
        var q52 = Q(M, pre + "q_052", QType.Creepy, "지금 책상 밑에 무언가 있는지 알고 싶습니까?", "Do you want to know if there is something under your desk right now?");
        No(q52, 0);
        A(q52, "알고 싶지 않습니다", "I don't want to know", 1);
        A(q52, "모른 척하고 있습니다", "I'm pretending not to know", 2);
        q52.afterAny.Add(new RaiseEvent { name = "under_desk" });
        list.Add(q52);

        var q53 = Q(M, pre + "q_053", QType.Creepy, "최근 귀하가 간 적 없는 곳에서 귀하를 마주쳤다는 연락이 늘었습니까?", "Have you recently been getting more messages from people who saw you in places you've never been?");
        Yes(q53, 0);
        No(q53, 1);
        list.Add(q53);

        var q17 = Q(M, pre + "q_017", QType.Creepy, "그 여성이 아직 그곳에 있을 것 같습니까?", "Do you think that woman is still there?");
        q17.showIf.Add(new ProgressAtLeast { count = 12 });
        var q17y = Yes(q17, 0);
        q17y.isang = true;
        No(q17, 1);
        A(q17, "그저께 가봤는데, 없었습니다.", "I went there the day before yesterday. She wasn't there.", 2, true);
        list.Add(q17);

        list.Add(Pool(M, pre + "q_018", wallPool));

        var q54 = Q(M, pre + "q_054", QType.Creepy, "최근 가족 중 한 명의 행동이 이상하다고 느끼십니까?", "Have you recently felt that a family member is acting strangely?");
        Yes(q54, 0);
        No(q54, 1);
        list.Add(q54);

        var q55 = Q(M, pre + "q_055", QType.Creepy, "그 사람은 교체된 것 같습니까?", "Do you think that person has been replaced?");
        q55.showIf.Add(new AnsweredWith { questionId = pre + "q_054", value = 0 });
        var q55y = Yes(q55, 0);
        q55y.isang = true;
        No(q55, 1);
        Ans(q55, "answer.dontknow", 2);
        list.Add(q55);

        var q56 = Q(M, pre + "q_056", QType.Creepy, "자기 전 창문에 비친 얼굴을 애써 무시하고 주무신 적이 있으십니까?", "Have you ever forced yourself to ignore a face in the window and gone to sleep?");
        Yes(q56, 0);
        No(q56, 1);
        list.Add(q56);

        //답하면 소리질문 끼움
        var q57 = Q(M, pre + "q_057", QType.Creepy, "새벽 3시 이후 현관 초인종이 울린 적이 있습니까?", "Has your doorbell ever rung after 3 a.m.?");
        A(q57, "없다", "Never", 0);
        A(q57, "있다", "Yes", 1);
        A(q57, "문을 열어 주었다", "I opened the door", 2, true);
        q57.afterAny.Add(new InsertQuestion { question = sori });
        list.Add(q57);

        var q58 = Q(M, pre + "q_058", QType.Creepy, "그때 들어온 사람은 지금도 집에 있습니까?", "Is the person who came in still in your home?");
        q58.showIf.Add(new AnsweredWith { questionId = pre + "q_057", value = 2 });
        var q58y = Yes(q58, 0);
        q58y.isang = true;
        No(q58, 1);
        A(q58, "환풍구에서 살고 있습니다", "They live in the vent", 2, true);
        list.Add(q58);

        var q59 = Q(M, pre + "q_059", QType.Normal, "어릴 적 상상 속 친구가 있었습니까?", "Did you have an imaginary friend as a child?");
        Yes(q59, 0);
        No(q59, 1);
        list.Add(q59);

        var q60 = Q(M, pre + "q_060", QType.Creepy, "그 친구는 지금 어디에 있습니까?", "Where is that friend now?");
        q60.showIf.Add(new AnsweredWith { questionId = pre + "q_059", value = 0 });
        A(q60, "기억나지 않습니다", "I don't remember", 0);
        A(q60, "떠났습니다", "They left", 1);
        A(q60, "옆에 있습니다", "Right next to me", 2, true);
        list.Add(q60);

        var q61 = Q(M, pre + "q_061", QType.Creepy, "손가락의 개수를 세어 주십시오.", "Please count your fingers.");
        A(q61, "10개", "10", 0);
        A(q61, "11개", "11", 1, true);
        A(q61, "세지 않겠습니다", "I won't count them", 2);
        list.Add(q61);

        var q62 = Q(M, pre + "q_062", QType.Creepy, "1372 - 148은 무엇입니까?", "What is 1372 - 148?");
        A(q62, "1224", "1224", 0);
        A(q62, "12월 24일", "December 24th", 1);
        A(q62, "그때까지 어떻게 살아 있었을까?", "How did I stay alive until then?", 2, true);
        list.Add(q62);

        list.Add(Pool(M, pre + "q_020", lightPool));

        var q63 = Q(M, pre + "q_063", QType.Creepy, "거울 속 귀하가 귀하보다 늦게 움직인 적이 있습니까?", "Has your reflection ever moved later than you?");
        var q63y = Yes(q63, 0);
        q63y.isang = true;
        No(q63, 1);
        list.Add(q63);

        var q64 = Q(M, pre + "q_064", QType.Creepy, "넣어 둔 적 없는 음식이 냉장고에 들어 있던 적이 있습니까?", "Have you ever found food in your fridge that you never put there?");
        Yes(q64, 0);
        No(q64, 1);
        list.Add(q64);

        var q65 = Q(M, pre + "q_065", QType.Creepy, "가족사진 속 인원이 실제 가족 수와 달랐던 적이 있습니까?", "Has the number of people in your family photo ever differed from your actual family?");
        Yes(q65, 0);
        No(q65, 1);
        list.Add(q65);

        //다음 문항 읽지 마세요~ → 읽었네
        var q66 = Q(M, pre + "q_066", QType.Creepy, "다음 문항은 읽지 마십시오.", "Do not read the next question.");
        A(q66, "확인했습니다", "Understood", 0);
        list.Add(q66);

        var q67 = Q(M, pre + "q_067", QType.Creepy, "읽으셨군요.\n계속하시겠습니까?", "You read it.\nWould you like to continue?");
        Yes(q67, 0);
        A(q67, "예.", "Yes.", 1);
        list.Add(q67);

        var q68 = Q(M, pre + "q_068", QType.Creepy, "귀하의 그림자는 지금 귀하와 같은 방향을 보고 있습니까?", "Is your shadow facing the same direction as you right now?");
        Yes(q68, 0);
        var q68n = No(q68, 1);
        q68n.isang = true;
        list.Add(q68);

        var q69 = Q(M, pre + "q_069", QType.Creepy, "잠든 사이 귀하의 휴대전화에서 보낸 적 없는 메시지가 발송된 적이 있습니까?", "Has your phone ever sent a message you never wrote while you were asleep?");
        Yes(q69, 0);
        No(q69, 1);
        list.Add(q69);

        list.Add(Pool(M, pre + "q_070", tensPool));

        //강제 뒤돌기
        var q28 = Q(M, pre + "q_028", QType.Creepy, "지금 등 뒤를 확인해 주시겠습니까?", "Could you check behind you right now?");
        Yes(q28, 0, new RaiseEvent { name = "force_turn" });
        No(q28, 1);
        list.Add(q28);

        var q71 = Q(M, pre + "q_071", QType.Creepy, "지금 이 방에 계신 분의 수를 선택해 주십시오.", "Please select the number of people in this room right now.");
        A(q71, "1명", "1", 0);
        A(q71, "2명", "2", 1, true);
        A(q71, "3명 이상", "3 or more", 2, true);
        A(q71, "세지 않겠습니다", "I won't count", 3);
        list.Add(q71);

        //또 50% 조명 → 확인
        var q72 = Q(M, pre + "q_072", QType.Creepy, "지금 들리는 숨소리는 귀하의 것입니까?", "Is the breathing you hear right now your own?");
        Yes(q72, 0);
        No(q72, 1);
        A(q72, "숨을 참겠습니다", "I'll hold my breath", 2, true);
        var flick2 = new Chance { p = 0.5f };
        flick2.then.Add(new RaiseEvent { name = "light_flicker" });
        flick2.then.Add(new SetTruth { truthKey = "flicker", value = 0 });
        flick2.otherwise.Add(new SetTruth { truthKey = "flicker", value = 1 });
        q72.afterAny.Add(flick2);
        list.Add(q72);

        var q73 = Q(M, pre + "q_073", QType.Event, "조금 전 화면이 어두워졌던 것을 인지하셨습니까?", "Did you notice the screen went dark a moment ago?", "flicker");
        Yes(q73, 0);
        No(q73, 1);
        list.Add(q73);

        // ━━━━━━━━━━ 4. 막바지 ━━━━━━━━━━
        var q74 = Q(M, pre + "q_074", QType.Creepy, "귀하는 오늘 아침 귀하의 집에서 일어나셨습니까?", "Did you wake up in your own home this morning?");
        Yes(q74, 0);
        No(q74, 1);
        Ans(q74, "answer.dontknow", 2);
        list.Add(q74);

        var q75 = Q(M, pre + "q_075", QType.Creepy, "귀하는 귀하가 맞으십니까?", "Are you really you?");
        Yes(q75, 0);
        No(q75, 1);
        Ans(q75, "answer.dontknow", 2);
        A(q75, "맞을 겁니다", "I should be", 3, true);
        list.Add(q75);

        //모르겠습니다 → 정말로?
        var q76b = Q(X, pre + "q_076b", QType.Creepy, "정말로 그렇게 생각하십니까?", "Do you really think so?");
        Yes(q76b, 0);
        No(q76b, 1);
        var q76 = Q(M, pre + "q_076", QType.Creepy, "이 모든 일은 무엇 때문에 발생한 것 같습니까?", "Why do you think all of this is happening?");
        A(q76, "그 여자를 죽여서", "Because I killed that woman", 0, true);
        A(q76, "그 여자를 묻어서", "Because I buried that woman", 1, true);
        A(q76, "재작년 7월 15일 의식을 진행해서", "Because of the ritual on July 15th, two years ago", 2, true);
        Ans(q76, "answer.dontknow", 3, new InsertQuestion { question = q76b });
        list.Add(q76);

        var q77 = Q(M, pre + "q_077", QType.Creepy, "최근 귀하의 이름이 기억나지 않았던 적이 있습니까?", "Have you recently been unable to remember your own name?");
        Yes(q77, 0);
        No(q77, 1);
        A(q77, "그가 알고 있었습니다", "He knew", 2, true);
        list.Add(q77);

        var q78 = Q(M, pre + "q_078", QType.Creepy, "설문 중 화면에 귀하를 부르는 소리가 들려도 답하지 마십시오.\n확인하셨습니까?", "Even if you hear something calling you during the survey, do not answer.\nDo you understand?");
        Yes(q78, 0);
        A(q78, "이미 답하였습니다.", "I already answered.", 1, true);
        list.Add(q78);

        var q79 = Q(M, pre + "q_079", QType.Creepy, "본 설문은 몇 번째 응시입니까?", "How many times have you taken this survey?");
        A(q79, "처음입니다", "This is my first time", 0);
        A(q79, "두 번째입니다", "This is my second time", 1);
        A(q79, "세지 않았습니다", "I stopped counting", 2, true);
        list.Add(q79);

        var q80 = Q(M, pre + "q_080", QType.Creepy, "귀하가 지금 생각하는 사람은 아직 그 사람이 맞습니까?", "Is the person you're thinking of still that person?");
        Yes(q80, 0);
        No(q80, 1);
        Ans(q80, "answer.dontknow", 2);
        A(q80, "12일 전부터 바뀐 것 같습니다", "I think they changed 12 days ago", 3, true);
        list.Add(q80);

        var q81 = Q(M, pre + "q_081", QType.Creepy, "이 설문이 끝난 뒤 돌아가실 곳이 있습니까?", "Do you have a place to return to after this survey?");
        Yes(q81, 0);
        No(q81, 1);
        A(q81, "이 곳보다 더합니다", "It's worse than here", 2, true);
        list.Add(q81);

        var q29 = Q(M, pre + "q_029", QType.Normal, "이 설문이 길다고 느끼십니까?", "Do you feel this survey is long?");
        Yes(q29, 0);
        No(q29, 1);
        list.Add(q29);

        //방 번호 직접 (1~99 숫자판). 사실대로면 괴물 직행
        var q30 = Q(M, pre + "q_030", QType.Tracking, "현재 계신 방은 몇 호실입니까?", "What is your room number?", "room");
        Range(q30, 1, 99);
        q30.afterAny.Add(new RaiseEvent { name = "rush_room" }); //괴물이 그 방으로 뜀
        q30.afterAny.Add(new LieCheckChance { question = lie });
        list.Add(q30);

        var q82 = Q(M, pre + "q_082", QType.Creepy, "귀하의 응답은 귀하가 직접 선택한 것입니까?", "Were your answers chosen by you?");
        Yes(q82, 0);
        No(q82, 1);
        A(q82, "절반은 그렇습니다", "Half of them were", 2, true);
        list.Add(q82);

        var q83 = Q(M, pre + "q_083", QType.Normal, "본 설문을 다른 분께 추천하시겠습니까?", "Would you recommend this survey to someone else?");
        Yes(q83, 0);
        No(q83, 1);
        A(q83, "집에 있는 존재에게 하겠습니다", "I'll recommend it to the thing in my house", 2, true);
        list.Add(q83);

        var q21 = Q(M, pre + "q_021", QType.Normal, "본 설문에 성실히 응답하셨습니까?", "Did you answer this survey honestly?");
        Yes(q21, 0);
        No(q21, 1);
        A(q21, "행복합니다", "I'm happy", 2, true);
        list.Add(q21);
        return Set(root + "/" + setName + ".asset", list.ToArray());
    }

}