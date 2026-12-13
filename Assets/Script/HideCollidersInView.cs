using UnityEngine;

//이 시점 보는 동안 콜라이더 끔~ (금고 몸통이 약 클릭 막을때)
public class HideCollidersInView : MonoBehaviour
{
    public ViewCameraController rig;
    public ViewPoint[] views;               //이 시점들에서 끔 (VP_금고)
    public Collider[] colliders;            //끌 콜라이더 (금고 몸통, 금고 문)
    public bool includeChildren;            //비워두고 이거 켜면 이 오브젝트 밑 전부 (약은 빼줌)
    public Collider[] keep;                 //includeChildren일때 안 끌거 (약 콜라이더)

    bool off;

    void Awake()
    {
        if (rig == null) rig = FindFirstObjectByType<ViewCameraController>();
        if (includeChildren && (colliders == null || colliders.Length == 0))
        {
            var all = GetComponentsInChildren<Collider>(true);
            var list = new System.Collections.Generic.List<Collider>();
            foreach (var c in all) if (System.Array.IndexOf(keep, c) < 0) list.Add(c);
            colliders = list.ToArray();
        }
    }

    void Update()
    {
        bool inView = rig != null && System.Array.IndexOf(views, rig.Current) >= 0;
        if (inView == off) return;
        off = inView;
        foreach (var c in colliders) if (c != null) c.enabled = !off;
    }
}
