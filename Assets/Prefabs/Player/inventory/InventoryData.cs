using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

public class InventoryData : MonoBehaviour, IPointerEnterHandler, IPointerClickHandler
{
    private TextMeshProUGUI helpInfoText;
    public int upgradeInfo = 0;
    public int upgradeLevel = 0;

    private void Start()
    {
        if (GameObject.FindGameObjectWithTag("HelpInfoText"))
            helpInfoText = GameObject.FindGameObjectWithTag("HelpInfoText").GetComponent<TextMeshProUGUI>();
        transform.localScale = new Vector3(1, 1, 1);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        string name = UpgradeDescriptionDatabase.Instance.GetUpgradeName(upgradeInfo);
        string desc = UpgradeDescriptionDatabase.Instance.GetUpgradeDescription(upgradeInfo, upgradeLevel);

        if (name != "") helpInfoText.text = $"[{name}] \n{desc}";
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
        if (upgradeInfo == 0 || gameObject.CompareTag("weapon parts")) { return; }

        Transform player = NetworkUtils.GetPlayerByNetworkId(PlayerMovement.LocalPlayerId).transform;

        UniversalUpgradeSpawn uus = FindAnyObjectByType<UniversalUpgradeSpawn>();

        if (upgradeInfo > 0)
        {
            int[] upgrade = { upgradeInfo, upgradeLevel };
            uus.SpawnWeaponUpgradeRpc(player.position, upgrade);
        }
        else 
            uus.SpawnDisposableUpgradeRpc(player.position, -upgradeInfo);

        upgradeInfo = 0;
        upgradeLevel = 0;

        GetComponent<Image>().sprite = GameObject.FindGameObjectWithTag("inventoryPartsObject").GetComponent<Image>().sprite;
    }

}