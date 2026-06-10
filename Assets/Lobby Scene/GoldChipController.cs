using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.EventSystems;
using System.Collections;

public class GoldChipController : MonoBehaviour
{
    [System.Serializable]
    public class GoldChipData
    {
        public string chipName;
        public string description;
        public Sprite icon;
    }

    public GoldChipData[] allChips;
    public Button[] goldChipButtons;
    public Button[] selectedSlots;
    public GameObject all_chips;

    public GameObject infoPanel;
    public TMP_Text infoText;

    private int currentlySelectedSlotIndex = -1;
    private int[] selectedChipIndices;
    private PlayerMovement pm;
    private PlayerWeapon pw;

    void Start()
    {
        StartCoroutine(LateStart());
    }

    private IEnumerator LateStart()
    {
        yield return new WaitForSeconds(0.3f);

        pm = Camera.main.transform.parent.parent.GetComponent<PlayerMovement>();
        pw = pm.weapon;

        for (int i = 0; i < selectedSlots.Length; i++)
        {

        }

        for (int i = 0; i < goldChipButtons.Length; i++)
        {
            int index = i;
            goldChipButtons[i].onClick.AddListener(() => SelectChip(index));

            TMP_Text goldChipText = goldChipButtons[i].GetComponentInChildren<TMP_Text>();
            goldChipText.text = allChips[i].chipName;
            // Наведение
            EventTrigger trigger = goldChipButtons[i].gameObject.AddComponent<EventTrigger>();

            AddTrigger(trigger, EventTriggerType.PointerEnter, () => ShowInfo(index));
            AddTrigger(trigger, EventTriggerType.PointerExit, () => HideInfo());
        }

        infoPanel.SetActive(false);

        selectedChipIndices = new int[selectedSlots.Length];
        for (int i = 0; i < selectedChipIndices.Length; i++)
            selectedChipIndices[i] = -1;

        for (int i = 0; i < selectedSlots.Length; i++)
        {
            int slotIndex = i;
            selectedSlots[i].onClick.AddListener(() => SelectSlot(slotIndex));
        }
    }

    void SelectSlot(int slotIndex)
    {
        currentlySelectedSlotIndex = slotIndex;
        all_chips.transform.position = new Vector3(selectedSlots[currentlySelectedSlotIndex].transform.position.x, all_chips.transform.position.y, 0);
        infoPanel.transform.position = all_chips.transform.position + new Vector3(330, 18, 0);
    }

    void AddTrigger(EventTrigger trigger, EventTriggerType type, UnityEngine.Events.UnityAction action)
    {
        EventTrigger.Entry entry = new EventTrigger.Entry { eventID = type };
        entry.callback.AddListener((eventData) => action());
        trigger.triggers.Add(entry);
    }

    void ShowInfo(int index)
    {
        GoldChipData chip = allChips[index];
        infoText.text = $"<b><size=150%><align=\"center\">{chip.chipName}</align></size></b>\n{chip.description}";

        infoPanel.SetActive(true);
    }

    void HideInfo()
    {
        infoPanel.SetActive(false);
    }

    void SelectChip(int chipIndex)
    {
        // Отменяем предыдущий выбор, если он был
        int previousChip = selectedChipIndices[currentlySelectedSlotIndex];
        if (previousChip != -1)
        {
            goldChipButtons[previousChip].interactable = true;
        }

        // Назначаем новый чип
        GoldChipData chip = allChips[chipIndex];
        TMP_Text slotText = selectedSlots[currentlySelectedSlotIndex].GetComponentInChildren<TMP_Text>();
        Image slotImage = selectedSlots[currentlySelectedSlotIndex].GetComponent<Image>();

        slotText.text = chip.chipName;
        slotImage.sprite = chip.icon;
        slotImage.color = Color.white;

        // Обновляем данные
        goldChipButtons[chipIndex].interactable = false;
        selectedChipIndices[currentlySelectedSlotIndex] = chipIndex;
    }

    public void ApplyGoldChips()
    {
        for (int i = 0; i < selectedChipIndices.Length; i++)
        {
            switch (selectedChipIndices[i])
            {
                case 0:
                    pw.alwaysCritOnPierce = true;
                    break;
                case 1:
                    pm.LifeCountMax += 2;
                    break;
                case 2:
                    break;
                case 3:
                    break;
                case 4:
                    break;
                case 5:
                    break;
                case 6:
                    break;
                case 7:
                    break;
                case 8:
                    break;
                default:
                    break;
            }

        }
    }

}
