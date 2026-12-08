using System.Collections;
using UnityEngine;
using UnityEngine.Events;

//열쇠 있으면 금고 열림~
public class SafeDoor : MonoBehaviour
{
    public Transform door;
    public Vector3 openEuler = new Vector3(0f, -100f, 0f);
    public float openTime = 1.2f;
    public ClickAction pillClick; //열리면 켜짐

    public AudioSource sfx;
    public AudioClip lockedClip;
    public AudioClip unlockClip;

    public UnityEvent onOpen;
    public UnityEvent onLocked;

    public bool Yeollim { get; private set; }

    void Awake()
    {
        if (pillClick != null) pillClick.enabled = false;
    }

    public void TryOpen()
    {
        if (Yeollim) return;

        if (!KeyDrop.HasKey)
        {
            Play(lockedClip); //덜컥덜컥
            onLocked?.Invoke();
            return;
        }

        Yeollim = true;
        Play(unlockClip);
        StartCoroutine(OpenCo());
    }

    IEnumerator OpenCo()
    {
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
