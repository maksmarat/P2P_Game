using System.Collections.Generic;
using UnityEngine;
using Unity.Netcode;
using TMPro;
using System.Collections;

public class GeneratedChip : NetworkBehaviour
{
    public ChipTargetType targetType;
    public ChipTier tier;

    public StatType[] stats;
    public int[] values;
    
    public int timerToDestroy;

    public List<StatModifier> modifiers = new();
    public Sprite sprite;
    private TextMeshPro text;

    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();

        if (IsServer)
        {
            SetGeneratedChipRpc(targetType, tier, stats, values);

            if (timerToDestroy != 0) {
                StartCoroutine(IsTimeOut(timerToDestroy));
            }
        }
    }

    IEnumerator IsTimeOut(int number)
    {
        yield return new WaitForSeconds(number);

        PublicDestroy();
    }

    [Rpc(SendTo.Everyone)]
    public void SetGeneratedChipRpc(ChipTargetType type, ChipTier chipTier, StatType[] stats, int[] values)
    {
        targetType = type;
        tier = chipTier;
        modifiers.Clear();
        text = transform.GetComponentInChildren<TextMeshPro>();
        text.text = "";

        for (int i = 0; i < stats.Length && i < values.Length; i++)
        {
            modifiers.Add(new StatModifier
            {
                stat = stats[i],
                value = values[i]
            });
            text.text += $"{stats[i]}\n{values[i]}%\n";
        }
    }

    public void PublicDestroy()
    {
        OnDestroyRpc();
    }

    [Rpc(SendTo.Everyone)]
    private void OnDestroyRpc()
    {
        gameObject.GetComponent<Collider>().enabled = false;
        gameObject.GetComponent<MeshRenderer>().enabled = false;
        text.text = "";

        if (IsServer)
            gameObject.GetComponent<NetworkObject>().Despawn();
    }
}
