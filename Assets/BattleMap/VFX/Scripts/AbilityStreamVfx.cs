using System.Collections;
using UnityEngine;

/// <summary>
/// Анимирует направленный поток жизненной силы от цели к кастеру (для способности высасывания жизни).
/// </summary>
public class AbilityStreamVfx : MonoBehaviour
{
    [Header("Компоненты потока")]
    public Transform streamHead;
    public LineRenderer tetherLine;
    public ParticleSystem absorbFlashPrefab;

    private float baseLineWidth = 0.14f;

    public static void Launch(
        GameObject streamPrefab,
        Vector3 startWorldPos,
        Unit targetUnit,
        Unit casterUnit,
        float duration = 0.42f)
    {
        if (!Application.isPlaying || streamPrefab == null) return;

        GameObject go = Instantiate(streamPrefab, startWorldPos, Quaternion.identity);
        AbilityStreamVfx stream = go.GetComponent<AbilityStreamVfx>();
        if (stream == null)
        {
            stream = go.AddComponent<AbilityStreamVfx>();
        }
        stream.Begin(startWorldPos, targetUnit, casterUnit, duration);
    }

    private void Begin(Vector3 startWorldPos, Unit targetUnit, Unit casterUnit, float duration)
    {
        if (tetherLine == null) tetherLine = GetComponentInChildren<LineRenderer>();
        if (tetherLine != null)
        {
            baseLineWidth = tetherLine.startWidth;
            tetherLine.useWorldSpace = true;
            tetherLine.positionCount = 12;
        }
        StartCoroutine(AnimateCoroutine(startWorldPos, targetUnit, casterUnit, Mathf.Max(0.15f, duration)));
    }

    private IEnumerator AnimateCoroutine(Vector3 fallbackStart, Unit targetUnit, Unit casterUnit, float duration)
    {
        Vector3 cachedEnd = casterUnit != null ? casterUnit.transform.position + Vector3.up * 0.9f : fallbackStart;
        Vector3 midOffset = Vector3.up * 0.65f;

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float eased = t * t * (3f - 2f * t);

            Vector3 startPos = targetUnit != null ? targetUnit.transform.position + Vector3.up * 0.85f : fallbackStart;
            Vector3 endPos = casterUnit != null ? casterUnit.transform.position + Vector3.up * 0.9f : cachedEnd;
            cachedEnd = endPos;

            Vector3 controlPos = Vector3.Lerp(startPos, endPos, 0.5f) + midOffset;
            Vector3 headPos = EvaluateQuadraticBezier(startPos, controlPos, endPos, eased);

            if (streamHead != null)
            {
                streamHead.position = headPos;
            }

            if (tetherLine != null)
            {
                int count = tetherLine.positionCount;
                for (int i = 0; i < count; i++)
                {
                    float u = (count > 1) ? (float)i / (count - 1) : 1f;
                    Vector3 pt = EvaluateQuadraticBezier(startPos, controlPos, endPos, u * eased);
                    float wave = Mathf.Sin(u * Mathf.PI * 3f - Time.time * 18f) * 0.08f * Mathf.Sin(u * Mathf.PI);
                    pt += Vector3.up * wave;
                    tetherLine.SetPosition(i, pt);
                }

                float pulse = Mathf.Sin(t * Mathf.PI);
                tetherLine.startWidth = baseLineWidth * (0.4f + 0.6f * pulse);
                tetherLine.endWidth = baseLineWidth * (0.65f + 0.5f * pulse);
            }

            yield return null;
        }

        // Останавливаем излучение шлейфа и запускаем вспышку поглощения на кастере
        if (streamHead != null)
        {
            streamHead.position = cachedEnd;
            var psList = streamHead.GetComponentsInChildren<ParticleSystem>();
            foreach (var ps in psList)
            {
                ps.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }
        }

        if (absorbFlashPrefab != null)
        {
            ParticleSystem flash = Instantiate(absorbFlashPrefab, cachedEnd, Quaternion.identity);
            flash.Play(true);
            Destroy(flash.gameObject, 1.5f);
        }

        // Плавно гасим связующий луч
        if (tetherLine != null)
        {
            float fade = 0.2f;
            float fElapsed = 0f;
            float wStart = tetherLine.startWidth;
            float wEnd = tetherLine.endWidth;
            while (fElapsed < fade)
            {
                fElapsed += Time.deltaTime;
                float k = 1f - Mathf.Clamp01(fElapsed / fade);
                tetherLine.startWidth = wStart * k;
                tetherLine.endWidth = wEnd * k;
                yield return null;
            }
            tetherLine.enabled = false;
        }

        Destroy(gameObject, 1.25f);
    }

    private static Vector3 EvaluateQuadraticBezier(Vector3 a, Vector3 b, Vector3 c, float t)
    {
        float inv = 1f - t;
        return inv * inv * a + 2f * inv * t * b + t * t * c;
    }
}
