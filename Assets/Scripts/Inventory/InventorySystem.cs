using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

[Serializable]
public class InventoryItemIconEntry
{
    public string itemName;
    public Sprite icon;
}

public class InventorySystem : MonoBehaviour
{
    public static InventorySystem Instance { get; private set; }

    [Header("Inventory UI")]
    [SerializeField] private GameObject inventoryScreenUI;
    [SerializeField] private TextMeshProUGUI statusMessageText;
    [SerializeField, Min(0.5f)] private float statusMessageDuration = 2.0f;

    [Header("Item Icons")]
    [SerializeField] private List<InventoryItemIconEntry> itemIcons = new List<InventoryItemIconEntry>();

    private readonly List<ItemSlot> slots = new List<ItemSlot>();
    private Coroutine statusCoroutine;

    public bool isOpen { get; private set; }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        CollectSlots();

        if (inventoryScreenUI != null)
        {
            inventoryScreenUI.SetActive(false);
            isOpen = false;
        }

        if (statusMessageText != null)
        {
            statusMessageText.gameObject.SetActive(false);
        }
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    private void Update()
    {
        if (BedInteraction.IsSleepingGlobal || Time.timeScale <= 0f)
        {
            return;
        }

        Keyboard keyboard = Keyboard.current;
        if (keyboard != null && keyboard.iKey.wasPressedThisFrame)
        {
            ToggleInventory();
        }
    }

    public void ToggleInventory()
    {
        if (isOpen)
        {
            CloseInventory();
        }
        else
        {
            OpenInventory();
        }
    }

    public void OpenInventory()
    {
        if (inventoryScreenUI == null || isOpen) return;

        isOpen = true;
        inventoryScreenUI.SetActive(true);

        if (UIManager.Instance != null)
        {
            UIManager.Instance.SetUIOpen(inventoryScreenUI, true);
        }
        else
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }

    public void CloseInventory()
    {
        if (inventoryScreenUI == null || !isOpen) return;

        isOpen = false;
        inventoryScreenUI.SetActive(false);

        if (UIManager.Instance != null)
        {
            UIManager.Instance.SetUIOpen(inventoryScreenUI, false);
        }
        else
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }

    public bool AddItem(string itemName, int amount = 1)
    {
        if (string.IsNullOrEmpty(itemName) || amount <= 0)
        {
            return false;
        }

        if (slots.Count == 0)
        {
            CollectSlots();
        }

        // Kiểm tra xem có đủ chỗ trống (gộp vào ô cùng loại + ô trống) cho toàn bộ số lượng không
        int availableCapacity = 0;
        for (int i = 0; i < slots.Count; i++)
        {
            ItemSlot slot = slots[i];
            if (slot.IsEmpty || string.Equals(slot.ItemName, itemName, StringComparison.OrdinalIgnoreCase))
            {
                availableCapacity += slot.RemainingSpace;
            }
        }

        if (availableCapacity < amount)
        {
            ShowInventoryMessage("Inventory Full!");
            return false;
        }

        Sprite icon = GetSpriteForItem(itemName);
        int remaining = amount;

        // Ưu tiên cộng dồn vào các ô đã có cùng loại vật phẩm (tối đa 5/ô)
        for (int i = 0; i < slots.Count && remaining > 0; i++)
        {
            ItemSlot slot = slots[i];
            if (!slot.IsEmpty &&
                string.Equals(slot.ItemName, itemName, StringComparison.OrdinalIgnoreCase) &&
                slot.RemainingSpace > 0)
            {
                int addNow = Mathf.Min(remaining, slot.RemainingSpace);
                slot.SetQuantity(slot.Quantity + addNow);
                remaining -= addNow;
            }
        }

        // Đặt phần còn lại vào ô trống đầu tiên
        for (int i = 0; i < slots.Count && remaining > 0; i++)
        {
            ItemSlot slot = slots[i];
            if (slot.IsEmpty)
            {
                int addNow = Mathf.Min(remaining, slot.MaxStack);
                slot.SetItem(itemName, icon, addNow);
                remaining -= addNow;
            }
        }

        return true;
    }

    public int GetItemCount(string itemName)
    {
        if (string.IsNullOrEmpty(itemName)) return 0;
        if (slots.Count == 0) CollectSlots();

        int total = 0;
        for (int i = 0; i < slots.Count; i++)
        {
            if (slots[i] != null && !slots[i].IsEmpty &&
                string.Equals(slots[i].ItemName, itemName, StringComparison.OrdinalIgnoreCase))
            {
                total += slots[i].Quantity;
            }
        }
        return total;
    }

    public bool ConsumeItem(string itemName, int amount = 1)
    {
        if (string.IsNullOrEmpty(itemName) || amount <= 0) return false;
        if (GetItemCount(itemName) < amount) return false;

        int remaining = amount;
        for (int i = slots.Count - 1; i >= 0 && remaining > 0; i--)
        {
            ItemSlot slot = slots[i];
            if (slot != null && !slot.IsEmpty &&
                string.Equals(slot.ItemName, itemName, StringComparison.OrdinalIgnoreCase))
            {
                int take = Mathf.Min(remaining, slot.Quantity);
                slot.SetQuantity(slot.Quantity - take);
                remaining -= take;
            }
        }

        return remaining == 0;
    }

    public void CompactSlots()
    {
        if (slots.Count == 0)
        {
            CollectSlots();
        }

        int writeIndex = 0;
        for (int readIndex = 0; readIndex < slots.Count; readIndex++)
        {
            ItemSlot readSlot = slots[readIndex];
            if (readSlot == null || readSlot.IsEmpty) continue;

            if (readIndex != writeIndex)
            {
                ItemSlot writeSlot = slots[writeIndex];
                string itemName = readSlot.ItemName;
                int qty = readSlot.Quantity;
                DragDrop dragItem = readSlot.CurrentDragItem;

                readSlot.DetachDragItem();
                writeSlot.AttachExistingDragItem(dragItem, itemName, qty);
            }
            writeIndex++;
        }
    }

    public void ShowInventoryMessage(string message)
    {
        if (statusMessageText == null)
        {
            Debug.Log($"[InventorySystem] {message}");
            return;
        }

        if (statusCoroutine != null)
        {
            StopCoroutine(statusCoroutine);
        }
        statusCoroutine = StartCoroutine(ShowStatusRoutine(message));
    }

    private IEnumerator ShowStatusRoutine(string message)
    {
        statusMessageText.text = message;
        statusMessageText.gameObject.SetActive(true);
        yield return new WaitForSecondsRealtime(statusMessageDuration);
        statusMessageText.gameObject.SetActive(false);
        statusCoroutine = null;
    }

    private void CollectSlots()
    {
        slots.Clear();
        if (inventoryScreenUI == null) return;

        ItemSlot[] found = inventoryScreenUI.GetComponentsInChildren<ItemSlot>(true);
        for (int i = 0; i < found.Length; i++)
        {
            if (found[i] != null)
            {
                slots.Add(found[i]);
            }
        }
    }

    public Sprite GetIconForItem(string itemName)
    {
        return GetSpriteForItem(itemName);
    }

    private Sprite GetSpriteForItem(string itemName)
    {
        for (int i = 0; i < itemIcons.Count; i++)
        {
            if (string.Equals(itemIcons[i].itemName, itemName, StringComparison.OrdinalIgnoreCase))
            {
                return itemIcons[i].icon;
            }
        }
        return null;
    }
}
