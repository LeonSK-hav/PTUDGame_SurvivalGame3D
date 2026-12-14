using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

[Serializable]
public class ConsumableFoodRange
{
    public string itemName;
    public int minHealth;
    public int maxHealth;
    public int minStamina;
    public int maxStamina;
}

public class ItemContextMenu : MonoBehaviour
{
    public static ItemContextMenu Instance { get; private set; }

    [Header("Context Menu UI")]
    [SerializeField] private RectTransform contextMenuPanel;
    [SerializeField] private Button consumeButton;
    [SerializeField] private Button destroyButton;

    [Header("Confirm Screen UI")]
    [SerializeField] private RectTransform confirmScreenRect;
    [SerializeField] private TextMeshProUGUI confirmationQuestionText;
    [SerializeField] private Button yesButton;
    [SerializeField] private Button noButton;

    [Header("Player References")]
    [SerializeField] private PlayerHealth playerHealth;
    [SerializeField] private PlayerStamina playerStamina;

    [Header("Messages")]
    [SerializeField] private string nonConsumableWarning = "THIS OBJECT CAN BE CONSUMED!";

    [Header("Food Stat Ranges")]
    [SerializeField] private List<ConsumableFoodRange> foodRanges = new List<ConsumableFoodRange>
    {
        new ConsumableFoodRange { itemName = "Apple", minHealth = 10, maxHealth = 20, minStamina = 10, maxStamina = 20 },
        new ConsumableFoodRange { itemName = "Banana", minHealth = 8, maxHealth = 15, minStamina = 15, maxStamina = 25 },
        new ConsumableFoodRange { itemName = "Avocado", minHealth = 15, maxHealth = 25, minStamina = 15, maxStamina = 25 },
        new ConsumableFoodRange { itemName = "Watermelon", minHealth = 20, maxHealth = 35, minStamina = 20, maxStamina = 30 }
    };

    private ItemSlot targetSlot;
    private int openedFrame = -1;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        if (playerHealth == null)
        {
            playerHealth = FindFirstObjectByType<PlayerHealth>();
        }
        if (playerStamina == null)
        {
            playerStamina = FindFirstObjectByType<PlayerStamina>();
        }

        if (consumeButton != null)
        {
            consumeButton.onClick.AddListener(OnConsumeClicked);
        }
        if (destroyButton != null)
        {
            destroyButton.onClick.AddListener(OnDestroyClicked);
        }
        if (yesButton != null)
        {
            yesButton.onClick.AddListener(OnConfirmYesClicked);
        }
        if (noButton != null)
        {
            noButton.onClick.AddListener(OnConfirmNoClicked);
        }

        HideContextMenu();
        HideConfirmScreen();
    }

    private void OnDestroy()
    {
        if (consumeButton != null) consumeButton.onClick.RemoveListener(OnConsumeClicked);
        if (destroyButton != null) destroyButton.onClick.RemoveListener(OnDestroyClicked);
        if (yesButton != null) yesButton.onClick.RemoveListener(OnConfirmYesClicked);
        if (noButton != null) noButton.onClick.RemoveListener(OnConfirmNoClicked);

        if (Instance == this)
        {
            Instance = null;
        }
    }

    private void Update()
    {
        if (InventorySystem.Instance != null && !InventorySystem.Instance.isOpen)
        {
            HideContextMenu();
            HideConfirmScreen();
            return;
        }

        if (contextMenuPanel != null && contextMenuPanel.gameObject.activeSelf && Time.frameCount != openedFrame)
        {
            Mouse mouse = Mouse.current;
            if (mouse != null && (mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame))
            {
                Vector2 mousePos = mouse.position.ReadValue();
                if (!RectTransformUtility.RectangleContainsScreenPoint(contextMenuPanel, mousePos, null))
                {
                    HideContextMenu();
                }
            }
        }
    }

    public void Show(ItemSlot slot, Vector2 screenPosition)
    {
        if (slot == null || slot.IsEmpty || contextMenuPanel == null)
        {
            return;
        }

        targetSlot = slot;
        openedFrame = Time.frameCount;

        contextMenuPanel.gameObject.SetActive(true);
        contextMenuPanel.position = ClampToScreen(screenPosition, contextMenuPanel);
        contextMenuPanel.SetAsLastSibling();
    }

    private Vector2 ClampToScreen(Vector2 desiredPos, RectTransform panel)
    {
        Vector2 size = panel.rect.size;
        float x = Mathf.Clamp(desiredPos.x, 10f, Mathf.Max(10f, Screen.width - size.x - 10f));
        float y = Mathf.Clamp(desiredPos.y, size.y + 10f, Mathf.Max(size.y + 10f, Screen.height - 10f));
        return new Vector2(x, y);
    }

    private void HideContextMenu()
    {
        if (contextMenuPanel != null && contextMenuPanel.gameObject.activeSelf)
        {
            contextMenuPanel.gameObject.SetActive(false);
        }
    }

    private void HideConfirmScreen()
    {
        if (confirmScreenRect != null && confirmScreenRect.gameObject.activeSelf)
        {
            confirmScreenRect.gameObject.SetActive(false);
        }
    }

    private void OnConsumeClicked()
    {
        HideContextMenu();

        if (targetSlot == null || targetSlot.IsEmpty)
        {
            return;
        }

        string itemName = targetSlot.ItemName;
        ConsumableFoodRange food = FindFoodRange(itemName);
        if (food == null)
        {
            InventorySystem.Instance?.ShowInventoryMessage(nonConsumableWarning);
            return;
        }

        int hpGain = UnityEngine.Random.Range(food.minHealth, food.maxHealth + 1);
        int staminaGain = UnityEngine.Random.Range(food.minStamina, food.maxStamina + 1);

        if (playerHealth != null)
        {
            playerHealth.Heal(hpGain);
        }
        if (playerStamina != null)
        {
            playerStamina.RestoreStamina(staminaGain);
        }

        targetSlot.SetQuantity(targetSlot.Quantity - 1);
        InventorySystem.Instance?.ShowInventoryMessage($"Consumed {itemName}: +{hpGain} HP, +{staminaGain} Stamina");
    }

    private void OnDestroyClicked()
    {
        HideContextMenu();

        if (targetSlot == null || targetSlot.IsEmpty)
        {
            return;
        }

        if (confirmationQuestionText != null)
        {
            confirmationQuestionText.text = $"Bạn có chắc chắn muốn xóa vật phẩm {targetSlot.ItemName} này không?";
        }

        if (confirmScreenRect != null)
        {
            confirmScreenRect.gameObject.SetActive(true);
            confirmScreenRect.SetAsLastSibling();
        }
    }

    private void OnConfirmYesClicked()
    {
        HideConfirmScreen();

        if (targetSlot != null && !targetSlot.IsEmpty)
        {
            targetSlot.ClearSlot();
            InventorySystem.Instance?.CompactSlots();
        }
        targetSlot = null;
    }

    private void OnConfirmNoClicked()
    {
        HideConfirmScreen();
    }

    private ConsumableFoodRange FindFoodRange(string itemName)
    {
        for (int i = 0; i < foodRanges.Count; i++)
        {
            if (string.Equals(foodRanges[i].itemName, itemName, StringComparison.OrdinalIgnoreCase))
            {
                return foodRanges[i];
            }
        }
        return null;
    }
}
