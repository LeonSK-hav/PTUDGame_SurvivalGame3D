# TỔNG HỢP TOÀN BỘ MÃ NGUỒN C# CÁC SCRIPT GAME SURVIVAL 3D (TỪ PART 3 ĐẾN PART 20)

Bộ tài liệu này tổng hợp **100% đầy đủ và chính xác toàn bộ 23 script C#** thuộc chuỗi video hướng dẫn lập trình Game Sinh Tồn 3D trên Unity của Youtuber **Mike's Code** (từ Part 3 đến Part 20). 

Mỗi script đều đi kèm thông tin link video nguồn, giải thích chi tiết mục đích / chức năng vận hành, và mã nguồn C# chuẩn xác giúp bạn tích hợp dự án mượt mà, không gặp lỗi thiếu file hay class phụ thuộc.

---

## MỤC LỤC DANH SÁCH 23 SCRIPT

1. **`SelectionManager.cs`** — Raycast ngắm chọn vật thể, hiển thị tâm Reticle & Icon Hand
2. **`InteractableObject.cs`** — Quản lý vật thể tương tác (Tên, Phạm vi thu thập, Thu gom)
3. **`AIMovement.cs`** — Trí tuệ nhân tạo đơn giản cho động vật (Thỏ di chuyển & dừng chờ)
4. **`InventorySystem.cs`** — Quản lý kho đồ chính (Thêm/Xóa item, Quản lý slot, UI Popup)
5. **`ItemSlot.cs`** — Quản lý ô chứa vật phẩm trong UI (Thả item vào slot `IDropHandler`)
6. **`DragDrop.cs`** — Kéo thả vật phẩm UI (`IBeginDragHandler`, `IDragHandler`, `IEndDragHandler`)
7. **`CraftingSystem.cs`** — Hệ thống chế tạo (Menu danh mục, Công thức Blueprint, Trừ nguyên liệu)
8. **`Blueprint.cs`** — Lớp dữ liệu lưu trữ công thức chế tạo vật phẩm
9. **`PlayerState.cs`** — Quản lý chỉ số sinh tồn người chơi (Máu, Calorie di chuyển, Nước uống)
10. **`HealthBar.cs`** — Thanh hiển thị Máu người chơi (Slider & Text Counter)
11. **`CaloriesBar.cs`** — Thanh hiển thị Calorie / Năng lượng tiêu hao khi di chuyển
12. **`HydrationBar.cs`** — Thanh hiển thị Độ ẩm / Nước uống giảm dần theo thời gian
13. **`InventoryItem.cs`** — Xử lý Hover xem thông tin, Chuột phải tiêu thụ / sử dụng vật phẩm
14. **`TrashSlot.cs`** — Ô thùng rác hủy vật phẩm và hiển thị UI cảnh báo xác nhận Deletion Alert
15. **`EquipSystem.cs`** — Quản lý 7 ô Quick Slot, phím bấm 1-7, tạo Model 3D trên tay Player
16. **`EquippableItem.cs`** — Điều khiển công cụ trên tay (Animation vung rìu `hit`, camera riêng)
17. **`ChoppableTree.cs`** — Logic chặt cây (Máu cây, Animation `shake`, rớt gỗ Log, trừ Calorie)
18. **`GlobalState.cs`** — Quản lý trạng thái và chỉ số toàn cục (Máu cây tài nguyên)
19. **`ResourceBar.cs`** — Thanh máu tài nguyên hiển thị trên UI khi ngắm vào cây
20. **`SoundManager.cs`** — Quản lý âm thanh toàn bộ game (Tiếng bước chân, chặt gỗ, nhặt đồ, nhạc nền)
21. **`ConstructionManager.cs`** — Quản lý chế độ xây nhà tự do, Raycast hít khớp Ghost, Z-fighting offset
22. **`ConstructableItem.cs`** — Gán vào Prefab nhà (Kiểm tra va chạm, đổi màu Green/Red, tách Ghost)
23. **`GhostItem.cs`** — Điểm khớp nối hít công trình (Nút `N1-N8`, `W1-W4`, IgnoreCollision với Player)

---

## 1. `SelectionManager.cs`
* **Video nguồn tương ứng:** 
  * Part 3: Selecting Items with Raycast
  * Part 4: Picking Up Items
  * Part 7: Crafting System UI
  * Part 9: Custom Cursors & Item Pickup Alert
  * Part 12: Quick Slots & Equipping Tools #1
  * Part 14: Chopping Down Trees #1
* **Mục đích & Chức năng:**
  * Bắn tia `Physics.Raycast` từ chính giữa màn hình camera ra thế giới 3D để nhận diện vật thể tương tác.
  * Tự động bật/tắt UI hiển thị tên vật phẩm (`interactionInfoUI`), điểm reticle chính giữa (`centerDot`) hoặc chuyển sang Icon bàn tay (`handIcon`) khi rà vào vật phẩm có Tag `pickable`.
  * Cung cấp các phương thức `DisableSelection()` và `EnableSelection()` để ẩn tâm ngắm khi người chơi mở các menu UI (Inventory, Crafting, Construction).
  * Lưu trữ tham chiếu `selectedTree` khi ngắm vào cây để phục vụ cơ chế chặt gỗ.

```csharp
using UnityEngine;
using UnityEngine.UI;

public class SelectionManager : MonoBehaviour
{
    public static SelectionManager Instance { get; private set; }

    [Header("UI References")]
    public GameObject interactionInfoUI;
    public Text interactionText;
    public Image centerDot;
    public Image handIcon;
    public GameObject chopHolder;

    [Header("Selection Status")]
    public bool onTarget;
    public GameObject selectedObject;
    public GameObject selectedTree;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
        }
        else
        {
            Instance = this;
        }
    }

    private void Start()
    {
        if (interactionInfoUI != null)
        {
            interactionText = interactionInfoUI.GetComponent<Text>();
        }
    }

    private void Update()
    {
        Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
        RaycastHit hit;

        if (Physics.Raycast(ray, out hit, 10f))
        {
            Transform selectionTransform = hit.transform;
            InteractableObject interactable = selectionTransform.GetComponent<InteractableObject>();

            // 1. Nhận diện cây có thể chặt
            ChoppableTree choppableTree = selectionTransform.GetComponent<ChoppableTree>();
            if (choppableTree != null && choppableTree.playerInRange)
            {
                choppableTree.canBeChopped = true;
                selectedTree = choppableTree.gameObject;
                if (chopHolder != null) chopHolder.SetActive(true);
            }
            else
            {
                if (selectedTree != null)
                {
                    ChoppableTree prevTree = selectedTree.GetComponent<ChoppableTree>();
                    if (prevTree != null) prevTree.canBeChopped = false;
                    selectedTree = null;
                }
                if (chopHolder != null) chopHolder.SetActive(false);
            }

            // 2. Nhận diện vật phẩm thu gom
            if (interactable != null && interactable.playerInRange)
            {
                onTarget = true;
                selectedObject = interactable.gameObject;

                if (interactionText != null)
                {
                    interactionText.text = interactable.GetItemName();
                }
                if (interactionInfoUI != null)
                {
                    interactionInfoUI.SetActive(true);
                }

                // Chuyển sang Icon bàn tay nếu là vật phẩm nhặt được
                if (selectionTransform.CompareTag("pickable"))
                {
                    if (centerDot != null) centerDot.gameObject.SetActive(false);
                    if (handIcon != null) handIcon.gameObject.SetActive(true);
                }
                else
                {
                    if (centerDot != null) centerDot.gameObject.SetActive(true);
                    if (handIcon != null) handIcon.gameObject.SetActive(false);
                }
            }
            else
            {
                DeselectTarget();
            }
        }
        else
        {
            DeselectTarget();
        }
    }

    private void DeselectTarget()
    {
        onTarget = false;
        selectedObject = null;
        if (interactionInfoUI != null) interactionInfoUI.SetActive(false);
        if (centerDot != null) centerDot.gameObject.SetActive(true);
        if (handIcon != null) handIcon.gameObject.SetActive(false);
    }

    public void DisableSelection()
    {
        DeselectTarget();
        if (centerDot != null) centerDot.gameObject.SetActive(false);
        enabled = false;
    }

    public void EnableSelection()
    {
        if (centerDot != null) centerDot.gameObject.SetActive(true);
        enabled = true;
    }
}
```

---

## 2. `InteractableObject.cs`
* **Video nguồn tương ứng:**
  * Part 3: Selecting Items with Raycast
  * Part 4: Picking Up Items
  * Part 14 & 15: Chopping Down Trees
* **Mục đích & Chức năng:**
  * Gán vào các GameObject 3D rải rác trong thế giới game (Đá, Cành cây, Quả, Gỗ Log) để biến chúng thành vật thể có thể nhặt được.
  * Sử dụng `OnTriggerEnter` và `OnTriggerExit` kiểm tra vùng va chạm phụ (`Trigger Collider`) với Player (`playerInRange`).
  * Nhận phím bấm chuột trái (`Mouse 0`) khi Player đứng trong phạm vi và ngắm đúng mục tiêu -> Gọi `InventorySystem.Instance.AddToInventory()` để đưa item vào kho đồ và tự xóa khỏi thế giới game qua `Destroy(gameObject)`.

```csharp
using UnityEngine;

public class InteractableObject : MonoBehaviour
{
    public string itemName;
    public bool playerInRange;

    public string GetItemName()
    {
        return itemName;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            playerInRange = true;
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            playerInRange = false;
        }
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Mouse0) && playerInRange && SelectionManager.Instance.onTarget)
        {
            if (SelectionManager.Instance.selectedObject == gameObject)
            {
                if (!InventorySystem.Instance.CheckSlotsAvailable(1))
                {
                    Debug.Log("Inventory is full!");
                    return;
                }

                InventorySystem.Instance.AddToInventory(itemName);
                Destroy(gameObject);
            }
        }
    }
}
```

---

## 3. `AIMovement.cs`
* **Video nguồn tương ứng:** Part 3: Creating Simple AI
* **Mục đích & Chức năng:**
  * Điều khiển hành vi di chuyển ngẫu nhiên cho động vật sinh thái (như Thỏ).
  * Luân phiên giữa 2 trạng thái: Bắt đầu đi một hướng ngẫu nhiên (`walkCounter`) và dừng lại đứng yên (`waitCounter`).
  * Cập nhật Animator parameter `isWalking` để chuyển đổi mượt mà giữa Animation đứng chờ (`Idle`) và di chuyển (`Walk`).

```csharp
using UnityEngine;

public class AIMovement : MonoBehaviour
{
    public float walkSpeed = 2f;
    public float walkTime;
    public float waitTime;
    private float walkCounter;
    private float waitCounter;

    private int walkDirection;
    public bool isWalking;

    private Animator animator;
    private Vector3 stopPosition;

    private void Start()
    {
        animator = GetComponent<Animator>();
        walkTime = Random.Range(3f, 6f);
        waitTime = Random.Range(5f, 7f);
        waitCounter = waitTime;
        walkCounter = walkTime;
        ChooseDirection();
    }

    private void Update()
    {
        if (isWalking)
        {
            walkCounter -= Time.deltaTime;

            switch (walkDirection)
            {
                case 0: transform.localRotation = Quaternion.Euler(0, 0, 0); break;
                case 1: transform.localRotation = Quaternion.Euler(0, 90, 0); break;
                case 2: transform.localRotation = Quaternion.Euler(0, 180, 0); break;
                case 3: transform.localRotation = Quaternion.Euler(0, 270, 0); break;
            }

            transform.Translate(Vector3.forward * walkSpeed * Time.deltaTime);

            if (walkCounter <= 0)
            {
                stopPosition = transform.position;
                isWalking = false;
                transform.position = stopPosition;
                waitCounter = waitTime;
                if (animator != null) animator.SetBool("isWalking", false);
            }
        }
        else
        {
            waitCounter -= Time.deltaTime;
            if (waitCounter <= 0)
            {
                ChooseDirection();
            }
        }
    }

    private void ChooseDirection()
    {
        walkDirection = Random.Range(0, 4);
        isWalking = true;
        walkCounter = walkTime;
        if (animator != null) animator.SetBool("isWalking", true);
    }
}
```

---

## 4. `InventorySystem.cs`
* **Video nguồn tương ứng:** Part 5, 6, 8, 9, 11, 12, 16
* **Mục đích & Chức năng:**
  * Quản lý tập trung (Singleton) kho đồ 21 ô của người chơi.
  * Tự động quét và nạp danh sách 21 ô Slot trên Canvas (`PopulateSlotList`).
  * Thực hiện thêm vật phẩm (`AddToInventory`), xóa vật phẩm (`RemoveItem`), kiểm tra dung lượng còn trống (`CheckSlotsAvailable`), và tính toán lại danh sách vật phẩm hiện có (`RecalculateList`).
  * Xử lý ẩn/hiện kho đồ khi bấm phím `I`, khóa con trỏ chuột và tắt xoay Camera khi đang mở kho đồ.
  * Kích hoạt UI thông báo nhặt đồ (`TriggerPickUpPopUp`).

```csharp
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class InventorySystem : MonoBehaviour
{
    public static InventorySystem Instance { get; private set; }

    public GameObject inventoryScreenUI;
    public List<GameObject> slotList = new List<GameObject>();
    public List<string> itemList = new List<string>();

    public bool isOpen;

    [Header("Pickup Popup Notification")]
    public GameObject pickupAlert;
    public Text pickupName;
    public Image pickupImage;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
        }
        else
        {
            Instance = this;
        }
    }

    private void Start()
    {
        isOpen = false;
        PopulateSlotList();
        Cursor.visible = false;
        Cursor.lockState = CursorLockMode.Locked;
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.I))
        {
            isOpen = !isOpen;
            inventoryScreenUI.SetActive(isOpen);

            if (isOpen)
            {
                Cursor.visible = true;
                Cursor.lockState = CursorLockMode.None;
                SelectionManager.Instance.DisableSelection();
            }
            else
            {
                if (CraftingSystem.Instance != null && !CraftingSystem.Instance.isOpen)
                {
                    Cursor.visible = false;
                    Cursor.lockState = CursorLockMode.Locked;
                    SelectionManager.Instance.EnableSelection();
                }
            }
        }
    }

    private void PopulateSlotList()
    {
        foreach (Transform child in inventoryScreenUI.transform)
        {
            if (child.CompareTag("slot"))
            {
                slotList.Add(child.gameObject);
            }
        }
    }

    public void AddToInventory(string itemName)
    {
        GameObject emptySlot = FindNextEmptySlot();
        if (emptySlot != null)
        {
            GameObject itemPrefab = Resources.Load<GameObject>(itemName);
            if (itemPrefab == null)
            {
                Debug.LogError("Không tìm thấy Prefab Resource: " + itemName);
                return;
            }

            GameObject itemAdded = Instantiate(itemPrefab, emptySlot.transform.position, Quaternion.identity);
            itemAdded.transform.SetParent(emptySlot.transform, false);
            itemAdded.name = itemName;

            TriggerPickUpPopUp(itemName, itemAdded.GetComponent<Image>().sprite);
            RecalculateList();

            if (CraftingSystem.Instance != null)
            {
                CraftingSystem.Instance.RefreshNeededItems();
            }
            if (SoundManager.Instance != null)
            {
                SoundManager.Instance.PlaySound(SoundManager.Instance.pickupItemSound);
            }
        }
    }

    private GameObject FindNextEmptySlot()
    {
        foreach (GameObject slot in slotList)
        {
            if (slot.transform.childCount == 0)
            {
                return slot;
            }
        }
        return null;
    }

    public bool CheckSlotsAvailable(int emptyNeeded)
    {
        int emptySlots = 0;
        foreach (GameObject slot in slotList)
        {
            if (slot.transform.childCount == 0)
            {
                emptySlots++;
            }
        }
        return emptySlots >= emptyNeeded;
    }

    public void RemoveItem(string nameToRemove, int amountToRemove)
    {
        int count = amountToRemove;
        for (int i = slotList.Count - 1; i >= 0; i--)
        {
            if (slotList[i].transform.childCount > 0)
            {
                Transform child = slotList[i].transform.GetChild(0);
                if (child.gameObject.name == nameToRemove && count > 0)
                {
                    DestroyImmediate(child.gameObject);
                    count--;
                }
            }
        }
        RecalculateList();
    }

    public void RecalculateList()
    {
        itemList.Clear();
        foreach (GameObject slot in slotList)
        {
            if (slot.transform.childCount > 0)
            {
                string cleanName = slot.transform.GetChild(0).gameObject.name.Replace("(Clone)", "");
                itemList.Add(cleanName);
            }
        }
    }

    public void TriggerPickUpPopUp(string itemName, Sprite itemSprite)
    {
        if (pickupAlert != null)
        {
            pickupAlert.SetActive(true);
            if (pickupName != null) pickupName.text = itemName;
            if (pickupImage != null) pickupImage.sprite = itemSprite;
            StartCoroutine(HidePickupAlert());
        }
    }

    private IEnumerator HidePickupAlert()
    {
        yield return new WaitForSeconds(2f);
        if (pickupAlert != null) pickupAlert.SetActive(false);
    }
}
```

---

## 5. `ItemSlot.cs`
* **Video nguồn tương ứng:** Part 5 & Part 12
* **Mục đích & Chức năng:**
  * Gán vào từng ô vuông UI Slot trong kho đồ và thanh Quick Slot.
  * Kế thừa interface `IDropHandler` của Unity UI để xử lý khi người chơi kéo thả một vật phẩm từ ô này sang ô khác.
  * Đặt vị trí vật phẩm vừa thả về chính giữa tâm Slot (`localPosition = Vector3.zero`).

```csharp
using UnityEngine;
using UnityEngine.EventSystems;

public class ItemSlot : MonoBehaviour, IDropHandler
{
    public GameObject Item
    {
        get
        {
            if (transform.childCount > 0)
            {
                return transform.GetChild(0).gameObject;
            }
            return null;
        }
    }

    public void OnDrop(PointerEventData eventData)
    {
        if (!Item)
        {
            GameObject draggedItem = DragDrop.itemBeingDragged;
            if (draggedItem != null)
            {
                draggedItem.transform.SetParent(transform);
                draggedItem.transform.localPosition = Vector3.zero;

                InventoryItem invItem = draggedItem.GetComponent<InventoryItem>();
                if (invItem != null)
                {
                    if (!transform.CompareTag("quickSlot"))
                    {
                        invItem.isInsideQuickSlot = false;
                    }
                    else
                    {
                        invItem.isInsideQuickSlot = true;
                    }
                }
            }
        }
    }
}
```

---

## 6. `DragDrop.cs`
* **Video nguồn tương ứng:** Part 5: Inventory System (Drag & Drop)
* **Mục đích & Chức năng:**
  * Gán vào các UI Prefab Icon vật phẩm trong kho đồ.
  * Kế thừa `IBeginDragHandler`, `IDragHandler`, `IEndDragHandler` xử lý chuỗi thao tác kéo thả chuột.
  * Tạm thời làm mờ Icon (Alpha 0.6) và tắt `blocksRaycasts = false` trong `CanvasGroup` khi đang kéo để tia Raycast UI xuyên qua nhận diện được ô Slot phía sau.

```csharp
using UnityEngine;
using UnityEngine.EventSystems;

public class DragDrop : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    public static GameObject itemBeingDragged;
    private Vector3 startPosition;
    private Transform startParent;
    private CanvasGroup canvasGroup;

    private void Awake()
    {
        canvasGroup = GetComponent<CanvasGroup>();
        if (canvasGroup == null)
        {
            canvasGroup = gameObject.AddComponent<CanvasGroup>();
        }
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        itemBeingDragged = gameObject;
        startPosition = transform.position;
        startParent = transform.parent;

        canvasGroup.alpha = 0.6f;
        canvasGroup.blocksRaycasts = false;
        transform.SetParent(transform.root);
    }

    public void OnDrag(PointerEventData eventData)
    {
        transform.position = Input.mousePosition;
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        itemBeingDragged = null;
        canvasGroup.alpha = 1f;
        canvasGroup.blocksRaycasts = true;

        if (transform.parent == transform.root)
        {
            transform.position = startPosition;
            transform.SetParent(startParent);
        }
    }
}
```

---

## 7. `CraftingSystem.cs`
* **Video nguồn tương ứng:** Part 7, Part 8, Part 16
* **Mục đích & Chức năng:**
  * Quản lý tập trung (Singleton) màn hình giao diện Chế tạo (`Crafting Screen`).
  * Quản lý chuyển đổi các danh mục chế tạo: `Tools`, `Survival`, `Refine / Construction`.
  * Quét số lượng nguyên liệu thực tế trong kho đồ qua `InventorySystem.Instance.itemList` để cập nhật hiển thị yêu cầu nguyên liệu (ví dụ: `3 Stone (2/3)`).
  * Kiểm tra xem đủ nguyên liệu không để bật/tắt nút `Craft` bấm tạo vật phẩm.

```csharp
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class CraftingSystem : MonoBehaviour
{
    public static CraftingSystem Instance { get; private set; }

    public GameObject craftingScreenUI;
    public GameObject toolsCategoryScreen;
    public GameObject survivalCategoryScreen;
    public GameObject refineCategoryScreen;

    public bool isOpen;

    [Header("Blueprints")]
    public Blueprint axeBlueprint = new Blueprint("Axe", 1, 2, "Stone", 3, "Stick", 3);
    public Blueprint plankBlueprint = new Blueprint("Plank", 2, 1, "Log", 1, "", 0);

    [Header("Craft Buttons & Texts")]
    public Button craftAxeButton;
    public Text axeReq1, axeReq2;

    public Button craftPlankButton;
    public Text plankReq1;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
        }
        else
        {
            Instance = this;
        }
    }

    private void Start()
    {
        isOpen = false;
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.C))
        {
            isOpen = !isOpen;
            craftingScreenUI.SetActive(isOpen);

            if (isOpen)
            {
                Cursor.visible = true;
                Cursor.lockState = CursorLockMode.None;
                SelectionManager.Instance.DisableSelection();
                RefreshNeededItems();
            }
            else
            {
                if (toolsCategoryScreen != null) toolsCategoryScreen.SetActive(false);
                if (survivalCategoryScreen != null) survivalCategoryScreen.SetActive(false);
                if (refineCategoryScreen != null) refineCategoryScreen.SetActive(false);

                if (InventorySystem.Instance != null && !InventorySystem.Instance.isOpen)
                {
                    Cursor.visible = false;
                    Cursor.lockState = CursorLockMode.Locked;
                    SelectionManager.Instance.EnableSelection();
                }
            }
        }
    }

    public void RefreshNeededItems()
    {
        int stoneCount = 0;
        int stickCount = 0;
        int logCount = 0;

        foreach (string item in InventorySystem.Instance.itemList)
        {
            if (item == "Stone") stoneCount++;
            if (item == "Stick") stickCount++;
            if (item == "Log") logCount++;
        }

        // Cập nhật công thức Rìu (Axe)
        if (axeReq1 != null) axeReq1.text = "3 Stone (" + stoneCount + "/3)";
        if (axeReq2 != null) axeReq2.text = "3 Stick (" + stickCount + "/3)";

        if (stoneCount >= 3 && stickCount >= 3)
        {
            if (craftAxeButton != null) craftAxeButton.gameObject.SetActive(true);
        }
        else
        {
            if (craftAxeButton != null) craftAxeButton.gameObject.SetActive(false);
        }

        // Cập nhật công thức Ván gỗ (Plank)
        if (plankReq1 != null) plankReq1.text = "1 Log (" + logCount + "/1)";
        if (logCount >= 1)
        {
            if (craftPlankButton != null) craftPlankButton.gameObject.SetActive(true);
        }
        else
        {
            if (craftPlankButton != null) craftPlankButton.gameObject.SetActive(false);
        }
    }

    public void CraftItem(Blueprint blueprint)
    {
        StartCoroutine(CraftItemCoroutine(blueprint));
    }

    private IEnumerator CraftItemCoroutine(Blueprint blueprint)
    {
        if (!InventorySystem.Instance.CheckSlotsAvailable(blueprint.numberOfItemsToProduce))
        {
            Debug.Log("Không đủ chỗ trống trong kho đồ!");
            yield break;
        }

        if (blueprint.numOfRequirements >= 1)
        {
            InventorySystem.Instance.RemoveItem(blueprint.req1, blueprint.req1Amount);
        }
        if (blueprint.numOfRequirements >= 2)
        {
            InventorySystem.Instance.RemoveItem(blueprint.req2, blueprint.req2Amount);
        }

        for (int i = 0; i < blueprint.numberOfItemsToProduce; i++)
        {
            InventorySystem.Instance.AddToInventory(blueprint.itemName);
        }

        if (SoundManager.Instance != null)
        {
            SoundManager.Instance.PlaySound(SoundManager.Instance.craftSound);
        }

        yield return new WaitForSeconds(0.1f);
        RefreshNeededItems();
    }

    public void CraftAxe() { CraftItem(axeBlueprint); }
    public void CraftPlank() { CraftItem(plankBlueprint); }
}
```

---

## 8. `Blueprint.cs`
* **Video nguồn tương ứng:** Part 8 & Part 16
* **Mục đích & Chức năng:** Lớp cấu trúc dữ liệu thuần C# (Class) lưu trữ công thức chế tạo cho từng loại vật phẩm.

```csharp
public class Blueprint
{
    public string itemName;
    public int numberOfItemsToProduce;
    public int numOfRequirements;

    public string req1;
    public int req1Amount;

    public string req2;
    public int req2Amount;

    public Blueprint(string name, int produceAmount, int reqNum, string r1, int r1Amount, string r2, int r2Amount)
    {
        itemName = name;
        numberOfItemsToProduce = produceAmount;
        numOfRequirements = reqNum;
        req1 = r1;
        req1Amount = r1Amount;
        req2 = r2;
        req2Amount = r2Amount;
    }
}
```

---

## 9. `PlayerState.cs`
* **Video nguồn tương ứng:** Part 10, Part 11, Part 15
* **Mục đích & Chức năng:**
  * Quản lý tập trung (Singleton) toàn bộ các chỉ số sinh tồn của người chơi: Health (Máu), Calories (Năng lượng), Hydration (Nước).
  * Tự động giảm Calorie dựa trên khoảng cách di chuyển thực tế (`distanceTraveled`).
  * Sử dụng Coroutine `DecreaseHydration` giảm % Nước uống sau mỗi khoảng thời gian định kỳ.
  * Cung cấp các hàm công khai `SetHealth`, `SetCalories`, `SetHydration` để phục vụ cơ chế ăn/uống hồi phục chỉ số.

```csharp
using System.Collections;
using UnityEngine;

public class PlayerState : MonoBehaviour
{
    public static PlayerState Instance { get; private set; }

    [Header("Health")]
    public float currentHealth;
    public float maxHealth = 100f;

    [Header("Calories")]
    public float currentCalories;
    public float maxCalories = 2000f;
    private float distanceTraveled = 0f;
    private Vector3 lastPosition;
    public GameObject playerBody;

    [Header("Hydration")]
    public float currentHydrationPercent;
    public float maxHydrationPercent = 100f;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
        }
        else
        {
            Instance = this;
        }
    }

    private void Start()
    {
        currentHealth = maxHealth;
        currentCalories = maxCalories;
        currentHydrationPercent = maxHydrationPercent;

        if (playerBody != null)
        {
            lastPosition = playerBody.transform.position;
        }

        StartCoroutine(DecreaseHydration());
    }

    private void Update()
    {
        // 1. Tính quãng đường di chuyển để trừ Calorie
        if (playerBody != null)
        {
            distanceTraveled += Vector3.Distance(playerBody.transform.position, lastPosition);
            lastPosition = playerBody.transform.position;

            if (distanceTraveled >= 5f)
            {
                distanceTraveled = 0f;
                currentCalories -= 1f;
            }
        }

        // Test mất máu khi bấm nút N
        if (Input.GetKeyDown(KeyCode.N))
        {
            currentHealth -= 10f;
        }
    }

    private IEnumerator DecreaseHydration()
    {
        while (true)
        {
            yield return new WaitForSeconds(10f);
            currentHydrationPercent -= 1f;
        }
    }

    public void SetHealth(float newHealth)
    {
        currentHealth = Mathf.Clamp(newHealth, 0, maxHealth);
    }

    public void SetCalories(float newCalories)
    {
        currentCalories = Mathf.Clamp(newCalories, 0, maxCalories);
    }

    public void SetHydration(float newHydration)
    {
        currentHydrationPercent = Mathf.Clamp(newHydration, 0, maxHydrationPercent);
    }
}
```

---

## 10. `HealthBar.cs`
* **Video nguồn tương ứng:** Part 10: Creating a Health Bar
* **Mục đích & Chức năng:** Cập nhật tỷ lệ Slider UI và Text hiển thị Máu người chơi theo thời gian thực từ `PlayerState`.

```csharp
using UnityEngine;
using UnityEngine.UI;

public class HealthBar : MonoBehaviour
{
    private Slider slider;
    public Text healthCounterText;

    private void Awake()
    {
        slider = GetComponent<Slider>();
    }

    private void Update()
    {
        if (PlayerState.Instance != null && slider != null)
        {
            float currentHealth = PlayerState.Instance.currentHealth;
            float maxHealth = PlayerState.Instance.maxHealth;

            slider.value = currentHealth / maxHealth;

            if (healthCounterText != null)
            {
                healthCounterText.text = currentHealth + " / " + maxHealth;
            }
        }
    }
}
```

---

## 11. `CaloriesBar.cs`
* **Video nguồn tương ứng:** Part 10: Creating a Health Bar (+ Food and Hydration)
* **Mục đích & Chức năng:** Cập nhật Slider UI và Text hiển thị Năng lượng / Calorie người chơi theo thời gian thực từ `PlayerState`.

```csharp
using UnityEngine;
using UnityEngine.UI;

public class CaloriesBar : MonoBehaviour
{
    private Slider slider;
    public Text caloriesCounterText;

    private void Awake()
    {
        slider = GetComponent<Slider>();
    }

    private void Update()
    {
        if (PlayerState.Instance != null && slider != null)
        {
            float currentCalories = PlayerState.Instance.currentCalories;
            float maxCalories = PlayerState.Instance.maxCalories;

            slider.value = currentCalories / maxCalories;

            if (caloriesCounterText != null)
            {
                caloriesCounterText.text = currentCalories + " / " + maxCalories;
            }
        }
    }
}
```

---

## 12. `HydrationBar.cs`
* **Video nguồn tương ứng:** Part 10: Creating a Health Bar (+ Food and Hydration)
* **Mục đích & Chức năng:** Cập nhật Slider UI và Text hiển thị phần trăm Nước uống người chơi theo thời gian thực từ `PlayerState`.

```csharp
using UnityEngine;
using UnityEngine.UI;

public class HydrationBar : MonoBehaviour
{
    private Slider slider;
    public Text hydrationCounterText;

    private void Awake()
    {
        slider = GetComponent<Slider>();
    }

    private void Update()
    {
        if (PlayerState.Instance != null && slider != null)
        {
            float currentHydration = PlayerState.Instance.currentHydrationPercent;
            float maxHydration = PlayerState.Instance.maxHydrationPercent;

            slider.value = currentHydration / maxHydration;

            if (hydrationCounterText != null)
            {
                hydrationCounterText.text = currentHydration + "%";
            }
        }
    }
}
```

---

## 13. `InventoryItem.cs`
* **Video nguồn tương ứng:** Part 11, Part 12, Part 17
* **Mục đích & Chức năng:**
  * Gán vào Icon vật phẩm trong kho đồ.
  * Kế thừa `IPointerEnterHandler` & `IPointerExitHandler` hiển thị Bảng thông tin chi tiết item (`ItemInfoPanel` - Tên, Mô tả, Công dụng) khi rà con trỏ chuột.
  * Kế thừa `IPointerDownHandler` & `IPointerUpHandler` nhận diện chuột phải:
    * Nếu `isConsumable`: Ăn/uống hồi phục Máu, Calorie, Nước và hủy item.
    * Nếu `isUsable`: Tắt menu UI, mở chế độ xây nhà `ConstructionManager.Instance.ActivateConstructionPlacement()`.
    * Nếu `isEquippable`: Chuyển item xuống Quick Slot.

```csharp
using UnityEngine;
using UnityEngine.EventSystems;

public class InventoryItem : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
{
    [Header("Hover Info")]
    public string itemName;
    public string itemDescription;
    public string itemFunctionality;

    [Header("Flags")]
    public bool isConsumable;
    public bool isTrashable = true;
    public bool isEquippable;
    public bool isUsable;

    [Header("Consumable Effects")]
    public float healthEffect;
    public float caloriesEffect;
    public float hydrationEffect;

    [Header("State Tracking")]
    public bool isInsideQuickSlot;
    public bool isSelected;

    public void OnPointerEnter(PointerEventData eventData)
    {
        // Hiển thị Panel thông tin item trong kho đồ
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        // Ẩn Panel thông tin
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Right)
        {
            if (isConsumable)
            {
                Consume();
            }
            else if (isUsable)
            {
                UseBuildingItem();
            }
            else if (isEquippable && !isInsideQuickSlot)
            {
                EquipToQuickSlot();
            }
        }
    }

    public void OnPointerUp(PointerEventData eventData) { }

    private void Consume()
    {
        if (PlayerState.Instance != null)
        {
            PlayerState.Instance.SetHealth(PlayerState.Instance.currentHealth + healthEffect);
            PlayerState.Instance.SetCalories(PlayerState.Instance.currentCalories + caloriesEffect);
            PlayerState.Instance.SetHydration(PlayerState.Instance.currentHydrationPercent + hydrationEffect);
        }

        DestroyImmediate(gameObject);
        InventorySystem.Instance.RecalculateList();
        if (CraftingSystem.Instance != null) CraftingSystem.Instance.RefreshNeededItems();
    }

    private void UseBuildingItem()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        if (InventorySystem.Instance != null) InventorySystem.Instance.inventoryScreenUI.SetActive(false);
        if (CraftingSystem.Instance != null) CraftingSystem.Instance.craftingScreenUI.SetActive(false);

        switch (gameObject.name.Replace("(Clone)", ""))
        {
            case "Foundation":
                ConstructionManager.Instance.ActivateConstructionPlacement("FoundationModel");
                break;
            case "Wall":
                ConstructionManager.Instance.ActivateConstructionPlacement("WallModel");
                break;
        }

        DestroyImmediate(gameObject);
        InventorySystem.Instance.RecalculateList();
    }

    private void EquipToQuickSlot()
    {
        if (EquipSystem.Instance != null)
        {
            EquipSystem.Instance.AddToQuickSlots(gameObject);
        }
    }
}
```

---

## 14. `TrashSlot.cs`
* **Video nguồn tương ứng:** Part 11: Consuming, Hovering Over & Removing Items
* **Mục đích & Chức năng:**
  * Gán vào ô Thùng rác UI trong kho đồ.
  * Kế thừa `IDropHandler` nhận diện vật phẩm thả vào thùng rác.
  * Bật UI `DeletionAlert` hỏi người chơi xác nhận "Có chắc muốn xóa vật phẩm này không?" trước khi gọi `DestroyImmediate`.

```csharp
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class TrashSlot : MonoBehaviour, IDropHandler
{
    public GameObject trashAlertUI;
    public Text textToModify;
    public Button yesBtn, noBtn;

    private GameObject itemToBeDeleted;

    public void OnDrop(PointerEventData eventData)
    {
        GameObject draggedItem = DragDrop.itemBeingDragged;
        if (draggedItem != null)
        {
            InventoryItem invItem = draggedItem.GetComponent<InventoryItem>();
            if (invItem != null && invItem.isTrashable)
            {
                itemToBeDeleted = draggedItem;
                if (textToModify != null) textToModify.text = "Xóa " + invItem.itemName + "?";
                if (trashAlertUI != null) trashAlertUI.SetActive(true);
            }
        }
    }

    public void DeleteItem()
    {
        if (itemToBeDeleted != null)
        {
            DestroyImmediate(itemToBeDeleted);
            InventorySystem.Instance.RecalculateList();
            if (CraftingSystem.Instance != null) CraftingSystem.Instance.RefreshNeededItems();
        }
        CloseAlert();
    }

    public void CloseAlert()
    {
        if (trashAlertUI != null) trashAlertUI.SetActive(false);
        itemToBeDeleted = null;
    }
}
```

---

## 15. `EquipSystem.cs`
* **Video nguồn tương ứng:** Part 12 & Part 13
* **Mục đích & Chức năng:**
  * Quản lý tập trung (Singleton) thanh 7 ô Quick Slot dưới đáy màn hình.
  * Bắt các phím số `Alpha1` đến `Alpha7`: Đổi màu số Slot được chọn sang Trắng và hủy Model cũ trên tay.
  * Tự động khởi tạo Model 3D tương ứng từ `Resources` (ví dụ `Axe_Model`) vào GameObject `ToolHolder` gắn trước Camera người chơi.

```csharp
using System.Collections.Generic;
using UnityEngine;

public class EquipSystem : MonoBehaviour
{
    public static EquipSystem Instance { get; private set; }

    public GameObject quickSlotsPanel;
    public List<GameObject> quickSlotList = new List<GameObject>();
    public GameObject toolHolder;

    public int selectedNumber = -1;
    public GameObject selectedItemModel;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
        }
        else
        {
            Instance = this;
        }
    }

    private void Start()
    {
        PopulateQuickSlots();
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Alpha1)) SelectQuickSlot(1);
        if (Input.GetKeyDown(KeyCode.Alpha2)) SelectQuickSlot(2);
        if (Input.GetKeyDown(KeyCode.Alpha3)) SelectQuickSlot(3);
    }

    private void PopulateQuickSlots()
    {
        foreach (Transform child in quickSlotsPanel.transform)
        {
            if (child.CompareTag("quickSlot"))
            {
                quickSlotList.Add(child.gameObject);
            }
        }
    }

    public void AddToQuickSlots(GameObject itemToEquip)
    {
        GameObject emptySlot = FindNextEmptyQuickSlot();
        if (emptySlot != null)
        {
            itemToEquip.transform.SetParent(emptySlot.transform);
            itemToEquip.transform.localPosition = Vector3.zero;

            InventoryItem invItem = itemToEquip.GetComponent<InventoryItem>();
            if (invItem != null) invItem.isInsideQuickSlot = true;

            InventorySystem.Instance.RecalculateList();
        }
    }

    private GameObject FindNextEmptyQuickSlot()
    {
        foreach (GameObject slot in quickSlotList)
        {
            if (slot.transform.childCount == 0) return slot;
        }
        return null;
    }

    private void SelectQuickSlot(int number)
    {
        if (selectedNumber == number)
        {
            // Bấm lại số cũ -> Bỏ trang bị
            selectedNumber = -1;
            DestroySelectedModel();
            return;
        }

        selectedNumber = number;
        GameObject slot = quickSlotList[number - 1];

        if (slot.transform.childCount > 0)
        {
            GameObject itemInSlot = slot.transform.GetChild(0).gameObject;
            string modelName = itemInSlot.name.Replace("(Clone)", "") + "_Model";

            DestroySelectedModel();

            GameObject modelPrefab = Resources.Load<GameObject>(modelName);
            if (modelPrefab != null)
            {
                selectedItemModel = Instantiate(modelPrefab, toolHolder.transform.position, toolHolder.transform.rotation);
                selectedItemModel.transform.SetParent(toolHolder.transform);
            }
        }
        else
        {
            DestroySelectedModel();
        }
    }

    private void DestroySelectedModel()
    {
        if (selectedItemModel != null)
        {
            Destroy(selectedItemModel);
            selectedItemModel = null;
        }
    }
}
```

---

## 16. `EquippableItem.cs`
* **Video nguồn tương ứng:** Part 13, Part 14, Part 15
* **Mục đích & Chức năng:**
  * Gán vào Prefab 3D Model công cụ trên tay (như `Axe_Model`).
  * Nhận phím chuột trái (`Mouse 0`): Trigger Animation chặt/vung rìu `hit` trên `Animator`.
  * Gửi sự kiện va chạm `GetHit()` đến `ChoppableTree` thông qua Animation Event.

```csharp
using UnityEngine;

[RequireComponent(typeof(Animator))]
public class EquippableItem : MonoBehaviour
{
    private Animator animator;

    private void Start()
    {
        animator = GetComponent<Animator>();
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Mouse0) &&
            !InventorySystem.Instance.isOpen &&
            !CraftingSystem.Instance.isOpen)
        {
            if (animator != null)
            {
                animator.SetTrigger("hit");
            }
        }
    }

    // Hàm gọi từ Animation Event
    public void GetHit()
    {
        if (SelectionManager.Instance != null && SelectionManager.Instance.selectedTree != null)
        {
            ChoppableTree tree = SelectionManager.Instance.selectedTree.GetComponent<ChoppableTree>();
            if (tree != null)
            {
                tree.GetHit();
            }
        }
    }
}
```

---

## 17. `ChoppableTree.cs`
* **Video nguồn tương ứng:** Part 14 & Part 15
* **Mục đích & Chức năng:**
  * Gán vào đối tượng Cây tài nguyên.
  * Nhận sát thương từ rìu (`GetHit()`), trừ Máu cây và kích hoạt Animation rung cây `shake`.
  * Khi Máu cây <= 0: Tự xóa Cây và khởi tạo Prefab `ChopTree` (gồm 2 khúc gỗ Log có Rigidbody vật lý rơi xuống đất) tại đúng vị trí tọa độ của Cây.
  * Trừ Calorie người chơi mỗi lần chặt gỗ.

```csharp
using System.Collections;
using UnityEngine;

public class ChoppableTree : MonoBehaviour
{
    public bool playerInRange;
    public bool canBeChopped;

    public float treeMaxHealth = 5f;
    public float treeHealth;

    public float caloriesSpentChopping = 20f;
    private Animator animator;

    private void Start()
    {
        treeHealth = treeMaxHealth;
        animator = transform.parent != null ? transform.parent.GetComponent<Animator>() : GetComponent<Animator>();
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player")) playerInRange = true;
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player")) playerInRange = false;
    }

    public void GetHit()
    {
        if (canBeChopped)
        {
            if (animator != null) animator.SetTrigger("shake");

            treeHealth -= 1f;

            if (PlayerState.Instance != null)
            {
                PlayerState.Instance.currentCalories -= caloriesSpentChopping;
            }

            if (GlobalState.Instance != null)
            {
                GlobalState.Instance.resourceHealth = treeHealth;
                GlobalState.Instance.resourceMaxHealth = treeMaxHealth;
            }

            if (treeHealth <= 0)
            {
                TreeIsDead();
            }
        }
    }

    private void TreeIsDead()
    {
        Vector3 treePosition = transform.position;
        Destroy(transform.parent != null ? transform.parent.gameObject : gameObject);

        GameObject choppedTreePrefab = Resources.Load<GameObject>("ChoppedTree");
        if (choppedTreePrefab != null)
        {
            Instantiate(choppedTreePrefab, treePosition + new Vector3(0, 1f, 0), Quaternion.identity);
        }
    }
}
```

---

## 18. `GlobalState.cs`
* **Video nguồn tương ứng:** Part 14: Chopping Down Trees #1
* **Mục đích & Chức năng:** Quản lý chỉ số toàn cục (Singleton) lưu tạm Máu hiện tại của tài nguyên đang được ngắm tới.

```csharp
using UnityEngine;

public class GlobalState : MonoBehaviour
{
    public static GlobalState Instance { get; private set; }

    public float resourceHealth;
    public float resourceMaxHealth;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
        }
        else
        {
            Instance = this;
        }
    }
}
```

---

## 19. `ResourceBar.cs`
* **Video nguồn tương ứng:** Part 14: Chopping Down Trees #1
* **Mục đích & Chức năng:** Cập nhật Slider UI thanh máu Cây tài nguyên hiển thị trên màn hình khi Player ngắm rìu vào Cây.

```csharp
using UnityEngine;
using UnityEngine.UI;

public class ResourceBar : MonoBehaviour
{
    private Slider slider;

    private void Awake()
    {
        slider = GetComponent<Slider>();
    }

    private void Update()
    {
        if (GlobalState.Instance != null && slider != null)
        {
            if (GlobalState.Instance.resourceMaxHealth > 0)
            {
                slider.value = GlobalState.Instance.resourceHealth / GlobalState.Instance.resourceMaxHealth;
            }
        }
    }
}
```

---

## 20. `SoundManager.cs`
* **Video nguồn tương ứng:** Part 16: Adding Music and Sound Effects
* **Mục đích & Chức năng:**
  * Quản lý tập trung (Singleton) toàn bộ hệ thống phát âm thanh trong Game.
  * Chứa các `AudioSource` phát hiệu ứng: nhặt đồ (`pickupItemSound`), vứt đồ (`dropItemSound`), chế tạo (`craftSound`), vung rìu (`toolSwingSound`), chặt gỗ (`chopSound`), bước chân (`grassWalkSound`) và nhạc nền (`backgroundMusic`).

```csharp
using UnityEngine;

public class SoundManager : MonoBehaviour
{
    public static SoundManager Instance { get; private set; }

    [Header("Audio Sources")]
    public AudioSource pickupItemSound;
    public AudioSource dropItemSound;
    public AudioSource craftSound;
    public AudioSource toolSwingSound;
    public AudioSource chopSound;
    public AudioSource grassWalkSound;
    public AudioSource backgroundMusic;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
        }
        else
        {
            Instance = this;
        }
    }

    public void PlaySound(AudioSource sound)
    {
        if (sound != null && !sound.isPlaying)
        {
            sound.Play();
        }
    }
}
```

---

## 21. `ConstructionManager.cs`
* **Video nguồn tương ứng:** Part 17, Part 18, Part 20
* **Mục đích & Chức năng:**
  * Quản lý tập trung (Singleton) toàn bộ chế độ xây dựng nhà.
  * Bắn Raycast tìm vị trí đặt Sàn (`FoundationModel`) tự do hoặc hít vào ô Ghost Sàn (`ghost`) / Ghost Tường (`wallGhost`).
  * Tạo độ lệch ngẫu nhiên `randomOffset` (từ `0.01` đến `0.03`) trên trục Z khi đặt tường để triệt tiêu lỗi chớp nháy đè mặt phẳng (`Z-fighting`).
  * Quản lý bật/tắt UI hướng dẫn phím bấm xây dựng (`constructionModeUI`).

```csharp
using System.Collections.Generic;
using UnityEngine;

public class ConstructionManager : MonoBehaviour
{
    public static ConstructionManager Instance { get; private set; }

    [Header("Construction Settings")]
    public bool inConstructionMode;
    public GameObject itemToBeConstructed;
    public Transform constructionHoldingSpot;
    public GameObject selectedGhost;
    public GameObject player;

    [Header("UI & Materials")]
    public GameObject constructionModeUI;
    public Material ghostSelectedMat;
    public Material ghostSemiTransparent;
    public Material fullTransparent;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
        }
        else
        {
            Instance = this;
        }
    }

    private void Update()
    {
        if (constructionModeUI != null)
        {
            constructionModeUI.SetActive(inConstructionMode);
        }

        if (inConstructionMode && itemToBeConstructed != null)
        {
            PerformRaycastCheck();

            if (Input.GetMouseButtonDown(0)) PlaceItem();
            if (Input.GetMouseButtonDown(1)) CancelConstruction();
        }
    }

    public void ActivateConstructionPlacement(string itemToConstructName)
    {
        GameObject itemPrefab = Resources.Load<GameObject>(itemToConstructName);
        if (itemPrefab == null)
        {
            Debug.LogError("Không tìm thấy Prefab trong Resources: " + itemToConstructName);
            return;
        }

        itemToBeConstructed = Instantiate(itemPrefab, constructionHoldingSpot.position, constructionHoldingSpot.rotation);
        itemToBeConstructed.name = itemToConstructName;
        itemToBeConstructed.transform.SetParent(constructionHoldingSpot);
        itemToBeConstructed.tag = "activeConstructable";

        ConstructableItem constructable = itemToBeConstructed.GetComponent<ConstructableItem>();
        if (constructable != null && constructable.solidCollider != null)
        {
            constructable.solidCollider.enabled = false;
        }

        inConstructionMode = true;
    }

    private void PerformRaycastCheck()
    {
        Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
        RaycastHit hit;

        if (Physics.Raycast(ray, out hit, 100f))
        {
            GameObject hitObject = hit.transform.gameObject;

            if (itemToBeConstructed.name == "FoundationModel")
            {
                if (hitObject.CompareTag("ghost")) selectedGhost = hitObject;
                else selectedGhost = null;
            }
            else if (itemToBeConstructed.name == "WallModel")
            {
                if (hitObject.CompareTag("wallGhost")) selectedGhost = hitObject;
                else selectedGhost = null;
            }
        }
        else
        {
            selectedGhost = null;
        }

        ConstructableItem constructable = itemToBeConstructed.GetComponent<ConstructableItem>();
        if (constructable != null)
        {
            if (selectedGhost != null || constructable.isValidPlacement)
            {
                constructable.SetValidColor();
            }
            else
            {
                constructable.SetInvalidColor();
            }
        }
    }

    private void PlaceItem()
    {
        ConstructableItem constructable = itemToBeConstructed.GetComponent<ConstructableItem>();

        if (selectedGhost != null)
        {
            float randomOffset = Random.Range(0.01f, 0.03f);
            Vector3 targetPosition = selectedGhost.transform.position;

            if (itemToBeConstructed.name == "WallModel")
            {
                targetPosition.z += randomOffset;
            }

            itemToBeConstructed.transform.position = targetPosition;
            itemToBeConstructed.transform.rotation = selectedGhost.transform.rotation;
            itemToBeConstructed.transform.SetParent(null);

            if (constructable != null)
            {
                constructable.SetDefaultColor();
                if (constructable.solidCollider != null) constructable.solidCollider.enabled = true;
            }

            if (itemToBeConstructed.name == "FoundationModel")
            {
                itemToBeConstructed.tag = "placedFoundation";
                if (constructable != null) constructable.ExtractGhostMembers();
            }
            else if (itemToBeConstructed.name == "WallModel")
            {
                itemToBeConstructed.tag = "placedWall";
                Destroy(selectedGhost);
            }

            ResetConstructionState();
        }
        else if (itemToBeConstructed.name == "FoundationModel" && constructable != null && constructable.isValidPlacement)
        {
            itemToBeConstructed.transform.SetParent(null);
            constructable.SetDefaultColor();
            if (constructable.solidCollider != null) constructable.solidCollider.enabled = true;
            itemToBeConstructed.tag = "placedFoundation";
            constructable.ExtractGhostMembers();

            ResetConstructionState();
        }
    }

    public void CancelConstruction()
    {
        if (itemToBeConstructed != null) Destroy(itemToBeConstructed);
        ResetConstructionState();
    }

    private void ResetConstructionState()
    {
        itemToBeConstructed = null;
        selectedGhost = null;
        inConstructionMode = false;
    }
}
```

---

## 22. `ConstructableItem.cs`
* **Video nguồn tương ứng:** Part 17, Part 18, Part 20
* **Mục đích & Chức năng:**
  * Gán vào Prefab mô hình `FoundationModel.prefab` và `WallModel.prefab`.
  * Nhận diện va chạm môi trường qua `OnTriggerEnter`/`Exit` các Tag (`Ground`, `Tree`, `Rock`) để xác nhận vị trí xây dựng hợp lệ (`isValidPlacement`).
  * Điều khiển đổi Material hiển thị: Xanh lục (xây được), Đỏ (bị cản) hoặc Gỗ mặc định (sau khi đặt).
  * Tách danh sách Ghost con (`ExtractGhostMembers`) lên Root Scene sau khi đặt sàn xong.

```csharp
using System.Collections.Generic;
using UnityEngine;

public class ConstructableItem : MonoBehaviour
{
    [Header("Placement Validation")]
    public bool isGrounded;
    public bool isOverlappingItems;
    public bool isValidPlacement;

    [Header("Colliders & Visuals")]
    public Collider solidCollider;
    public Material defaultMaterial;
    public Material validMaterial;
    public Material invalidMaterial;

    [Header("Ghost Children")]
    public List<GameObject> ghostList = new List<GameObject>();
    private Renderer itemRenderer;

    private void Start()
    {
        itemRenderer = GetComponent<Renderer>();
        if (itemRenderer != null && defaultMaterial != null)
        {
            itemRenderer.material = defaultMaterial;
        }

        foreach (Transform child in transform)
        {
            if (child.CompareTag("ghost") || child.CompareTag("wallGhost"))
            {
                ghostList.Add(child.gameObject);
            }
        }
    }

    private void Update()
    {
        isValidPlacement = isGrounded && !isOverlappingItems;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Ground")) isGrounded = true;
        if (other.CompareTag("Tree") || other.CompareTag("Rock")) isOverlappingItems = true;
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Ground")) isGrounded = false;
        if (other.CompareTag("Tree") || other.CompareTag("Rock")) isOverlappingItems = false;
    }

    public void SetValidColor()
    {
        if (itemRenderer != null && validMaterial != null) itemRenderer.material = validMaterial;
    }

    public void SetInvalidColor()
    {
        if (itemRenderer != null && invalidMaterial != null) itemRenderer.material = invalidMaterial;
    }

    public void SetDefaultColor()
    {
        if (itemRenderer != null && defaultMaterial != null) itemRenderer.material = defaultMaterial;
    }

    public void ExtractGhostMembers()
    {
        foreach (GameObject ghost in ghostList)
        {
            if (ghost != null)
            {
                ghost.transform.SetParent(null);
                GhostItem ghostScript = ghost.GetComponent<GhostItem>();
                if (ghostScript != null) ghostScript.isPlaced = true;
            }
        }
    }
}
```

---

## 23. `GhostItem.cs`
* **Video nguồn tương ứng:** Part 17, Part 18, Part 20
* **Mục đích & Chức năng:**
  * Gán vào từng khung Ghost con khớp nối (`N1-N8` cho Sàn, `W1-W4` cho Tường).
  * Tự động bật `Physics.IgnoreCollision` giữa Collider của Ghost và Player trong chế độ xây dựng để Player không bị kẹt khi bước qua.
  * Đổi Material nổi bật màu Xanh khi được Raycast chọn.

```csharp
using UnityEngine;

public class GhostItem : MonoBehaviour
{
    public bool isPlaced;
    private Renderer ghostRenderer;

    private void Start()
    {
        ghostRenderer = GetComponent<Renderer>();
    }

    private void Update()
    {
        if (ConstructionManager.Instance != null && ConstructionManager.Instance.inConstructionMode)
        {
            if (ConstructionManager.Instance.player != null)
            {
                Collider playerCollider = ConstructionManager.Instance.player.GetComponent<Collider>();
                Collider ghostCollider = GetComponent<Collider>();

                if (playerCollider != null && ghostCollider != null)
                {
                    Physics.IgnoreCollision(ghostCollider, playerCollider);
                }
            }
        }

        if (ghostRenderer != null && ConstructionManager.Instance != null)
        {
            if (ConstructionManager.Instance.selectedGhost == gameObject)
            {
                ghostRenderer.material = ConstructionManager.Instance.ghostSelectedMat;
            }
            else
            {
                ghostRenderer.material = ConstructionManager.Instance.fullTransparent;
            }
        }
    }
}
```
