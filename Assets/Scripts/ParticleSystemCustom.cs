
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

    [Header("Collision")]
    public LayerMask collisionMask;
    public float bounceStrength = 0.7f;
    public float collisionRadius = 0.04f;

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

    private Matrix4x4[] matrices = new Matrix4x4[MAX_INSTANCES];
    private Vector4[] particleProperties = new Vector4[MAX_INSTANCES];

    // Zdarzenie informujące o uderzeniu cząsteczki.
    public event System.Action<Vector3, Vector3> OnParticleImpact;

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

            // Obliczanie ruchu orbitalnego.
            Vector3 radialDirection =
                (particle.position - transform.position).normalized;

            Vector3 tangentDirection =
                Vector3.Cross(Vector3.up, radialDirection).normalized;

            Vector3 orbitForce = tangentDirection * orbitStrength;

            particle.velocity += orbitForce * deltaTime;

            // Przewidywana droga cząsteczki.
            Vector3 movement = particle.velocity * deltaTime;

            float distance = movement.magnitude;

            if (distance > 0.0001f)
            {
                Vector3 direction = movement / distance;

                // Wykrywanie kolizji z powierzchnią.
                if (Physics.SphereCast(
                    particle.position,
                    collisionRadius,
                    direction,
                    out RaycastHit hit,
                    distance,
                    collisionMask,
                    QueryTriggerInteraction.Ignore))
                {
                    // Przesunięcie cząsteczki poza powierzchnię.
                    particle.position =
                        hit.point + hit.normal * (collisionRadius + 0.001f);

                    // Odbicie cząsteczki.
                    particle.velocity = Vector3.Reflect(
                        particle.velocity,
                        hit.normal
                    ) * bounceStrength;

                    // Powiadomienie innych systemów o kolizji.
                    OnParticleImpact?.Invoke(
                        hit.point,
                        hit.normal
                    );
                }
                else
                {
                    particle.position += movement;
                }
            }

            particles[i] = particle;
        }
    }

    private void SpawnParticles()
    {
        spawnTimer += Time.deltaTime;

        float spawnInterval =
            1f / Mathf.Max(spawnRate, 0.01f);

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
        Vector3 randomDirection = UnityEngine.Random.onUnitSphere;

        Vector3 spawnPosition =
            transform.position + randomDirection * spawnRadius;

        Vector3 tangentDirection =
            Vector3.Cross(Vector3.up, randomDirection).normalized;

        Vector3 outwardDirection =
            randomDirection * UnityEngine.Random.Range(0.1f, 0.5f);

        Vector3 velocity =
            tangentDirection * UnityEngine.Random.Range(minSpeed, maxSpeed)
            + outwardDirection;

        float lifetime =
            UnityEngine.Random.Range(minLifetime, maxLifetime);

        float size =
            UnityEngine.Random.Range(minSize, maxSize);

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

        Quaternion cameraRotation =
            renderCamera.transform.rotation;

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

                float normalizedAge =
                    particle.GetNormalizedAge();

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
