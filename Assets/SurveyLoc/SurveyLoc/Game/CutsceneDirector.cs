using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;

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

    IEnumerator Run()
    {
        rig.Ipryeok_makgi = true;

        if (mainRunner.MyRoom == null) mainRunner.MakeRooms();
        var my = mainRunner.MyRoom;
        if (room != null) room.Apply(my);

        Loc.SetToken("room", my.number.ToString());
        if (my.stats.TryGetValue("wall", out int w)) Loc.SetToken("wall", Loc.Get("wall." + w));
        if (my.stats.TryGetValue("light", out int l)) Loc.SetToken("light", Loc.Get("light." + l));

        onStart?.Invoke();

        foreach (var s in shots)
        {
            if (s.view != null)
            {
                rig.Gangje_Dolgi(s.view);
                yield return new WaitForSeconds(s.view.moveTime);
            }
            yield return Type(Loc.Get(s.textKey));
            yield return new WaitForSeconds(s.hold);
            if (caption != null) caption.text = "";
        }

        if (endView != null)
        {
            rig.Gangje_Dolgi(endView);
            yield return new WaitForSeconds(endView.moveTime + 0.2f);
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
            yield return new WaitForSeconds(1f / Mathf.Max(1f, charsPerSec));
        }
        caption.maxVisibleCharacters = 99999;
    }
}
