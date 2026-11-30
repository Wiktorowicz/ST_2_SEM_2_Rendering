
using System.Collections.Generic;
using UnityEngine;

public class EnergyImpactManager : MonoBehaviour
{
    public ParticleSystemCustom customParticleSystem;

    public int maxImpacts = 30;
    public float impactLifetime = 2f;
    public float impactRadius = 1.5f;

    public bool showDebugImpacts = false;

    private List<EnergyImpact> impacts = new List<EnergyImpact>();

    private void OnEnable()
    {
        if (customParticleSystem != null)
        {
            customParticleSystem.OnParticleImpact += RegisterImpact;
        }
    }

    private void OnDisable()
    {
        if (customParticleSystem != null)
        {
            customParticleSystem.OnParticleImpact -= RegisterImpact;
        }
    }

    private void RegisterImpact(Vector3 position, Vector3 normal)
    {
        EnergyImpact impact = new EnergyImpact
        {
            position = position,
            normal = normal,
            age = 0f
        };

        impacts.Add(impact);

        if (impacts.Count > maxImpacts)
        {
            impacts.RemoveAt(0);
        }

        if (showDebugImpacts)
        {
            Debug.Log("Energy impact at: " + position);
        }
    }

    private void Update()
    {
        for (int i = impacts.Count - 1; i >= 0; i--)
        {
            impacts[i].age += Time.deltaTime;

            if (impacts[i].age >= impactLifetime)
            {
                impacts.RemoveAt(i);
            }
        }
    }

    public List<EnergyImpact> GetImpacts()
    {
        return impacts;
    }
}

[System.Serializable]
public class EnergyImpact
{
    public Vector3 position;
    public Vector3 normal;
    public float age;
}
