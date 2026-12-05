using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Hover target in the pause menu: a weapon slot, artifact slot or relic cell. Pointer enter / exit asks PauseMenu
/// to show / hide the item tooltip. Kind + index say which held item (PauseMenu resolves it, so the target never
/// holds stale data). Needs a raycast-target Graphic on itself or a child.
/// </summary>
public class PauseTooltipTarget : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    public enum Kind { Weapon, Artifact, Relic }

    public Kind kind;
    [Tooltip("Slot index: weapon / artifact slot, or position in the relic grid.")]
    public int index;
    public PauseMenu menu;

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (menu != null)
            menu.ShowTooltip(this);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (menu != null)
            menu.HideTooltip(this);
    }

    private void OnDisable()
    {
        if (menu != null)
            menu.HideTooltip(this);
    }
}
