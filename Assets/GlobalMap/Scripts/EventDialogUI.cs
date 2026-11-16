using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[System.Serializable]
public class EventChoiceButtonUI
{
    public GameObject buttonRoot;
    public Button button;
    public TextMeshProUGUI buttonText;
}

public class EventDialogUI : MonoBehaviour
{
    private static EventDialogUI instance;
    public static EventDialogUI Instance
    {
        get
        {
            if (instance == null)
            {
                instance = FindFirstObjectByType<EventDialogUI>(FindObjectsInactive.Include);
            }
            return instance;
        }
    }

    [Header("Ссылки на элементы UI сцены")]
    public GameObject dialogRoot;
    public TextMeshProUGUI titleText;
    public TextMeshProUGUI descText;
    public TextMeshProUGUI effectText;
    public List<EventChoiceButtonUI> choiceButtons = new List<EventChoiceButtonUI>();

    private System.Action onCompleteCallback;

    private void Awake()
    {
        if (instance == null) instance = this;
    }

    public void Show(GameEvent gameEvent, System.Action onComplete)
    {
        onCompleteCallback = onComplete;
        if (dialogRoot != null) dialogRoot.SetActive(true);

        if (titleText != null) titleText.text = gameEvent.title;
        if (descText != null) descText.text = gameEvent.description;
        if (effectText != null) effectText.text = $"<i>{gameEvent.effectText}</i>";

        for (int i = 0; i < choiceButtons.Count; i++)
        {
            var btnUI = choiceButtons[i];
            if (btnUI == null || btnUI.buttonRoot == null) continue;

            if (i < gameEvent.choices.Count)
            {
                var choice = gameEvent.choices[i];
                btnUI.buttonRoot.SetActive(true);
                if (btnUI.buttonText != null) btnUI.buttonText.text = choice.buttonText;
                if (btnUI.button != null)
                {
                    btnUI.button.onClick.RemoveAllListeners();
                    btnUI.button.onClick.AddListener(() =>
                    {
                        choice.onChosen?.Invoke();
                        Hide();
                        onCompleteCallback?.Invoke();
                    });
                }
            }
            else
            {
                btnUI.buttonRoot.SetActive(false);
            }
        }
    }

    public void Hide()
    {
        if (dialogRoot != null) dialogRoot.SetActive(false);
    }
}
