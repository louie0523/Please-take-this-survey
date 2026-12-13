using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

//게임 시작 컷씬~ 벽 → 번호 → 조명 순으로 비추고 자막
public class CutsceneDirector : MonoBehaviour
{
    [Serializable]
    public class Shot
    {
        public ViewPoint view;
        public string textKey;   //"cut.wall" 같은거, {wall} {room} {light} 토큰
        public float hold = 2.5f;
    }

    public ViewCameraController rig;
    public SurveyRunner mainRunner;
    public RoomVisuals room;
    public TMP_Text caption;           //HUD 자막
    public float charsPerSec = 14f;    //타자 속도
    public AudioSource sfx;
    public AudioClip typeClip;

    public List<Shot> shots = new List<Shot>();
    public ViewPoint endView;          //VP_컴퓨터
    public bool playOnStart;           //게임 씬 따로면 켜기

    [Header("스킵")]
    public bool spaceNext = true;      //스페이스 = 바로 다음 장면
    public bool escSkipAll = true;     //ESC/엔터 = 컷씬 통째로 스킵
    public GameObject skipHint;        //"SPACE 다음 / ESC 건너뛰기" 같은 안내 (없어도 됨)

    bool running, nextPressed, skipAll;

    public UnityEvent onStart;
    public UnityEvent onDone;

    void Awake()
    {
        if (caption != null) caption.text = "";
    }

    void Start()
    {
        if (playOnStart) Play();
    }

    public void Play()
    {
        StartCoroutine(Run());
    }

    void Update()
    {
        if (!running) return;
        if (spaceNext && PressedNext()) nextPressed = true;
        if (escSkipAll && PressedSkip()) skipAll = true;
    }

    //기다리다가 스페이스면 바로 넘어감~
    IEnumerator Wait(float t)
    {
        while (t > 0f && !nextPressed && !skipAll) { t -= Time.deltaTime; yield return null; }
    }

    IEnumerator Run()
    {
        rig.Ipryeok_makgi = true;
        running = true;
        nextPressed = skipAll = false;
        if (skipHint != null) skipHint.SetActive(true);

        if (mainRunner.MyRoom == null) mainRunner.MakeRooms();
        var my = mainRunner.MyRoom;
        if (room != null) room.Apply(my);

        Loc.SetToken("room", my.number.ToString());
        if (my.stats.TryGetValue("wall", out int w)) Loc.SetToken("wall", Loc.Get("wall." + w));
        if (my.stats.TryGetValue("light", out int l)) Loc.SetToken("light", Loc.Get("light." + l));

        onStart?.Invoke();

        foreach (var s in shots)
        {
            if (skipAll) break;
            nextPressed = false;
            if (s.view != null)
            {
                rig.Gangje_Dolgi(s.view);
                yield return Wait(s.view.moveTime);
            }
            if (!nextPressed && !skipAll) yield return Type(Loc.Get(s.textKey));
            if (!nextPressed && !skipAll) yield return Wait(s.hold);
            if (caption != null) caption.text = "";
        }

        if (caption != null) caption.text = "";
        if (skipHint != null) skipHint.SetActive(false);
        running = false;

        if (endView != null)
        {
            if (skipAll) rig.Gangje_Dolgi(endView, 0.3f);
            else rig.Gangje_Dolgi(endView);
            yield return new WaitForSeconds((skipAll ? 0.3f : endView.moveTime) + 0.2f);
        }

        mainRunner.Begin();
        rig.Ipryeok_makgi = false;
        onDone?.Invoke();
    }

    IEnumerator Type(string text)
    {
        if (caption == null) yield break;
        caption.text = text;
        caption.maxVisibleCharacters = 0;
        caption.ForceMeshUpdate();
        int total = caption.textInfo.characterCount;

        for (int i = 1; i <= total; i++)
        {
            caption.maxVisibleCharacters = i;
            if (sfx != null && typeClip != null && i % 2 == 0) sfx.PlayOneShot(typeClip, 0.5f);
            yield return Wait(1f / Mathf.Max(1f, charsPerSec));
            if (nextPressed || skipAll) break;
        }
        caption.maxVisibleCharacters = 99999;
    }

#if ENABLE_INPUT_SYSTEM
    static bool PressedNext() => Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame
        || Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
    static bool PressedSkip() => Keyboard.current != null && (Keyboard.current.escapeKey.wasPressedThisFrame || Keyboard.current.enterKey.wasPressedThisFrame);
#else
    static bool PressedNext() => Input.GetKeyDown(KeyCode.Space) || Input.GetMouseButtonDown(0);
    static bool PressedSkip() => Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.Return);
#endif
}