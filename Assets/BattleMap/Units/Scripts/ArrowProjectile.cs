using System;
using System.Collections;
using UnityEngine;

public class ArrowProjectile : MonoBehaviour
{
    [Header("Flight Settings")]
    [SerializeField] private float speed = 16f;
    [SerializeField] private float baseArcHeight = 1.2f;

    public void Launch(Vector3 startPos, Vector3 targetPos, Action onImpact)
    {
        transform.position = startPos;
        Vector3 initialDir = (targetPos - startPos);
        if (initialDir.sqrMagnitude > 0.001f)
        {
            transform.rotation = Quaternion.LookRotation(initialDir.normalized);
        }
        StartCoroutine(FlyRoutine(startPos, targetPos, onImpact));
    }

    private IEnumerator FlyRoutine(Vector3 start, Vector3 target, Action onImpact)
    {
        float distance = Vector3.Distance(start, target);
        // Base duration on flight distance, clamped to keep it snappy and responsive
        float duration = Mathf.Clamp(distance / Mathf.Max(speed, 1f), 0.25f, 0.85f);
        float elapsed = 0f;

        // Dynamic arc height based on distance (shallower for close targets, higher for long shots)
        float currentArcHeight = Mathf.Clamp(distance * 0.25f, 0.6f, baseArcHeight * 1.8f);

        Vector3 prevPos = start;

        while (elapsed < duration)
        {
            // Note: elapsed uses Time.deltaTime so speedup via Spacebar works automatically!
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);

            Vector3 currentPos = Vector3.Lerp(start, target, t);
            float heightBonus = Mathf.Sin(t * Mathf.PI) * currentArcHeight;
            currentPos.y += heightBonus;

            transform.position = currentPos;

            Vector3 velocity = currentPos - prevPos;
            if (velocity.sqrMagnitude > 0.0001f)
            {
                transform.rotation = Quaternion.LookRotation(velocity.normalized);
            }

            prevPos = currentPos;
            yield return null;
        }

        transform.position = target;

        try
        {
            onImpact?.Invoke();
        }
        catch (Exception ex)
        {
            Debug.LogError($"[ArrowProjectile] Error in onImpact callback: {ex}");
        }

        Destroy(gameObject);
    }
}
