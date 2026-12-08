# SurveyLoc

설문 + 다국어 시스템. 툴 안에 사용법 있음 (Tools → 설문 셋 툴 → [사용법])

## 폴더
```
Localization/
  Loc.cs              다국어 (CSV 읽기, 언어 바꾸기, 토큰)
  LocText.cs          TMP 텍스트에 붙이면 key대로 글자 바뀜
Survey/
  SurveyQuestion.cs   질문 에셋 + 답
  SurveySet.cs        질문 목록 에셋
  SurveyFlow.cs       진행 (다음 문항, 답 처리, 거짓말 판정)
  SurveyContext.cs    상태 (플래그, 카운터, 진실값, 이벤트)
  SurveyEffects.cs    답 이후 효과 블록들
  SurveyConditions.cs 조건 블록들
Editor/
  SurveySetTool.cs    설문 셋 툴 창
  LocCsvFile.cs       에디터용 CSV 읽기쓰기
  SubclassPickerDrawer.cs  효과/조건 드롭다운
Resources/Loc/strings.csv  모든 문장
```

## 시작
1. Create → Survey → Set
2. Tools → 설문 셋 툴, 셋 넣기
3. [+ 새 질문], 문장 쓰기, [CSV 저장]

## 게임에서
```csharp
Loc.LoadSavedLang();

var flow = new SurveyFlow(set);
flow.ctx.truths["light"] = 1;                 //내 방 정보
flow.ctx.OnUisim += (key, value, amount, not) => { };
flow.ctx.OnGameEvent += (name, i, f, s) => { };
flow.ctx.OnSound += (clip, vol) => { };
flow.OnEnd += () => { };

var q = flow.Next();
string 질문 = Loc.Get(flow.CurrentTextKey);
foreach (var a in flow.CurrentAnswers) { /* a.DisplayText */ }

flow.Answer(flow.CurrentAnswers[고른번호]);
flow.Next();
```

## 효과 / 조건 추가하는 법
`SurveyEffects.cs`에 클래스 하나 추가하면 드롭다운에 자동으로 뜸
```csharp
[Serializable]
public class 내효과 : SurveyEffect
{
    public int 값;
    public override void Run(SurveyContext ctx) { }
}
```
조건은 `SurveyCondition` 상속하고 `Eval` 구현.
이미 쓰고 있는 클래스 이름은 바꾸지 말 것 (넣어둔 블록 날아감)
