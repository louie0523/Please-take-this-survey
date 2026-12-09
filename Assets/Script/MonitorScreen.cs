using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class MonitorScreen : MonoBehaviour
{
    public Camera viewCam;
    public Camera uiCam;
    public RenderTexture rt;
    public GraphicRaycaster raycaster;

    public Renderer screenRenderer;
    public Collider screenCollider; //MeshCollider여야 UV 나옴
    public string texProp = "_MainTex";
    public bool flipX = true; //머티리얼 Flip Horizontally랑 맞추기
    public bool flipY = false;

    public bool Jakdong; //컴퓨터 시점일때만 켜기

    [Header("딸깍 소리")]
    public AudioSource clickSfx;
    public AudioClip clickClip;
    public static event System.Action OnScreenClick; //괴물이 들음~

    PointerEventData ped;
    readonly List<RaycastResult> results = new List<RaycastResult>();
    GameObject hover;

    void Start()
    {
        uiCam.targetTexture = rt;
        screenRenderer.material.SetTexture(texProp, rt);

        //진짜 마우스로는 안눌리게
        raycaster.enabled = false;
        ped = new PointerEventData(EventSystem.current);
    }

    public void SetJakdong(bool on)
    {
        Jakdong = on;
        if (!on) SetHover(null);
    }

    void Update()
    {
        if (!Jakdong) return;

        if (!GetScreenUV(out Vector2 uv))
        {
            SetHover(null);
            return;
        }

        ped.position = new Vector2(uv.x * rt.width, uv.y * rt.height);
        results.Clear();
        raycaster.Raycast(ped, results);

        GameObject top = results.Count > 0 ? results[0].gameObject : null;
        SetHover(top);

        bool klik = Clicked();
        if (klik)
        {
            if (clickSfx != null && clickClip != null) clickSfx.PlayOneShot(clickClip);
            OnScreenClick?.Invoke();
        }

        if (top != null && klik)
        {
            ped.pointerPress = top;
            ExecuteEvents.ExecuteHierarchy(top, ped, ExecuteEvents.pointerClickHandler);
        }
    }

    bool GetScreenUV(out Vector2 uv)
    {
        uv = Vector2.zero;
        Ray ray = viewCam.ScreenPointToRay(MousePos());
        if (!Physics.Raycast(ray, out RaycastHit hit, 10f)) return false;
        if (hit.collider != screenCollider) return false;

        uv = hit.textureCoord;
        if (flipX) uv.x = 1f - uv.x;
        if (flipY) uv.y = 1f - uv.y;
        return true;
    }

    void SetHover(GameObject next)
    {
        if (next == hover) return;

        if (hover != null)
            ExecuteEvents.ExecuteHierarchy(hover, ped, ExecuteEvents.pointerExitHandler);

        hover = next;
        ped.pointerEnter = next;

        if (next != null)
            ExecuteEvents.ExecuteHierarchy(next, ped, ExecuteEvents.pointerEnterHandler);
    }

#if ENABLE_INPUT_SYSTEM
    bool Clicked() => Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
    Vector2 MousePos() => Mouse.current != null ? Mouse.current.position.ReadValue() : Vector2.zero;
#else
    bool Clicked() => Input.GetMouseButtonDown(0);
    Vector2 MousePos() => Input.mousePosition;
#endif
}
