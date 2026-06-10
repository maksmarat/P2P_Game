using UnityEngine;
using TMPro;
using System;
using System.Collections.Generic;

public enum StatTypeUI
{
    Speed,
    Health,
    Armor,
    BulletSpeed,
    Damage,
    CritChance,
    ShieldVampirism,
    FireRate
}

public class StatDisplayUI : MonoBehaviour
{
    public PlayerMovement pm;
    public PlayerWeapon pw;
    public GameObject displayStatsObject;

    private Dictionary<StatTypeUI, TextMeshProUGUI> statTexts = new Dictionary<StatTypeUI, TextMeshProUGUI>();

    private void Start()
    {
        DisplayStats();

        UpdateDisplay(); // начальное отображение
    }

    private void FixedUpdate()
    {
        UpdateDisplay();
    }

    public void DisplayStats()
    {
        TextMeshProUGUI[] texts = displayStatsObject.GetComponentsInChildren<TextMeshProUGUI>();
        StatTypeUI[] statTypes = (StatTypeUI[])Enum.GetValues(typeof(StatTypeUI));

        if (texts.Length < statTypes.Length)
        {
            Debug.LogWarning("Недостаточно TextMeshProUGUI для всех StatTypeUI!");
            return;
        }

        for (int i = 0; i < statTypes.Length; i++)
        {
            statTexts[statTypes[i]] = texts[i];
        }
    }

    public void UpdateDisplay()
    {
        foreach (var stat in statTexts.Keys)
        {
            string display = stat switch
            {
                StatTypeUI.Speed => $"Скорость: {pm.speed * 10:F0}",
                StatTypeUI.Health => $"Максимальное Здоровье: {pm.hpMax * 10:F0}",
                StatTypeUI.Armor => $"Максимальная Броня: {pm.armorMax * 10:F0}",
                StatTypeUI.BulletSpeed => $"Скорость пули: {pw.weapon_bulletSpeed * pw.bulletSpeed:F0}",
                StatTypeUI.Damage => $"Урон: {pw.bulletDamage * pw.weapon_damage * 9:F0} - {pw.bulletDamage * pw.weapon_damage * 11:F0}",
                StatTypeUI.CritChance => $"Крит. шанс: {(pw.criticalChance * 100f):F0}%",
                StatTypeUI.ShieldVampirism => $"Щит. вампиризм: {(pw.shieldVampirism * 1000f):F0}%",
                StatTypeUI.FireRate => $"Скорость стрельбы: {(1f / (pw.cooldownFire[0] / pw.cooldownFireScale)):F2}/сек",
                _ => ""
            };

            statTexts[stat].text = display;
        }
    }
}
