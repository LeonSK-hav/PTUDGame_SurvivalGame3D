# BẢNG THIẾT KẾ CÁC MÃ TASK VÀ BỘ MÃ NGUỒN C# CHO HỆ THỐNG MENU NGỮ CẢNH CHUỘT PHẢI & XÓA VẬT PHẨM (INVEN-011A & INVEN-011B)

Tài liệu này tổng hợp toàn bộ thông số thiết kế, quy trình cấu hình Editor/Canvas/Inspector và bộ mã nguồn C# chi tiết 100% cho hai mã task **INVEN-011A** (Menu Ngữ Cảnh Chuột Phải Vật Phẩm) và **INVEN-011B** (Tiêu Thụ Chỉ Số & Bảng Xác Nhận Xóa Vật Phẩm Yes/No) thuộc dự án Game 3D Survival Unity.

---

## I. TỔNG QUAN VÀ CHI TIẾT CÁC MÃ TASK

### 1. MÃ TASK: `INVEN-011A` — Menu Ngữ Cảnh Chuột Phải Vật Phẩm (Item Context Menu)
* **Công việc được giao:** Lập trình hệ thống Menu Ngữ Cảnh (`ItemContextMenuUI`) xuất hiện tại vị trí con trỏ chuột khi người chơi click chuột phải vào vật phẩm trong ô kho đồ, tự động làm mờ nút "Consume" nếu vật phẩm không thể ăn/uống được.
* **Mục đích:** Cung cấp giao diện tương tác trực quan, giúp người chơi dễ dàng lựa chọn hành động Tiêu thụ (`Consume`) hoặc Bỏ/Xóa vật phẩm (`Remove`).

#### **a. Nội dung / Mô tả chi tiết**
* Khởi tạo bảng UI `ItemContextMenuUI` dạng Pop-up tự động di chuyển theo tọa độ con trỏ chuột `Input.mousePosition` khi nhấp chuột phải vào bất kỳ ô vật phẩm nào.
* Phân tích thuộc tính `isConsumable` của vật phẩm đang chọn:
  * Nếu `isConsumable = true` (Quả mộng, Chai nước, Thịt): Nút **Consume** ở trạng thái sáng rõ (`interactable = true`), màu chữ trắng sáng.
  * Nếu `isConsumable = false` (Đá `Stone`, Rìu `Axe`, Gỗ `Log`): Nút **Consume** tự động mờ đi (`interactable = false`), chữ chuyển sang màu xám đục `(RGBA: 128, 128, 128, 150)` và vô hiệu hóa bấm chuột.
* Nút **Remove** luôn ở trạng thái sáng rõ cho mọi loại vật phẩm.
* Tự động đóng Menu Ngữ Cảnh khi người chơi click chuột trái ra ngoài vùng bảng menu hoặc đóng kho đồ.

#### **b. Chi tiết các bước thực hiện (Dự kiến)**
1. Dựng `ItemContextMenuUI` trên Canvas gồm 2 nút bấm `ConsumeButton` và `RemoveButton`.
2. Định dạng trạng thái `Disabled Color` cho `ConsumeButton` trong Inspector để tạo hiệu ứng mờ chữ chuẩn xám khi bị vô hiệu hóa.
3. Viết script Singleton `ItemContextMenu.cs` quản lý vị trí và trạng thái bật/tắt menu.
4. Cập nhật `InventoryItem.cs` triển khai interface `IPointerClickHandler` để bắt sự kiện chuột phải `PointerEventData.InputButton.Right`.
5. Kiểm thử phản hồi của các loại vật phẩm ăn được và không ăn được.

#### **c. Các file / folder commit Git**
* `Assets/Scripts/Inventory/ItemContextMenu.cs`
* `Assets/Scripts/Inventory/InventoryItem.cs`
* `Assets/Prefabs/UI/ItemContextMenuUI.prefab`

#### **d. Tiêu chí hoàn thành**
* Click chuột phải xuất hiện menu ngữ cảnh chính xác tại vị trí con trỏ.
* Nút Consume sáng hoặc mờ chuẩn xác 100% theo thuộc tính vật phẩm.
* Click chuột ra ngoài menu tự động ẩn bảng.

---

### 2. MÃ TASK: `INVEN-011B` — Tiêu Thụ Chỉ Số & Bảng Xác Nhận Xóa Vật Phẩm (Deletion Alert UI)
* **Công việc được giao:** Lập trình tính năng tăng/nạp chỉ số sinh tồn nhân vật khi tiêu thụ và hiển thị bảng xác nhận xóa `DeletionAlertUI` (Yes/No) khi chọn loại bỏ vật phẩm.
* **Mục đích:** Đảm bảo trải nghiệm quản lý kho đồ an toàn, tránh người chơi lỡ tay xóa mất các trang bị hoặc tài nguyên quan trọng.

#### **a. Nội dung / Mô tả chi tiết**
* **Xử lý Tiêu thụ (`Consume`):** Khi bấm nút Consume trên menu ngữ cảnh, hệ thống đọc các giá trị dinh dưỡng (`healthEffect`, `caloriesEffect`, `hydrationEffect`) của vật phẩm và nạp trực tiếp vào `PlayerState.cs`. Vật phẩm sau đó bị hủy khỏi kho và danh sách kho đồ được tính toán lại.
* **Xử lý Xóa (`Remove`):** Khi bấm nút Remove, hệ thống mở bảng thông báo `DeletionAlertUI` đặt ở chính giữa màn hình với thông điệp động: *"Are you sure you want to remove [Tên_Vật_Phẩm]?"*.
  * **Chọn "Yes":** Xóa hẳn vật phẩm khỏi kho đồ (`DestroyImmediate`), cập nhật lại danh sách kho đồ và đóng bảng thông báo.
  * **Chọn "No":** Hủy thao tác, đóng bảng thông báo và giữ nguyên vật phẩm trong kho đồ.

#### **b. Chi tiết các bước thực hiện (Dự kiến)**
1. Dựng `DeletionAlertUI` ở trung tâm Canvas với 1 Text thông báo và 2 Button `YesButton`, `NoButton`.
2. Viết script Singleton `DeletionAlertUI.cs` tiếp nhận tham chiếu vật phẩm và xử lý sự kiện nút bấm.
3. Cập nhật các hàm tăng chỉ số sinh tồn `IncreaseHealth()`, `IncreaseCalories()`, `IncreaseHydration()` trong `PlayerState.cs`.
4. Liên kết sự kiện nút Remove từ `ItemContextMenu.cs` sang `DeletionAlertUI.cs`.
5. Kiểm thử các luồng đồng ý xóa (Yes) và hủy lệnh xóa (No).

#### **c. Các file / folder commit Git**
* `Assets/Scripts/Inventory/DeletionAlertUI.cs`
* `Assets/Scripts/Player/PlayerState.cs`
* `Assets/Prefabs/UI/DeletionAlertUI.prefab`

#### **d. Tiêu chí hoàn thành**
* Ăn/uống vật phẩm nạp đúng và đủ số lượng Máu/Calo/Nước vào thanh sinh tồn.
* Bảng xác nhận hiển thị chính xác tên của vật phẩm đang chọn xóa.
* Nút Yes xóa triệt để vật phẩm và cập nhật lại lưới ô chứa; nút No hủy bỏ thao tác an toàn.

---

## II. HƯỚNG DẪN THAO TÁC CẤU HÌNH UI / PREFAB / INSPECTOR TỪ A - Z

### 1. Cấu hình `ItemContextMenuUI` (Menu Ngữ Cảnh)
1. Trong cửa sổ **Hierarchy**, nhấp chuột phải vào `Canvas` -> Chọn **UI** -> **Image**. Đặt tên là `ItemContextMenuUI`.
2. Thiết lập đối tượng `ItemContextMenuUI` trong **RectTransform**:
   * **Width**: `140`, **Height**: `90`.
   * **Pivot**: `X = 0`, `Y = 1` (Giúp menu xuất hiện từ góc trên bên trái của con trỏ chuột kéo xuống).
   * **Image Color**: Chọn màu xám đen mờ `(RGBA: 20, 20, 20, 230)`.
3. Nhấp chuột phải vào `ItemContextMenuUI` -> Chọn **UI** -> **Button - TextMeshPro** (đặt tên là `ConsumeButton`).
   * Chỉnh kích thước: Width = 130, Height = 35.
   * Chỉnh nội dung Text con: `"Consume"`.
   * Trong component **Button** của `ConsumeButton`, tìm đến mục **Color Block**:
     * **Normal Color**: Trắng `(RGBA: 255, 255, 255, 255)`.
     * **Disabled Color**: Màu xám tối `(RGBA: 100, 100, 100, 160)`.
4. Nhấp chuột phải vào `ItemContextMenuUI` -> Chọn **UI** -> **Button - TextMeshPro** (đặt tên là `RemoveButton`).
   * Chỉnh kích thước: Width = 130, Height = 35.
   * Chỉnh nội dung Text con: `"Remove"`.
5. Kéo script `ItemContextMenu.cs` vào GameObject `ItemContextMenuUI`.
6. Kéo thả các tham chiếu trong Inspector:
   * **Context Menu Panel**: Kéo bản thân `ItemContextMenuUI` vào.
   * **Consume Button**: Kéo `ConsumeButton` vào.
   * **Remove Button**: Kéo `RemoveButton` vào.
   * **Consume Text**: Kéo đối tượng Text con của `ConsumeButton` vào.
7. Kéo `ItemContextMenuUI` từ Hierarchy vào thư mục `Assets/Prefabs/UI/` để lưu Prefab.

---

### 2. Cấu hình `DeletionAlertUI` (Bảng Xác Nhận Xóa)
1. Trong cửa sổ **Hierarchy**, nhấp chuột phải vào `Canvas` -> Chọn **UI** -> **Image**. Đặt tên là `DeletionAlertUI`.
2. Thiết lập **RectTransform**:
   * **Width**: `360`, **Height**: `180`.
   * **Anchors / Pos**: Đặt ở chính giữa màn hình (`Pos X = 0, Pos Y = 0`).
   * **Image Color**: Màu xám đậm `(RGBA: 30, 30, 30, 245)`.
3. Thêm một đối tượng Text làm con (`UI` -> `Text - TextMeshPro`), đặt tên `AlertText`.
   * Alignment: Center / Middle.
   * Nội dung mặc định: `"Are you sure you want to remove this object?"`.
4. Thêm 2 Nút bấm làm con:
   * `YesButton` (Nút màu đỏ hoặc xám đậm, Text hiển thị `"Yes"`).
   * `NoButton` (Nút màu xanh hoặc xám nhạt, Text hiển thị `"No"`).
5. Kéo script `DeletionAlertUI.cs` vào GameObject `DeletionAlertUI`.
6. Kéo các tham chiếu Inspector tương ứng (`Alert Panel`, `Alert Text`, `Yes Button`, `No Button`).
7. **Tắt Checkbox Active** ở góc trên bên trái của Inspector để mặc định ẩn bảng khi bắt đầu Game.

---

## III. BỘ MÃ NGUỒN C# CHI TIẾT 100% CỦA HỆ THỐNG

### 1. `InventoryItem.cs`
* **Vị trí lưu:** `Assets/Scripts/Inventory/InventoryItem.cs`
* **Mô tả:** Quản lý thuộc tính vật phẩm, sự kiện click chuột phải và phương thức tiêu thụ nạp chỉ số sinh tồn.

```csharp
using UnityEngine;
using UnityEngine.EventSystems;

public class InventoryItem : MonoBehaviour, IPointerClickHandler
{
    [Header("Item Basic Info")]
    public string itemName;

    [Header("Consumable Properties")]
    public bool isConsumable;
    public float healthEffect;
    public float caloriesEffect;
    public float hydrationEffect;

    // Bắt sự kiện Click chuột (Phân biệt chuột trái và chuột phải)
    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Right)
        {
            if (ItemContextMenu.Instance != null)
            {
                ItemContextMenu.Instance.OpenContextMenu(this, Input.mousePosition);
            }
        }
    }

    // Phương thức thực thi tiêu thụ vật phẩm nạp vào PlayerState
    public void ConsumeItem()
    {
        if (PlayerState.Instance != null)
        {
            PlayerState.Instance.IncreaseHealth(healthEffect);
            PlayerState.Instance.IncreaseCalories(caloriesEffect);
            PlayerState.Instance.IncreaseHydration(hydrationEffect);
        }

        // Hủy vật phẩm UI sau khi ăn/uống
        DestroyImmediate(gameObject);

        // Cập nhật lại kho đồ
        if (InventorySystem.Instance != null)
        {
            InventorySystem.Instance.RecalculateList();
        }
    }
}
```

---

### 2. `ItemContextMenu.cs`
* **Vị trí lưu:** `Assets/Scripts/Inventory/ItemContextMenu.cs`
* **Mô tả:** Singleton quản lý Menu Ngữ Cảnh, xử lý hiển thị sáng/mờ nút Consume và chuyển tiếp lệnh sang DeletionAlertUI.

```csharp
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class ItemContextMenu : MonoBehaviour
{
    public static ItemContextMenu Instance { get; private set; }

    [Header("UI References")]
    public GameObject contextMenuPanel;
    public Button consumeButton;
    public Button removeButton;
    public TextMeshProUGUI consumeText;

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

        if (removeButton != null)
        {
            removeButton.onClick.AddListener(OnRemoveClicked);
        }
    }

    private void Update()
    {
        // Khi menu đang mở và người chơi nhấp chuột trái ra ngoài
        if (contextMenuPanel != null && contextMenuPanel.activeSelf && Input.GetMouseButtonDown(0))
        {
            RectTransform rect = contextMenuPanel.GetComponent<RectTransform>();
            if (!RectTransformUtility.RectangleContainsScreenPoint(rect, Input.mousePosition))
            {
                CloseContextMenu();
            }
        }
    }

    // Mở Menu Ngữ Cảnh tại vị trí con trỏ chuột
    public void OpenContextMenu(InventoryItem item, Vector3 position)
    {
        selectedItem = item;
        contextMenuPanel.transform.position = position;
        contextMenuPanel.SetActive(true);

        // Xử lý sáng / mờ cho nút Consume
        if (selectedItem.isConsumable)
        {
            consumeButton.interactable = true;
            if (consumeText != null)
            {
                consumeText.color = Color.white;
            }
        }
        else
        {
            consumeButton.interactable = false;
            if (consumeText != null)
            {
                consumeText.color = new Color(0.5f, 0.5f, 0.5f, 0.6f);
            }
        }
    }

    public void CloseContextMenu()
    {
        if (contextMenuPanel != null)
        {
            contextMenuPanel.SetActive(false);
        }
        selectedItem = null;
    }

    private void OnConsumeClicked()
    {
        if (selectedItem != null && selectedItem.isConsumable)
        {
            selectedItem.ConsumeItem();
            CloseContextMenu();
        }
    }

    private void OnRemoveClicked()
    {
        if (selectedItem != null)
        {
            if (DeletionAlertUI.Instance != null)
            {
                DeletionAlertUI.Instance.OpenAlert(selectedItem);
            }
            CloseContextMenu();
        }
    }
}
```

---

### 3. `DeletionAlertUI.cs`
* **Vị trí lưu:** `Assets/Scripts/Inventory/DeletionAlertUI.cs`
* **Mô tả:** Singleton điều khiển bảng thông báo xác nhận xóa vật phẩm với 2 lựa chọn Yes và No.

```csharp
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class DeletionAlertUI : MonoBehaviour
{
    public static DeletionAlertUI Instance { get; private set; }

    [Header("UI References")]
    public GameObject alertPanel;
    public TextMeshProUGUI alertText;
    public Button yesButton;
    public Button noButton;

    private InventoryItem itemToDelete;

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
        if (alertPanel != null)
        {
            alertPanel.SetActive(false);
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

    // Mở bảng thông báo xác nhận xóa với tên vật phẩm động
    public void OpenAlert(InventoryItem item)
    {
        itemToDelete = item;
        if (alertText != null)
        {
            alertText.text = "Are you sure you want to remove " + item.itemName + "?";
        }
        if (alertPanel != null)
        {
            alertPanel.SetActive(true);
        }
    }

    public void CloseAlert()
    {
        if (alertPanel != null)
        {
            alertPanel.SetActive(false);
        }
        itemToDelete = null;
    }

    // Chọn Yes -> Xóa vật phẩm khỏi kho
    private void OnYesClicked()
    {
        if (itemToDelete != null)
        {
            DestroyImmediate(itemToDelete.gameObject);

            if (InventorySystem.Instance != null)
            {
                InventorySystem.Instance.RecalculateList();
            }
        }
        CloseAlert();
    }

    // Chọn No -> Hủy lệnh xóa
    private void OnNoClicked()
    {
        CloseAlert();
    }
}
```

---

### 4. `PlayerState.cs`
* **Vị trí lưu:** `Assets/Scripts/Player/PlayerState.cs`
* **Mô tả:** Quản lý chỉ số Máu, Calo, Nước của nhân vật và tiếp nhận giá trị nạp từ vật phẩm tiêu thụ.

```csharp
using UnityEngine;

public class PlayerState : MonoBehaviour
{
    public static PlayerState Instance { get; private set; }

    [Header("Player Vitals")]
    public float currentHealth = 100f;
    public float maxHealth = 100f;

    public float currentCalories = 100f;
    public float maxCalories = 100f;

    public float currentHydration = 100f;
    public float maxHydration = 100f;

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
        Debug.Log("Health increased by " + value + ". Current: " + currentHealth);
    }

    public void IncreaseCalories(float value)
    {
        currentCalories = Mathf.Clamp(currentCalories + value, 0, maxCalories);
        Debug.Log("Calories increased by " + value + ". Current: " + currentCalories);
    }

    public void IncreaseHydration(float value)
    {
        currentHydration = Mathf.Clamp(currentHydration + value, 0, maxHydration);
        Debug.Log("Hydration increased by " + value + ". Current: " + currentHydration);
    }
}
```

---

## IV. QUY TRÌNH KIỂM THỬ GAME (TESTING PROCEDURE)

1. **Kiểm thử Menu Ngữ Cảnh Chuột Phải:**
   * Mở kho đồ (Phím `I`).
   * Click chuột phải vào vật phẩm Quả mộng (`Berry` - `isConsumable = true`): Menu xuất hiện tại con trỏ, nút Consume hiển thị chữ màu trắng sáng rõ.
   * Click chuột phải vào Viên đá (`Stone` - `isConsumable = false`): Menu xuất hiện tại con trỏ, nút Consume hiển thị chữ xám đục và không thể bấm.
2. **Kiểm thử Tiêu thụ Vật phẩm (`Consume`):**
   * Nhấp chọn nút Consume khi mở menu quả mộng -> Quả mộng biến mất khỏi kho đồ, thanh Calo/Máu trong `PlayerState` được cộng chỉ số chuẩn xác.
3. **Kiểm thử Bảng Xác Nhận Xóa (`Deletion Alert UI`):**
   * Click chuột phải vào Viên đá (`Stone`), chọn nút **Remove**.
   * Bảng thông báo giữa màn hình bật lên với câu hỏi *"Are you sure you want to remove Stone?"*.
   * Click nút **No**: Bảng biến mất, Viên đá vẫn nằm nguyên trong kho đồ.
   * Click chuột phải lại, chọn Remove -> Click nút **Yes**: Bảng biến mất, Viên đá bị xóa sạch khỏi kho đồ và lưới kho tự động tính toán lại.
