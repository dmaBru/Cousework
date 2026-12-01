using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public enum ButtonSoundType
{
    Default,
    Ability,
    Node,
    Unit,
    None
}

/// <summary>
/// Автоматически воспроизводит звук при нажатии на UI элемент (Button, Toggle).
/// </summary>
[RequireComponent(typeof(Selectable))]
public class UIButtonSound : MonoBehaviour, IPointerClickHandler
{
    [Tooltip("Тип звука кнопки")]
    public ButtonSoundType soundType = ButtonSoundType.Default;

    [Tooltip("Если true, проигрывается звук выбора способности (для совместимости)")]
    public bool isAbilityButton
    {
        get => soundType == ButtonSoundType.Ability;
        set { if (value) soundType = ButtonSoundType.Ability; }
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        Selectable selectable = GetComponent<Selectable>();
        if (selectable != null && !selectable.IsInteractable()) return;
        if (GameAudioManager.Instance == null) return;

        switch (soundType)
        {
            case ButtonSoundType.Default:
                GameAudioManager.Instance.PlayButtonClick();
                break;
            case ButtonSoundType.Ability:
                GameAudioManager.Instance.PlayAbilitySelect();
                break;
            case ButtonSoundType.Node:
                GameAudioManager.Instance.PlayNodeSelect();
                break;
            case ButtonSoundType.Unit:
                GameAudioManager.Instance.PlayUnitSelect();
                break;
            case ButtonSoundType.None:
                break;
        }
    }
}
