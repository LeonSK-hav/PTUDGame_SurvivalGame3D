using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;
using System.Collections.Generic;

[System.Serializable]
public class InventorySlot
{
    public ItemData itemData;
    public int count;
}

public class InventoryManager : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    [Header("UI References")]
    public Transform slotsContainer;             // Chứa các btnSlot trong Panel lưới
    public TextMeshProUGUI txtItemName;          // txtItemName
    public TextMeshProUGUI txtItemUsage;         // txtItemUsage
    public TextMeshProUGUI txtCount;             // txtCount (hiển thị "Quantity: X")
    public Button btnUse;                        // btnUse
    public RectTransform inventoryPanelRect;     // Khung Panel tổng để kiểm tra vứt đồ ra ngoài
    public Transform canvasTransform;            // Canvas chính để chứa icon clone khi kéo thả
    public GameObject notificationPanel;                   // Panel thông báo (UIManager sẽ dùng để hiển thị thông báo)
    [Header("Inventory Data")]
    public int totalSlots = 35;                  // Số ô trong lưới (35 ô)
    public List<InventorySlot> slots = new List<InventorySlot>();

    [Header("World Drop Settings")]
    public Transform playerTransform;            // Vị trí người chơi để sinh vật phẩm ra thế giới
    public GameObject worldItemPrefab;          // Kéo Prefab WorldItem vừa tạo ở Bước 1 vào đây!

    [Header("Player References")]
    public PlayerHealth playerHealth;

    private int selectedSlotIndex = -1;          // Ô đang được chọn để xem chi tiết
    private int draggedSlotIndex = -1;           // Ô đang bị kéo chuột
    private GameObject draggedIconClone;         // Bản sao icon đi theo chuột khi kéo thả
    private CanvasGroup cloneCanvasGroup;

    private static InventoryManager _instance;
    public static InventoryManager Instance
    {
        get
        {
            if (_instance == null)
            {
                _instance = FindFirstObjectByType<InventoryManager>(FindObjectsInactive.Include);
            }
            if (_instance != null)
            {
                _instance.InitSlotsIfNeeded();
            }
            return _instance;
        }
        private set
        {
            _instance = value;
        }
    }

    private void Awake()
    {
        if (_instance == null || _instance == this)
        {
            _instance = this;
        }
        else
        {
            Destroy(gameObject);
            return;
        }

        InitSlotsIfNeeded();
    }

    private void OnDestroy()
    {
        if (_instance == this)
        {
            _instance = null;
        }
    }

    private void OnEnable()
    {
        if (UIManager.Instance != null)
        {
            UIManager.Instance.SetUIOpen(gameObject, true);
        }
    }

    private void OnDisable()
    {
        if (UIManager.Instance != null)
        {
            UIManager.Instance.SetUIOpen(gameObject, false);
        }
    }

    void Start()
    {
        if (slots == null)
        {
            slots = new List<InventorySlot>();
        }

        InitSlotsIfNeeded();

        if (btnUse != null)
        {
            btnUse.onClick.AddListener(OnUseItemButtonClicked);
            btnUse.gameObject.SetActive(false);
        }

        if (slotsContainer != null)
        {
            for (int i = 0; i < slotsContainer.childCount; i++)
            {
                int index = i;
                Button slotButton = slotsContainer.GetChild(i).GetComponent<Button>();
                if (slotButton != null)
                {
                    slotButton.onClick.RemoveAllListeners();
                    slotButton.onClick.AddListener(() => OnSelectSlot(index));
                }
            }
        }

        if (canvasTransform == null)
        {
            canvasTransform = Object.FindFirstObjectByType<Canvas>()?.transform;
        }

        if (playerTransform == null)
        {
            GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
            if (playerObject != null)
            {
                playerTransform = playerObject.transform;
            }
        }

        if (playerHealth == null && playerTransform != null)
        {
            playerHealth = playerTransform.GetComponentInParent<PlayerHealth>();
        }

        if (playerHealth == null)
        {
            playerHealth = FindFirstObjectByType<PlayerHealth>();
        }

        if (GameProgressManager.Instance == null || !GameProgressManager.Instance.hasSavedState)
        {
            AddStartingItemsIfNeeded();
        }

        RefreshUI();
    }

    private void AddStartingItemsIfNeeded()
    {
        bool hasAnyItem = false;
        if (slots != null)
        {
            foreach (var s in slots)
            {
                if (s != null && s.itemData != null && s.count > 0)
                {
                    hasAnyItem = true;
                    break;
                }
            }
        }

        if (!hasAnyItem)
        {
            ItemData knifeItem = LoadItemByName("SM_Camping_Knife");
            ItemData appleItem = LoadItemByName("Apple_01");

            if (knifeItem != null) AddItem(knifeItem, 1);
            if (appleItem != null) AddItem(appleItem, 3);
        }
    }

    private static ItemData LoadItemByName(string assetName)
    {
        GameItemCatalog catalog = GameItemCatalog.Load();
        if (catalog != null)
        {
            ItemData fromCatalog = catalog.FindByAssetName(assetName);
            if (fromCatalog != null) return fromCatalog;
        }

        ItemData res = Resources.Load<ItemData>($"Items/{assetName}");
        if (res != null) return res;
#if UNITY_EDITOR
        return UnityEditor.AssetDatabase.LoadAssetAtPath<ItemData>($"Assets/Items/{assetName}.asset");
#else
        return null;
#endif
    }

    private bool isInitialized = false;

    // Hàm đảm bảo danh sách slots luôn sẵn sàng dù Inventory chưa mở
    public void InitSlotsIfNeeded()
    {
        if (isInitialized) return;
        isInitialized = true;

        if (slots == null)
        {
            slots = new List<InventorySlot>();
        }

        int requiredSlotCount = Mathf.Max(0, totalSlots);
        while (slots.Count < requiredSlotCount)
        {
            slots.Add(new InventorySlot());
        }

        for (int i = 0; i < slots.Count; i++)
        {
            slots[i] ??= new InventorySlot();
        }
    }
    // Thêm vật phẩm vào kho
    public bool AddItem(ItemData newItem, int amount)
    {
        if (newItem == null || amount <= 0 || newItem.maxStack <= 0) return false;

        InitSlotsIfNeeded();

        long availableSpace = 0;
        if (newItem.itemType != ItemType.Equipment)
        {
            foreach (var slot in slots)
            {
                if (slot != null && slot.itemData == newItem && slot.count > 0 && slot.count < newItem.maxStack)
                {
                    availableSpace += newItem.maxStack - slot.count;
                }
            }
        }

        foreach (var slot in slots)
        {
            if (slot != null && (slot.itemData == null || slot.count <= 0))
            {
                availableSpace += newItem.maxStack;
            }
        }

        if (availableSpace < amount)
        {
            Debug.Log("Inventory đã đầy thực sự!");
            return false;
        }

        int remaining = amount;
        if (newItem.itemType != ItemType.Equipment)
        {
            foreach (var slot in slots)
            {
                if (slot == null || slot.itemData != newItem || slot.count <= 0 || slot.count >= newItem.maxStack)
                {
                    continue;
                }

                int added = Mathf.Min(remaining, newItem.maxStack - slot.count);
                slot.count += added;
                remaining -= added;
                if (remaining == 0) break;
            }
        }

        foreach (var slot in slots)
        {
            if (remaining <= 0) break;
            if (slot == null || (slot.itemData != null && slot.count > 0)) continue;

            slot.itemData = newItem;
            slot.count = Mathf.Min(remaining, slot.itemData.maxStack);
            remaining -= slot.count;
        }

        if (newItem.isKeyItem && !string.IsNullOrEmpty(newItem.keyId) && GameProgressManager.Instance != null)
        {
            GameProgressManager.Instance.CollectKey(newItem.keyId);
        }

        RefreshUI();
        return true;
    }

    /// <summary>
    /// Đếm số lượng Chìa Khóa thoát hiểm khác nhau đang có trong túi đồ (không tính card_security)
    /// </summary>
    public int CountEscapeKeysInInventory()
    {
        if (slots == null) return 0;
        HashSet<string> uniqueKeys = new HashSet<string>();
        for (int i = 0; i < slots.Count; i++)
        {
            var slot = slots[i];
            if (slot != null && slot.itemData != null && slot.count > 0 && slot.itemData.isKeyItem)
            {
                string id = string.IsNullOrEmpty(slot.itemData.keyId) ? slot.itemData.itemName : slot.itemData.keyId;
                if (!id.Equals("card_security", System.StringComparison.OrdinalIgnoreCase))
                {
                    uniqueKeys.Add(id);
                }
            }
        }
        return uniqueKeys.Count;
    }

    /// <summary>
    /// Đếm tổng số lượng của một loại vật phẩm trong Inventory
    /// </summary>
    public int GetItemCount(ItemData item)
    {
        if (item == null || slots == null) return 0;

        int total = 0;
        for (int i = 0; i < slots.Count; i++)
        {
            if (slots[i] != null && slots[i].itemData != null && slots[i].count > 0)
            {
                if (slots[i].itemData == item || slots[i].itemData.itemName == item.itemName)
                {
                    total += slots[i].count;
                }
            }
        }
        return total;
    }

    /// <summary>
    /// Đếm tổng số lượng đạn theo AmmoType trong Inventory (hỗ trợ kiểm tra linh hoạt)
    /// </summary>
    public int GetAmmoCount(AmmoType ammoType)
    {
        if (ammoType == AmmoType.None || slots == null) return 0;

        int total = 0;
        for (int i = 0; i < slots.Count; i++)
        {
            var s = slots[i];
            if (s != null && s.itemData != null &&
                s.itemData.itemType == ItemType.Consumable &&
                s.itemData.equipmentType == EquipmentType.None &&
                s.itemData.ammoType == ammoType && s.count > 0)
            {
                total += s.count;
            }
        }
        return total;
    }

    /// <summary>
    /// Trừ số lượng vật phẩm chỉ định khỏi kho đồ
    /// </summary>
    public bool RemoveItem(ItemData itemToRemove, int amount)
    {
        if (itemToRemove == null || amount <= 0 || slots == null) return false;

        int currentTotal = GetItemCount(itemToRemove);
        if (currentTotal < amount) return false;

        int remainingToRemove = amount;
        for (int i = 0; i < slots.Count; i++)
        {
            var slot = slots[i];
            if (slot != null && slot.itemData != null && slot.count > 0)
            {
                if (slot.itemData == itemToRemove || slot.itemData.itemName == itemToRemove.itemName)
                {
                    int take = Mathf.Min(remainingToRemove, slot.count);
                    slot.count -= take;
                    remainingToRemove -= take;

                    if (slot.count <= 0)
                    {
                        slot.itemData = null;
                        slot.count = 0;
                    }

                    if (remainingToRemove <= 0) break;
                }
            }
        }

        RefreshUI();
        return true;
    }

    /// <summary>
    /// Trừ đạn từ kho đồ (ưu tiên đúng loại item đạn hoặc bất kỳ item nào cùng AmmoType)
    /// </summary>
    public bool RemoveAmmo(ItemData preferredAmmoItem, AmmoType ammoType, int amount)
    {
        if (amount <= 0 || slots == null) return false;

        // 1. Ưu tiên trừ đúng preferredAmmoItem nếu có đủ số lượng
        if (preferredAmmoItem != null)
        {
            int count = GetItemCount(preferredAmmoItem);
            if (count >= amount)
            {
                return RemoveItem(preferredAmmoItem, amount);
            }
            else if (count > 0)
            {
                // Trừ hết số lượng của preferredAmmoItem trước
                RemoveItem(preferredAmmoItem, count);
                amount -= count;
            }
        }

        // 2. Trừ tiếp từ bất kỳ item nào có cùng ammoType
        if (ammoType != AmmoType.None && amount > 0)
        {
            int available = GetAmmoCount(ammoType);
            if (available < amount) return false;

            int remaining = amount;
            for (int i = 0; i < slots.Count; i++)
            {
                var slot = slots[i];
                if (slot != null && slot.itemData != null && slot.itemData.itemType==ItemType.Consumable&&slot.itemData.equipmentType==EquipmentType.None
                 && slot.itemData.ammoType == ammoType && slot.count > 0)
                {
                    int take = Mathf.Min(remaining, slot.count);
                    slot.count -= take;
                    remaining -= take;

                    if (slot.count <= 0)
                    {
                        slot.itemData = null;
                        slot.count = 0;
                    }

                    if (remaining <= 0) break;
                }
            }

            RefreshUI();
            return true;
        }

        return false;
    }

    public void RefreshUI()
    {
        if (slotsContainer == null)
        {
            Debug.LogError("Chưa gán Slots Container trong InventoryManager.", this);
            RefreshSelectedDetails();
            return;
        }

        if (slotsContainer.childCount != slots.Count)
        {
            Debug.LogError(
                $"Số ô UI ({slotsContainer.childCount}) không khớp số ô dữ liệu ({slots.Count}) trong InventoryManager.",
                this);
        }

        int slotCount = Mathf.Max(slotsContainer.childCount, slots.Count);
        for (int i = 0; i < slotCount; i++)
        {
            InventorySlot slotData = i < slots.Count ? slots[i] : null;
            if (slotData != null && (slotData.itemData == null || slotData.count <= 0))
            {
                slotData.itemData = null;
                slotData.count = 0;
            }

            if (i >= slotsContainer.childCount) continue;

            Transform slotTransform = slotsContainer.GetChild(i);
            Transform imgItemTransform = slotTransform.Find("imgItem");
            Transform txtCountTransform = slotTransform.Find("txtCount");

            Image imgItem = imgItemTransform != null ? imgItemTransform.GetComponent<Image>() : null;
            TextMeshProUGUI countText = txtCountTransform != null ? txtCountTransform.GetComponent<TextMeshProUGUI>() : null;

            bool hasItem = slotData != null && slotData.itemData != null && slotData.count > 0;
            if (imgItem != null)
            {
                imgItem.sprite = hasItem ? slotData.itemData.itemIcon : null;
                imgItem.enabled = hasItem;
                imgItem.gameObject.SetActive(true);
                Color iconColor = imgItem.color;
                iconColor.a = 1f;
                imgItem.color = iconColor;
            }

            if (countText != null)
            {
                countText.text = hasItem && slotData.count > 1 ? slotData.count.ToString() : "";
                countText.enabled = hasItem && slotData.count > 1;
                countText.gameObject.SetActive(true);
            }
        }

        RefreshSelectedDetails();
    }

    public void UpdateInventoryUI()
    {
        RefreshUI();
    }

    // Chọn ô slot để xem thông tin
    public void OnSelectSlot(int index)
    {
        if (index < 0 || index >= slots.Count) return;
        selectedSlotIndex = index;
        RefreshSelectedDetails();
    }

    // Làm mới thông tin chi tiết item được chọn
    void RefreshSelectedDetails()
    {
        if (selectedSlotIndex < 0 || selectedSlotIndex >= slots.Count)
        {
            ClearDetailsPanel();
            return;
        }

        var slot = slots[selectedSlotIndex];
        if (slot.itemData == null || slot.count <= 0)
        {
            ClearDetailsPanel();
            return;
        }

        if (txtItemName != null) txtItemName.text = slot.itemData.itemName;
        if (txtItemUsage != null) txtItemUsage.text = slot.itemData.itemUsageDescription;
        if (txtCount != null) txtCount.text = $"Quantity: {slot.count}";

        if (btnUse != null)
        {
            bool isEquipment = IsWeaponItem(slot.itemData) || slot.itemData.itemType == ItemType.Equipment;
            TextMeshProUGUI btnText = btnUse.GetComponentInChildren<TextMeshProUGUI>();
            if (btnText != null)
            {
                btnText.text = isEquipment ? "Trang bị" : "Sử dụng";
            }
            btnUse.gameObject.SetActive(true);
        }
    }

    public bool IsWeaponItem(ItemData item)
    {
        if (item == null) return false;
        if (item.equipmentType == EquipmentType.Weapon) return true;
        if (item.itemType == ItemType.Consumable || item.itemType == ItemType.Equipment) return false;
        string lower = item.itemName != null ? item.itemName.ToLower() : "";
        return item.itemName == "M1911" ||
               lower.Contains("gun") ||
               lower.Contains("pistol") ||
               lower.Contains("rifle") ||
               lower.Contains("shotgun") ||
               lower.Contains("knife") ||
               lower.Contains("axe") ||
               lower == "pan" ||
               lower.Contains("hammer") ||
               lower.Contains("chainsaw");
    }

    // Nút Sử dụng / Trang bị vật phẩm
    void OnUseItemButtonClicked()
    {
        if (selectedSlotIndex < 0 || selectedSlotIndex >= slots.Count) return;
        var slot = slots[selectedSlotIndex];

        if (slot.itemData == null || slot.count <= 0) return;

        // 1. Nếu là vũ khí: Trang bị lên tay Player và chuyển khỏi túi đồ
        if (IsWeaponItem(slot.itemData))
        {
            EquipWeaponFromInventory(slot.itemData, selectedSlotIndex);
            return;
        }

        // 2. Nếu là trang bị (mũ, áo, quần, giày, phụ kiện): Trang bị vào PlayerStats và hoán đổi nếu đã mặc
        if (slot.itemData.itemType == ItemType.Equipment)
        {
            EquipEquipmentFromInventory(slot.itemData, selectedSlotIndex);
            return;
        }

        // 3. Nếu là đồ tiêu hao (thuốc, thức ăn...): áp dụng hiệu ứng và trừ số lượng
        if (!ApplyItemEffect(slot.itemData)) return;

        if (slot.itemData.itemType == ItemType.Consumable)
        {
            slot.count--;
            if (slot.count <= 0)
            {
                slot.itemData = null;
                slot.count = 0;
            }
        }

        RefreshUI();
    }

    private void EquipEquipmentFromInventory(ItemData equipmentItem, int slotIndex)
    {
        if (equipmentItem == null) return;

        PlayerLevelSystem levelSystem = PlayerLevelSystem.Instance != null
            ? PlayerLevelSystem.Instance
            : FindFirstObjectByType<PlayerLevelSystem>();
        int currentLevel = levelSystem != null ? levelSystem.CurrentLevel : 1;

        if (equipmentItem.requiredLevel > currentLevel)
        {
            Debug.LogWarning($"[Inventory] Cần Level {equipmentItem.requiredLevel} để trang bị {equipmentItem.itemName}! (Level hiện tại: {currentLevel})");
            return;
        }

        PlayerStats stats = null;
        if (playerHealth != null) stats = playerHealth.GetComponent<PlayerStats>();
        if (stats == null && playerTransform != null) stats = playerTransform.GetComponentInParent<PlayerStats>();
        if (stats == null) stats = FindFirstObjectByType<PlayerStats>();

        if (stats == null)
        {
            Debug.LogWarning("[Inventory] Không tìm thấy PlayerStats trên Player để trang bị quần áo/giáp!");
            return;
        }

        InventorySlot targetSlot = (slotIndex >= 0 && slotIndex < slots.Count) ? slots[slotIndex] : null;
        if (targetSlot == null || targetSlot.itemData != equipmentItem || targetSlot.count <= 0) return;

        // Tạm thời trừ 1 vật phẩm khỏi slot để đảm bảo luôn có chỗ trả lại trang bị cũ nếu túi đầy
        ItemData cachedItem = targetSlot.itemData;
        int cachedCount = targetSlot.count;
        targetSlot.count--;
        if (targetSlot.count <= 0)
        {
            targetSlot.itemData = null;
            targetSlot.count = 0;
        }

        if (stats.TryEquipItem(equipmentItem, out ItemData previousItem))
        {
            if (previousItem != null && !AddItem(previousItem, 1))
            {
                // Hoàn tác nếu không thể trả đồ cũ về túi
                if (previousItem != null) stats.TryEquipItem(previousItem, out _);
                else stats.UnequipSlot(equipmentItem.equipmentType);

                targetSlot.itemData = cachedItem;
                targetSlot.count = cachedCount;
                RefreshUI();
                return;
            }

            Debug.Log($"<color=green><b>[Inventory] Đã trang bị {equipmentItem.itemName} ({equipmentItem.equipmentType}). Defense: {stats.currentDefense}, Agility: {stats.currentAgility}</b></color>");

            if (UIManager.Instance != null)
            {
                List<string> statParts = new List<string>();
                int hpAdd = Mathf.RoundToInt(equipmentItem.healAmount);
                int dmgAdd = Mathf.RoundToInt(equipmentItem.damageBonus);
                int defAdd = Mathf.RoundToInt(equipmentItem.defenseBonus);
                int agiAdd = Mathf.RoundToInt(equipmentItem.agilityBonus);
                if (hpAdd > 0) statParts.Add($"+{hpAdd} HP");
                if (dmgAdd > 0) statParts.Add($"+{dmgAdd} Damage");
                if (defAdd > 0) statParts.Add($"+{defAdd} Defense");
                if (agiAdd > 0) statParts.Add($"+{agiAdd} Agility");

                string bonusText = statParts.Count > 0 ? $" ({string.Join(", ", statParts)})" : "";
                UIManager.Instance.ShowNotification(notificationPanel, $"Đã trang bị {equipmentItem.itemName}{bonusText}!", 3f);
            }
        }
        else
        {
            targetSlot.itemData = cachedItem;
            targetSlot.count = cachedCount;
        }

        RefreshUI();
    }

    private void EquipWeaponFromInventory(ItemData weaponItem, int slotIndex)
    {
        if (weaponItem == null) return;

        PlayerLevelSystem levelSystem = PlayerLevelSystem.Instance != null ? PlayerLevelSystem.Instance : FindFirstObjectByType<PlayerLevelSystem>();
        int currentLevel = levelSystem != null ? levelSystem.CurrentLevel : 1;

        if (weaponItem.requiredLevel > currentLevel)
        {
            Debug.LogWarning($"[Inventory] Cần Level {weaponItem.requiredLevel} để trang bị {weaponItem.itemName}! (Level hiện tại: {currentLevel})");
            return;
        }

        WeaponSwitcher switcher = WeaponSwitcher.Instance != null ? WeaponSwitcher.Instance : FindFirstObjectByType<WeaponSwitcher>();
        if (switcher == null)
        {
            Debug.LogWarning("[Inventory] Không tìm thấy WeaponSwitcher trên Player để trang bị vũ khí!");
            return;
        }

        // Tạm thời trừ vật phẩm khỏi ô túi đồ TRƯỚC để tạo ô trống nhận vũ khí hoán đổi nếu túi đồ đang đầy 35/35
        InventorySlot targetSlot = (slotIndex >= 0 && slotIndex < slots.Count) ? slots[slotIndex] : null;
        ItemData cachedItem = null;
        int cachedCount = 0;
        if (targetSlot != null && (targetSlot.itemData == weaponItem || (targetSlot.itemData != null && targetSlot.itemData.itemName == weaponItem.itemName)))
        {
            cachedItem = targetSlot.itemData;
            cachedCount = targetSlot.count;
            targetSlot.count--;
            if (targetSlot.count <= 0)
            {
                targetSlot.itemData = null;
                targetSlot.count = 0;
            }
        }

        bool success = switcher.EquipWeaponFromInventory(weaponItem);
        if (success)
        {
            Debug.Log($"<color=green><b>[Inventory] Đã chuyển {weaponItem.itemName} từ túi đồ lên trang bị trên tay Player!</b></color>");

            // Đóng bảng Inventory để người chơi thấy ngay súng ngoài thế giới
            if (UIManager.Instance != null)
            {
                UIManager.Instance.SetUIOpen(gameObject, false);
            }
            gameObject.SetActive(false);
        }
        else
        {
            // Nếu trang bị thất bại, hoàn tác lại ô túi đồ như cũ để không làm mất đồ của người chơi
            if (targetSlot != null && cachedItem != null)
            {
                targetSlot.itemData = cachedItem;
                targetSlot.count = cachedCount;
            }
            Debug.LogWarning($"[Inventory] Không thể kích hoạt vũ khí {weaponItem.itemName} trong WeaponHolder!");
        }

        RefreshUI();
    }

    bool ApplyItemEffect(ItemData item)
    {
        if (item == null)
        {
            Debug.LogError("Không thể sử dụng vật phẩm rỗng.", this);
            return false;
        }

        PlayerLevelSystem levelSystem = PlayerLevelSystem.Instance;
        if (levelSystem == null)
        {
            Debug.LogError("Không tìm thấy PlayerLevelSystem để kiểm tra cấp độ vật phẩm.", this);
            return false;
        }

        if (item.requiredLevel > levelSystem.CurrentLevel)
        {
            Debug.LogWarning("Level của bạn chưa đủ để sử dụng vật phẩm này!", this);
            return false;
        }

        if (item.healAmount > 0f)
        {
            if (playerHealth == null)
            {
                Debug.LogError("Không tìm thấy PlayerHealth để sử dụng vật phẩm hồi máu.", this);
                return false;
            }

            if (!playerHealth.CanHeal)
            {
                UIManager.Instance.ShowNotification(notificationPanel, "Máu của bạn đã đầy!", 3f);
                Debug.Log("Máu của Player đã đầy, không thể sử dụng vật phẩm hồi máu.");
                return false;
            }

            playerHealth.Heal(item.healAmount);
            UIManager.Instance.ShowNotification(notificationPanel, $"Đã hồi {Mathf.RoundToInt(item.healAmount)} HP (Hiện tại: {Mathf.RoundToInt(playerHealth.CurrentHealth)} HP)!", 3f);

        }

        Debug.Log($"Đã sử dụng {item.itemName}. Tác dụng: Hồi {item.healAmount} HP.");
        return true;
    }

    void ClearDetailsPanel()
    {
        if (txtItemName != null) txtItemName.text = "";
        if (txtItemUsage != null) txtItemUsage.text = "";
        if (txtCount != null) txtCount.text = "";
        if (btnUse != null) btnUse.gameObject.SetActive(false);
    }

    // --- CƠ CHẾ KÉO THẢ (DRAG & DROP) & VỨT ĐỒ RA THẾ GIỚI ---

    private int GetSlotIndexUnderMouse(Vector2 screenPosition, Camera eventCamera)
    {
        if (slotsContainer == null) return -1;

        for (int i = 0; i < slotsContainer.childCount; i++)
        {
            RectTransform slotRect = slotsContainer.GetChild(i) as RectTransform;
            if (slotRect != null && RectTransformUtility.RectangleContainsScreenPoint(slotRect, screenPosition, eventCamera))
            {
                return i;
            }
        }
        return -1;
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        draggedSlotIndex = GetSlotIndexUnderMouse(eventData.position, eventData.pressEventCamera);

        if (draggedSlotIndex >= 0 && draggedSlotIndex < slots.Count && slots[draggedSlotIndex].itemData != null && slots[draggedSlotIndex].count > 0)
        {
            if (canvasTransform != null)
            {
                draggedIconClone = new GameObject("DraggedIconClone");
                draggedIconClone.transform.SetParent(canvasTransform, false);

                Image cloneImage = draggedIconClone.AddComponent<Image>();
                cloneImage.sprite = slots[draggedSlotIndex].itemData.itemIcon;
                cloneImage.raycastTarget = false;
                cloneImage.color = new Color(1f, 1f, 1f, 0.8f);

                cloneCanvasGroup = draggedIconClone.AddComponent<CanvasGroup>();
                cloneCanvasGroup.blocksRaycasts = false;

                RectTransform cloneRect = draggedIconClone.GetComponent<RectTransform>();
                cloneRect.sizeDelta = new Vector2(60, 60);
                cloneRect.position = eventData.position;
            }
        }
        else
        {
            draggedSlotIndex = -1;
        }
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (draggedIconClone != null)
        {
            RectTransform cloneRect = draggedIconClone.GetComponent<RectTransform>();
            cloneRect.position = eventData.position;
        }
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (draggedIconClone != null)
        {
            Destroy(draggedIconClone);
        }

        if (draggedSlotIndex < 0) return;

        if (inventoryPanelRect != null && !RectTransformUtility.RectangleContainsScreenPoint(inventoryPanelRect, eventData.position, eventData.pressEventCamera))
        {
            DropItemToWorld(draggedSlotIndex);
            draggedSlotIndex = -1;
            return;
        }

        int targetSlotIndex = GetSlotIndexUnderMouse(eventData.position, eventData.pressEventCamera);
        if (targetSlotIndex >= 0 && targetSlotIndex < slots.Count)
        {
            if (targetSlotIndex != draggedSlotIndex)
            {
                InventorySlot sourceSlot = slots[draggedSlotIndex];
                InventorySlot targetSlot = slots[targetSlotIndex];

                if (targetSlot.itemData == sourceSlot.itemData && targetSlot.itemData.itemType != ItemType.Equipment)
                {
                    int totalCount = targetSlot.count + sourceSlot.count;
                    if (totalCount <= 99)
                    {
                        targetSlot.count = totalCount;
                        sourceSlot.itemData = null;
                        sourceSlot.count = 0;
                    }
                    else
                    {
                        targetSlot.count = 99;
                        sourceSlot.count = totalCount - 99;
                    }
                }
                else
                {
                    InventorySlot temp = new InventorySlot { itemData = targetSlot.itemData, count = targetSlot.count };
                    targetSlot.itemData = sourceSlot.itemData;
                    targetSlot.count = sourceSlot.count;
                    
                    sourceSlot.itemData = temp.itemData;
                    sourceSlot.count = temp.count;
                }

                RefreshUI();
            }
        }

        draggedSlotIndex = -1;
    }


    // Sinh vật phẩm ra thế giới khi kéo vứt ra ngoài khung inventory
    void DropItemToWorld(int slotIndex)
{
    var slot = slots[slotIndex];
    if (slot.itemData == null || slot.count <= 0) return;

    Debug.Log($"Đã vứt vật phẩm {slot.itemData.itemName} (Số lượng: {slot.count}) ra ngoài thế giới!");

    // Ưu tiên lấy prefab riêng của từng ItemData, nếu không có thì dùng prefab chung của InventoryManager
    GameObject prefabToSpawn = slot.itemData.worldItemPrefab != null ? slot.itemData.worldItemPrefab : worldItemPrefab;

    if (prefabToSpawn == null)
    {
        Debug.LogWarning("Chưa gán World Item Prefab (cả ở ItemData lẫn InventoryManager Inspector)!");
        return;
    }

    if (prefabToSpawn.GetComponent<WorldItem>() == null)
    {
        Debug.LogError("World Item Prefab không có component WorldItem.", prefabToSpawn);
        return;
    }

    ItemData droppedItem = slot.itemData;
    int droppedCount = slot.count;
    slot.itemData = null;
    slot.count = 0;

    // Kiểm tra xem vật phẩm có phải là Đạn hay không (dựa vào itemType hoặc tên loại)
    bool isAmmo = droppedItem.itemType == ItemType.Consumable && droppedItem.ammoType != AmmoType.None; 

    if (isAmmo)
    {
        // 1. Nếu là đạn: Chỉ tạo 1 GameObject duy nhất chứa toàn bộ số lượng đạn
        Vector3 dropPos = playerTransform != null
            ? playerTransform.position + playerTransform.forward * 2f + Vector3.up * 2.5f
            : transform.position;

        GameObject droppedObj = Instantiate(prefabToSpawn, dropPos, Quaternion.identity);
        WorldItem worldItemComp = droppedObj.GetComponent<WorldItem>();
        
        if (worldItemComp != null)
        {
            worldItemComp.Init(droppedItem, droppedCount);
        }
    }
    else
    {
        // 2. Nếu là vật phẩm khác (cam, táo...): Tạo số lượng GameObject đúng bằng droppedCount
        for (int i = 0; i < droppedCount; i++)
        {
            // Tạo độ lệch vị trí ngẫu nhiên nhỏ xung quanh phía trước player để các quả không bị đè cứng lên nhau
            Vector3 randomOffset = new Vector3(Random.Range(-0.5f, 0.5f), 0f, Random.Range(-0.5f, 0.5f));
            Vector3 dropPos = playerTransform != null
                ? playerTransform.position + playerTransform.forward * 2f + randomOffset + Vector3.up * (2.5f + (i * 0.2f))
                : transform.position + randomOffset;

            GameObject droppedObj = Instantiate(prefabToSpawn, dropPos, Quaternion.identity);
            WorldItem worldItemComp = droppedObj.GetComponent<WorldItem>();
            
            if (worldItemComp != null)
            {
                // Mỗi object rơi ra sẽ mang số lượng là 1
                worldItemComp.Init(droppedItem, 1);
            }
        }
    }
    RefreshUI();
    UpdateInventoryUI();
    ClearDetailsPanel();
    }
}