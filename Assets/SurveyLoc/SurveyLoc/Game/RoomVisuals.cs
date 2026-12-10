using System.Collections;
using TMPro;
using UnityEngine;

//내 방 정보대로 벽, 번호판, 조명 바꾸기~
public class RoomVisuals : MonoBehaviour
{
    [Header("벽 (wall 값 순서: 콘크리트 타일 철판 나무)")]
    public Renderer[] walls;
    public Material[] wallMats = new Material[4];

    [Header("방 번호판")]
    public TMP_Text[] numberTexts;
    public string numberFormat = "ROOM {0}";

    [Header("조명 (light 값 순서: 빨 파 흰 초)")]
    public Light[] lights;
    public Color[] lightColors =
    {
        new Color(1f, 0.25f, 0.25f),
        new Color(0.3f, 0.45f, 1f),
        new Color(1f, 1f, 0.95f),
        new Color(0.35f, 1f, 0.4f),
    };

    [Header("조명 깜빡 (설문 light_flicker)")]
    public SurveyRunner runner;
    public float flickerOff = 0.6f;     //완전히 꺼져있는 시간
    public AudioSource flickerSfx;
    public AudioClip flickerClip;       //지직 (없어도 됨)
    public Renderer[] lampRenderers;    //전등 갓 같은거 (발광 머티리얼이면 같이 꺼짐)

    void Awake()
    {
        if (runner != null) runner.On("light_flicker", _ => Flicker());
    }

    public void Flicker()
    {
        StopAllCoroutines();
        StartCoroutine(FlickerCo());
    }

    IEnumerator FlickerCo()
    {
        if (flickerSfx != null && flickerClip != null) flickerSfx.PlayOneShot(flickerClip);

        //파박 → 꺼짐 → 파박 → 켜짐
        float[] pattern = { 0.05f, 0.08f, 0.04f, 0.1f };
        for (int i = 0; i < pattern.Length; i++)
        {
            SetLights(i % 2 == 1);
            yield return new WaitForSeconds(pattern[i]);
        }
        SetLights(false);
        yield return new WaitForSeconds(flickerOff);
        SetLights(true);
        yield return new WaitForSeconds(0.05f);
        SetLights(false);
        yield return new WaitForSeconds(0.07f);
        SetLights(true);
    }

    public void SetLights(bool on)
    {
        foreach (var li in lights) if (li != null) li.enabled = on;
        if (lampRenderers != null) foreach (var r in lampRenderers) if (r != null) r.enabled = on;
    }

    public void Apply(SurveyRunner.Room room)
    {
        if (room == null) return;

        if (room.stats.TryGetValue("wall", out int w) && w < wallMats.Length && wallMats[w] != null)
            foreach (var r in walls) if (r != null) r.sharedMaterial = wallMats[w];

        foreach (var t in numberTexts) if (t != null) t.text = string.Format(numberFormat, room.number);

        if (room.stats.TryGetValue("light", out int l) && l < lightColors.Length)
            foreach (var li in lights) if (li != null) li.color = lightColors[l];
    }
}
