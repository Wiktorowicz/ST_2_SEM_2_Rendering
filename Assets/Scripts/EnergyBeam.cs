
using UnityEngine;
using UnityEngine.Rendering;

[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class EnergyBeam : MonoBehaviour
{
    [Header("Beam Shape")]
    [Min(0.1f)]
    public float length = 12f;

    [Min(0.05f)]
    public float startRadius = 0.12f;

    [Min(0.1f)]
    public float endRadius = 2.5f;

    [Range(16, 64)]
    public int angularSegments = 48;

    [Range(8, 64)]
    public int lengthSegments = 32;

    [Range(16, 64)]
    public int radialLayers = 48;

    [Header("Material")]
    public Material beamMaterial;

    private Mesh beamMesh;

    private void Start()
    {
        GenerateBeam();
    }

    private void GenerateBeam()
    {
        MeshFilter meshFilter = GetComponent<MeshFilter>();
        MeshRenderer meshRenderer = GetComponent<MeshRenderer>();

        if (beamMaterial == null)
        {
            Debug.LogError("EnergyBeam: Assign Beam Material!", this);
            return;
        }

        if (beamMesh != null)
            Destroy(beamMesh);

        beamMesh = new Mesh();
        beamMesh.name = "Volumetric Energy Beam";

        int verticesPerLayer =
            (lengthSegments + 1) * (angularSegments + 1);

        int totalVertices = verticesPerLayer * radialLayers;

        if (totalVertices > 65535)
            beamMesh.indexFormat = IndexFormat.UInt32;

        Vector3[] vertices = new Vector3[totalVertices];
        Vector2[] uvs = new Vector2[totalVertices];

        int[] triangles = new int[
            radialLayers * lengthSegments * angularSegments * 6
        ];

        int vertexIndex = 0;
        int triangleIndex = 0;

        for (int layer = 0; layer < radialLayers; layer++)
        {
            float radialFactor =
                (layer + 1f) / radialLayers;

            int layerStart = vertexIndex;

            for (int z = 0; z <= lengthSegments; z++)
            {
                float t = (float)z / lengthSegments;

                float radiusAtLength = Mathf.Lerp(
                    startRadius,
                    endRadius,
                    t
                );

                float currentRadius =
                    radiusAtLength * radialFactor;

                for (int a = 0; a <= angularSegments; a++)
                {
                    float angle =
                        (float)a / angularSegments * Mathf.PI * 2f;

                    float x = Mathf.Cos(angle) * currentRadius;
                    float y = Mathf.Sin(angle) * currentRadius;

                    vertices[vertexIndex] =
                        new Vector3(x, y, t * length);

                    uvs[vertexIndex] = new Vector2(
                        radialFactor,
                        t
                    );

                    vertexIndex++;
                }
            }

            for (int z = 0; z < lengthSegments; z++)
            {
                for (int a = 0; a < angularSegments; a++)
                {
                    int current =
                        layerStart +
                        z * (angularSegments + 1) + a;

                    int next = current + angularSegments + 1;

                    triangles[triangleIndex++] = current;
                    triangles[triangleIndex++] = current + 1;
                    triangles[triangleIndex++] = next;

                    triangles[triangleIndex++] = current + 1;
                    triangles[triangleIndex++] = next + 1;
                    triangles[triangleIndex++] = next;
                }
            }
        }

        beamMesh.vertices = vertices;
        beamMesh.uv = uvs;
        beamMesh.triangles = triangles;

        beamMesh.RecalculateBounds();

        meshFilter.sharedMesh = beamMesh;

        meshRenderer.sharedMaterial = beamMaterial;
        meshRenderer.shadowCastingMode = ShadowCastingMode.Off;
        meshRenderer.receiveShadows = false;
        meshRenderer.lightProbeUsage = LightProbeUsage.Off;
        meshRenderer.reflectionProbeUsage = ReflectionProbeUsage.Off;

        Debug.Log("Energy Beam generated successfully.", this);
    }

    private void OnDestroy()
    {
        if (beamMesh != null)
            Destroy(beamMesh);
    }
}
