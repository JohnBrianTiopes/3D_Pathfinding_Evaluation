using System.Collections;
using UnityEngine;

public class DynamicObstacle : MonoBehaviour
{
    [Header("Layer Assignment")]
    public LayerMask obstacleLayer;

    public bool HasFallen { get; private set; } = false;

    public void FallOntoPath(Vector3 targetPosition, System.Action onFallComplete)
    {
        if (HasFallen) return;
        HasFallen = true;

        StartCoroutine(AnimateFallRoutine(targetPosition, onFallComplete));
    }

    private IEnumerator AnimateFallRoutine(Vector3 targetPosition, System.Action onFallComplete)
    {
        Vector3 startPos = transform.position;
        Quaternion startRot = transform.rotation;

        Vector3 directionToBlock = (targetPosition - startPos).normalized;
        if (directionToBlock == Vector3.zero) directionToBlock = transform.forward;

        Quaternion targetRot = Quaternion.LookRotation(directionToBlock) * Quaternion.Euler(90f, 0f, 0f);

        float duration = 0.5f;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / duration;
            float gravityT = t * t;

            transform.rotation = Quaternion.Slerp(startRot, targetRot, gravityT);
            transform.position = Vector3.Lerp(startPos, targetPosition, gravityT);

            yield return null;
        }

        transform.rotation = targetRot;
        transform.position = targetPosition;


        int layerIndex = GetLayerIndexFromMask(obstacleLayer);
        if (layerIndex >= 0)
        {
            SetLayerRecursively(gameObject, layerIndex);
        }

        Debug.Log($"<color=orange>[DynamicObstacle]</color> Tree '{gameObject.name}' fell on path node at {transform.position}!");

        onFallComplete?.Invoke();
    }

    private int GetLayerIndexFromMask(LayerMask mask)
    {
        int layerVal = mask.value;
        if (layerVal == 0) return -1;
        int layerIndex = 0;
        while (layerVal > 1)
        {
            layerVal >>= 1;
            layerIndex++;
        }
        return layerIndex;
    }

    private void SetLayerRecursively(GameObject obj, int newLayer)
    {
        if (obj == null) return;
        obj.layer = newLayer;
        foreach (Transform child in obj.transform)
        {
            if (child != null) SetLayerRecursively(child.gameObject, newLayer);
        }
    }
}