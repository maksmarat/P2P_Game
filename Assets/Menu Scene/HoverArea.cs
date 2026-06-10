using UnityEngine;
using UnityEngine.EventSystems;

public class HoverArea : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [SerializeField] private HoverButtonHandler controller;

    public void OnPointerEnter(PointerEventData eventData)
    {
        controller.OnHoverEnter();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        controller.OnHoverExit();
    }
}
