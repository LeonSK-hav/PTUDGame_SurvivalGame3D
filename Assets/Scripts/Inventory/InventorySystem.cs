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
        if (inventoryScreenUI == null) return;

        isOpen = !isOpen;
        inventoryScreenUI.SetActive(isOpen);

        if (UIManager.Instance != null)
        {
            UIManager.Instance.SetUIOpen(inventoryScreenUI, isOpen);
        }
        else
        {
            Cursor.lockState = isOpen ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = isOpen;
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
