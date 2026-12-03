using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class WeaponSwitcher : MonoBehaviour
{
    public const int SLOT_GUN_1 = 0;
    public const int SLOT_GUN_2 = 1;
    public const int SLOT_MELEE = 2;
    public const int SLOT_UNARMED = 3;
    public const int TOTAL_SLOTS = 4;

    [Header("Weapons List (4 Fixed Slots: 0=Gun1, 1=Gun2, 2=Melee, 3=Unarmed)")]
    [Tooltip("Danh sách vũ khí quản lý theo 4 slot cố định.")]
    public List<WeaponController> weapons = new List<WeaponController>(new WeaponController[TOTAL_SLOTS]);
    [Tooltip("Số lượng slot vũ khí tối đa mà Player có thể mang theo (4 slot cố định)")]
    [Range(1, 9)] public int maxWeaponSlots = TOTAL_SLOTS;

    [Header("Selection")]
    public int selectedWeapon = 0;

    [Header("Audio")]
    public AudioClip switchSound;

    [Header("Scroll Settings")]
    [Tooltip("Độ nhạy ngưỡng cuộn chuột để kích hoạt đổi vũ khí")]
    public float scrollThreshold = 0.1f;
    [Tooltip("Cho phép lăn chuột đổi súng trực tiếp ngoài gameplay (tắt để chỉ đổi khi mở bảng Slot Q)")]
    public bool allowDirectGameplaySwitch = false;

    /// <summary>
    /// Event thông báo khi đổi vũ khí, truyền vào WeaponController mới (null nếu đang tay không)
    /// </summary>
    public event Action<WeaponController> onWeaponChanged;

    /// <summary>
    /// Event thông báo khi danh sách 4 slot thay đổi (trang bị mới / tháo về túi đồ)
    /// </summary>
    public event Action onSlotsUpdated;

    public static WeaponSwitcher Instance { get; private set; }

    [Header("Templates Pool")]
    [Tooltip("Danh sách các mẫu vũ khí trong scene dùng làm khuôn nhân bản")]
    [SerializeField] private List<WeaponController> templateWeapons = new List<WeaponController>();
    private bool hasInitializedOnce = false;

    public int CurrentWeaponIndex
    {
        get { return selectedWeapon; }
    }

    public int WeaponCount
    {
        get { return weapons != null ? weapons.Count : 0; }
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            // Giữ instance đầu tiên
        }
        else
        {
            Instance = this;
        }

        InitTemplatesAndWeapons();
        EnsureSlotWheelUI();
    }

    private void EnsureSlotWheelUI()
    {
        if (FindFirstObjectByType<WeaponSlotWheelUI>(FindObjectsInactive.Include) == null)
        {
            GameObject wheelObj = new GameObject("WeaponSlotWheelUI");
            wheelObj.AddComponent<WeaponSlotWheelUI>();
        }
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    private void Start()
    {
        InitTemplatesAndWeapons();

        // Tự động kích hoạt slot hợp lệ đầu tiên và ẩn các vũ khí còn lại
        int initialIndex = SLOT_UNARMED;
        for (int i = 0; i < TOTAL_SLOTS; i++)
        {
            if (weapons[i] != null && CanUseWeapon(i))
            {
                initialIndex = i;
                break;
            }
        }

        selectedWeapon = initialIndex;
        ForceSelectWeapon(selectedWeapon);
        onSlotsUpdated?.Invoke();
    }

    /// <summary>
    /// Đồng bộ và phân loại vũ khí đang trang bị vs các khuôn mẫu (Templates)
    /// </summary>
    public void RefreshWeaponList()
    {
        InitTemplatesAndWeapons();
    }

    private void EnsureFourSlots()
    {
        maxWeaponSlots = TOTAL_SLOTS;
        if (weapons == null)
        {
            weapons = new List<WeaponController>();
        }

        while (weapons.Count < TOTAL_SLOTS)
        {
            weapons.Add(null);
        }

        if (weapons.Count > TOTAL_SLOTS)
        {
            for (int i = TOTAL_SLOTS; i < weapons.Count; i++)
            {
                WeaponController excessWc = weapons[i];
                if (excessWc != null)
                {
                    if (!templateWeapons.Contains(excessWc))
                    {
                        templateWeapons.Add(excessWc);
                    }
                    excessWc.gameObject.SetActive(false);
                }
            }
            weapons.RemoveRange(TOTAL_SLOTS, weapons.Count - TOTAL_SLOTS);
        }
    }

    private bool IsMeleeWeaponController(WeaponController wc)
    {
        if (wc == null) return false;
        if (wc is MeleeController || wc.IsMeleeWeapon) return true;
        ItemData item = wc.GetSourceItemData();
        return IsMeleeItem(item);
    }

    private bool IsMeleeItem(ItemData item)
    {
        if (item == null) return false;
        string lower = item.itemName != null ? item.itemName.ToLower() : "";
        return item.ammoType == AmmoType.None ||
               lower.Contains("knife") ||
               lower.Contains("axe") ||
               lower.Contains("hammer") ||
               lower.Contains("pan") ||
               lower.Contains("chainsaw");
    }

    private void InitTemplatesAndWeapons()
    {
        if (templateWeapons == null)
        {
            templateWeapons = new List<WeaponController>();
        }
        else
        {
            templateWeapons.RemoveAll(w => w == null);
        }

        EnsureFourSlots();

        // Chuẩn hoá vị trí các vũ khí hiện có vào đúng slot loại của nó (0/1 = Súng, 2 = Cận chiến)
        List<WeaponController> existing = new List<WeaponController>();
        for (int i = 0; i < TOTAL_SLOTS; i++)
        {
            if (weapons[i] != null)
            {
                existing.Add(weapons[i]);
                weapons[i] = null;
            }
        }

        foreach (WeaponController wc in existing)
        {
            PlaceInAppropriateSlot(wc);
        }

        // 1. Quét tất cả các con hiện có của WeaponHolder
        for (int i = 0; i < transform.childCount; i++)
        {
            Transform child = transform.GetChild(i);
            WeaponController wc = child.GetComponent<WeaponController>();
            if (wc == null) continue;

            // Nếu con này nằm trong danh sách vũ khí đang trang bị (weapons)
            if (weapons.Contains(wc))
            {
                wc.ResolveAnimator();
                continue;
            }

            // Nếu không nằm trong weapons, đây là Template dùng để nhân bản
            if (!templateWeapons.Contains(wc))
            {
                templateWeapons.Add(wc);
            }

            // Ẩn template đi để không hiển thị hay nhận input ngoài ý muốn
            child.gameObject.SetActive(false);
        }

        // 2. Chỉ tự động nạp vũ khí mặc định 1 lần duy nhất lúc khởi tạo scene nếu chưa có vũ khí nào
        if (!hasInitializedOnce)
        {
            hasInitializedOnce = true;
            bool hasAnyEquipped = weapons[SLOT_GUN_1] != null || weapons[SLOT_GUN_2] != null || weapons[SLOT_MELEE] != null;
            if (!hasAnyEquipped && templateWeapons.Count > 0)
            {
                WeaponController first = templateWeapons[0];
                templateWeapons.RemoveAt(0);
                PlaceInAppropriateSlot(first);
                first.ResolveAnimator();
            }
        }
    }

    private void PlaceInAppropriateSlot(WeaponController wc)
    {
        if (wc == null) return;

        if (IsMeleeWeaponController(wc))
        {
            if (weapons[SLOT_MELEE] == null)
            {
                weapons[SLOT_MELEE] = wc;
                return;
            }
        }
        else
        {
            if (weapons[SLOT_GUN_1] == null)
            {
                weapons[SLOT_GUN_1] = wc;
                return;
            }
            if (weapons[SLOT_GUN_2] == null)
            {
                weapons[SLOT_GUN_2] = wc;
                return;
            }
        }

        // Dư thì đưa về template và ẩn đi
        if (!templateWeapons.Contains(wc))
        {
            templateWeapons.Add(wc);
        }
        wc.gameObject.SetActive(false);
    }

    public bool IsTemplate(WeaponController wc)
    {
        if (wc == null) return false;
        if (templateWeapons.Contains(wc)) return true;
        string objName = wc.gameObject.name;
        if (!objName.Contains("(Clone)") && !System.Text.RegularExpressions.Regex.IsMatch(objName, @"_[0-9a-fA-F]{4}$"))
        {
            return true;
        }
        return false;
    }

    private void Update()
    {
        if (!allowDirectGameplaySwitch) return;
        if (weapons == null || weapons.Count == 0) return;

        // Chặn đổi vũ khí khi gameplay input bị khoá hoặc cursor tự do
        if (IsSwitchBlocked()) return;

        // 1. Kiểm tra cuộn chuột (Mouse ScrollWheel)
        if (Mouse.current != null)
        {
            float scrollY = Mouse.current.scroll.ReadValue().y;
            if (scrollY > scrollThreshold)
            {
                SelectPreviousWeapon();
            }
            else if (scrollY < -scrollThreshold)
            {
                SelectNextWeapon();
            }
        }

        // 2. Kiểm tra Input Action Previous / Next từ Input System
        if (InputManager.Instance != null && InputManager.Instance.playerInput != null)
        {
            var prevAction = InputManager.Instance.playerInput.Player.Previous;
            var nextAction = InputManager.Instance.playerInput.Player.Next;

            if (prevAction.WasPressedThisFrame())
            {
                SelectPreviousWeapon();
            }
            else if (nextAction.WasPressedThisFrame())
            {
                SelectNextWeapon();
            }
        }

        // 3. Kiểm tra phím số trực tiếp (1, 2, 3, 4)
        CheckNumberKeysInput();
    }

    private void CheckNumberKeysInput()
    {
        Keyboard kb = Keyboard.current;
        if (kb == null) return;

        Key[] digitKeys = new Key[]
        {
            Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4,
            Key.Digit5, Key.Digit6, Key.Digit7, Key.Digit8, Key.Digit9
        };

        Key[] numpadKeys = new Key[]
        {
            Key.Numpad1, Key.Numpad2, Key.Numpad3, Key.Numpad4,
            Key.Numpad5, Key.Numpad6, Key.Numpad7, Key.Numpad8, Key.Numpad9
        };

        for (int i = 0; i < weapons.Count && i < digitKeys.Length; i++)
        {
            if (kb[digitKeys[i]].wasPressedThisFrame || kb[numpadKeys[i]].wasPressedThisFrame)
            {
                SelectWeapon(i);
                break;
            }
        }
    }

    /// <summary>
    /// Kiểm tra điều kiện chặn đổi súng:
    /// - Khi UI đang mở / Cursor tự do
    /// - Khi vũ khí hiện tại đang trong trạng thái Reload
    /// </summary>
    public bool IsSwitchBlocked()
    {
        if (UIManager.Instance != null && UIManager.Instance.IsGameplayInputBlocked)
        {
            return true;
        }

        if (Cursor.visible || Cursor.lockState != CursorLockMode.Locked)
        {
            return true;
        }

        WeaponController currentWeapon = GetActiveWeapon();
        if (currentWeapon != null && currentWeapon.IsReloading)
        {
            return true;
        }

        return false;
    }

    /// <summary>
    /// Lấy level hiện tại của người chơi từ PlayerLevelSystem
    /// </summary>
    public int GetPlayerCurrentLevel()
    {
        if (PlayerLevelSystem.Instance != null)
        {
            return PlayerLevelSystem.Instance.CurrentLevel;
        }

        PlayerLevelSystem pls = FindFirstObjectByType<PlayerLevelSystem>();
        return pls != null ? pls.CurrentLevel : 1;
    }

    /// <summary>
    /// Kiểm tra người chơi có đủ cấp độ để sử dụng vũ khí ở slot index không (slot trống/tay không luôn cho phép)
    /// </summary>
    public bool CanUseWeapon(int index)
    {
        if (weapons == null || index < 0 || index >= weapons.Count) return false;
        WeaponController wc = weapons[index];
        if (wc == null) return true; // Slot trống / Tay không luôn sử dụng được
        if (wc.weaponData == null) return true; // Fallback: không có cấu hình WeaponData -> luôn cho phép

        int playerLevel = GetPlayerCurrentLevel();
        return playerLevel >= wc.weaponData.requiredLevel;
    }

    public WeaponController GetSlotWeapon(int slotIndex)
    {
        if (weapons == null || slotIndex < 0 || slotIndex >= weapons.Count) return null;
        return weapons[slotIndex];
    }

    /// <summary>
    /// Đổi vũ khí theo ô được chọn từ bảng Slot UI (cho phép chọn cả ô trống/tay không)
    /// </summary>
    public void SelectSlotFromWheel(int slotIndex)
    {
        EnsureFourSlots();
        if (slotIndex < 0 || slotIndex >= TOTAL_SLOTS) return;

        if (!CanUseWeapon(slotIndex))
        {
            WeaponController target = weapons[slotIndex];
            string wName = (target != null && target.weaponData != null) ? target.weaponData.weaponName : $"Slot {slotIndex + 1}";
            int reqLevel = (target != null && target.weaponData != null) ? target.weaponData.requiredLevel : 1;
            Debug.LogWarning($"[WeaponSwitcher] Cần Level {reqLevel} để sử dụng {wName}! (Level hiện tại: {GetPlayerCurrentLevel()})");
            return;
        }

        ForceSelectWeapon(slotIndex);
    }

    public void SelectNextWeapon()
    {
        if (weapons == null || weapons.Count <= 1) return;

        int start = selectedWeapon;
        for (int i = 1; i <= weapons.Count; i++)
        {
            int next = (start + i) % weapons.Count;
            if (CanUseWeapon(next))
            {
                SelectWeapon(next);
                return;
            }
        }

        Debug.LogWarning("[WeaponSwitcher] Không có vũ khí nào khác khả dụng hoặc đủ cấp độ để đổi!");
    }

    public void SelectPreviousWeapon()
    {
        if (weapons == null || weapons.Count <= 1) return;

        int start = selectedWeapon;
        for (int i = 1; i <= weapons.Count; i++)
        {
            int prev = (start - i) % weapons.Count;
            if (prev < 0) prev += weapons.Count;

            if (CanUseWeapon(prev))
            {
                SelectWeapon(prev);
                return;
            }
        }

        Debug.LogWarning("[WeaponSwitcher] Không có vũ khí nào khác khả dụng hoặc đủ cấp độ để đổi!");
    }

    /// <summary>
    /// Chuyển đổi sang vũ khí theo index chỉ định (có kiểm tra Level yêu cầu)
    /// </summary>
    public void SelectWeapon(int newIndex)
    {
        if (weapons == null || weapons.Count == 0) return;
        if (newIndex < 0 || newIndex >= weapons.Count) return;

        // Kiểm tra điều kiện level yêu cầu
        if (!CanUseWeapon(newIndex))
        {
            WeaponController target = weapons[newIndex];
            string wName = (target != null && target.weaponData != null) ? target.weaponData.weaponName : $"Slot {newIndex + 1}";
            int reqLevel = (target != null && target.weaponData != null) ? target.weaponData.requiredLevel : 1;
            Debug.LogWarning($"[WeaponSwitcher] Cần Level {reqLevel} để sử dụng {wName}! (Level hiện tại: {GetPlayerCurrentLevel()})");
            return;
        }

        // Nếu chọn đúng vũ khí đang cầm và nó đã active thì không cần đổi lại
        if (newIndex == selectedWeapon && weapons[newIndex] != null && weapons[newIndex].gameObject.activeSelf)
        {
            return;
        }

        if (IsSwitchBlocked()) return;

        ForceSelectWeapon(newIndex);
    }

    /// <summary>
    /// Cưỡng chế bật vũ khí tại slot newIndex và ẩn các vũ khí khác
    /// </summary>
    private void ForceSelectWeapon(int newIndex)
    {
        selectedWeapon = newIndex;

        for (int i = 0; i < weapons.Count; i++)
        {
            if (weapons[i] != null)
            {
                bool isActive = (i == selectedWeapon);
                weapons[i].gameObject.SetActive(isActive);
            }
        }

        if (AudioManager.Instance != null && switchSound != null)
        {
            AudioManager.Instance.PlayEffectSound(switchSound);
        }

        WeaponController active = GetActiveWeapon();
        if (onWeaponChanged != null)
        {
            onWeaponChanged.Invoke(active);
        }
    }

    /// <summary>
    /// Trả về WeaponController của vũ khí hiện tại đang kích hoạt
    /// </summary>
    public WeaponController GetActiveWeapon()
    {
        if (weapons == null || weapons.Count == 0) return null;
        if (selectedWeapon >= 0 && selectedWeapon < weapons.Count)
        {
            return weapons[selectedWeapon];
        }
        return null;
    }

    /// <summary>
    /// Gán hoặc thay đổi cấu hình WeaponData cho một slot vũ khí nhất định
    /// Phục vụ cho việc kết nối với Inventory và hệ thống trang bị (có kiểm tra Level)
    /// </summary>
    public bool EquipWeaponToSlot(int slotIndex, WeaponData newWeaponData)
    {
        if (weapons == null || slotIndex < 0 || slotIndex >= weapons.Count)
        {
            Debug.LogWarning($"Slot index {slotIndex} không hợp lệ trong WeaponSwitcher.", this);
            return false;
        }

        if (newWeaponData != null)
        {
            int playerLevel = GetPlayerCurrentLevel();
            if (newWeaponData.requiredLevel > playerLevel)
            {
                Debug.LogWarning($"[WeaponSwitcher] Level của bạn ({playerLevel}) chưa đủ để trang bị {newWeaponData.weaponName} (Yêu cầu Lv.{newWeaponData.requiredLevel})!");
                return false;
            }
        }

        WeaponController targetWeapon = weapons[slotIndex];
        if (targetWeapon == null)
        {
            Debug.LogWarning($"WeaponController ở slot {slotIndex} là null.", this);
            return false;
        }

        targetWeapon.SetupWeapon(newWeaponData);

        if (slotIndex == selectedWeapon && onWeaponChanged != null)
        {
            onWeaponChanged.Invoke(targetWeapon);
        }

        return true;
    }

    /// <summary>
    /// Trang bị vũ khí từ vật phẩm trong Inventory lên tay người chơi:
    /// - Nếu còn slot trống (weapons.Count < maxWeaponSlots): Tạo slot mới (Slot 2, Slot 3...) và chuyển sang vũ khí đó.
    /// - Nếu tất cả slot đã đầy: Hoán đổi với vũ khí đang cầm trên tay (vũ khí cũ cất về lại Inventory).
    /// </summary>
    public bool EquipWeaponFromInventory(ItemData weaponItem)
    {
        if (weaponItem == null) return false;

        int playerLevel = GetPlayerCurrentLevel();
        if (weaponItem.requiredLevel > playerLevel)
        {
            Debug.LogWarning($"[WeaponSwitcher] Level của bạn ({playerLevel}) chưa đủ để trang bị {weaponItem.itemName} (Yêu cầu Lv.{weaponItem.requiredLevel})!");
            return false;
        }

        RefreshWeaponList();

        // 1. Khởi tạo vũ khí mới (ưu tiên nhân bản từ mẫu trong WeaponHolder để giữ đúng vị trí, animator, muzzle flash)
        WeaponController templateWc = FindTemplateWeapon(weaponItem.itemName);
        WeaponController newWc = null;

        if (templateWc != null)
        {
            GameObject clonedObj = Instantiate(templateWc.gameObject, transform);
            clonedObj.name = $"{weaponItem.itemName}_{Guid.NewGuid().ToString().Substring(0, 4)}";
            clonedObj.transform.localPosition = templateWc.transform.localPosition;
            clonedObj.transform.localRotation = templateWc.transform.localRotation;
            clonedObj.transform.localScale = templateWc.transform.localScale;
            newWc = clonedObj.GetComponent<WeaponController>();
            if (newWc != null)
            {
                newWc.sourceItemData = weaponItem;
                newWc.ResolveAnimator();
            }
        }
        else if (weaponItem.worldItemPrefab != null)
        {
            GameObject newWeaponObj = Instantiate(weaponItem.worldItemPrefab, transform);
            newWeaponObj.name = $"{weaponItem.itemName}_{Guid.NewGuid().ToString().Substring(0, 4)}";
            // Đặt vị trí cầm tay hợp lý thay vì nằm ngay ống kính (0,0,0)
            newWeaponObj.transform.localPosition = new Vector3(0.2f, -0.2f, 0.45f);
            newWeaponObj.transform.localRotation = Quaternion.Euler(0f, -10f, 0f);
            newWeaponObj.transform.localScale = Vector3.one;

            // Xóa physics/colliders của pickup
            Rigidbody rb = newWeaponObj.GetComponent<Rigidbody>();
            if (rb != null) Destroy(rb);
            Collider col = newWeaponObj.GetComponent<Collider>();
            if (col != null) Destroy(col);

            newWc = newWeaponObj.GetComponent<WeaponController>();
            if (newWc == null)
            {
                // Nếu là vũ khí cận chiến (không dùng đạn), thêm Animator và MeleeController
                if (weaponItem.ammoType == AmmoType.None)
                {
                    Animator anim = newWeaponObj.GetComponent<Animator>();
                    if (anim == null)
                    {
                        anim = newWeaponObj.AddComponent<Animator>();
                    }
                    if (anim.runtimeAnimatorController == null)
                    {
                        string cleanName = weaponItem.itemName.Replace("SM_Camping_", "").Replace("SM_", "");
#if UNITY_EDITOR
                        RuntimeAnimatorController ctrl = UnityEditor.AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(
                            $"Assets/Animations/Weapons/{cleanName}/{cleanName}.controller");
                        if (ctrl != null)
                        {
                            anim.runtimeAnimatorController = ctrl;
                        }
#endif
                    }

                    newWc = newWeaponObj.AddComponent<MeleeController>();
                }
                else
                {
                    newWc = newWeaponObj.AddComponent<WeaponController>();
                }
            }

            if (newWc != null)
            {
                newWc.sourceItemData = weaponItem;
                newWc.ResolveAnimator();
            }
        }

        if (newWc == null)
        {
            Debug.LogWarning($"[WeaponSwitcher] Không thể khởi tạo vũ khí cho {weaponItem.itemName}!");
            return false;
        }

        WeaponData wData = FindWeaponDataForItem(weaponItem);
        newWc.SetupWeapon(wData, weaponItem);

        int targetSlotIndex = -1;
        bool isMelee = IsMeleeItem(weaponItem) || (wData != null && wData.isMelee);

        if (isMelee)
        {
            // Slot 2 cố định cho vũ khí cận chiến
            targetSlotIndex = SLOT_MELEE;
        }
        else
        {
            // Slot 0 & 1 cố định cho 2 khẩu súng
            if (weapons[SLOT_GUN_1] == null)
            {
                targetSlotIndex = SLOT_GUN_1;
            }
            else if (weapons[SLOT_GUN_2] == null)
            {
                targetSlotIndex = SLOT_GUN_2;
            }
            else
            {
                // Cả 2 slot súng đã đầy: hoán đổi với súng đang cầm (nếu đang cầm súng) hoặc mặc định Slot 0
                targetSlotIndex = (selectedWeapon == SLOT_GUN_1 || selectedWeapon == SLOT_GUN_2)
                    ? selectedWeapon
                    : SLOT_GUN_1;
            }
        }

        WeaponController oldWc = weapons[targetSlotIndex];
        if (oldWc != null)
        {
            ItemData oldItemData = oldWc.GetSourceItemData();
            if (oldItemData != null && InventoryManager.Instance != null)
            {
                InventoryManager.Instance.AddItem(oldItemData, 1);
                Debug.Log($"<color=yellow>[WeaponSwitcher] Đã cất vũ khí cũ ở Slot {targetSlotIndex + 1} ({oldItemData.itemName}) về lại túi đồ!</color>");
            }

            if (IsTemplate(oldWc))
            {
                oldWc.gameObject.SetActive(false);
            }
            else
            {
                Destroy(oldWc.gameObject);
            }
        }

        weapons[targetSlotIndex] = newWc;
        Debug.Log($"<color=cyan><b>[WeaponSwitcher] Đã trang bị {weaponItem.itemName} vào Slot {targetSlotIndex + 1}!</b></color>");

        // 4. Kích hoạt vũ khí vừa trang bị và báo cập nhật UI 4 slot
        ForceSelectWeapon(targetSlotIndex);
        onSlotsUpdated?.Invoke();
        return true;
    }

    /// <summary>
    /// Tháo vũ khí tại slotIndex về lại túi đồ Inventory (giữ nguyên vị trí 4 slot cố định)
    /// </summary>
    public bool UnequipWeapon(int slotIndex)
    {
        EnsureFourSlots();
        if (slotIndex < 0 || slotIndex >= TOTAL_SLOTS) return false;

        WeaponController wc = weapons[slotIndex];
        if (wc == null) return false;

        ItemData itemData = wc.GetSourceItemData();
        if (itemData != null && InventoryManager.Instance != null)
        {
            if (!InventoryManager.Instance.AddItem(itemData, 1))
            {
                Debug.LogWarning("[WeaponSwitcher] Túi đồ đã đầy, không thể cất vũ khí về túi!");
                return false;
            }
        }

        weapons[slotIndex] = null;

        if (IsTemplate(wc))
        {
            wc.gameObject.SetActive(false);
        }
        else
        {
            Destroy(wc.gameObject);
        }

        if (selectedWeapon == slotIndex)
        {
            // Đang cầm chính món vừa cất -> chuyển về trạng thái tay không ở slot đó (hoặc Slot 3)
            ForceSelectWeapon(SLOT_UNARMED);
        }
        else
        {
            ForceSelectWeapon(selectedWeapon);
        }

        onSlotsUpdated?.Invoke();
        Debug.Log($"<color=yellow>[WeaponSwitcher] Đã tháo vũ khí ở Slot {slotIndex + 1} về túi đồ.</color>");
        return true;
    }

    private WeaponController FindTemplateWeapon(string itemName)
    {
        if (string.IsNullOrEmpty(itemName)) return null;
        string cleanInput = CleanWeaponName(itemName);

        // 1. Tìm trong templateWeapons trước
        for (int i = 0; i < templateWeapons.Count; i++)
        {
            WeaponController wc = templateWeapons[i];
            if (wc == null) continue;

            string templateName = wc.weaponData != null ? wc.weaponData.weaponName : wc.gameObject.name;
            string cleanTemplate = CleanWeaponName(templateName);

            if (cleanTemplate.Equals(cleanInput, StringComparison.OrdinalIgnoreCase) ||
                cleanTemplate.Contains(cleanInput, StringComparison.OrdinalIgnoreCase) ||
                cleanInput.Contains(cleanTemplate, StringComparison.OrdinalIgnoreCase))
            {
                return wc;
            }
        }

        // 2. Tìm trong tất cả children của transform
        for (int i = 0; i < transform.childCount; i++)
        {
            Transform child = transform.GetChild(i);
            WeaponController wc = child.GetComponent<WeaponController>();
            if (wc != null)
            {
                string childName = wc.weaponData != null ? wc.weaponData.weaponName : child.name;
                string cleanChild = CleanWeaponName(childName);

                if (cleanChild.Equals(cleanInput, StringComparison.OrdinalIgnoreCase) ||
                    cleanChild.Contains(cleanInput, StringComparison.OrdinalIgnoreCase) ||
                    cleanInput.Contains(cleanChild, StringComparison.OrdinalIgnoreCase))
                {
                    return wc;
                }
            }
        }

        return null;
    }

    private string CleanWeaponName(string name)
    {
        if (string.IsNullOrEmpty(name)) return "";
        string clean = name;
        if (clean.Contains("(Clone)")) clean = clean.Replace("(Clone)", "");
        clean = System.Text.RegularExpressions.Regex.Replace(clean, @"_[0-9a-fA-F]{4}$", "");
        clean = clean.Replace("SM_Camping_", "").Replace("SM_", "").Replace("SSG_", "").Replace("WeaponData_", "").Trim().ToLower();
        return clean;
    }

    private WeaponData FindWeaponDataForItem(ItemData item)
    {
        if (item == null) return null;
        string itemName = item.itemName;
        WeaponData wData = Resources.Load<WeaponData>($"Weapons/WeaponData_{itemName}");
#if UNITY_EDITOR
        if (wData == null)
        {
            wData = UnityEditor.AssetDatabase.LoadAssetAtPath<WeaponData>($"Assets/Resources/Weapons/WeaponData_{itemName}.asset");
        }
        if (wData == null)
        {
            wData = UnityEditor.AssetDatabase.LoadAssetAtPath<WeaponData>($"Assets/Items/WeaponData_{itemName}.asset");
        }
        if (wData == null)
        {
            string clean = CleanWeaponName(itemName);
            string[] guids = UnityEditor.AssetDatabase.FindAssets("t:WeaponData", new[] { "Assets/Resources/Weapons" });
            foreach (string guid in guids)
            {
                string path = UnityEditor.AssetDatabase.GUIDToAssetPath(guid);
                WeaponData data = UnityEditor.AssetDatabase.LoadAssetAtPath<WeaponData>(path);
                if (data != null)
                {
                    string cleanData = CleanWeaponName(data.weaponName);
                    if (cleanData.Equals(clean, StringComparison.OrdinalIgnoreCase) ||
                        cleanData.Contains(clean, StringComparison.OrdinalIgnoreCase) ||
                        clean.Contains(cleanData, StringComparison.OrdinalIgnoreCase))
                    {
                        wData = data;
                        break;
                    }
                }
            }
        }
#endif
        return wData;
    }

    /// <summary>
    /// Tìm và trang bị vũ khí theo tên từ Inventory
    /// </summary>
    public bool EquipWeaponByName(string weaponName)
    {
        if (string.IsNullOrEmpty(weaponName)) return false;
        ItemData dummy = ScriptableObject.CreateInstance<ItemData>();
        dummy.itemName = weaponName;
        return EquipWeaponFromInventory(dummy);
    }
}
