using UnityEngine;

[System.Serializable]
public struct ParticleData
{
    public Vector3 position;
    public Vector3 velocity;

    public float lifetime;
    public float age;

    public float startSize;
    public Color color;

    public ParticleData(
        Vector3 position,
        Vector3 velocity,
        float lifetime,
        float startSize,
        Color color)
    {
        this.position = position;
        this.velocity = velocity;

        this.lifetime = lifetime;
        this.age = 0f;

        this.startSize = startSize;
        this.color = color;
    }

    public float GetNormalizedAge()
    {
        return Mathf.Clamp01(age / lifetime);
    }

    public bool IsAlive()
    {
        return age < lifetime;
    }
}