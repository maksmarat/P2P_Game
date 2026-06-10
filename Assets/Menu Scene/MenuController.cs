using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

public class MenuController : MonoBehaviour
{
    [SerializeField] private Sprite normalSprite;
    [SerializeField] private Sprite activeSprite;

    [System.Serializable]
    public class MenuTab
    {
        public string tabName;
        public GameObject tabContent;
        public Button tabButton;
    }

    public MenuTab[] tabs;

    private GameObject currentOpenTab = null;
    private Button currentActiveButton = null;

    void Start()
    {
        foreach (var tab in tabs)
        {
            tab.tabContent.SetActive(false);

            if (tab.tabButton != null)
            {
                string capturedTabName = tab.tabName;
                tab.tabButton.onClick.AddListener(() => OpenTab(capturedTabName));
                SetButtonSprite(tab.tabButton, false);
            }
        }

        OpenTab("Home");
    }

    public void OpenTab(string tabName)
    {
        foreach (var tab in tabs)
        {
            bool isThisTab = tab.tabName == tabName;

            if (isThisTab)
            {
                if (currentOpenTab == tab.tabContent)
                    return;

                if (currentOpenTab != null)
                    currentOpenTab.SetActive(false);
                if (currentActiveButton != null)
                    SetButtonSprite(currentActiveButton, false);

                tab.tabContent.SetActive(true);
                SetButtonSprite(tab.tabButton, true);

                currentOpenTab = tab.tabContent;
                currentActiveButton = tab.tabButton;
            }
            else
            {
                tab.tabContent.SetActive(false);
            }
        }
    }

    private void SetButtonSprite(Button button, bool isActive)
    {
        Image img = button.GetComponent<Image>();
        if (img != null && button.gameObject.name != "Settings")
        {
            img.sprite = isActive ? activeSprite : normalSprite;
        }
    }

}
