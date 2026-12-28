using UnityEngine;

[ExecuteAlways]
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer), typeof(MeshCollider))]
public class ProceduralTerrainMesh : MonoBehaviour
{
    [Header("Terrain Dimensions")]
    public int width = 100;
    public int depth = 100;

    [Header("Hill Intensity Settings")]
    public float heightScale = 12f;
    public float frequency = 0.025f;
    public float detailFrequency = 0.08f;
    public float detailScale = 2.5f;

    [Header("Noise Seed / Offsets")]
    public float offsetX = 0f;
    public float offsetZ = 0f;

    [Header("Material")]
    public Material terrainMaterial;

    private MeshFilter meshFilter;
    private MeshCollider meshCollider;

    private void OnEnable()
    {
        BuildMesh();
    }

    private void OnValidate()
    {
        if (gameObject.activeInHierarchy)
        {
            BuildMesh();
        }
    }

    [ContextMenu("Generate Terrain")]
    public void GenerateTerrain()
    {
        offsetX = Random.Range(0f, 10000f);
        offsetZ = Random.Range(0f, 10000f);
        BuildMesh();
    }

    public void BuildMesh()
    {
        int terrainLayerIndex = LayerMask.NameToLayer("Terrain");
        if (terrainLayerIndex != -1)
        {
            gameObject.layer = terrainLayerIndex;
        }

        meshFilter = GetComponent<MeshFilter>();
        meshCollider = GetComponent<MeshCollider>();

        Mesh mesh = new Mesh();
        mesh.name = "ProceduralTerrain";

        Vector3[] vertices = new Vector3[(width + 1) * (depth + 1)];
        Vector2[] uvs = new Vector2[vertices.Length];
        int[] triangles = new int[width * depth * 6];

        float halfWidth = width / 2f;
        float halfDepth = depth / 2f;

        for (int z = 0, i = 0; z <= depth; z++)
        {
            for (int x = 0; x <= width; x++, i++)
            {
                float worldX = transform.position.x - halfWidth + x;
                float worldZ = transform.position.z - halfDepth + z;

                float baseNoise = Mathf.PerlinNoise((worldX * frequency) + offsetX, (worldZ * frequency) + offsetZ) * heightScale;
                float detailNoise = Mathf.PerlinNoise((worldX * detailFrequency) + offsetX, (worldZ * detailFrequency) + offsetZ) * detailScale;
                float finalY = baseNoise + detailNoise;

                vertices[i] = new Vector3(x - halfWidth, finalY - (heightScale / 2f), z - halfDepth);
                uvs[i] = new Vector2((float)x / width, (float)z / depth);
            }
        }

        int vert = 0;
        int tris = 0;
        for (int z = 0; z < depth; z++)
        {
            for (int x = 0; x < width; x++)
            {
                triangles[tris + 0] = vert;
                triangles[tris + 1] = vert + width + 1;
                triangles[tris + 2] = vert + 1;
                triangles[tris + 3] = vert + 1;
                triangles[tris + 4] = vert + width + 1;
                triangles[tris + 5] = vert + width + 2;

                vert++;
                tris += 6;
            }
            vert++;
        }

        mesh.vertices = vertices;
        mesh.triangles = triangles;
        mesh.uv = uvs;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();

        if (meshFilter != null) meshFilter.sharedMesh = mesh;

        if (meshCollider != null)
        {
            meshCollider.sharedMesh = null;
            meshCollider.sharedMesh = mesh;
        }

        MeshRenderer mr = GetComponent<MeshRenderer>();
        if (terrainMaterial != null && mr != null)
        {
            mr.material = terrainMaterial;
        }
    }

    public float GetHeightAtPosition(Vector3 worldPos)
    {
        Vector3 rayStart = new Vector3(worldPos.x, transform.position.y + 100f, worldPos.z);
        int layerMask = 1 << LayerMask.NameToLayer("Terrain");

        if (Physics.Raycast(rayStart, Vector3.down, out RaycastHit hit, 200f, layerMask))
        {
            return hit.point.y;
        }
        return transform.position.y;
    }
}