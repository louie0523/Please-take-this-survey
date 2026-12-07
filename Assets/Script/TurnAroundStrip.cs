using UnityEngine;
using UnityEngine.EventSystems;

[RequireComponent(typeof(CanvasGroup))]
public class TurnAroundStrip : MonoBehaviour, IPointerEnterHandler
{
    public ViewCameraController rig;
    CanvasGroup cg;

    void Awake()
    {
        cg = GetComponent<CanvasGroup>();
    }

    void OnEnable()
    {
        if (rig != null) rig.OnViewChanged += Refresh;
    }

    void OnDisable()
    {
        if (rig != null) rig.OnViewChanged -= Refresh;
    }

    void Start()
    {
        if (rig != null && rig.Current != null) Refresh(rig.Current);
    }

    void Refresh(ViewPoint v)
    {
        bool on = v != null && v.backView != null;
        cg.alpha = on ? 1f : 0f;
        cg.blocksRaycasts = on;
    }

    public void OnPointerEnter(PointerEventData e)
    {
        rig.TurnAround();
    }
}
