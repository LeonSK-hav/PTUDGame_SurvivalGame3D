using UnityEngine;
using UnityEngine.EventSystems;

public class ItemSlot : MonoBehaviour, IDropHandler
{
    public GameObject Item
    {
        get
        {
            if (transform.childCount > 0)
                return transform.GetChild(0).gameObject;
            return null;
        }
    }

    public void OnDrop(PointerEventData eventData)
    {
        // Nếu ô đang trống thì tiếp nhận vật phẩm
        // (Logic kéo-thả chính được xử lý bởi InventoryManager; DragDrop/InventorySystem không còn tồn tại trong dự án)
        if (Item == null)
        {
            if (InventoryManager.Instance != null)
            {
                InventoryManager.Instance.RefreshUI();
            }
        }
    }
}
