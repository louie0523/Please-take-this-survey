using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

//금고 키패드~ 번호는 시작할때 랜덤
public class SafeLock : MonoBehaviour
{
    public TMP_Text display;
    public Button[] digitButtons = new Button[10]; //0~9 순서대로
    public Button backButton;

    public Transform door;
    public Vector3 openEuler = new Vector3(0f, -100f, 0f);
    public float openTime = 1.2f;

    public AudioSource sfx;
    public AudioClip pressClip;
    public AudioClip wrongClip;
    public AudioClip openClip;

    public UnityEvent onOpen;
    public UnityEvent onWrong;

    public string Code { get; private set; }
    public bool Yeollim { get; private set; }

    string input = "";
    bool busy;

    void Awake()
    {
        Code = Random.Range(0, 10000).ToString("D4");
        Loc.SetToken("code", Code);

        for (int i = 0; i < digitButtons.Length; i++)
        {
            if (digitButtons[i] == null) continue;
            int d = i;
            digitButtons[i].onClick.AddListener(() => Press(d));
        }
        if (backButton != null) backButton.onClick.AddListener(Back);
        Refresh();
    }

    public void Press(int d)
    {
        if (Yeollim || busy || input.Length >= 4) return;
        input += d;
        Play(pressClip);
        Refresh();
        if (input.Length == 4) Check();
    }

    public void Back()
    {
        if (Yeollim || busy || input.Length == 0) return;
        input = input.Substring(0, input.Length - 1);
        Refresh();
    }

    void Check()
    {
        if (input == Code)
        {
            Yeollim = true;
            Play(openClip);
            if (door != null) StartCoroutine(OpenDoor());
            onOpen?.Invoke();
        }
        else
        {
            Play(wrongClip);
            onWrong?.Invoke();
            StartCoroutine(Wrong());
        }
    }

    IEnumerator Wrong()
    {
        busy = true;
        yield return new WaitForSeconds(0.6f);
        input = "";
        busy = false;
        Refresh();
    }

    IEnumerator OpenDoor()
    {
        Quaternion a = door.localRotation;
        Quaternion b = a * Quaternion.Euler(openEuler);
        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / openTime;
            float e = 1f - (1f - t) * (1f - t);
            door.localRotation = Quaternion.Slerp(a, b, Mathf.Clamp01(e));
            yield return null;
        }
    }

    void Refresh()
    {
        if (display != null) display.text = input.PadRight(4, '_');
    }

    void Play(AudioClip c)
    {
        if (sfx != null && c != null) sfx.PlayOneShot(c);
    }
}
