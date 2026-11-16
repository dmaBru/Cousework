using TMPro;
using UnityEngine;

public class GlobalMapPointsUI : MonoBehaviour
{
    public static GlobalMapPointsUI Instance { get; private set; }

    [Header("UI")]
    public TextMeshProUGUI pointsText;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    private void Start()
    {
        UpdatePointsText();
    }

    private void Update()
    {
        UpdatePointsText();
    }

    public void UpdatePointsText()
    {
        if (pointsText != null)
        {
            pointsText.text = $"Очки: <color=#FFD54F><b>{RunManager.Points}</b></color>";
        }
    }
}
