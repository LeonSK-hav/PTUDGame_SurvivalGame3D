# MÃ TASK INVEN-012: CONTEXT MENU (CONSUME & DESTROY) IN INVENTORY

## **I. THÔNG TIN CHUNG VỀ TASK**

| Hạng mục | Nội dung chi tiết |
| :--- | :--- |
| **Nhóm task** | `INVEN` (Inventory System) |
| **Mã task** | `INVEN-012` |
| **Tên công việc** | Xây dựng Menu ngữ cảnh chuột phải (`ItemContextMenu`), cơ chế tiêu thụ thực phẩm ngẫu nhiên chỉ số Máu/Stamina, cảnh báo tiêu thụ vật phẩm không hợp lệ và màn hình xác nhận xóa vật phẩm (`ConfirmationModalUI`). |
| **Video tham khảo** | 3D Survival Game Tutorial - Part 10 & Part 11 (Mike's Code) |
| **Tài liệu căn cứ** | `PTUDGameNC(BTNhom) - Danh sách mã task và nội dung chi tiết cho phần tạo địa hình và nhà.docx` |

---

## **II. NỘI DUNG / MÔ TẢ TASK**

1. **Menu ngữ cảnh chuột phải (`ItemContextMenuUI`):**
   * Khi người chơi nhấp chuột phải vào bất kỳ ô vật phẩm (`Slot`) nào trong bảng giao diện kho đồ (`InventoryScreen`), một Menu ngữ cảnh nhỏ sẽ xuất hiện ngay tại vị trí con trỏ chuột (`Input.mousePosition`).
   * Menu ngữ cảnh bao gồm 2 nút bấm lựa chọn: **CONSUME** (Tiêu thụ) và **DESTROY** (Xóa hủy).

2. **Cơ chế Tiêu thụ Thực phẩm (`CONSUME`):**
   * **Phân loại vật phẩm:** Chức năng tiêu thụ chỉ áp dụng cho các loại đồ ăn, thức uống (Ví dụ: `Avocado`, `Apple`, `Banana`, `Watermelon`).
   * **Tăng chỉ số ngẫu nhiên (Random Stats):** Mỗi loại thực phẩm khi được tiêu thụ sẽ tính toán cộng một khoảng chỉ số **Máu (Health)** và **Thể lực (Stamina)** ngẫu nhiên trong khoảng giá trị định sẵn (`Random.Range(minHealth, maxHealth)` và `Random.Range(minStamina, maxStamina)`).
     * *Ví dụ:* Bơ (`Avocado`) ngẫu nhiên tăng `15–25 HP` và `10–20 Stamina`; Táo (`Apple`) ngẫu nhiên tăng `10–15 HP` và `5–12 Stamina`.
   * **Cảnh báo vật phẩm không ăn được:** Nếu người chơi nhấp **CONSUME** vào một vật phẩm không phải thực phẩm (Ví dụ: `Wood Log`, `Stone`, `Axe`), hệ thống sẽ **KHÔNG** cho phép tiêu thụ và hiển thị thông báo cảnh báo trên màn hình với nội dung chuẩn: `"THIS OBJECT CAN BE CONSUMED!"`.

3. **Cơ chế Xóa vật phẩm (`DESTROY`):**
   * Khi người chơi nhấp vào lựa chọn **DESTROY**, hệ thống đóng Menu ngữ cảnh và bật màn hình xác nhận (`ConfirmationModalUI`) ở chính giữa Canvas.
   * **Nội dung câu hỏi động (Confirmation Question Text):** Màn hình xác nhận hiển thị câu hỏi phù hợp được nạp động theo tên vật phẩm từ script, ví dụ: `"Bạn có chắc chắn muốn xóa vật phẩm Wood Log này không?"`.
   * **2 Nút bấm lựa chọn:**
     * **Nút YES:** Tiến hành xóa hẳn đối tượng vật phẩm UI khỏi kho đồ (`DestroyImmediate`), cập nhật danh sách kho đồ `InventorySystem.Instance.RecalculateList()` và đóng màn hình xác nhận.
     * **Nút NO:** Hủy bỏ thao tác xóa, giữ nguyên vật phẩm trong ô chứa và đóng màn hình xác nhận an toàn.

---

## **III. CHI TIẾT CÁC BƯỚC THỰC HIỆN (DỰ KEIN)**

1. **Bước 1 (Thiết kế UI Menu Ngữ cảnh `ItemContextMenuUI`):**
   * Tạo Image Panel nhỏ trên Canvas làm khung nền Menu ngữ cảnh.
   * Thêm 2 Nút Button con: `ConsumeButton` và `DestroyButton`.
2. **Bước 2 (Thiết kế UI Màn hình Xác nhận `ConfirmationModalUI`):**
   * Tạo Image Panel ở vị trí trung tâm Canvas làm khung thông báo.
   * Thêm TextMeshPro `ConfirmationText` hiển thị câu hỏi và 2 Nút Button: `YesButton`, `NoButton`.
3. **Bước 3 (Thiết kế UI Notification Warning):**
   * Tạo Panel thông báo ngắn `NotificationUI` hiển thị Text cảnh báo khi chọn tiêu thụ sai loại vật phẩm.
4. **Bước 4 (Lập trình dữ liệu Thực phẩm `InventoryItem.cs`):**
   * Khai báo các thuộc tính phân loại thực phẩm: `isConsumable`, các khoảng random `minHealth`, `maxHealth`, `minStamina`, `maxStamina`.
   * Bắt sự kiện click chuột phải (`IPointerClickHandler`) để gọi `ItemContextMenu.Instance.OpenMenu()`.
5. **Bước 5 (Lập trình logic Menu & Cảnh báo `ItemContextMenu.cs`):**
   * Viết hàm xử lý nút **CONSUME**: Kiểm tra `isConsumable`. Nếu `true`, tính toán `Random.Range` cộng Máu/Stamina vào `PlayerState.cs` và hủy vật phẩm. Nếu `false`, kích hoạt `NotificationManager` hiển thị thông báo cảnh báo `"THIS OBJECT CAN BE CONSUMED!"`.
   * Viết hàm xử lý nút **DESTROY**: Gọi `ConfirmationModalUI.Instance.OpenConfirmation()`.
6. **Bước 6 (Lập trình Modal Xác nhận `ConfirmationModalUI.cs`):**
   * Định dạng chuỗi văn bản tự động điền tên vật phẩm: `"Bạn có chắc chắn muốn xóa vật phẩm " + itemName + " này không?"`.
   * Gán sự kiện cho `YesButton` (thực hiện xóa) và `NoButton` (đóng Modal).
7. **Bước 7 (Kiểm thử thực tế trong Play Mode):**
   * Click chuột phải vào `Apple` -> Chọn CONSUME -> Chỉ số Máu và Stamina tăng ngẫu nhiên trong khoảng quy định, Apple biến mất khỏi kho đồ.
   * Click chuột phải vào `Wood Log` -> Chọn CONSUME -> Màn hình xuất hiện Text cảnh báo `"THIS OBJECT CAN BE CONSUMED!"`, Wood Log không bị mất.
   * Click chuột phải vào `Wood Log` -> Chọn DESTROY -> Màn hình xác nhận xuất hiện câu hỏi `"Bạn có chắc chắn muốn xóa vật phẩm Wood Log này không?"`. Bấm NO -> Hủy lệnh. Bấm YES -> Wood Log bị xóa sạch khỏi kho.

---

## **IV. CÁC FILE / FOLDER ĐƯỢC COMMIT LÊN PROJECT GIT (DỰ KIẾN)**

* `Assets/Scripts/Inventory/InventoryItem.cs` (Cập nhật phân loại thực phẩm, min/max random Máu & Stamina, nhấp chuột phải).
* `Assets/Scripts/Inventory/ItemContextMenu.cs` (Script điều khiển Menu ngữ cảnh chuột phải CONSUME & DESTROY).
* `Assets/Scripts/Inventory/ConfirmationModalUI.cs` (Script điều khiển màn hình xác nhận xóa Yes/No).
* `Assets/Scripts/UI/NotificationManager.cs` (Script hiển thị thông báo cảnh báo khi tiêu thụ sai).
* `Assets/Scripts/Player/PlayerState.cs` (Cập nhật nhận chỉ số Máu và Stamina tăng lên).
* `Assets/Prefabs/UI/ItemContextMenuUI.prefab` (Prefab giao diện Menu ngữ cảnh).
* `Assets/Prefabs/UI/ConfirmationModalUI.prefab` (Prefab giao diện màn hình xác nhận Yes/No).
* `Assets/Prefabs/UI/NotificationUI.prefab` (Prefab giao diện thông báo cảnh báo).

---

## **V. TIÊU CHÍ HOÀN THÀNH**

1. **Hiển thị Menu đúng vị trí:** Click chuột phải vào ô chứa có vật phẩm xuất hiện ngay Menu ngữ cảnh tại vị trí con trỏ chuột.
2. **Tiêu thụ & Random chỉ số chuẩn xác:**
   * Chọn **CONSUME** với thực phẩm (`Avocado`, `Apple`, `Banana`, `Watermelon`) sẽ tính toán ngẫu nhiên chỉ số Máu và Stamina trong khoảng cho phép, cộng chuẩn xác vào `PlayerState` và xóa vật phẩm khỏi kho đồ.
   * Chọn **CONSUME** với vật phẩm không phải thực phẩm (`Wood Log`, `Stone`, `Axe`) sẽ không bị mất vật phẩm và hiển thị dòng chữ cảnh báo chuẩn: `"THIS OBJECT CAN BE CONSUMED!"`.
3. **Màn hình xác nhận hủy mượt mà:**
   * Chọn **DESTROY** bật màn hình xác nhận với câu hỏi tự động nạp tên vật phẩm dạng: `"Bạn có chắc chắn muốn xóa vật phẩm [Tên_Vật_Phẩm] này không?"`.
   * Nút **YES** xóa sạch vật phẩm và sắp xếp lại kho đồ; nút **NO** đóng bảng an toàn.

---

## **VI. NHỮNG THỨ CẦN CẢI THIỆN / HOÀN THÀNH NỐT**

* Tích hợp âm thanh hiệu ứng khi ăn/uống (`Eat_SFX`, `Drink_SFX`) và âm thanh khi bấm nút xóa vật phẩm (`Trash_SFX`).
* Thêm hiệu ứng hoạt họa hiển thị số chỉ số hồi phục ngẫu nhiên (+15 HP, +10 Stamina) bay lên trên thanh UI Máu/Stamina.

---

## **VII. HƯỚNG DẪN THAO TÁC CÀI ĐẶT UI / PREFAB / CANVAS / INSPECTOR TỪ A - Z**

### **1. Cài đặt Menu Ngữ Cảnh (`ItemContextMenuUI`)**
1. Trong cây phân cấp **Hierarchy**, nhấp chuột phải vào `Canvas` -> Chọn `UI` -> `Image`. Đặt tên là `ItemContextMenuUI`.
2. Chỉnh thông số **RectTransform**: `Width = 140`, `Height = 80`. Đặt Pivot: `X = 0`, `Y = 1`.
3. Thêm 2 nút bấm con vào `ItemContextMenuUI`:
   * Nhấp chuột phải vào `ItemContextMenuUI` -> `UI` -> `Button - TextMeshPro`. Đặt tên `ConsumeButton`. Chỉnh Text hiển thị: `"CONSUME"`.
   * Nhấp chuột phải vào `ItemContextMenuUI` -> `UI` -> `Button - TextMeshPro`. Đặt tên `DestroyButton`. Chỉnh Text hiển thị: `"DESTROY"`.
4. Gắn script `ItemContextMenu.cs` vào GameObject `ItemContextMenuUI`. Kéo `ConsumeButton` và `DestroyButton` vào các ô tham chiếu tương ứng trên Inspector.
5. Kéo `ItemContextMenuUI` từ Hierarchy vào thư mục `Assets/Prefabs/UI/` để lưu thành Prefab, sau đó ẩn GameObject này trong Scene (`SetActive(false)`).

### **2. Cài đặt Màn hình Xác nhận (`ConfirmationModalUI`)**
1. Trong `Canvas`, nhấp chuột phải -> `UI` -> `Image`. Đặt tên là `ConfirmationModalUI`.
2. Chỉnh thông số **RectTransform**: `Width = 400`, `Height = 200`, `Pos X = 0`, `Pos Y = 0`.
3. Thêm các đối tượng con vào `ConfirmationModalUI`:
   * Nhấp chuột phải -> `UI` -> `Text - TextMeshPro`. Đặt tên `ConfirmationText`. Chỉnh kích thước `Width = 360`, `Height = 80`, Căn giữa Text (`Center/Middle`). Nội dung mặc định: `"Bạn có chắc chắn muốn xóa vật phẩm này không?"`.
   * Nhấp chuột phải vào `ConfirmationModalUI` -> `UI` -> `Button - TextMeshPro`. Đặt tên `YesButton`, vị trí `Pos X = -80`, `Pos Y = -50`. Text hiển thị: `"YES"`.
   * Nhấp chuột phải vào `ConfirmationModalUI` -> `UI` -> `Button - TextMeshPro`. Đặt tên `NoButton`, vị trí `Pos X = 80`, `Pos Y = -50`. Text hiển thị: `"NO"`.
4. Gắn script `ConfirmationModalUI.cs` vào GameObject `ConfirmationModalUI`. Kéo `ConfirmationText`, `YesButton`, `NoButton` vào các trường tương ứng trên Inspector.
5. Đóng gói Prefab vào `Assets/Prefabs/UI/` và tắt checkbox Active trên Inspector.

### **3. Cài đặt Panel Thông báo Cảnh báo (`NotificationUI`)**
1. Trong `Canvas`, nhấp chuột phải -> `UI` -> `Image`. Đặt tên là `NotificationUI`.
2. Chỉnh thông số **RectTransform**: `Width = 380`, `Height = 50`, `Pos X = 0`, `Pos Y = 150`.
3. Thêm một TextMeshPro con tên `NotificationText`, chỉnh màu chữ Đỏ/Vàng, căn giữa.
4. Gắn script `NotificationManager.cs` vào `NotificationUI`, kéo `NotificationText` vào ô tham chiếu và tắt active.

---

## **VIII. MÃ NGUỒN C# CHI TIẾT 100% CỦA CÁC SCRIPT**

### **Script 1: `InventoryItem.cs`**
* **Vị trí tạo:** `Assets/Scripts/Inventory/InventoryItem.cs`
* **Mô tả:** Khai báo thông số thực phẩm ngẫu nhiên và bắt sự kiện click chuột phải.

```csharp
using UnityEngine;
using UnityEngine.EventSystems;

public class InventoryItem : MonoBehaviour, IPointerClickHandler
{
    [Header("Basic Item Info")]
    public string itemName = "Item";

    [Header("Consumable Configuration")]
    public bool isConsumable = false;

    [Header("Random Health Restoration Range")]
    public float minHealth = 10f;
    public float maxHealth = 25f;

    [Header("Random Stamina Restoration Range")]
    public float minStamina = 5f;
    public float maxStamina = 15f;

    // Bắt sự kiện Click chuột vào ô vật phẩm kho đồ
    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Right)
        {
            if (ItemContextMenu.Instance != null)
            {
                ItemContextMenu.Instance.OpenMenu(this, Input.mousePosition);
            }
        }
    }

    // Thực hiện tiêu thụ thực phẩm với giá trị tăng ngẫu nhiên
    public void ConsumeFood()
    {
        if (!isConsumable)
        {
            return;
        }

        // Tính toán giá trị hồi phục ngẫu nhiên
        float randomHealth = Random.Range(minHealth, maxHealth);
        float randomStamina = Random.Range(minStamina, maxStamina);

        if (PlayerState.Instance != null)
        {
            PlayerState.Instance.IncreaseHealth(randomHealth);
            PlayerState.Instance.IncreaseStamina(randomStamina);
            Debug.Log($"Đã tiêu thụ {itemName}: Hồi {randomHealth:F1} Máu và {randomStamina:F1} Stamina.");
        }

        // Hủy đối tượng vật phẩm UI khỏi kho đồ
        DestroyImmediate(gameObject);

        // Cập nhật lại danh sách kho đồ
        if (InventorySystem.Instance != null)
        {
            InventorySystem.Instance.RecalculateList();
        }
    }
}
```

---

### **Script 2: `ItemContextMenu.cs`**
* **Vị trí tạo:** `Assets/Scripts/Inventory/ItemContextMenu.cs`
* **Mô tả:** Singleton quản lý Menu ngữ cảnh CONSUME & DESTROY.

```csharp
using UnityEngine;
using UnityEngine.UI;

public class ItemContextMenu : MonoBehaviour
{
    public static ItemContextMenu Instance { get; private set; }

    [Header("UI Panel & Buttons")]
    public GameObject contextMenuPanel;
    public Button consumeButton;
    public Button destroyButton;

    private InventoryItem selectedItem;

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
        if (contextMenuPanel != null)
        {
            contextMenuPanel.SetActive(false);
        }

        if (consumeButton != null)
        {
            consumeButton.onClick.AddListener(OnConsumeClicked);
        }

        if (destroyButton != null)
        {
            destroyButton.onClick.AddListener(OnDestroyClicked);
        }
    }

    private void Update()
    {
        // Click chuột trái ra ngoài khu vực Menu để ẩn Menu ngữ cảnh
        if (contextMenuPanel != null && contextMenuPanel.activeSelf && Input.GetMouseButtonDown(0))
        {
            if (!RectTransformUtility.RectangleContainsScreenPoint(contextMenuPanel.GetComponent<RectTransform>(), Input.mousePosition))
            {
                CloseMenu();
            }
        }
    }

    public void OpenMenu(InventoryItem item, Vector3 position)
    {
        selectedItem = item;
        if (contextMenuPanel != null)
        {
            contextMenuPanel.transform.position = position;
            contextMenuPanel.SetActive(true);
        }
    }

    public void CloseMenu()
    {
        if (contextMenuPanel != null)
        {
            contextMenuPanel.SetActive(false);
        }
        selectedItem = null;
    }

    // Xử lý sự kiện bấm CONSUME
    private void OnConsumeClicked()
    {
        if (selectedItem == null) return;

        if (selectedItem.isConsumable)
        {
            selectedItem.ConsumeFood();
            CloseMenu();
        }
        else
        {
            // Hiển thị thông báo cảnh báo khi nhấp CONSUME vào vật phẩm không phải đồ ăn
            if (NotificationManager.Instance != null)
            {
                NotificationManager.Instance.ShowNotification("THIS OBJECT CAN BE CONSUMED!");
            }
            else
            {
                Debug.LogWarning("THIS OBJECT CAN BE CONSUMED!");
            }
            CloseMenu();
        }
    }

    // Xử lý sự kiện bấm DESTROY -> Bật màn hình xác nhận
    private void OnDestroyClicked()
    {
        if (selectedItem != null)
        {
            if (ConfirmationModalUI.Instance != null)
            {
                ConfirmationModalUI.Instance.OpenConfirmation(selectedItem);
            }
            CloseMenu();
        }
    }
}
```

---

### **Script 3: `ConfirmationModalUI.cs`**
* **Vị trí tạo:** `Assets/Scripts/Inventory/ConfirmationModalUI.cs`
* **Mô tả:** Singleton quản lý màn hình xác nhận hủy vật phẩm Yes/No.

```csharp
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class ConfirmationModalUI : MonoBehaviour
{
    public static ConfirmationModalUI Instance { get; private set; }

    [Header("UI References")]
    public GameObject modalPanel;
    public TextMeshProUGUI confirmationText;
    public Button yesButton;
    public Button noButton;

    private InventoryItem itemToDestroy;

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
        if (modalPanel != null)
        {
            modalPanel.SetActive(false);
        }

        if (yesButton != null)
        {
            yesButton.onClick.AddListener(OnYesClicked);
        }

        if (noButton != null)
        {
            noButton.onClick.AddListener(OnNoClicked);
        }
    }

    public void OpenConfirmation(InventoryItem item)
    {
        itemToDestroy = item;

        if (confirmationText != null && itemToDestroy != null)
        {
            confirmationText.text = "Bạn có chắc chắn muốn xóa vật phẩm " + itemToDestroy.itemName + " này không?";
        }

        if (modalPanel != null)
        {
            modalPanel.SetActive(true);
        }
    }

    public void CloseConfirmation()
    {
        if (modalPanel != null)
        {
            modalPanel.SetActive(false);
        }
        itemToDestroy = null;
    }

    private void OnYesClicked()
    {
        if (itemToDestroy != null)
        {
            DestroyImmediate(itemToDestroy.gameObject);

            if (InventorySystem.Instance != null)
            {
                InventorySystem.Instance.RecalculateList();
            }
        }
        CloseConfirmation();
    }

    private void OnNoClicked()
    {
        CloseConfirmation();
    }
}
```

---

### **Script 4: `NotificationManager.cs`**
* **Vị trí tạo:** `Assets/Scripts/UI/NotificationManager.cs`
* **Mô tả:** Quản lý hiển thị thông báo cảnh báo ngắn trên Canvas.

```csharp
using System.Collections;
using UnityEngine;
using TMPro;

public class NotificationManager : MonoBehaviour
{
    public static NotificationManager Instance { get; private set; }

    [Header("UI Elements")]
    public GameObject notificationPanel;
    public TextMeshProUGUI notificationText;
    public float displayDuration = 2.5f;

    private Coroutine currentCoroutine;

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
        if (notificationPanel != null)
        {
            notificationPanel.SetActive(false);
        }
    }

    public void ShowNotification(string message)
    {
        if (currentCoroutine != null)
        {
            StopCoroutine(currentCoroutine);
        }

        currentCoroutine = StartCoroutine(ShowNotificationRoutine(message));
    }

    private IEnumerator ShowNotificationRoutine(string message)
    {
        if (notificationText != null)
        {
            notificationText.text = message;
        }

        if (notificationPanel != null)
        {
            notificationPanel.SetActive(true);
        }

        yield return new WaitForSeconds(displayDuration);

        if (notificationPanel != null)
        {
            notificationPanel.SetActive(false);
        }
    }
}
```

---

### **Script 5: `PlayerState.cs` (Cập nhật Máu & Stamina)**
* **Vị trí tạo:** `Assets/Scripts/Player/PlayerState.cs`
* **Mô tả:** Singleton quản lý các thanh chỉ số sinh tồn của người chơi.

```csharp
using UnityEngine;

public class PlayerState : MonoBehaviour
{
    public static PlayerState Instance { get; private set; }

    [Header("Health System")]
    public float currentHealth = 100f;
    public float maxHealth = 100f;

    [Header("Stamina System")]
    public float currentStamina = 100f;
    public float maxStamina = 100f;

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

    public void IncreaseHealth(float value)
    {
        currentHealth = Mathf.Clamp(currentHealth + value, 0, maxHealth);
    }

    public void IncreaseStamina(float value)
    {
        currentStamina = Mathf.Clamp(currentStamina + value, 0, maxStamina);
    }
}
```
