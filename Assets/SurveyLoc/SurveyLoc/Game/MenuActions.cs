using UnityEngine;
using UnityEngine.Audio;

//메뉴 이벤트 이름으로 알아서 받음~ 인스펙터 events에 안넣어도 됨
public class MenuActions : MonoBehaviour
{
    public SurveyRunner menuRunner;
    public SurveyRunner mainRunner;
    public CutsceneDirector cutscene;   //있으면 컷씬 → 본설문, 없으면 바로 본설문
    public SurveyScreen screen;

    [Header("게임 규칙 (itch 페이지)")]
    public string rulesUrl = "";

    [Header("볼륨 (믹서 있으면 믹서, 없으면 소스 직접)")]
    public AudioMixer mixer;
    public string bgmParam = "BGM";
    public string sfxParam = "SFX";
    public AudioSource[] bgmSources;
    public AudioSource[] sfxSources;

    public static float BgmVol = 1f;
    public static float SfxVol = 1f;

    void Awake()
    {
        BgmVol = PlayerPrefs.GetFloat("vol_bgm", 1f);
        SfxVol = PlayerPrefs.GetFloat("vol_sfx", 1f);

        menuRunner.On("play", _ => Play());
        menuRunner.On("rules", _ => OpenRules());
        menuRunner.On("quit", _ => Quit());
        menuRunner.On("volume_bgm", v => SetBgm(v / 100f));
        menuRunner.On("volume_sfx", v => SetSfx(v / 100f));
        menuRunner.On("screen", v => SetScreen(v == 0));
    }

    void Start()
    {
        ApplyVolume();
    }

    void Play()
    {
        menuRunner.Stop();
        if (cutscene != null) cutscene.Play();
        else mainRunner.Begin();
    }

    void OpenRules()
    {
        if (string.IsNullOrEmpty(rulesUrl))
        {
            Debug.LogWarning("[메뉴] rulesUrl 비어있음");
            return;
        }
        Application.OpenURL(rulesUrl);
    }

    void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#elif UNITY_WEBGL
        //웹은 못닫음~
        menuRunner.Stop();
        if (screen != null) screen.ShowMessage("menu.quit_web");
#else
        Application.Quit();
#endif
    }

    void SetBgm(float v)
    {
        BgmVol = v;
        PlayerPrefs.SetFloat("vol_bgm", v);
        ApplyVolume();
    }

    void SetSfx(float v)
    {
        SfxVol = v;
        PlayerPrefs.SetFloat("vol_sfx", v);
        ApplyVolume();
    }

    void ApplyVolume()
    {
        if (mixer != null)
        {
            mixer.SetFloat(bgmParam, ToDb(BgmVol));
            mixer.SetFloat(sfxParam, ToDb(SfxVol));
            return;
        }
        if (bgmSources != null) foreach (var s in bgmSources) if (s != null) s.volume = BgmVol;
        if (sfxSources != null) foreach (var s in sfxSources) if (s != null) s.volume = SfxVol;
    }

    static float ToDb(float v) => v <= 0.0001f ? -80f : Mathf.Log10(v) * 20f;

    void SetScreen(bool full)
    {
        Screen.fullScreen = full;
    }
}
