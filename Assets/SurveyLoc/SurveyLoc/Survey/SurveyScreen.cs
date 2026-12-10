using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

//모니터 캔버스에 붙이는 설문 화면~
public class SurveyScreen : MonoBehaviour
{
    public TMP_Text questionText;
    public TMP_Text progressText;   //비워도 됨
    public string progressKey = "q.progress";

    public Transform listParent;    //Vertical Layout Group
    public Transform gridParent;    //Grid Layout Group (1~99 방번호용)
    [Tooltip("켜면 세로로 10개씩 채움 (1~10 첫 열, 11~20 둘째 열 = 맵이랑 같은 배치)")]
    public bool gridByTens = true;
    public Toggle answerPrefab;     //자식에 TMP_Text 있어야됨
    public ToggleGroup group;
    public Button nextButton;

    [Header("묶음 (비워도 됨)")]
    public GameObject surveyRoot;   //질문 답 다음버튼 묶은 부모
    public GameObject messageRoot;  //설문 끝 번호 같은거
    public TMP_Text messageText;

    SurveyFlow flow;
    string messageKey;
    float shownAt;

    public bool Showing => flow != null && flow.Current != null && !holding && !blocked;
    public float ShownFor => Time.unscaledTime - shownAt;
    readonly List<Toggle> toggles = new List<Toggle>();
    int pick = -1;

    void Awake()
    {
        nextButton.onClick.AddListener(OnNext);
        answerPrefab.gameObject.SetActive(false);
        if (group != null) group.allowSwitchOff = true; //첫번째 답 자동선택 방지
    }

    void OnEnable() => Loc.OnLangChanged += Redraw;
    void OnDisable() => Loc.OnLangChanged -= Redraw;

    public void Bind(SurveyFlow f)
    {
        if (flow != null) flow.OnQuestion -= OnQuestion;
        flow = f;
        flow.OnQuestion += OnQuestion;
        HideMessage();
        SetSurveyVisible(true);
        if (flow.Current != null) OnQuestion(flow.Current);
    }

    public void Unbind()
    {
        if (flow != null) flow.OnQuestion -= OnQuestion;
        flow = null;
        pick = -1;
        Clear();
        if (questionText != null) questionText.text = "";
        if (progressText != null) progressText.text = "";
    }

    bool blocked;   //캡차/메시지가 가림
    bool holding;   //소리 끝나길 기다리는중

    public void SetSurveyVisible(bool on)
    {
        blocked = !on;
        ApplyVisible();
    }

    void ApplyVisible()
    {
        if (surveyRoot != null) surveyRoot.SetActive(!blocked && !holding);
    }

    //끝나면 번호 띄우기 같은거~
    public void ShowMessage(string key)
    {
        messageKey = key;
        SetSurveyVisible(false);
        if (messageRoot != null) messageRoot.SetActive(true);
        if (messageText != null) messageText.text = Loc.Get(key);
    }

    public void HideMessage()
    {
        messageKey = null;
        if (messageRoot != null) messageRoot.SetActive(false);
    }

    void OnQuestion(SurveyQuestion q)
    {
        pick = -1;
        Clear();

        Transform parent = q.useRange && gridParent != null ? gridParent : listParent;
        if (gridParent != null) gridParent.gameObject.SetActive(parent == gridParent);
        listParent.gameObject.SetActive(parent == listParent);

        if (parent == gridParent && gridByTens) SetupGrid();

        for (int i = 0; i < flow.CurrentAnswers.Count; i++)
        {
            var t = Instantiate(answerPrefab, parent);
            t.gameObject.SetActive(true);
            t.group = group;
            t.SetIsOnWithoutNotify(false);
            int idx = i;
            t.onValueChanged.AddListener(on =>
            {
                if (on) pick = idx;
                else if (pick == idx) pick = -1;
                RefreshNext();
            });
            toggles.Add(t);
        }

        Redraw();
        RefreshNext();
        shownAt = Time.unscaledTime;

        if (flow.ctx.HoldUntil > Time.time) StartCoroutine(HoldCo());
    }

    //소리 다 들리고 나서 질문 보여주기~
    System.Collections.IEnumerator HoldCo()
    {
        holding = true;
        ApplyVisible();
        while (flow != null && flow.ctx.HoldUntil > Time.time) yield return null;
        holding = false;
        ApplyVisible();
        shownAt = Time.unscaledTime;
    }

    void Redraw()
    {
        if (messageKey != null && messageText != null) messageText.text = Loc.Get(messageKey);
        if (flow == null || flow.Current == null) return;

        Loc.SetToken("now", (flow.ctx.AnsweredCount + 1).ToString());
        Loc.SetToken("total", flow.MainCount.ToString());
        if (questionText != null) questionText.text = Loc.Get(flow.CurrentTextKey);
        else Debug.LogWarning("[설문] questionText 연결 안됨");
        if (progressText != null) progressText.text = Loc.Get(progressKey);

        for (int i = 0; i < toggles.Count && i < flow.CurrentAnswers.Count; i++)
        {
            SetLabel(toggles[i], flow.CurrentAnswers[i].DisplayText);
        }
    }

    //기본 Toggle은 옛날 Text라 둘다 받기
    static void SetLabel(Toggle t, string s)
    {
        var tmp = t.GetComponentInChildren<TMP_Text>(true);
        if (tmp != null) { tmp.text = s; return; }
        var legacy = t.GetComponentInChildren<Text>(true);
        if (legacy != null) { legacy.text = s; return; }
        Debug.LogWarning("[설문] 답 토글에 글자 컴포넌트 없음");
    }

    void RefreshNext()
    {
        nextButton.interactable = pick >= 0;
    }

    void OnNext()
    {
        if (flow == null || holding || pick < 0 || pick >= flow.CurrentAnswers.Count) return;
        //끝나고 루프로 새 flow 붙을 수 있어서 잡아두기~
        var f = flow;
        f.ctx.LastAnswerSeconds = Time.unscaledTime - shownAt;
        f.Answer(f.CurrentAnswers[pick]);
        if (!f.Ended) f.Next();
    }

    //세로로 10개씩 = 한 열이 10의 자리 하나~
    void SetupGrid()
    {
        var g = gridParent.GetComponent<GridLayoutGroup>();
        if (g == null) return;
        g.startAxis = GridLayoutGroup.Axis.Vertical;
        g.constraint = GridLayoutGroup.Constraint.FixedRowCount;
        g.constraintCount = 10;
    }

    void Clear()
    {
        foreach (var t in toggles) if (t != null) Destroy(t.gameObject);
        toggles.Clear();
    }
}