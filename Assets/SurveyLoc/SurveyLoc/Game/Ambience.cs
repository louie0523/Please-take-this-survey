using System.Collections;
using UnityEngine;
using UnityEngine.Audio;

//배경음(엠비언스) 하나~ 설정 BGM 볼륨 따라감, 죽기 직전 정적
public class Ambience : MonoBehaviour
{
    public AudioSource source;      //Loop 켜고 클립 넣기
    [Range(0f, 1f)] public float baseVolume = 0.6f;
    public float fadeIn = 2f;
    public float silenceFade = 0.15f;

    [Tooltip("게임 씬 바로 켰을때도 설정 볼륨 적용 (메뉴 거치면 이미 됨)")]
    public AudioMixer mixer;

    void Start()
    {
        if (mixer != null)
        {
            mixer.SetFloat("BGM", Db(PlayerPrefs.GetFloat("vol_bgm", 1f)));
            mixer.SetFloat("SFX", Db(PlayerPrefs.GetFloat("vol_sfx", 1f)));
        }
        if (source == null) return;
        source.loop = true;
        source.volume = 0f;
        source.Play();
        StartCoroutine(Fade(Target, fadeIn));
    }

    //믹서 그룹 붙어있으면 믹서가 볼륨 처리 (두번 곱하면 너무 작아짐)
    float Target => source != null && source.outputAudioMixerGroup != null
        ? baseVolume
        : baseVolume * PlayerPrefs.GetFloat("vol_bgm", 1f);

    static float Db(float v) => v <= 0.0001f ? -80f : Mathf.Log10(v) * 20f;

    //뚝 끊기 (거의 바로)
    public void Silence()
    {
        StopAllCoroutines();
        StartCoroutine(Fade(0f, silenceFade, true));
    }

    public void Resume()
    {
        StopAllCoroutines();
        if (source != null && !source.isPlaying) source.Play();
        StartCoroutine(Fade(Target, fadeIn));
    }

    IEnumerator Fade(float to, float time, bool stopAtEnd = false)
    {
        if (source == null) yield break;
        float from = source.volume, t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / Mathf.Max(0.01f, time);
            source.volume = Mathf.Lerp(from, to, t);
            yield return null;
        }
        if (stopAtEnd) source.Stop();
    }
}