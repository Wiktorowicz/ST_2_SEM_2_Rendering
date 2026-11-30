
using UnityEngine;

public class EnergyLightController : MonoBehaviour
{
    [Header("Light")]
    public Light coreLight;

    [Header("Energy Settings")]
    [Range(0f, 1f)]
    public float energyLevel = 0.7f;

    public float minIntensity = 1.5f;
    public float maxIntensity = 5f;

    public float lightRange = 12f;

    [Header("Animation")]
    public float pulseSpeed = 1.5f;
    public float pulseAmount = 0.25f;

    [Header("Color")]
    public Color lowEnergyColor =
        new Color(0.0f, 0.4f, 0.55f);

    public Color highEnergyColor =
        new Color(0.1f, 1f, 0.75f);

    private float noiseOffset;

    private void Start()
    {
        noiseOffset = Random.Range(0f, 100f);
    }

    private void Update()
    {
        if (coreLight == null)
            return;

        float pulse = Mathf.Sin(
            Time.time * pulseSpeed
        ) * pulseAmount;

        float noise = Mathf.PerlinNoise(
            noiseOffset,
            Time.time * 0.35f
        );

        float fluctuation = Mathf.Lerp(
            -0.08f,
            0.08f,
            noise
        );

        float intensityFactor = Mathf.Clamp01(
            energyLevel + pulse + fluctuation
        );

        coreLight.intensity = Mathf.Lerp(
            minIntensity,
            maxIntensity,
            intensityFactor
        );

        coreLight.color = Color.Lerp(
            lowEnergyColor,
            highEnergyColor,
            energyLevel
        );

        coreLight.range = lightRange;

        Shader.SetGlobalFloat(
            "_LabEnergy",
            energyLevel
        );
    }
}
