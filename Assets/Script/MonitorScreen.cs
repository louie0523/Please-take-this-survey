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

    [Header("휜 화면 클릭 보정")]
    [Tooltip("메쉬 UV에서 화면이 차지하는 범위 (컴포넌트 ⋮ → UV 범위 읽기)")]
    public Vector2 uvMin = Vector2.zero;
    public Vector2 uvMax = Vector2.one;
    [Tooltip("CRT 셰이더가 화면을 휘게 그리면 맞추기 (0=끔, 보통 3~8, 작을수록 많이 휨)")]
    public float curvature = 0f;
    public Vector2 uvScale = Vector2.one;   //미세조정
    public Vector2 uvOffset = Vector2.zero;
    [Tooltip("버튼 살짝 빗나가도 이 픽셀 안이면 눌림")]
    public float snapRadius = 16f;
    [Tooltip("카메라 안 거치고 버튼 위치 직접 계산 (웹에서 클릭 안될때)")]
    public bool directHit = true;
    [Tooltip("모니터 캔버스 안 커서 이미지 (화면 가리킬때만 보임)")]
    public RectTransform debugCursor;
    public bool hideSystemCursor = true;    //모니터 가리키는 동안 진짜 커서 숨김
    [Tooltip("진짜 커서 이미지 (웹은 숨겼다 다시 켜면 기본 화살표로 돌아가서 다시 넣어줌). 128x128 이하, Texture Type: Cursor")]
    public Texture2D systemCursor;
    public Vector2 systemCursorHotspot;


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
        if (systemCursor != null) Cursor.SetCursor(systemCursor, systemCursorHotspot, CursorMode.Auto);
        uiCam.targetTexture = rt;
        mat = screenRenderer.material;
        mat.SetTexture(texProp, rt);
        foreach (var g in glitchProps)
            if (!mat.HasProperty(g.name)) Debug.LogWarning("[모니터] 셰이더에 " + g.name + " 없음. 머티리얼 인스펙터 Debug 모드에서 이름 확인");

        //진짜 마우스로는 안눌리게
        raycaster.enabled = false;
        ShowCursor(false);
        ped = new PointerEventData(EventSystem.current);
    }

    public void SetJakdong(bool on)
    {
        Jakdong = on;
        if (!on) { SetHover(null); ShowCursor(false); }
    }

    //화면 위면 모니터 커서, 밖이면 진짜 커서~
    bool onScreen = true;
    void ShowCursor(bool screen)
    {
        if (screen == onScreen) return;
        onScreen = screen;
        //모니터 커서 없으면 진짜 커서 안 숨김 (둘다 안보이는거 방지)
        if (hideSystemCursor && debugCursor != null)
        {
            Cursor.visible = !screen;
            if (!screen && systemCursor != null) Cursor.SetCursor(systemCursor, systemCursorHotspot, CursorMode.Auto);
        }
        if (debugCursor != null) debugCursor.gameObject.SetActive(screen);
    }

    void OnDisable()
    {
        if (hideSystemCursor) Cursor.visible = true;
    }

    void Update()
    {
        UpdateGlitch();

        if (!Jakdong) { ShowCursor(false); return; }

        if (!GetScreenUV(out Vector2 uv))
        {
            SetHover(null);
            ShowCursor(false);
            return;
        }
        ShowCursor(true);

        Vector2 px = new Vector2(uv.x * rt.width, uv.y * rt.height);
        GameObject top = directHit ? PickDirect(uv) : null;
        if (top == null) top = Pick(px);
        SetHover(top);
        MoveDebugCursor(px);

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

    //웹에서 카메라 변환 어긋나도 되게~ 화면 비율로 버튼 직접 찾기
    readonly List<Selectable> selBuf = new List<Selectable>();
    readonly Vector3[] cornerBuf = new Vector3[4];

    GameObject PickDirect(Vector2 uv)
    {
        var canvas = raycaster != null ? raycaster.GetComponent<Canvas>() : null;
        if (canvas == null) return null;
        var root = canvas.rootCanvas.transform as RectTransform;
        if (root == null) return null;

        float pad = snapRadius / Mathf.Max(1f, rt.width); //살짝 빗나가도 봐줌
        canvas.GetComponentsInChildren(false, selBuf);
        GameObject best = null;
        float bestD = float.MaxValue;
        for (int i = 0; i < selBuf.Count; i++)
        {
            var sel = selBuf[i];
            if (!sel.IsInteractable() || !sel.isActiveAndEnabled) continue;
            var cg = sel.GetComponentInParent<CanvasGroup>();
            if (cg != null && (!cg.interactable || !cg.blocksRaycasts || cg.alpha <= 0.01f)) continue;

            var r = sel.transform as RectTransform;
            r.GetWorldCorners(cornerBuf);
            Vector2 a = Norm(root, cornerBuf[0]), b = Norm(root, cornerBuf[2]);
            Vector2 mn = Vector2.Min(a, b) - Vector2.one * pad, mx = Vector2.Max(a, b) + Vector2.one * pad;
            if (uv.x < mn.x || uv.x > mx.x || uv.y < mn.y || uv.y > mx.y) continue;

            //안에 딱 들어오면 0, 패딩에 걸치면 거리만큼
            Vector2 c = Vector2.Max(Vector2.Min(uv, Vector2.Max(a, b)), Vector2.Min(a, b));
            float d = (uv - c).sqrMagnitude - i * 1e-7f; //나중에 그려진거(위에 있는거) 살짝 우선
            if (d < bestD) { bestD = d; best = sel.gameObject; }
        }
        return best;
    }

    static Vector2 Norm(RectTransform root, Vector3 world)
    {
        Vector2 l = root.InverseTransformPoint(world);
        var rr = root.rect;
        return new Vector2((l.x - rr.xMin) / rr.width, (l.y - rr.yMin) / rr.height);
    }

    //정확히 안 맞아도 근처 버튼 잡아줌~
    static readonly Vector2[] Around =
    {
        new Vector2(1, 0), new Vector2(-1, 0), new Vector2(0, 1), new Vector2(0, -1),
        new Vector2(0.7f, 0.7f), new Vector2(-0.7f, 0.7f), new Vector2(0.7f, -0.7f), new Vector2(-0.7f, -0.7f),
    };

    GameObject Pick(Vector2 px)
    {
        GameObject hit = CastAt(px, out bool selectable);
        if (selectable || snapRadius <= 0f) return hit;
        for (int r = 1; r <= 2; r++)
            foreach (var d in Around)
            {
                var g = CastAt(px + d * snapRadius * r * 0.5f, out bool sel);
                if (sel) return g;
            }
        return hit;
    }

    GameObject CastAt(Vector2 px, out bool selectable)
    {
        ped.position = px;
        results.Clear();
        raycaster.Raycast(ped, results);
        selectable = false;
        if (results.Count == 0) return null;
        var go = results[0].gameObject;
        selectable = go.GetComponentInParent<Selectable>() != null;
        return go;
    }

    void MoveDebugCursor(Vector2 px)
    {
        if (debugCursor == null || !(debugCursor.parent is RectTransform parent)) return;
        //카메라 변환 없이 화면 비율로 바로 놓기 (웹에서도 똑같이)~
        Vector2 uv = new Vector2(px.x / Mathf.Max(1, rt.width), px.y / Mathf.Max(1, rt.height));
        Vector3[] c = new Vector3[4];
        var canvasRect = (debugCursor.GetComponentInParent<Canvas>()?.rootCanvas.transform as RectTransform) ?? parent;
        canvasRect.GetWorldCorners(c);
        Vector3 world = Vector3.Lerp(Vector3.Lerp(c[0], c[3], uv.x), Vector3.Lerp(c[1], c[2], uv.x), uv.y);
        debugCursor.position = world;
    }

    //메쉬 UV 범위 자동으로~
    [ContextMenu("UV 범위 읽기")]
    void ReadUVBounds()
    {
        var mc = screenCollider as MeshCollider;
        var mesh = mc != null ? mc.sharedMesh : null;
        if (mesh == null) { Debug.LogWarning("[모니터] Screen Collider가 MeshCollider가 아님"); return; }
        var uvs = mesh.uv;
        if (uvs == null || uvs.Length == 0) { Debug.LogWarning("[모니터] UV 못읽음 (메쉬 Read/Write 켜기)"); return; }
        Vector2 mn = uvs[0], mx = uvs[0];
        foreach (var u in uvs) { mn = Vector2.Min(mn, u); mx = Vector2.Max(mx, u); }
        uvMin = mn; uvMax = mx;
        Debug.Log($"[모니터] UV 범위 {mn} ~ {mx}");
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
        //화면 UV 범위 → 0~1
        uv.x = Mathf.InverseLerp(uvMin.x, uvMax.x, uv.x);
        uv.y = Mathf.InverseLerp(uvMin.y, uvMax.y, uv.y);
        if (flipX) uv.x = 1f - uv.x;
        if (flipY) uv.y = 1f - uv.y;

        //CRT 휨 따라가기~
        if (curvature > 0f)
        {
            Vector2 c = uv * 2f - Vector2.one;
            Vector2 off = new Vector2(Mathf.Abs(c.y), Mathf.Abs(c.x)) / curvature;
            c += Vector2.Scale(c, Vector2.Scale(off, off));
            uv = c * 0.5f + new Vector2(0.5f, 0.5f);
        }
        uv = Vector2.Scale(uv - new Vector2(0.5f, 0.5f), uvScale) + new Vector2(0.5f, 0.5f) + uvOffset;
        return uv.x >= 0f && uv.x <= 1f && uv.y >= 0f && uv.y <= 1f;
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