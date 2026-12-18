using System.Collections;
using TMPro;
using UnityEngine;

public class DamagePopup : MonoBehaviour
{
    private TextMeshPro textMesh;
    private float lifetime = 1.0f;
    private float floatSpeed = 1.2f;
    private Color textColor;

    public static DamagePopup Create(Vector3 worldPosition, int amount, bool isArmorDamage, float xOffset = 0f)
    {
        if (!Application.isPlaying) return null;
        GameObject go = new GameObject("DamagePopup");

        Vector3 spawnPos = worldPosition + new Vector3(xOffset + Random.Range(-0.15f, 0.15f), 1.6f, Random.Range(-0.1f, 0.1f));
        go.transform.position = spawnPos;

        DamagePopup popup = go.AddComponent<DamagePopup>();
        popup.SetupDamage(amount, isArmorDamage);
        return popup;
    }

    public static DamagePopup CreateText(Vector3 worldPosition, string text, Color color, float fontSize = 5.5f)
    {
        if (!Application.isPlaying) return null;
        GameObject go = new GameObject("TextPopup");
        Vector3 spawnPos = worldPosition + new Vector3(Random.Range(-0.1f, 0.1f), 1.6f, Random.Range(-0.1f, 0.1f));
        go.transform.position = spawnPos;
        DamagePopup popup = go.AddComponent<DamagePopup>();
        popup.SetupText(text, color, fontSize);
        return popup;
    }

    private void SetupDamage(int amount, bool isArmorDamage)
    {
        Color col = isArmorDamage ? new Color(0.75f, 0.8f, 0.88f, 1f) : new Color(1.0f, 0.22f, 0.22f, 1f);
        SetupText($"-{amount}", col, 5.5f);
    }
    private void SetupText(string text, Color color, float fontSize)
    {
        textMesh = gameObject.AddComponent<TextMeshPro>();
        textMesh.text = text;
        textMesh.fontSize = fontSize;
        textMesh.alignment = TextAlignmentOptions.Center;
        textMesh.fontStyle = FontStyles.Bold;
        textColor = color;
        textMesh.color = textColor;
        textMesh.outlineWidth = 0.22f;
        textMesh.outlineColor = new Color32(15, 15, 20, 255);
        StartCoroutine(AnimateAndDestroy());
    }

    private void LateUpdate()
    {
        if (Camera.main != null)
        {
            transform.forward = Camera.main.transform.forward;
        }
    }

    private IEnumerator AnimateAndDestroy()
    {
        float elapsed = 0f;
        Vector3 originalScale = Vector3.one;
        transform.localScale = originalScale * 1.35f;
        while (elapsed < lifetime)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / lifetime;
            transform.position += Vector3.up * floatSpeed * Time.deltaTime;
            if (t < 0.2f)
            {
                transform.localScale = Vector3.Lerp(originalScale * 1.35f, originalScale, t / 0.2f);
            }
            if (t > 0.45f)
            {
                float fadeT = (t - 0.45f) / 0.55f;
                Color c = textColor;
                c.a = Mathf.Lerp(1f, 0f, fadeT);
                textMesh.color = c;
            }
            yield return null;
        }
        Destroy(gameObject);
    }
}