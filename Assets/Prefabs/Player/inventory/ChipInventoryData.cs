using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class ChipInventoryData : MonoBehaviour, IPointerEnterHandler, IPointerClickHandler
{
    public GameObject chipPrefab;
    public List<StatModifier> generatedModifiers = new();
    public ChipTargetType targetType;
    public ChipTier tier;

    private TextMeshProUGUI helpInfoText;

    private void Start()
    {
        if (GameObject.FindGameObjectWithTag("HelpInfoText"))
            helpInfoText = GameObject.FindGameObjectWithTag("HelpInfoText").GetComponent<TextMeshProUGUI>();
        transform.localScale = new Vector3(1, 1, 1);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {

        if (generatedModifiers.Count != 0)
        {
            helpInfoText.text = "Chip Info \n";

            for (int i = 0; i < generatedModifiers.Count; i++)
            {
                helpInfoText.text += $"{generatedModifiers[i].stat} = {generatedModifiers[i].value}% \n";
            }
            
        }
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        helpInfoText.text = "";

        if (eventData.button == PointerEventData.InputButton.Right)
        {
            OnRightClick();
        }
    }

    void OnRightClick()
    {
        if (generatedModifiers.Count == 0) { return; }

        Transform player = NetworkUtils.GetPlayerByNetworkId(PlayerMovement.LocalPlayerId).transform;

        List<StatType> stats = new();
        List<int> values = new();

        for (int i = 0; i < generatedModifiers.Count; i++)
        {
            stats.Add(generatedModifiers[i].stat);
            values.Add(generatedModifiers[i].value);
        }

        FindAnyObjectByType<UniversalUpgradeSpawn>().SpawnChipRpc(player.position, targetType, tier, stats.ToArray(), values.ToArray(), 60);
        generatedModifiers.Clear();

        GetComponent<Image>().sprite = GameObject.FindGameObjectWithTag("inventoryPartsObject").GetComponent<Image>().sprite;
    }
}