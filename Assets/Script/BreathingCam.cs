using UnityEngine;

public class BreathingCam : MonoBehaviour
{
    public float breathSpeed = 0.25f;
    public float breathSize = 0.006f;
    public float shake = 0.5f;

    [Range(0f, 1f)] public float gongpo = 0f; //괴물 가까우면 올리기
    public float gongpoSpeedMul = 3f;
    public float gongpoShakeMul = 3f;

    float scale = 1f;
    float targetScale = 1f;
    float sum_wisang;
    float seed;

    void Awake()
    {
        seed = Random.value * 100f;
    }

    public void SetScale(float s)
    {
        targetScale = s;
    }

    void Update()
    {
        scale = Mathf.MoveTowards(scale, targetScale, Time.deltaTime * 2f);

        //속도 바뀌어도 안튀게 위상 누적
        float speed = breathSpeed * Mathf.Lerp(1f, gongpoSpeedMul, gongpo);
        sum_wisang += Time.deltaTime * speed * Mathf.PI * 2f;
        if (sum_wisang > Mathf.PI * 2f) sum_wisang -= Mathf.PI * 2f;

        float amount = shake * Mathf.Lerp(1f, gongpoShakeMul, gongpo) * scale;
        float nt = Time.time * 0.35f * Mathf.Lerp(1f, 2f, gongpo);
        float rx = (Mathf.PerlinNoise(seed, nt) - 0.5f) * 2f * amount;
        float ry = (Mathf.PerlinNoise(nt, seed) - 0.5f) * 2f * amount;

        float y = Mathf.Sin(sum_wisang) * breathSize * scale;

        transform.localPosition = new Vector3(0f, y, 0f);
        transform.localRotation = Quaternion.Euler(rx - y * 30f, ry, 0f);
    }
}
