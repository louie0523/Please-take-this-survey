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

    [System.Serializable]
    public class GlitchProp
    {
        public string name;     //셰이더 속성 이름 (_NoiseIntensity 같은거)
        public float normal;
        public float glitch;
    }

    [Header("지직 (괴물 문앞)")]
    public GlitchProp[] glitchProps =
    {
        new GlitchProp { name = "_NoiseIntensity", normal = 0.139f, glitch = 0.6f },
        new GlitchProp { name = "_GlitchFlashIntensity", normal = 0.05f, glitch = 0.5f },
        new GlitchProp { name = "_ScreenJitterIntensity", normal = 0.005f, glitch = 0.03f },
    };
    public float glitchSpeed = 3f;

    float glitch;
    float glitchTarget;
    Material mat;

    bool glitchAsked;
    bool glitchForced;

    public void SetGlitch(bool on)
    {
        glitchAsked = on;
        glitchTarget = glitchAsked || glitchForced ? 1f : 0f;
    }

    //에러 다 찼을때 같은거 (괴물쪽에서 꺼도 계속 지직)
    public void ForceGlitch(bool on)
    {
        glitchForced = on;
        glitchTarget = glitchAsked || glitchForced ? 1f : 0f;
    }

    PointerEventData ped;
    readonly List<RaycastResult> results = new List<RaycastResult>();
    GameObject hover;

    void Start()
    {
        uiCam.targetTexture = rt;
        mat = screenRenderer.material;
        mat.SetTexture(texProp, rt);
        foreach (var g in glitchProps)
            if (!mat.HasProperty(g.name)) Debug.LogWarning("[모니터] 셰이더에 " + g.name + " 없음. 머티리얼 인스펙터 Debug 모드에서 이름 확인");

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
        UpdateGlitch();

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

    void UpdateGlitch()
    {
        if (mat == null || (glitch == glitchTarget && glitch == 0f)) return;
        glitch = Mathf.MoveTowards(glitch, glitchTarget, Time.deltaTime * glitchSpeed);
        float k = glitch * (glitch > 0f ? Random.Range(0.6f, 1f) : 1f); //지직지직 흔들리게
        foreach (var g in glitchProps)
            if (mat.HasProperty(g.name)) mat.SetFloat(g.name, Mathf.Lerp(g.normal, g.glitch, k));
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