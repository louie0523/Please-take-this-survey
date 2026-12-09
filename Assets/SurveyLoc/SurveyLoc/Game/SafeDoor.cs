using System.Collections;
using UnityEngine;
using UnityEngine.Events;

//설문 끝나면 금고 자동으로 열림~ 그전엔 눌러도 덜컥
public class SafeDoor : MonoBehaviour
{
    public Transform door;
    public Vector3 openEuler = new Vector3(0f, -100f, 0f);
    public float openTime = 1.2f;
    public float openDelay = 1.5f;  //감사합니다 뜨고 좀 있다가
    public ClickAction pillClick;   //열리면 켜짐

    public AudioSource sfx;         //금고 쪽 3D 소리
    public AudioClip lockedClip;
    public AudioClip unlockClip;

    public UnityEvent onOpen;
    public UnityEvent onLocked;

    public bool Yeollim { get; private set; }

    void Awake()
    {
        if (pillClick != null) pillClick.enabled = false;
    }

    //금고 ClickAction에 연결
    public void Rattle()
    {
        if (Yeollim) return;
        Play(lockedClip); //덜컥덜컥
        onLocked?.Invoke();
    }

    //MainRunner onEnd에 연결
    public void Open()
    {
        if (Yeollim) return;
        Yeollim = true;
        StartCoroutine(OpenCo());
    }

    IEnumerator OpenCo()
    {
        yield return new WaitForSeconds(openDelay);
        Play(unlockClip);

        if (door != null)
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

        if (pillClick != null) pillClick.enabled = true;
        onOpen?.Invoke();
    }

    void Play(AudioClip c)
    {
        if (sfx != null && c != null) sfx.PlayOneShot(c);
    }
}
