# MÃ TASK WORLD-014: TỰ ĐỘNG SINH VẬT PHẨM NGẪU NHIÊN TRÊN ĐỊA HÌNH (RANDOM ITEM SPAWNER ON TERRAIN)

---

### **1. Nội dung / Mô tả task**
* **Mã task:** `WORLD-014`
* **Công việc được giao:** Lập trình hệ thống tự động sinh ngẫu nhiên các vật phẩm sinh tồn (`Stone`, `Wood/Log`, `BerryBush`, v.v.) trên bản đồ địa hình (`Terrain`) khi bắt đầu chạy game (`Play Mode`).
* **Mô tả chi tiết:**
  * Xây dựng script `RandomItemSpawner.cs` cho phép thiết lập danh sách các Prefab vật phẩm có thể thu thập, tỷ lệ xuất hiện, số lượng sinh ra tối đa và phạm vi tọa độ ngẫu nhiên trên bề mặt Terrain.
  * Tự động tính toán vị trí tọa độ $(X, Z)$ ngẫu nhiên trong vùng chỉ định của Terrain, sau đó xác định độ cao $Y$ chính xác bằng phương thức `Terrain.activeTerrain.SampleHeight()` hoặc phương pháp Raycast từ trên cao xuống nhằm đảm bảo vật phẩm đặt tiếp xúc sát mặt đất.
  * Tích hợp cơ chế kiểm tra độ dốc địa hình (`Terrain Normal / Slope Check`): Bỏ qua các tọa độ có độ dốc vượt quá ngưỡng cho phép (ví dụ: vách đá dựng đứng $> 30^\circ$) để tránh vật phẩm lơ lửng hoặc xuất hiện ở vị trí không hợp lý.
  * Tích hợp kiểm tra va chạm bán kính (`SphereCast / Physics Check`): Ngăn ngừa vật phẩm sinh ra đè chồng lên cây cối, hòn đá có sẵn hoặc công trình nhà ở của người chơi.

---

### **2. Chi tiết các bước thực hiện (Dự kiến - Sẽ có change trong quá trình làm)**

* **Bước 1: Khởi tạo Spawner GameObject trong Scene**
  * Tạo một GameObject rỗng tên `ItemSpawnerManager` trong Hierarchy để chứa script quản lý sinh vật phẩm.
* **Bước 2: Chuẩn bị Prefab vật phẩm**
  * Đảm bảo các Prefab vật phẩm (`Stone.prefab`, `WoodLog.prefab`, `Berry.prefab`) đã được gắn đầy đủ `Collider` và script tương tác `InteractableObject.cs` hoặc `SpawnableItem.cs`.
* **Bước 3: Lập trình thuật toán xác định vị trí ngẫu nhiên**
  * Trong `RandomItemSpawner.cs`, lấy thông tin kích thước `TerrainData.size`.
  * Tạo tọa độ $X, Z$ ngẫu nhiên trong phạm vi Terrain.
  * Tính độ cao $Y = \text{Terrain.SampleHeight}(Vector3) + \text{Terrain.transform.position.y}$.
* **Bước 4: Kiểm tra điều kiện hợp lệ trước khi Instantiate**
  * Kiểm tra độ dốc: `Vector3.Angle(Vector3.up, terrainNormal) < maxSlopeAngle`.
  * Kiểm tra va chạm xung quanh bằng `Physics.CheckSphere(spawnPos, checkRadius, obstacleLayer)`.
* **Bước 5: Khởi tạo và quản lý số lượng**
  * Khởi tạo Prefab tại vị trí hợp lệ bằng `Instantiate()`.
  * Đưa vật phẩm vào danh sách quản lý để có thể tái sinh (Respawn) khi bị người chơi thu thập (tùy chọn).

---

### **3. Các file / folder được commit lên project Git (Dự kiến - Sẽ có change trong quá trình làm)**
* `Assets/Scripts/Environment/RandomItemSpawner.cs` (Script chính quản lý sinh ngẫu nhiên vật phẩm).
* `Assets/Scripts/Environment/SpawnableItem.cs` (Script phụ gán lên Prefab vật phẩm để định nghĩa trọng số xuất hiện).
* `Assets/Prefabs/Spawners/ItemSpawnerManager.prefab` (Prefab quản lý bộ Spawner).
* `Assets/Scenes/<Scene_Dang_Su_Dung>.unity` (Scene thử nghiệm tích hợp Spawner).

---

### **4. Tiêu chí hoàn thành**
1. **Xuất hiện ngẫu nhiên khi Play Mode:** Ngay khi ấn nút Play, các vật phẩm tự động xuất hiện rải rác trên bề mặt Terrain theo đúng số lượng đã cài đặt trong Inspector.
2. **Tiếp xúc mặt đất chính xác:** Vật phẩm nằm sát mặt đất, không bị lơ lửng trên không trung và không bị chìm lấp dưới lòng đất.
3. **Phân bố hợp lý:** Vật phẩm không xuất hiện trên các vách núi dựng đứng hoặc đè đè lên các chướng ngại vật lớn có sẵn trong game.
4. **Tích hợp mượt mà với Inventory:** Vật phẩm sau khi được sinh ra vẫn giữ nguyên đầy đủ thuộc tính và có thể nhặt/thêm vào kho đồ bình thường qua `InteractableObject.cs`.

---

### **5. Những thứ cần cải thiện / hoàn thành nốt trong task này (nếu có)**
* **Hệ thống Respawn theo thời gian:** Tự động sinh bổ sung vật phẩm mới sau một khoảng thời gian nhất định khi số lượng vật phẩm trên map bị giảm do người chơi nhặt.
* **Tối ưu hiệu năng (Object Pooling):** Tái sử dụng lại các GameObject vật phẩm bị ẩn thay vì liên tục `Instantiate` và `Destroy` gây ngắt gián đoạn bộ nhớ.

---

### **6. Hướng dẫn thao tác cài đặt UI / Prefab / Canvas / Inspector từ A - Z**

1. **Bước 1: Tạo GameObject Spawner trên Hierarchy**
   * Trong màn hình Hierarchy của Scene Unity, nhấp chuột phải -> Chọn `Create Empty`.
   * Đặt tên GameObject là `ItemSpawnerManager`.
   * Tại cửa sổ Inspector, đặt vị trí `Transform Position = (0, 0, 0)`.

2. **Bước 2: Gắn Script và Cấu hình Inspector**
   * Kéo thả script `RandomItemSpawner.cs` vào GameObject `ItemSpawnerManager`.
   * Tại giao diện Inspector của `RandomItemSpawner`:
     * **Target Terrain:** Kéo đối tượng Terrain trong Scene vào ô này (nếu để trống, script sẽ tự động tìm `Terrain.activeTerrain`).
     * **Item Prefabs:** Nhấn dấu `+` để thêm các Prefab vật phẩm (`Stone`, `WoodLog`, `Berry`).
     * **Total Items To Spawn:** Nhập số lượng vật phẩm muốn sinh ra (ví dụ: `50`).
     * **Max Slope Angle:** Nhập góc nghiêng tối đa (ví dụ: `25` độ).
     * **Obstacle Layer:** Chọn các Layer cần tránh đè lên (ví dụ: `Tree`, `Rock`, `Building`).

3. **Bước 3: Chuẩn bị Prefab Vật phẩm**
   * Mở thư mục `Assets/Resources/` hoặc `Assets/Prefabs/Items/`.
   * Chọn Prefab vật phẩm (ví dụ `Stone.prefab`), kiểm tra đã gắn component `InteractableObject.cs` và `BoxCollider` / `MeshCollider`.
   * (Tùy chọn) Gắn thêm script `SpawnableItem.cs` vào Prefab để điều chỉnh độ hiếm (`spawnWeight`).

4. **Bước 4: Chạy kiểm thử trong Play Mode**
   * Nhấn nút **Play** trong Unity Editor.
   * Quan sát trên cửa sổ Scene/Game: Các vật phẩm sẽ tự động xuất hiện rải rác trên bề mặt Terrain.
   * Điều khiển nhân vật di chuyển lại gần và nhấp chuột để kiểm tra tính năng nhặt vật phẩm.

---

### **7. Mã nguồn C# chi tiết 100% cho các Script**

#### **Script 1: `RandomItemSpawner.cs`**
* **Vị trí lưu:** `Assets/Scripts/Environment/RandomItemSpawner.cs`
* **Mô tả:** Script quản lý chính, tự động tính toán tọa độ ngẫu nhiên trên Terrain và khởi tạo vật phẩm.

```csharp
using System.Collections.Generic;
using UnityEngine;

public class RandomItemSpawner : MonoBehaviour
{
    [System.Serializable]
    public class SpawnableItemData
    {
        public string itemName;
        public GameObject itemPrefab;
        [Range(1, 100)] public int spawnWeight = 50; // Trọng số xuất hiện (càng cao càng dễ xuất hiện)
        public float heightOffset = 0.1f; // Độ lệch Y để sát mặt đất
    }

    [Header("Terrain & Spawn Area")]
    public Terrain targetTerrain;
    public Vector3 spawnAreaOffset = Vector3.zero;

    [Header("Item Configuration")]
    public List<SpawnableItemData> spawnableItems = new List<SpawnableItemData>();
    public int totalItemsToSpawn = 50;
    public float maxSlopeAngle = 30f; // Góc nghiêng tối đa của mặt đất
    public float checkRadius = 1f; // Bán kính kiểm tra va chạm
    public LayerMask obstacleLayer; // Các layer chướng ngại vật cần né

    [Header("Parent Container")]
    public Transform spawnedItemsHolder;

    private void Start()
    {
        if (targetTerrain == null)
        {
            targetTerrain = Terrain.activeTerrain;
        }

        if (targetTerrain == null)
        {
            Debug.LogError("[RandomItemSpawner] Không tìm thấy Terrain trong Scene!");
            return;
        }

        // Tạo GameObject cha để chứa các vật phẩm sinh ra cho gọn Hierarchy
        if (spawnedItemsHolder == null)
        {
            GameObject holder = new GameObject("SpawnedItemsHolder");
            spawnedItemsHolder = holder.transform;
        }

        SpawnAllItems();
    }

    public void SpawnAllItems()
    {
        if (spawnableItems.Count == 0)
        {
            Debug.LogWarning("[RandomItemSpawner] Danh sách Prefab vật phẩm đang trống!");
            return;
        }

        int spawnedCount = 0;
        int maxAttempts = totalItemsToSpawn * 10; // Giới hạn số lần thử để tránh vòng lặp vô tận
        int attempts = 0;

        while (spawnedCount < totalItemsToSpawn && attempts < maxAttempts)
        {
            attempts++;

            Vector3 randomPosition = GetRandomPositionOnTerrain();
            
            if (IsValidSpawnPosition(randomPosition, out Vector3 finalSpawnPos, out Quaternion finalRotation))
            {
                SpawnableItemData selectedItem = GetRandomItemByWeight();
                if (selectedItem != null && selectedItem.itemPrefab != null)
                {
                    Vector3 adjustedPos = finalSpawnPos + new Vector3(0, selectedItem.heightOffset, 0);
                    GameObject spawnedObj = Instantiate(selectedItem.itemPrefab, adjustedPos, finalRotation, spawnedItemsHolder);
                    spawnedObj.name = selectedItem.itemName;
                    spawnedCount++;
                }
            }
        }

        Debug.Log($"[RandomItemSpawner] Đã sinh thành công {spawnedCount}/{totalItemsToSpawn} vật phẩm sau {attempts} lần thử.");
    }

    private Vector3 GetRandomPositionOnTerrain()
    {
        Vector3 terrainPos = targetTerrain.transform.position;
        Vector3 terrainSize = targetTerrain.terrainData.size;

        float randomX = Random.Range(terrainPos.x, terrainPos.x + terrainSize.x);
        float randomZ = Random.Range(terrainPos.z, terrainPos.z + terrainSize.z);

        float y = targetTerrain.SampleHeight(new Vector3(randomX, 0, randomZ)) + terrainPos.y;

        return new Vector3(randomX, y, randomZ);
    }

    private bool IsValidSpawnPosition(Vector3 position, out Vector3 finalPosition, out Quaternion finalRotation)
    {
        finalPosition = position;
        finalRotation = Quaternion.identity;

        // 1. Raycast từ trên cao xuống để lấy chính xác vị trí và độ nghiêng mặt đất
        Ray ray = new Ray(position + Vector3.up * 50f, Vector3.down);
        if (Physics.Raycast(ray, out RaycastHit hit, 100f))
        {
            // Kiểm tra độ dốc địa hình
            float slopeAngle = Vector3.Angle(Vector3.up, hit.normal);
            if (slopeAngle > maxSlopeAngle)
            {
                return false; // Quá dốc
            }

            // 2. Kiểm tra va chạm chướng ngại vật xung quanh
            if (Physics.CheckSphere(hit.point, checkRadius, obstacleLayer))
            {
                return false; // Vướng chướng ngại vật
            }

            finalPosition = hit.point;
            // Align vật phẩm theo độ nghiêng mặt đất (tùy chọn)
            finalRotation = Quaternion.FromToRotation(Vector3.up, hit.normal);
            return true;
        }

        return false;
    }

    private SpawnableItemData GetRandomItemByWeight()
    {
        int totalWeight = 0;
        foreach (var item in spawnableItems)
        {
            totalWeight += item.spawnWeight;
        }

        int randomValue = Random.Range(0, totalWeight);
        int currentWeightSum = 0;

        foreach (var item in spawnableItems)
        {
            currentWeightSum += item.spawnWeight;
            if (randomValue < currentWeightSum)
            {
                return item;
            }
        }

        return spawnableItems[0];
    }

    private void OnDrawGizmosSelected()
    {
        if (targetTerrain != null)
        {
            Gizmos.color = Color.green;
            Vector3 terrainPos = targetTerrain.transform.position;
            Vector3 terrainSize = targetTerrain.terrainData.size;
            Gizmos.DrawWireCube(terrainPos + terrainSize / 2f, terrainSize);
        }
    }
}
```

---

#### **Script 2: `SpawnableItem.cs`**
* **Vị trí lưu:** `Assets/Scripts/Environment/SpawnableItem.cs`
* **Mô tả:** Component phụ gán vào Prefab vật phẩm để định nghĩa tên và các thiết lập tự động tinh chỉnh vị trí khi sinh ra.

```csharp
using UnityEngine;

public class SpawnableItem : MonoBehaviour
{
    [Header("Item Spawn Metadata")]
    public string itemID;
    public bool alignToTerrainNormal = true;
    public float groundOffset = 0.05f;

    private void Start()
    {
        // Tự động căn chỉnh nhẹ sát mặt đất khi khởi tạo
        if (alignToTerrainNormal)
        {
            Ray ray = new Ray(transform.position + Vector3.up * 2f, Vector3.down);
            if (Physics.Raycast(ray, out RaycastHit hit, 5f))
            {
                transform.position = hit.point + new Vector3(0, groundOffset, 0);
            }
        }
    }
}
```
