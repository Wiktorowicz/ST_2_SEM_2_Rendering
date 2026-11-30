
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public class ParticleSystemCustom : MonoBehaviour
{
    [Header("Particle Settings")]
    public int maxParticles = 500;
    public float spawnRate = 40f;

    [Header("Spawn Area")]
    public float spawnRadius = 1.5f;

    [Header("Lifetime")]
    public float minLifetime = 2f;
    public float maxLifetime = 4f;

    [Header("Movement")]
    public float minSpeed = 0.3f;
    public float maxSpeed = 1f;
    public float orbitStrength = 0.5f;

    [Header("Appearance")]
    public float minSize = 0.03f;
    public float maxSize = 0.08f;
    public Color particleColor = new Color(0f, 0.8f, 1f, 1f);

    [Header("Rendering")]
    public Material particleMaterial;
    public Camera renderCamera;

    private List<ParticleData> particles = new List<ParticleData>();

    private float spawnTimer;

    private Mesh particleMesh;
    private MaterialPropertyBlock propertyBlock;

    private const int MAX_INSTANCES = 1023;

    private Matrix4x4[] matrices =
        new Matrix4x4[MAX_INSTANCES];

    private Vector4[] particleProperties =
        new Vector4[MAX_INSTANCES];

    private void Start()
    {
        CreateParticleMesh();

        propertyBlock = new MaterialPropertyBlock();

        if (renderCamera == null)
            renderCamera = Camera.main;

        if (particleMaterial != null)
            particleMaterial.enableInstancing = true;
    }

    private void Update()
    {
        UpdateParticles();
        SpawnParticles();
    }

    private void LateUpdate()
    {
        RenderParticles();
    }

    private void UpdateParticles()
    {
        float deltaTime = Time.deltaTime;

        for (int i = particles.Count - 1; i >= 0; i--)
        {
            ParticleData particle = particles[i];

            particle.age += deltaTime;

            if (!particle.IsAlive())
            {
                particles.RemoveAt(i);
                continue;
            }

            Vector3 radialDirection =
                (particle.position - transform.position).normalized;

            Vector3 tangentDirection =
                Vector3.Cross(Vector3.up, radialDirection).normalized;

            Vector3 orbitForce = tangentDirection * orbitStrength;

            particle.velocity += orbitForce * deltaTime;

            particle.position += particle.velocity * deltaTime;

            particles[i] = particle;
        }
    }

    private void SpawnParticles()
    {
        spawnTimer += Time.deltaTime;

        float spawnInterval = 1f / Mathf.Max(spawnRate, 0.01f);

        while (spawnTimer >= spawnInterval &&
               particles.Count < maxParticles)
        {
            spawnTimer -= spawnInterval;
            CreateParticle();
        }

        if (particles.Count >= maxParticles)
            spawnTimer = 0f;
    }

    private void CreateParticle()
    {
        Vector3 randomDirection = Random.onUnitSphere;

        Vector3 spawnPosition =
            transform.position + randomDirection * spawnRadius;

        Vector3 tangentDirection =
            Vector3.Cross(Vector3.up, randomDirection).normalized;

        Vector3 outwardDirection =
            randomDirection * Random.Range(0.1f, 0.5f);

        Vector3 velocity =
            tangentDirection * Random.Range(minSpeed, maxSpeed)
            + outwardDirection;

        float lifetime = Random.Range(minLifetime, maxLifetime);
        float size = Random.Range(minSize, maxSize);

        ParticleData particle = new ParticleData(
            spawnPosition,
            velocity,
            lifetime,
            size,
            particleColor
        );

        particles.Add(particle);
    }

    private void CreateParticleMesh()
    {
        particleMesh = new Mesh();
        particleMesh.name = "Custom Particle Quad";

        Vector3[] vertices =
        {
            new Vector3(-0.5f, -0.5f, 0),
            new Vector3(-0.5f,  0.5f, 0),
            new Vector3( 0.5f,  0.5f, 0),
            new Vector3( 0.5f, -0.5f, 0)
        };

        Vector2[] uv =
        {
            new Vector2(0, 0),
            new Vector2(0, 1),
            new Vector2(1, 1),
            new Vector2(1, 0)
        };

        int[] triangles =
        {
            0, 1, 2,
            0, 2, 3
        };

        particleMesh.vertices = vertices;
        particleMesh.uv = uv;
        particleMesh.triangles = triangles;

        particleMesh.RecalculateBounds();
    }

    private void RenderParticles()
    {
        if (particleMaterial == null ||
            particleMesh == null ||
            renderCamera == null ||
            particles.Count == 0)
        {
            return;
        }

        Quaternion cameraRotation = renderCamera.transform.rotation;

        int totalParticles = particles.Count;

        for (int start = 0; start < totalParticles;
             start += MAX_INSTANCES)
        {
            int batchCount = Mathf.Min(
                MAX_INSTANCES,
                totalParticles - start
            );

            for (int i = 0; i < batchCount; i++)
            {
                ParticleData particle = particles[start + i];

                float normalizedAge = particle.GetNormalizedAge();

                float currentSize =
                    particle.startSize *
                    (1f - normalizedAge * 0.5f);

                matrices[i] = Matrix4x4.TRS(
                    particle.position,
                    cameraRotation,
                    Vector3.one * currentSize
                );

                particleProperties[i] = new Vector4(
                    particle.color.r,
                    particle.color.g,
                    particle.color.b,
                    normalizedAge
                );
            }

            propertyBlock.Clear();

            propertyBlock.SetVectorArray(
                "_ParticleData",
                particleProperties
            );

            Graphics.DrawMeshInstanced(
                particleMesh,
                0,
                particleMaterial,
                matrices,
                batchCount,
                propertyBlock,
                ShadowCastingMode.Off,
                false,
                gameObject.layer,
                renderCamera
            );
        }
    }

    public List<ParticleData> GetParticles()
    {
        return particles;
    }

    private void OnDestroy()
    {
        if (particleMesh != null)
            Destroy(particleMesh);
    }
}
