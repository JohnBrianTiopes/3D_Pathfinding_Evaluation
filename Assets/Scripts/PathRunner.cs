using System;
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

        Shader shader = Shader.Find("Sprites/Default");
        if (shader == null) shader = Shader.Find("Unlit/Color");

        Material mat = new Material(shader);
        mat.color = color;

        lineRenderer.material = mat;
        lineRenderer.startColor = color;
        lineRenderer.endColor = color;
        lineRenderer.positionCount = 0;
    }

    public void AnimatePath(List<Node> fullPath, Vector3 startPos, Vector3 targetPos, float yOffset, Vector3 sideOffset, float delayPerStep, Action onMidpointReached = null)
    {
        if (drawCoroutine != null) StopCoroutine(drawCoroutine);
        if (fullPath == null || fullPath.Count == 0) return;

        List<Vector3> points = new List<Vector3>();

        points.Add(startPos + new Vector3(0f, yOffset, 0f) + sideOffset);

        foreach (Node n in fullPath)
        {
            points.Add(n.worldPosition + new Vector3(0f, yOffset, 0f) + sideOffset);
        }

        points.Add(targetPos + new Vector3(0f, yOffset, 0f) + sideOffset);

        drawCoroutine = StartCoroutine(DrawPathRoutine(points, delayPerStep, onMidpointReached));
    }

    private IEnumerator DrawPathRoutine(List<Vector3> points, float delayPerStep, Action onMidpointReached)
    {
        lineRenderer.positionCount = 0;
        if (points == null || points.Count == 0) yield break;

        int midIndex = points.Count / 2;
        bool midpointFired = false;

        for (int i = 0; i < points.Count; i++)
        {
            lineRenderer.positionCount = i + 1;
            lineRenderer.SetPosition(i, points[i]);

            if (i >= midIndex && !midpointFired)
            {
                midpointFired = true;
                Debug.Log("<color=green>[PathRunner] Midpoint reached! Triggering dynamic obstacle spawn...</color>");
                onMidpointReached?.Invoke();
            }

            if (delayPerStep > 0f)
            {
                yield return new WaitForSeconds(delayPerStep);
            }
            else
            {
                yield return null; 
            }
        }
    }

    public void ClearPath()
    {
        if (drawCoroutine != null) StopCoroutine(drawCoroutine);
        if (lineRenderer != null) lineRenderer.positionCount = 0;
    }
}