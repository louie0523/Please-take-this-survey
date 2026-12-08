using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

//인간이 맞습니까? 시간 날리기용~
public class CaptchaScreen : MonoBehaviour
{
    public SurveyScreen survey;
    public GameObject root;
    public TMP_Text titleText;
    public TMP_Text promptText;
    public Button[] cells = new Button[9]; //자식에 Check 오브젝트
    public string checkChildName = "Check";
    public Button verifyButton;

    public List<CaptchaPuzzle> puzzles = new List<CaptchaPuzzle>();
    public int passNeed = 2;

    public AudioSource sfx;
    public AudioClip failClip;
    public UnityEvent onPass;

    readonly bool[] answer = new bool[9];
    readonly bool[] picked = new bool[9];
    CaptchaPuzzle cur;
    int passed;

    public bool IsOpen => root != null && root.activeSelf;

    void Awake()
    {
        root.SetActive(false);
        for (int i = 0; i < cells.Length; i++)
        {
            int idx = i;
            cells[i].onClick.AddListener(() => Pick(idx));
        }
        verifyButton.onClick.AddListener(Verify);
    }

    void OnEnable() => Loc.OnLangChanged += RedrawText;
    void OnDisable() => Loc.OnLangChanged -= RedrawText;

    public void Open()
    {
        if (puzzles.Count == 0)
        {
            Debug.LogWarning("[캡차] 퍼즐 없음");
            return;
        }
        passed = 0;
        root.SetActive(true);
        if (survey != null) survey.SetSurveyVisible(false);
        NewRound();
    }

    void NewRound()
    {
        cur = puzzles[Random.Range(0, puzzles.Count)];
        RedrawText();

        int n = Mathf.Clamp(Random.Range(cur.minTargets, cur.maxTargets + 1), 1, cells.Length);
        var pool = new List<(Sprite s, bool t)>();
        Fill(pool, cur.targets, n, true);
        Fill(pool, cur.others, cells.Length - n, false);
        Shuffle(pool);

        for (int i = 0; i < cells.Length; i++)
        {
            bool has = i < pool.Count;
            if (cells[i].image != null) cells[i].image.sprite = has ? pool[i].s : null;
            answer[i] = has && pool[i].t;
            picked[i] = false;
            SetCheck(i, false);
        }
    }

    static void Fill(List<(Sprite, bool)> pool, List<Sprite> src, int count, bool isTarget)
    {
        if (src == null || src.Count == 0) return;
        var copy = new List<Sprite>(src);
        Shuffle(copy);
        for (int i = 0; i < count; i++) pool.Add((copy[i % copy.Count], isTarget)); //모자라면 중복~
    }

    static void Shuffle<T>(List<T> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
    }

    void RedrawText()
    {
        if (cur == null) return;
        if (titleText != null) titleText.text = Loc.Get("captcha.title");
        if (promptText != null) promptText.text = Loc.Get(cur.promptKey);
    }

    void Pick(int i)
    {
        picked[i] = !picked[i];
        SetCheck(i, picked[i]);
    }

    void SetCheck(int i, bool on)
    {
        var c = cells[i].transform.Find(checkChildName);
        if (c != null) c.gameObject.SetActive(on);
    }

    void Verify()
    {
        for (int i = 0; i < cells.Length; i++)
        {
            if (picked[i] == answer[i]) continue;
            if (sfx != null && failClip != null) sfx.PlayOneShot(failClip);
            NewRound();
            return;
        }

        passed++;
        if (passed < passNeed)
        {
            NewRound();
            return;
        }

        root.SetActive(false);
        if (survey != null) survey.SetSurveyVisible(true);
        onPass?.Invoke();
    }
}
