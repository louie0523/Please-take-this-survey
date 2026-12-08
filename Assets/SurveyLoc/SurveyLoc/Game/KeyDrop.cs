using System.Collections;
using UnityEngine;
using UnityEngine.Events;

//설문 끝나면 문 밑으로 열쇠 쓱~
public class KeyDrop : MonoBehaviour
{
    [Header("열쇠")]
    public Transform key;
    public Transform keyFrom;   //문 밖
    public Transform keyTo;     //문 안쪽 바닥
    public float slideTime = 0.8f;
    public ClickAction keyClick;

    [Header("문 밑 그림자")]
    public Transform shadow;
    public Transform shadowFrom;
    public Transform shadowTo;
    public float shadowTime = 3f;
    public float shadowStop = 1.2f; //문 앞에서 멈칫

    [Header("소리")]
    public AudioSource doorSfx;     //문 쪽에 둔 3D 소리
    public AudioClip thudClip;
    public AudioClip slideClip;
    public AudioClip pickClip;

    public float delay = 1.5f;
    public UnityEvent onDropped;
    public UnityEvent onPicked;

    public static bool HasKey { get; private set; }

    void Awake()
    {
        HasKey = false;
        if (key != null) key.gameObject.SetActive(false);
        if (shadow != null) shadow.gameObject.SetActive(false);
        if (keyClick != null) keyClick.enabled = false;
    }

    public void Drop()
    {
        StartCoroutine(DropCo());
    }

    IEnumerator DropCo()
    {
        yield return new WaitForSeconds(delay);

        //그림자 문앞까지
        if (shadow != null)
        {
            shadow.gameObject.SetActive(true);
            Vector3 mid = Vector3.Lerp(shadowFrom.position, shadowTo.position, 0.5f);
            yield return Move(shadow, shadowFrom.position, mid, shadowTime * 0.5f);
        }

        Play(thudClip);
        yield return new WaitForSeconds(shadowStop * 0.5f);

        if (key != null)
        {
            key.gameObject.SetActive(true);
            Play(slideClip);
            yield return Move(key, keyFrom.position, keyTo.position, slideTime);
            key.rotation = keyTo.rotation;
        }
        if (keyClick != null) keyClick.enabled = true;
        onDropped?.Invoke();

        yield return new WaitForSeconds(shadowStop * 0.5f);

        //그림자 가버림
        if (shadow != null)
        {
            yield return Move(shadow, shadow.position, shadowTo.position, shadowTime * 0.5f);
            shadow.gameObject.SetActive(false);
        }
    }

    public void PickUp()
    {
        HasKey = true;
        if (key != null) key.gameObject.SetActive(false);
        Play(pickClip);
        onPicked?.Invoke();
    }

    IEnumerator Move(Transform t, Vector3 a, Vector3 b, float time)
    {
        float g = 0f;
        while (g < time)
        {
            g += Time.deltaTime;
            float e = Mathf.SmoothStep(0f, 1f, g / time);
            t.position = Vector3.Lerp(a, b, e);
            yield return null;
        }
        t.position = b;
    }

    void Play(AudioClip c)
    {
        if (doorSfx != null && c != null) doorSfx.PlayOneShot(c);
    }
}
