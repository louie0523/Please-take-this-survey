using TMPro;
using UnityEngine;

//내 방 정보대로 벽, 번호판, 조명 바꾸기~
public class RoomVisuals : MonoBehaviour
{
    [Header("벽 (wall 값 순서: 타일 벽지 콘크리트 나무)")]
    public Renderer[] walls;
    public Material[] wallMats = new Material[4];

    [Header("방 번호판")]
    public TMP_Text[] numberTexts;

    [Header("조명 (light 값 순서: 빨 파 흰 초)")]
    public Light[] lights;
    public Color[] lightColors =
    {
        new Color(1f, 0.25f, 0.25f),
        new Color(0.3f, 0.45f, 1f),
        new Color(1f, 1f, 0.95f),
        new Color(0.35f, 1f, 0.4f),
    };

    public void Apply(SurveyRunner.Room room)
    {
        if (room == null) return;

        if (room.stats.TryGetValue("wall", out int w) && w < wallMats.Length && wallMats[w] != null)
            foreach (var r in walls) if (r != null) r.sharedMaterial = wallMats[w];

        foreach (var t in numberTexts) if (t != null) t.text = room.number.ToString();

        if (room.stats.TryGetValue("light", out int l) && l < lightColors.Length)
            foreach (var li in lights) if (li != null) li.color = lightColors[l];
    }
}
