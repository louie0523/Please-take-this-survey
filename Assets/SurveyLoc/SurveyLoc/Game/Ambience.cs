using System.Collections;
using UnityEngine;

//배경음(엠비언스) 하나~ 설정 BGM 볼륨 따라감, 죽기 직전 정적
public class Ambience : MonoBehaviour
{
    public AudioSource source;      //Loop 켜고 클립 넣기
    [Range(0f, 1f)] public float baseVolume = 0.6f;
    public float fadeIn = 2f;
    public float silenceFade = 0.15f;

    void Start()
    {
        if (source == null) return;
        source.loop = true;
        source.volume = 0f;
        source.Play();
        StartCoroutine(Fade(Target, fadeIn));
    }

    float Target => baseVolume * PlayerPrefs.GetFloat("vol_bgm", 1f);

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
