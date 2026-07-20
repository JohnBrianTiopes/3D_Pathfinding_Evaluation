using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(LineRenderer))]
public class PathRunner : MonoBehaviour
{
    private LineRenderer lineRenderer;
    private Coroutine drawCoroutine;

    private void Awake()
    {
        lineRenderer = GetComponent<LineRenderer>();
    }

    public void SetupPipeline(Color color, float lineWidth)
    {
        if (lineRenderer == null) lineRenderer = GetComponent<LineRenderer>();

        lineRenderer.startWidth = lineWidth;
        lineRenderer.endWidth = lineWidth;

        // Create a robust visible material
        Shader shader = Shader.Find("Sprites/Default");
        if (shader == null) shader = Shader.Find("Unlit/Color");

        Material mat = new Material(shader);
        mat.color = color;

        lineRenderer.material = mat;
        lineRenderer.startColor = color;
        lineRenderer.endColor = color;
        lineRenderer.positionCount = 0;
    }

    public void AnimatePath(List<Node> path, Vector3 startPos, Vector3 targetPos, float verticalOffset, float delayPerStep)
    {
        if (drawCoroutine != null) StopCoroutine(drawCoroutine);
        if (path == null || path.Count == 0) return;

        // Use baseline Y from startPos
        float baselineY = startPos.y;

        List<Vector3> adjustedPath = new List<Vector3>();

        // Start point
        adjustedPath.Add(new Vector3(startPos.x, baselineY + verticalOffset, startPos.z));

        // Midpoints (flattened to single plane)
        foreach (Node n in path)
        {
            adjustedPath.Add(new Vector3(n.worldPosition.x, baselineY + verticalOffset, n.worldPosition.z));
        }

        // Target point (flattened to match baseline Y plane)
        adjustedPath.Add(new Vector3(targetPos.x, baselineY + verticalOffset, targetPos.z));

        drawCoroutine = StartCoroutine(DrawPathRoutine(adjustedPath, delayPerStep));
    }

    private IEnumerator DrawPathRoutine(List<Vector3> points, float delayPerStep)
    {
        lineRenderer.positionCount = 0;

        if (points == null || points.Count == 0) yield break;

        for (int i = 0; i < points.Count; i++)
        {
            lineRenderer.positionCount = i + 1;
            lineRenderer.SetPosition(i, points[i]);

            if (delayPerStep > 0f)
            {
                yield return new WaitForSeconds(delayPerStep);
            }
        }
    }

    public void ClearPath()
    {
        if (drawCoroutine != null) StopCoroutine(drawCoroutine);
        if (lineRenderer != null) lineRenderer.positionCount = 0;
    }
}