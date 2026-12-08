using TMPro;
using UnityEngine;

[RequireComponent(typeof(TMP_Text))]
public class LocText : MonoBehaviour
{
    public string key;
    TMP_Text text;

    void Awake()
    {
        text = GetComponent<TMP_Text>();
    }

    void OnEnable()
    {
        Loc.OnLangChanged += Refresh;
        Refresh();
    }

    void OnDisable()
    {
        Loc.OnLangChanged -= Refresh;
    }

    public void SetKey(string k)
    {
        key = k;
        Refresh();
    }

    public void Refresh()
    {
        if (text != null && !string.IsNullOrEmpty(key)) text.text = Loc.Get(key);
    }
}
