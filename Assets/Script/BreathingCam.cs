using UnityEngine;

public class BreathingCam : MonoBehaviour
{
    public float breathSpeed = 0.25f;
    public float breathSize = 0.006f;
    public float shake = 0.5f;

    [Range(0f, 1f)] public float gongpo = 0f; //괴물 가까우면 올리기
    public float gongpoSpeedMul = 3f;
    public float gongpoShakeMul = 3f;

    [Header("패닉 (문 덜컥일때 거칠게)")]
    [Range(0f, 1f)] public float panic = 0f; //괴물이 올림
    public float panicSpeedMul = 2f;        //공포 위에 더 빨라짐
    public float gaspSize = 0.012f;         //헉 하고 들이쉬는 크기
    public float tremble = 0.6f;            //덜덜 (도)

    [Header("숨소리 (없어도 됨)")]
    public AudioSource breathSource;        //거친 숨 루프, 2D
    public float breathMaxVol = 0.8f;
    [Range(0f, 1f)] public float breathFromGongpo = 0.25f; //공포만으로도 살짝 들림

    float gasp, nextGasp, hush;

    float scale = 1f;
    float targetScale = 1f;
    float sum_wisang;
    float seed;

    void Awake()
    {
        seed = Random.value * 100f;
    }

    //불 꺼질때 숨 멈춤~ (헙)
    public void Hush(float seconds = 99f)
    {
        hush = Time.time + seconds;
        panic = 0f;
        gongpo = 0f;
    }

    public void SetScale(float s)
    {
        targetScale = s;
    }

    void Update()
    {
        scale = Mathf.MoveTowards(scale, targetScale, Time.deltaTime * 2f);

        //속도 바뀌어도 안튀게 위상 누적
        float speed = breathSpeed * Mathf.Lerp(1f, gongpoSpeedMul, gongpo) * Mathf.Lerp(1f, panicSpeedMul, panic);
        if (Time.time < hush) speed *= 0.1f;

        //헉... 불규칙하게 들이쉼
        if (panic > 0.2f && Time.time >= nextGasp)
        {
            gasp = 1f;
            nextGasp = Time.time + Random.Range(0.35f, 1.2f) / Mathf.Max(0.3f, panic);
        }
        gasp = Mathf.MoveTowards(gasp, 0f, Time.deltaTime * 4f);
        sum_wisang += Time.deltaTime * speed * Mathf.PI * 2f;
        if (sum_wisang > Mathf.PI * 2f) sum_wisang -= Mathf.PI * 2f;

        float amount = shake * Mathf.Lerp(1f, gongpoShakeMul, gongpo) * scale;
        float nt = Time.time * 0.35f * Mathf.Lerp(1f, 2f, gongpo);
        float rx = (Mathf.PerlinNoise(seed, nt) - 0.5f) * 2f * amount;
        float ry = (Mathf.PerlinNoise(nt, seed) - 0.5f) * 2f * amount;

        float y = Mathf.Sin(sum_wisang) * breathSize * scale * (1f + panic * 0.6f);
        y += gasp * gasp * gaspSize * panic * scale;

        //덜덜
        float tr = tremble * panic * scale;
        rx += (Mathf.PerlinNoise(seed + 7f, Time.time * 18f) - 0.5f) * 2f * tr;
        ry += (Mathf.PerlinNoise(Time.time * 18f, seed + 3f) - 0.5f) * 2f * tr;

        transform.localPosition = new Vector3(0f, y, 0f);
        transform.localRotation = Quaternion.Euler(rx - y * 30f, ry, 0f);

        //숨소리
        if (breathSource != null)
        {
            float v = Time.time < hush ? 0f : Mathf.Max(gongpo * breathFromGongpo, panic) * breathMaxVol;
            breathSource.volume = Mathf.MoveTowards(breathSource.volume, v, Time.deltaTime * (Time.time < hush ? 8f : 1.5f));
            breathSource.pitch = Mathf.Lerp(1f, 1.3f, panic);
            if (breathSource.volume > 0.01f && !breathSource.isPlaying) breathSource.Play();
            else if (breathSource.volume <= 0.01f && breathSource.isPlaying) breathSource.Stop();
        }
    }
}