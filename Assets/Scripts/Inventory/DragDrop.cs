using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[RequireComponent(typeof(RectTransform))]
[RequireComponent(typeof(CanvasGroup))]
[RequireComponent(typeof(Image))]
public class DragDrop : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerClickHandler
{
    private RectTransform rectTransform;
    private CanvasGroup canvasGroup;
    private Image iconImage;
    private Canvas rootCanvas;

    private Transform originalParent;
    private Vector2 originalAnchoredPos;
    private bool wasDroppedOnValidSlot;

    public ItemSlot OriginalSlot { get; private set; }
    public string ItemName { get; private set; }
    public Sprite ItemSprite => iconImage != null ? iconImage.sprite : null;

    private void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
        canvasGroup = GetComponent<CanvasGroup>();
        iconImage = GetComponent<Image>();
        rootCanvas = GetComponentInParent<Canvas>()?.rootCanvas;
    }

    public void Initialize(ItemSlot ownerSlot, string itemName, Sprite sprite)
    {
        OriginalSlot = ownerSlot;
        ItemName = itemName;

        if (iconImage == null) iconImage = GetComponent<Image>();
        if (iconImage != null)
        {
            iconImage.sprite = sprite;
            iconImage.preserveAspect = true;
            iconImage.raycastTarget = true;
        }

        if (rootCanvas == null)
        {
            rootCanvas = GetComponentInParent<Canvas>()?.rootCanvas;
        }
    }

    public void SetOwnerSlot(ItemSlot newSlot)
    {
        OriginalSlot = newSlot;
    }

    public void MarkDroppedOnValidSlot()
    {
        wasDroppedOnValidSlot = true;
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Right &&
            OriginalSlot != null && !OriginalSlot.IsEmpty)
        {
            ItemContextMenu.Instance?.Show(OriginalSlot, eventData.position);
        }
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (OriginalSlot == null || OriginalSlot.IsEmpty)
        {
            eventData.pointerDrag = null;
            return;
        }

        if (rootCanvas == null)
        {
            rootCanvas = GetComponentInParent<Canvas>()?.rootCanvas;
        }

        originalParent = transform.parent;
        originalAnchoredPos = rectTransform.anchoredPosition;
        wasDroppedOnValidSlot = false;

        if (rootCanvas != null)
        {
            transform.SetParent(rootCanvas.transform, true);
            transform.SetAsLastSibling();
        }

        canvasGroup.alpha = 0.6f;
        canvasGroup.blocksRaycasts = false;
    }

    public void OnDrag(PointerEventData eventData)
    {
        float scaleFactor = rootCanvas != null && rootCanvas.scaleFactor > 0f ? rootCanvas.scaleFactor : 1f;
        rectTransform.anchoredPosition += eventData.delta / scaleFactor;
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        canvasGroup.alpha = 1f;
        canvasGroup.blocksRaycasts = true;

        if (!wasDroppedOnValidSlot && originalParent != null)
        {
            transform.SetParent(originalParent, false);
            rectTransform.anchoredPosition = originalAnchoredPos;
            OriginalSlot?.EnsureQuantityTextOnTop();
        }
    }
}
