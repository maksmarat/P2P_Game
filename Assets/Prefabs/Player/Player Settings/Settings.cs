using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Unity.Netcode;

public class Settings : MonoBehaviour
{
    public GameObject settingsGameObject;
    private bool isOpen = true;

    public void OpenSettings()
    {
        settingsGameObject.gameObject.SetActive(isOpen);
        isOpen = !isOpen;
    }
}