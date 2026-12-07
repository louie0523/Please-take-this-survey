using System;
using UnityEngine;

[RequireComponent(typeof(Collider))]
public class ClickTarget : MonoBehaviour
{
    public ViewPoint target;
    public ViewPoint[] allowedFrom; //비워두면 어디서든

    public bool Nureul_su_inna(ViewPoint current)
    {
        if (target == null) return false;
        if (allowedFrom == null || allowedFrom.Length == 0) return true;
        return Array.IndexOf(allowedFrom, current) >= 0;
    }
}
