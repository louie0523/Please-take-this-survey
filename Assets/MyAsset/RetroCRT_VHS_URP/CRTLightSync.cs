using UnityEngine;

public class CRTLightSync : MonoBehaviour
{
    [Header("References")]
    public Light tvLight;

    public Renderer tvRenderer;

    [Header("Material Settings")]
    public int screenMaterialIndex = 1;

    [Header("Light Settings")]
    public float lightMultiplier = 1.5f;

    private Material tvMat;

    void Start()
    {
        if (tvRenderer == null)
        {
            tvRenderer = GetComponent<Renderer>();
        }

        if (tvRenderer != null && tvRenderer.materials.Length > screenMaterialIndex)
        {
            tvMat = tvRenderer.materials[screenMaterialIndex];
        }

        if (tvLight == null)
        {
            tvLight = GetComponentInChildren<Light>();
        }
    }

    void Update()
    {
        if (tvMat != null && tvLight != null)
        {
            float brightness = tvMat.HasProperty("_Brightness") ? tvMat.GetFloat("_Brightness") : 1.0f;
            float flashIntensity = tvMat.HasProperty("_GlitchFlashIntensity") ? tvMat.GetFloat("_GlitchFlashIntensity") : 0.0f;
            float flashSpeed = tvMat.HasProperty("_GlitchFlashSpeed") ? tvMat.GetFloat("_GlitchFlashSpeed") : 1.0f;

            float time = Time.time;
            float flash = (Mathf.Sin(time * flashSpeed) * 0.5f + 0.5f) * flashIntensity;

            tvLight.intensity = (brightness + flash * 2.0f) * lightMultiplier;
        }
    }
}