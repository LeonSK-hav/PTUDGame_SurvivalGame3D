using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class InteractableObject : MonoBehaviour
{
    [Header("Interaction Settings")]
    [SerializeField] private string itemName = "Interactable Object";

    public string ItemName => itemName;

    public string GetItemName()
    {
        return itemName;
    }
}
