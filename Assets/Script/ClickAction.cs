using System;
using UnityEngine;
using UnityEngine.Events;

//눌렀을때 이벤트만 (열쇠 줍기, 금고, 약 같은거)~
[RequireComponent(typeof(Collider))]
public class ClickAction : MonoBehaviour
{
    public ViewPoint[] allowedFrom; //비워두면 어디서든
    public bool once;
    public UnityEvent onClick;

    bool used;

    void OnEnable() { }

    public bool Nureul_su_inna(ViewPoint current)
    {
        if (!enabled || (once && used)) return false;
        if (allowedFrom == null || allowedFrom.Length == 0) return true;
        return Array.IndexOf(allowedFrom, current) >= 0;
    }

    public void Click()
    {
        used = true;
        onClick?.Invoke();
    }
}
