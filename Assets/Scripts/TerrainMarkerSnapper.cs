using UnityEngine;

[ExecuteAlways]
public class TerrainMarkerSnapper : MonoBehaviour
{
    public GridVoxelizer voxelizer;

    private void Update()
    {
        if (voxelizer == null) return;

        Vector3 pos = transform.position;
        float groundY = voxelizer.GetTerrainHeightAtPosition(pos);

        // Offset Y by half the scale (radius) so the bottom touches the ground
        float radiusOffset = transform.localScale.y * 0.5f;

        transform.position = new Vector3(pos.x, groundY + radiusOffset, pos.z);
    }
}