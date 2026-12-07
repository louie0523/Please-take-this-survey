using UnityEngine;
using UnityEngine.Events;

public class ViewPoint : MonoBehaviour
{
    public float fov = 60f;
    public float moveTime = 0.5f;
    [Range(0f, 1f)] public float sumswigi_baeyul = 1f; //PC화면은 좀더 낮게 설정

    public ViewPoint backView;
    public ViewPoint exitView;

    public GameObject viewUI; //이 시점에서만 켜지는 UI

    public UnityEvent onArrive;
    public UnityEvent onLeave;

    void Awake()
    {
        if (viewUI != null)
            viewUI.SetActive(false);
    }

    public void SetUI(bool on)
    {
        if (viewUI != null)
            viewUI.SetActive(on);
    }

#if UNITY_EDITOR
    void OnDrawGizmos()
    {
        Gizmos.color = new Color(0.3f, 0.9f, 1f, 0.8f);
        Gizmos.matrix = transform.localToWorldMatrix;

        Gizmos.DrawFrustum(Vector3.zero, fov, 0.6f, 0.05f, 16f / 9f);
        Gizmos.matrix = Matrix4x4.identity;

        if (exitView != null && (exitView.transform.position - transform.position).sqrMagnitude > 0.0001f)
        {
            Gizmos.color = Color.magenta;
            Gizmos.DrawLine(transform.position, exitView.transform.position);
        }

        UnityEditor.Handles.Label(transform.position + Vector3.up * 0.08f, name);
    }
#endif
}