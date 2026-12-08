using System;
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class ViewCameraController : MonoBehaviour
{
    public Camera cam;
    public BreathingCam breathing;
    public ViewPoint startView;
    public LayerMask clickLayer = ~0;
    public float clickDistance = 20f;

    public ViewPoint Current { get; private set; }
    public bool Idongjung { get; private set; }
    public bool Ipryeok_makgi; //컷씬 같은거 할때

    public event Action<ViewPoint> OnViewChanged;

    Coroutine moveCo;

    void Awake()
    {
        if (cam == null) cam = GetComponentInChildren<Camera>();
        if (breathing == null) breathing = GetComponentInChildren<BreathingCam>();
    }

    void Start()
    {
        if (startView != null) Snap(startView);
    }

    void Update()
    {
        if (Idongjung || Ipryeok_makgi || Current == null) return;

        if (ExitPressed() && Current.exitView != null)
        {
            GoTo(Current.exitView);
            return;
        }

        //뒤돌기 없으면 나가기로~
        if (TurnPressed())
        {
            ViewPoint next = Current.backView != null ? Current.backView : Current.exitView;
            if (next != null)
            {
                GoTo(next);
                return;
            }
        }

        if (Clicked() && !OverUI())
        {
            Ray ray = cam.ScreenPointToRay(MousePos());
            if (Physics.Raycast(ray, out RaycastHit hit, clickDistance, clickLayer))
            {
                var act = hit.collider.GetComponentInParent<ClickAction>();
                if (act != null && act.Nureul_su_inna(Current))
                {
                    act.Click();
                    return;
                }

                var t = hit.collider.GetComponentInParent<ClickTarget>();
                if (t != null && t.Nureul_su_inna(Current)) GoTo(t.target);
            }
        }
    }

    public void TurnAround()
    {
        if (Idongjung || Ipryeok_makgi || Current == null || Current.backView == null) return;
        GoTo(Current.backView);
    }

    public void GoTo(ViewPoint v)
    {
        if (v == null || v == Current || Idongjung) return;
        moveCo = StartCoroutine(Move(v, v.moveTime));
    }

    //소리 이벤트 강제 뒤돌기용~
    public void Gangje_Dolgi(ViewPoint v, float time = -1f)
    {
        if (v == null) return;
        if (moveCo != null) StopCoroutine(moveCo);
        Idongjung = false;
        moveCo = StartCoroutine(Move(v, time < 0f ? v.moveTime : time));
    }

    public void Snap(ViewPoint v)
    {
        if (v == null) return;
        if (moveCo != null) StopCoroutine(moveCo);
        if (Current != null && Current != v)
        {
            Current.SetUI(false);
            Current.onLeave?.Invoke();
        }

        transform.SetPositionAndRotation(v.transform.position, v.transform.rotation);
        cam.fieldOfView = v.fov;
        if (breathing != null) breathing.SetScale(v.sumswigi_baeyul);
        Arrive(v);
    }

    IEnumerator Move(ViewPoint v, float time)
    {
        Idongjung = true;
        if (Current != null)
        {
            Current.SetUI(false);
            Current.onLeave?.Invoke();
        }
        if (breathing != null) breathing.SetScale(v.sumswigi_baeyul);

        Vector3 p0 = transform.position;
        Quaternion r0 = transform.rotation;
        float f0 = cam.fieldOfView;
        float elapsed = 0f;

        while (elapsed < time)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / time);
            float e = t * t * (3f - 2f * t);

            transform.SetPositionAndRotation(
                Vector3.Lerp(p0, v.transform.position, e),
                Quaternion.Slerp(r0, v.transform.rotation, e));
            cam.fieldOfView = Mathf.Lerp(f0, v.fov, e);
            yield return null;
        }

        transform.SetPositionAndRotation(v.transform.position, v.transform.rotation);
        cam.fieldOfView = v.fov;
        Arrive(v);
    }

    void Arrive(ViewPoint v)
    {
        Current = v;
        Idongjung = false;
        moveCo = null;
        v.SetUI(true);
        v.onArrive?.Invoke();
        OnViewChanged?.Invoke(v);
    }

    bool OverUI()
    {
        return EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
    }

#if ENABLE_INPUT_SYSTEM
    bool Clicked() => Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
    bool ExitPressed() =>
        (Mouse.current != null && Mouse.current.rightButton.wasPressedThisFrame) ||
        (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame);
    Vector2 MousePos() => Mouse.current != null ? Mouse.current.position.ReadValue() : Vector2.zero;
    bool TurnPressed() => Keyboard.current != null &&
        (Keyboard.current.sKey.wasPressedThisFrame || Keyboard.current.spaceKey.wasPressedThisFrame);
#else
    bool TurnPressed() => Input.GetKeyDown(KeyCode.S) || Input.GetKeyDown(KeyCode.Space);
    bool Clicked() => Input.GetMouseButtonDown(0);
    bool ExitPressed() => Input.GetMouseButtonDown(1) || Input.GetKeyDown(KeyCode.Escape);
    Vector2 MousePos() => Input.mousePosition;
#endif
}
