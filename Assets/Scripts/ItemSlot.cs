using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class ItemSlot : MonoBehaviour, IDropHandler, IPointerClickHandler
{
    [Header("Slot Settings")]
    [SerializeField, Min(1)] private int maxStack = 5;
    [SerializeField] private TextMeshProUGUI quantityText;

    public string ItemName { get; private set; }
    public int Quantity { get; private set; }
    public DragDrop CurrentDragItem { get; private set; }

    public int MaxStack => maxStack;
    public bool IsEmpty => string.IsNullOrEmpty(ItemName) || Quantity <= 0 || CurrentDragItem == null;
    public int RemainingSpace => IsEmpty ? maxStack : Mathf.Max(0, maxStack - Quantity);

    private void Awake()
    {
        if (quantityText == null)
        {
            quantityText = GetComponentInChildren<TextMeshProUGUI>(true);
        }

        if (quantityText != null)
        {
            quantityText.raycastTarget = false;
        }

        UpdateQuantityUI();
    }

    public void SetItem(string itemName, Sprite sprite, int quantity)
    {
        ItemName = itemName;
        Quantity = Mathf.Clamp(quantity, 1, maxStack);

        if (CurrentDragItem == null)
        {
            CurrentDragItem = CreateDragItemObject(itemName, sprite);
        }
        else
        {
            CurrentDragItem.Initialize(this, itemName, sprite);
        }

        UpdateQuantityUI();
        EnsureQuantityTextOnTop();
    }

    public void SetQuantity(int newQuantity)
    {
        if (newQuantity <= 0)
        {
            ClearSlot();
            return;
        }

        Quantity = Mathf.Clamp(newQuantity, 1, maxStack);
        UpdateQuantityUI();
        EnsureQuantityTextOnTop();
    }

    public void ClearSlot()
    {
        ItemName = string.Empty;
        Quantity = 0;

        if (CurrentDragItem != null)
        {
            Destroy(CurrentDragItem.gameObject);
            CurrentDragItem = null;
        }

        UpdateQuantityUI();
    }

    public void DetachDragItem()
    {
        ItemName = string.Empty;
        Quantity = 0;
        CurrentDragItem = null;
        UpdateQuantityUI();
    }

    public void AttachExistingDragItem(DragDrop dragItem, string itemName, int quantity)
    {
        ItemName = itemName;
        Quantity = Mathf.Clamp(quantity, 1, maxStack);
        CurrentDragItem = dragItem;

        RectTransform itemRect = dragItem.GetComponent<RectTransform>();
        dragItem.transform.SetParent(transform, false);
        itemRect.anchorMin = new Vector2(0.1f, 0.1f);
        itemRect.anchorMax = new Vector2(0.9f, 0.9f);
        itemRect.offsetMin = Vector2.zero;
        itemRect.offsetMax = Vector2.zero;
        itemRect.localScale = Vector3.one;

        dragItem.SetOwnerSlot(this);
        UpdateQuantityUI();
        EnsureQuantityTextOnTop();
    }

    public void EnsureQuantityTextOnTop()
    {
        if (quantityText != null)
        {
            quantityText.transform.SetAsLastSibling();
        }
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Right && !IsEmpty)
        {
            ItemContextMenu.Instance?.Show(this, eventData.position);
        }
    }

    public void OnDrop(PointerEventData eventData)
    {
        if (eventData.pointerDrag == null) return;

        DragDrop dragged = eventData.pointerDrag.GetComponent<DragDrop>();
        if (dragged == null) return;

        ItemSlot sourceSlot = dragged.OriginalSlot;
        if (sourceSlot == null || sourceSlot == this) return;

        // 1. Ô đích đang trống -> chuyển vật phẩm sang ô này
        if (IsEmpty)
        {
            string movedName = sourceSlot.ItemName;
            int movedQty = sourceSlot.Quantity;
            sourceSlot.DetachDragItem();
            AttachExistingDragItem(dragged, movedName, movedQty);
            dragged.MarkDroppedOnValidSlot();
            return;
        }

        // 2. Ô đích chứa cùng loại vật phẩm -> gộp nếu tổng <= maxStack (5)
        if (string.Equals(ItemName, sourceSlot.ItemName, StringComparison.OrdinalIgnoreCase))
        {
            int combined = Quantity + sourceSlot.Quantity;
            if (combined <= maxStack)
            {
                SetQuantity(combined);
                sourceSlot.DetachDragItem();
                dragged.MarkDroppedOnValidSlot();
                Destroy(dragged.gameObject);
            }
            else
            {
                InventorySystem.Instance?.ShowInventoryMessage("Exceeds maximum items per slot! (Max 5)");
            }
            return;
        }

        // 3. Ô đích chứa vật phẩm khác loại -> hoán đổi 2 ô
        string targetName = ItemName;
        int targetQty = Quantity;
        DragDrop targetDragItem = CurrentDragItem;

        string sourceName = sourceSlot.ItemName;
        int sourceQty = sourceSlot.Quantity;

        sourceSlot.DetachDragItem();
        DetachDragItem();

        AttachExistingDragItem(dragged, sourceName, sourceQty);
        sourceSlot.AttachExistingDragItem(targetDragItem, targetName, targetQty);
        dragged.MarkDroppedOnValidSlot();
    }

    private DragDrop CreateDragItemObject(string itemName, Sprite sprite)
    {
        GameObject iconObj = new GameObject($"{itemName}_Inv", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(CanvasGroup), typeof(DragDrop));
        iconObj.transform.SetParent(transform, false);

        RectTransform rt = iconObj.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.1f, 0.1f);
        rt.anchorMax = new Vector2(0.9f, 0.9f);
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        rt.localScale = Vector3.one;

        DragDrop drag = iconObj.GetComponent<DragDrop>();
        drag.Initialize(this, itemName, sprite);
        return drag;
    }

    private void UpdateQuantityUI()
    {
        if (quantityText != null)
        {
            quantityText.text = $"x{Quantity}";
        }
    }
}
