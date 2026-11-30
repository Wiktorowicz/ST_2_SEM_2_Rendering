
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public class EnergyImpactRenderer : MonoBehaviour
{
    [Header("References")]
    public EnergyImpactManager impactManager;
    public Material impactMaterial;

    [Header("Rendering")]
    public float surfaceOffset = 0.015f;

    private Mesh impactMesh;
    private MaterialPropertyBlock propertyBlock;

    private const int MaxInstances = 1023;

    private readonly Matrix4x4[] matrices =
        new Matrix4x4[MaxInstances];

    private readonly Vector4[] impactData =
        new Vector4[MaxInstances];

    private void Awake()
    {
        CreateImpactMesh();
        propertyBlock = new MaterialPropertyBlock();
    }

    private void LateUpdate()
    {
        if (impactManager == null || impactMaterial == null)
            return;

        if (impactMesh == null)
            return;

        List<EnergyImpact> impacts = impactManager.GetImpacts();

        int count = Mathf.Min(impacts.Count, MaxInstances);

        for (int i = 0; i < count; i++)
        {
            EnergyImpact impact = impacts[i];

            Vector3 normal = impact.normal.normalized;

            // Ustawienie powierzchni zgodnie z normalną podłoża.
            Quaternion rotation = Quaternion.LookRotation(normal);

            Vector3 position =
                impact.position + normal * surfaceOffset;

            float diameter = impactManager.impactRadius * 0.35f;

            matrices[i] = Matrix4x4.TRS(
                position,
                rotation,
                Vector3.one * diameter
            );

            // Wartość 0 oznacza początek efektu,
            // a 1 jego koniec.
            float normalizedAge =
                impactManager.impactLifetime > 0f
                ? impact.age / impactManager.impactLifetime
                : 1f;

            impactData[i] = new Vector4(
                normalizedAge,
                impactManager.impactRadius,
                0f,
                0f
            );
        }

        if (count == 0)
            return;

        propertyBlock.Clear();
        propertyBlock.SetVectorArray("_ImpactData", impactData);

        Graphics.DrawMeshInstanced(
            impactMesh,
            0,
            impactMaterial,
            matrices,
            count,
            propertyBlock,
            ShadowCastingMode.Off,
            false,
            gameObject.layer,
            null,
            LightProbeUsage.Off
        );
    }

    private void CreateImpactMesh()
    {
        impactMesh = new Mesh();
        impactMesh.name = "Energy Impact Quad";

        Vector3[] vertices =
        {
            new Vector3(-0.5f, -0.5f, 0f),
            new Vector3( 0.5f, -0.5f, 0f),
            new Vector3( 0.5f,  0.5f, 0f),
            new Vector3(-0.5f,  0.5f, 0f)
        };

        Vector2[] uv =
        {
            new Vector2(0f, 0f),
            new Vector2(1f, 0f),
            new Vector2(1f, 1f),
            new Vector2(0f, 1f)
        };

        int[] triangles =
        {
            0, 2, 1,
            0, 3, 2
        };

        impactMesh.vertices = vertices;
        impactMesh.uv = uv;
        impactMesh.triangles = triangles;

        impactMesh.RecalculateNormals();
        impactMesh.RecalculateBounds();
    }

    private void OnDestroy()
    {
        if (impactMesh != null)
        {
            Destroy(impactMesh);
        }
    }
}
