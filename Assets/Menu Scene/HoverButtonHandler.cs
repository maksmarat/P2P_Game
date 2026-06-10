using UnityEngine;
using UnityEngine.EventSystems;

public class HoverButtonHandler : MonoBehaviour
{
    [SerializeField] private GameObject settingsWindow;
    private int hoverCount = 0;

    private void Start()
    {
    }

    public void OnHoverEnter()
    {
        hoverCount++;
        settingsWindow.SetActive(true);
    }

    public void OnHoverExit()
    {
        hoverCount--;
        if (hoverCount <= 0)
        {
            hoverCount = 0;
            settingsWindow.SetActive(false);
        }
    }
}

