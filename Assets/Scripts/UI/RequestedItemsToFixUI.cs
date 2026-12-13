using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

[Serializable]
public class RepairMaterialIconEntry
{
    public string materialName;
    public Sprite icon;
}

public class RequestedItemsToFixUI : MonoBehaviour
{
    private static RequestedItemsToFixUI _instance;
    public static RequestedItemsToFixUI Instance
    {
        get
        {
            if (_instance == null)
            {
                _instance = FindFirstObjectByType<RequestedItemsToFixUI>(FindObjectsInactive.Include);
            }
            return _instance;
        }
    }

    [Header("UI References")]
    [SerializeField] private TextMeshProUGUI requestedItemsText;
    [SerializeField] private Image materialIconImage;
    [SerializeField] private TextMeshProUGUI quantityText;
    [SerializeField] private Button plusButton;
    [SerializeField] private Button minusButton;
    [SerializeField] private Button fixButton;
    [SerializeField] private Button cancelButton;

    [Header("Material Icons (Fallback)")]
    [SerializeField] private List<RepairMaterialIconEntry> materialIcons = new List<RepairMaterialIconEntry>();

    private RepairableStructure currentStructure;
    private int selectedQuantity;
    private int maxAllowedQuantity;
    private bool listenersRegistered;

    private void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }
        _instance = this;

        RegisterListeners();
        gameObject.SetActive(false);
    }

    private void OnDestroy()
    {
        if (plusButton != null) plusButton.onClick.RemoveListener(OnPlusClicked);
        if (minusButton != null) minusButton.onClick.RemoveListener(OnMinusClicked);
        if (fixButton != null) fixButton.onClick.RemoveListener(OnFixClicked);
        if (cancelButton != null) cancelButton.onClick.RemoveListener(OnCancelClicked);

        if (_instance == this)
        {
            _instance = null;
        }
    }

    private void Update()
    {
        if (!gameObject.activeSelf) return;

        Keyboard keyboard = Keyboard.current;
        if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
        {
            Close();
        }
    }

    private void RegisterListeners()
    {
        if (listenersRegistered) return;
        listenersRegistered = true;

        if (plusButton != null) plusButton.onClick.AddListener(OnPlusClicked);
        if (minusButton != null) minusButton.onClick.AddListener(OnMinusClicked);
        if (fixButton != null) fixButton.onClick.AddListener(OnFixClicked);
        if (cancelButton != null) cancelButton.onClick.AddListener(OnCancelClicked);
    }

    public void OpenForStructure(RepairableStructure structure)
    {
        if (structure == null || !structure.NeedsRepair) return;

        RegisterListeners();
        currentStructure = structure;

        float missingPercent = Mathf.Max(0f, 1f - structure.HealthPercent);
        int neededForFull = Mathf.CeilToInt(missingPercent / structure.RepairPercentPerItem);
        int ownedInInventory = InventorySystem.Instance != null
            ? InventorySystem.Instance.GetItemCount(structure.RepairMaterialName)
            : 0;

        maxAllowedQuantity = Mathf.Min(neededForFull, ownedInInventory);
        selectedQuantity = maxAllowedQuantity;

        UpdateMaterialIcon(structure.RepairMaterialName);
        RefreshUI();

        gameObject.SetActive(true);
        transform.SetAsLastSibling();

        if (UIManager.Instance != null)
        {
            UIManager.Instance.SetUIOpen(gameObject, true);
        }
        else
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }

    public void Close()
    {
        currentStructure = null;
        gameObject.SetActive(false);

        if (UIManager.Instance != null)
        {
            UIManager.Instance.SetUIOpen(gameObject, false);
        }
        else
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }

    private void OnPlusClicked()
    {
        if (selectedQuantity < maxAllowedQuantity)
        {
            selectedQuantity++;
            RefreshUI();
        }
    }

    private void OnMinusClicked()
    {
        if (selectedQuantity > 0)
        {
            selectedQuantity--;
            RefreshUI();
        }
    }

    private void OnFixClicked()
    {
        if (currentStructure == null || selectedQuantity <= 0)
        {
            return;
        }

        if (InventorySystem.Instance == null ||
            !InventorySystem.Instance.ConsumeItem(currentStructure.RepairMaterialName, selectedQuantity))
        {
            InventorySystem.Instance?.ShowInventoryMessage($"Not enough {currentStructure.RepairMaterialName}!");
            return;
        }

        currentStructure.ApplyRepair(selectedQuantity);
        InventorySystem.Instance?.ShowInventoryMessage(
            $"Repaired {currentStructure.StructureName} ({Mathf.RoundToInt(currentStructure.HealthPercent * 100f)}% HP)");
        Close();
    }

    private void OnCancelClicked()
    {
        Close();
    }

    private void RefreshUI()
    {
        if (currentStructure == null) return;

        int curHp = Mathf.CeilToInt(currentStructure.CurrentHealth);
        int maxHp = Mathf.CeilToInt(currentStructure.MaxHealth);
        int pct = Mathf.RoundToInt(currentStructure.HealthPercent * 100f);

        if (requestedItemsText != null)
        {
            requestedItemsText.text =
                $"{currentStructure.StructureName} - {curHp}/{maxHp} HP ({pct}%)\nNeed {currentStructure.RepairMaterialName} to repair:";
        }

        if (quantityText != null)
        {
            quantityText.text = $"x{selectedQuantity}";
        }

        if (plusButton != null) plusButton.interactable = selectedQuantity < maxAllowedQuantity;
        if (minusButton != null) minusButton.interactable = selectedQuantity > 0;
        if (fixButton != null) fixButton.interactable = selectedQuantity > 0;
    }

    private void UpdateMaterialIcon(string materialName)
    {
        if (materialIconImage == null) return;

        Sprite icon = InventorySystem.Instance != null ? InventorySystem.Instance.GetIconForItem(materialName) : null;
        if (icon == null)
        {
            for (int i = 0; i < materialIcons.Count; i++)
            {
                if (string.Equals(materialIcons[i].materialName, materialName, StringComparison.OrdinalIgnoreCase))
                {
                    icon = materialIcons[i].icon;
                    break;
                }
            }
        }

        if (icon != null)
        {
            materialIconImage.sprite = icon;
            materialIconImage.preserveAspect = true;
        }
    }
}
