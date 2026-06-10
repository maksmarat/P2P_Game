using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class BuildLobbyManager : MonoBehaviour
{
    [Header("Ссылки на кнопки Build")]
    public List<Button> buildButtons;

    [Header("Ссылки на соответствующие BuildMenu (нижние плашки)")]
    public List<GameObject> buildMenus;

    private int currentOpenIndex = -1;

    private void Start()
    {
        // Назначаем события на кнопки
        for (int i = 0; i < buildButtons.Count; i++)
        {
            int index = i; // важно для замыкания
            buildButtons[i].onClick.AddListener(() => ToggleBuildMenu(index));
        }

        // Отключить все меню при старте
        foreach (var menu in buildMenus)
        {
            menu.SetActive(false);
        }
    }

    private void ToggleBuildMenu(int index)
    {
        Image slotImage;
        // Если уже открыто это же меню — закроем его
        if (currentOpenIndex == index)
        {
            slotImage = buildButtons[index].GetComponent<Image>();
            slotImage.color = Color.white;
            buildMenus[index].SetActive(false);
            currentOpenIndex = -1;
            return;
        }

        // Закрыть предыдущие
        for (int i = 0; i < buildMenus.Count; i++)
        {
            slotImage = buildButtons[i].GetComponent<Image>();
            slotImage.color = Color.white;
            buildMenus[i].SetActive(false);
        }

        // Открыть нужное
        buildMenus[index].SetActive(true);
        slotImage = buildButtons[index].GetComponent<Image>();
        slotImage.color = Color.green;
        currentOpenIndex = index;
    }
}
