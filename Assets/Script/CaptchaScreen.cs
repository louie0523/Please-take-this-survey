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
    public Button[] cells = new Button[9]; //자식에 Check 오브젝트. 순서 = 왼쪽 위부터 0 1 2 / 3 4 5 / 6 7 8
    public string checkChildName = "Check";
    public Button verifyButton;

    public List<CaptchaPuzzle> puzzles = new List<CaptchaPuzzle>(); //넣은 순서대로, 한번 나온건 다시 안나옴
    public int passNeed = 2;

    [Header("퍼즐 다 씀 → 강제 경보")]
    public SurveyRunner runner;              //MainRunner
    public string doneKey = "captcha.fail";  //확인 결과: 사람인지 불분명...
    public float doneHold = 3f;              //이 글 보여주고 경보

    int nextPuzzle;
    public bool AllUsed => nextPuzzle >= puzzles.Count;

    public AudioSource sfx;
    public AudioClip failClip;
    public UnityEvent onPass;

    readonly bool[] answer = new bool[9];
    readonly bool[] picked = new bool[9];
    CaptchaPuzzle cur;
    public bool samePrompt = true; //문구 전부 captcha.p 로 통일
    readonly Dictionary<Sprite, Sprite[]> splitCache = new Dictionary<Sprite, Sprite[]>();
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
        if (AllUsed) return; //다 했으면 더 안나옴
        passed = 0;
        root.SetActive(true);
        if (survey != null) survey.SetSurveyVisible(false);
        NewRound();
    }

    void NewRound()
    {
        if (AllUsed) { RunDone(); return; }
        cur = puzzles[nextPuzzle++]; //순서대로~
        RedrawText();

        //한장 쪼개기~
        if (cur.IsSplit)
        {
            var parts = Split(cur.whole);
            for (int i = 0; i < cells.Length; i++)
            {
                if (cells[i].image != null) cells[i].image.sprite = i < 9 ? parts[i] : null;
                answer[i] = i < 9 && cur.answerCells[i];
                picked[i] = false;
                SetCheck(i, false);
            }
            return;
        }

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

    //큰 사진 → 9조각 (위줄부터)
    Sprite[] Split(Sprite s)
    {
        if (splitCache.TryGetValue(s, out var got)) return got;
        var r = s.textureRect;
        float w = r.width / 3f, h = r.height / 3f;
        var parts = new Sprite[9];
        for (int i = 0; i < 9; i++)
        {
            int col = i % 3, row = i / 3;
            var sub = new Rect(r.x + col * w, r.y + (2 - row) * h, w, h); //텍스처는 아래가 0이라 뒤집기
            parts[i] = Sprite.Create(s.texture, sub, new Vector2(0.5f, 0.5f), s.pixelsPerUnit);
        }
        splitCache[s] = parts;
        return parts;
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
        if (promptText != null) promptText.text = Loc.Get(samePrompt || string.IsNullOrEmpty(cur.promptKey) ? "captcha.p" : cur.promptKey);
    }

    //root에 이 스크립트 붙어있으면 꺼질때 코루틴 죽어서 runner로 돌림~
    void RunDone()
    {
        MonoBehaviour host = runner != null ? runner : (MonoBehaviour)this;
        host.StartCoroutine(Done());
    }

    //퍼즐 다 씀 → "사람인지 불분명" → 강제 MISMATCH
    System.Collections.IEnumerator Done()
    {
        root.SetActive(false);
        if (survey != null) survey.ShowMessage(doneKey);
        yield return new WaitForSeconds(doneHold);
        if (runner != null) runner.ForceAlarm("captcha", doneKey);
        else Debug.LogWarning("[캡차] runner 비었음 → 경보 못냄");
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
        if (AllUsed) { RunDone(); return; } //마지막 퍼즐까지 끝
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