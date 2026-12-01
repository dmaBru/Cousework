using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Триггер всплывающей подсказки способности при наведении курсора мыши.
/// </summary>
public class AbilityTooltipTrigger : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    public AbilityData ability;

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (ability != null && AbilityTooltip.Instance != null)
        {
            AbilityTooltip.Instance.Show(ability, transform.position);
        }
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (AbilityTooltip.Instance != null)
        {
            AbilityTooltip.Instance.Hide();
        }
    }

    private void OnDisable()
    {
        if (AbilityTooltip.Instance != null)
        {
            AbilityTooltip.Instance.Hide();
        }
    }
}
