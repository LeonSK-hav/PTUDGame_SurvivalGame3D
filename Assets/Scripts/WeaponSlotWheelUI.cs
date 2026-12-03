using System;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using TMPro;

/// <summary>
/// Giao diện 4 ô vũ khí hình chữ thập (Trên: Súng 1, Phải: Súng 2, Dưới: Cận chiến, Trái: Tay không/Mở rộng).
/// - Nhấn [Q] để mở/đóng (đóng băng toàn bộ thế giới bằng Time.timeScale = 0).
/// - Cuộn chuột để di chuyển ô sáng qua 4 vị trí; đóng bảng sẽ đổi vũ khí theo ô đang sáng.
/// - Nhấn Chuột trái vào ô có vũ khí để hiện hộp thoại xác nhận Có/Không cất vũ khí về túi đồ.
/// </summary>
public class WeaponSlotWheelUI : MonoBehaviour
{
    public static WeaponSlotWheelUI Instance { get; private set; }

    [Header("Controls")]
    public Key toggleKey = Key.Q;
    public float scrollThreshold = 0.05f;

    [Header("Colors")]
    public Color normalBgColor = new Color(0.08f, 0.09f, 0.11f, 0.88f);
    public Color highlightBgColor = new Color(0.18f, 0.21f, 0.26f, 0.96f);
    public Color normalBorderColor = new Color(0.32f, 0.35f, 0.4f, 0.85f);
    public Color highlightBorderColor = new Color(1f, 0.86f, 0.35f, 1f);
    public Color normalAmmoColor = Color.white;
    public Color lowAmmoColor = new Color(1f, 0.75f, 0.15f);
    public Color noAmmoColor = new Color(1f, 0.3f, 0.3f);

    private class SlotWidgets
    {
        public RectTransform root;
        public Image background;
        public Image border;
        public Image icon;
        public TextMeshProUGUI tagText;
        public TextMeshProUGUI nameText;
        public TextMeshProUGUI ammoText;
    }

    private Canvas wheelCanvas;
    private GameObject wheelPanel;
    private readonly SlotWidgets[] slotWidgets = new SlotWidgets[WeaponSwitcher.TOTAL_SLOTS];

    private GameObject confirmPanel;
    private TextMeshProUGUI confirmMessageText;
    private TextMeshProUGUI warningText;

    private WeaponSwitcher weaponSwitcher;
    private bool isOpen;
    private bool isConfirmOpen;
    private bool suppressClickThisFrame;
    private int highlightedSlot = WeaponSwitcher.SLOT_GUN_1;
    private float previousTimeScale = 1f;

    public bool IsOpen => isOpen;

    private static readonly Vector2[] SlotPositions = new Vector2[]
    {
        new Vector2(0f, 145f),    // 0: Trên - Súng 1
        new Vector2(215f, 0f),    // 1: Phải - Súng 2
        new Vector2(0f, -145f),   // 2: Dưới - Cận chiến
        new Vector2(-215f, 0f)    // 3: Trái - Tay không / Mở rộng
    };

    private static readonly string[] SlotTags = new string[]
    {
        "1 • SÚNG CHÍNH",
        "2 • SÚNG PHỤ",
        "3 • CẬN CHIẾN",
        "4 • TAY KHÔNG"
    };

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        BuildUIIfNeeded();
        if (wheelPanel != null) wheelPanel.SetActive(false);
        if (confirmPanel != null) confirmPanel.SetActive(false);
    }

    private void OnDestroy()
    {
        if (isOpen)
        {
            Time.timeScale = previousTimeScale > 0f ? previousTimeScale : 1f;
            if (UIManager.Instance != null && wheelPanel != null)
            {
                UIManager.Instance.SetUIOpen(wheelPanel, false);
            }
        }

        if (weaponSwitcher != null)
        {
            weaponSwitcher.onSlotsUpdated -= RefreshAllSlots;
        }

        if (Instance == this)
        {
            Instance = null;
        }
    }

    private void ResolveWeaponSwitcher()
    {
        if (weaponSwitcher != null) return;

        weaponSwitcher = WeaponSwitcher.Instance != null
            ? WeaponSwitcher.Instance
            : FindFirstObjectByType<WeaponSwitcher>();

        if (weaponSwitcher != null)
        {
            weaponSwitcher.onSlotsUpdated -= RefreshAllSlots;
            weaponSwitcher.onSlotsUpdated += RefreshAllSlots;
        }
    }

    private void Update()
    {
        ResolveWeaponSwitcher();
        if (weaponSwitcher == null) return;

        Keyboard kb = Keyboard.current;
        if (kb == null) return;

        if (kb[toggleKey].wasPressedThisFrame)
        {
            if (isOpen)
            {
                CloseAndConfirmSelection();
                return;
            }
            else if (CanOpenWheel())
            {
                OpenWheel();
                return;
            }
        }

        if (!isOpen) return;

        if (kb.escapeKey.wasPressedThisFrame)
        {
            if (isConfirmOpen)
            {
                CloseConfirmDialog();
            }
            else
            {
                CloseAndConfirmSelection();
            }
            return;
        }

        if (suppressClickThisFrame)
        {
            suppressClickThisFrame = false;
            return;
        }

        if (isConfirmOpen) return;

        HandleScrollInput();
        HandleNumberKeyInput(kb);
        HandleLeftClickStore();
        RefreshAllSlots();
    }

    private bool CanOpenWheel()
    {
        if (Time.timeScale <= 0f) return false;
        if (UIManager.Instance != null && UIManager.Instance.IsUIOpen) return false;
        return true;
    }

    public void OpenWheel()
    {
        ResolveWeaponSwitcher();
        if (weaponSwitcher == null) return;

        BuildUIIfNeeded();

        previousTimeScale = Time.timeScale > 0f ? Time.timeScale : 1f;
        Time.timeScale = 0f;

        isOpen = true;
        isConfirmOpen = false;
        highlightedSlot = Mathf.Clamp(weaponSwitcher.CurrentWeaponIndex, 0, WeaponSwitcher.TOTAL_SLOTS - 1);

        if (warningText != null) warningText.gameObject.SetActive(false);
        if (confirmPanel != null) confirmPanel.SetActive(false);
        if (wheelPanel != null) wheelPanel.SetActive(true);

        if (UIManager.Instance != null && wheelPanel != null)
        {
            UIManager.Instance.SetUIOpen(wheelPanel, true);
        }

        RefreshAllSlots();
    }

    public void CloseAndConfirmSelection()
    {
        if (!isOpen) return;

        isConfirmOpen = false;
        isOpen = false;

        if (confirmPanel != null) confirmPanel.SetActive(false);
        if (wheelPanel != null) wheelPanel.SetActive(false);

        Time.timeScale = previousTimeScale > 0f ? previousTimeScale : 1f;

        if (UIManager.Instance != null && wheelPanel != null)
        {
            UIManager.Instance.SetUIOpen(wheelPanel, false);
        }

        if (weaponSwitcher != null)
        {
            weaponSwitcher.SelectSlotFromWheel(highlightedSlot);
        }
    }

    private void HandleScrollInput()
    {
        if (Mouse.current == null) return;
        float scrollY = Mouse.current.scroll.ReadValue().y;

        if (scrollY > scrollThreshold)
        {
            highlightedSlot = (highlightedSlot + WeaponSwitcher.TOTAL_SLOTS - 1) % WeaponSwitcher.TOTAL_SLOTS;
            UpdateHighlightVisuals();
        }
        else if (scrollY < -scrollThreshold)
        {
            highlightedSlot = (highlightedSlot + 1) % WeaponSwitcher.TOTAL_SLOTS;
            UpdateHighlightVisuals();
        }
    }

    private void HandleNumberKeyInput(Keyboard kb)
    {
        if (kb.digit1Key.wasPressedThisFrame || kb.numpad1Key.wasPressedThisFrame) highlightedSlot = 0;
        else if (kb.digit2Key.wasPressedThisFrame || kb.numpad2Key.wasPressedThisFrame) highlightedSlot = 1;
        else if (kb.digit3Key.wasPressedThisFrame || kb.numpad3Key.wasPressedThisFrame) highlightedSlot = 2;
        else if (kb.digit4Key.wasPressedThisFrame || kb.numpad4Key.wasPressedThisFrame) highlightedSlot = 3;
        else return;

        UpdateHighlightVisuals();
    }

    private void HandleLeftClickStore()
    {
        if (Mouse.current == null || !Mouse.current.leftButton.wasPressedThisFrame) return;

        Vector2 mousePos = Mouse.current.position.ReadValue();
        for (int i = 0; i < WeaponSwitcher.TOTAL_SLOTS; i++)
        {
            if (slotWidgets[i] != null && slotWidgets[i].root != null &&
                RectTransformUtility.RectangleContainsScreenPoint(slotWidgets[i].root, mousePos, null))
            {
                highlightedSlot = i;
                UpdateHighlightVisuals();
                break;
            }
        }

        WeaponController wc = weaponSwitcher.GetSlotWeapon(highlightedSlot);
        if (wc == null) return;

        OpenConfirmDialog(wc);
    }

    private void OpenConfirmDialog(WeaponController wc)
    {
        if (confirmPanel == null || wc == null) return;

        string wName = GetWeaponDisplayName(wc);
        if (confirmMessageText != null)
        {
            confirmMessageText.text = $"Bạn có muốn cất <b>{wName}</b> về túi đồ không?";
        }

        if (warningText != null) warningText.gameObject.SetActive(false);
        isConfirmOpen = true;
        confirmPanel.SetActive(true);
    }

    private void CloseConfirmDialog()
    {
        isConfirmOpen = false;
        suppressClickThisFrame = true;
        if (confirmPanel != null) confirmPanel.SetActive(false);
    }

    private void OnConfirmStoreYes()
    {
        if (weaponSwitcher == null)
        {
            CloseConfirmDialog();
            return;
        }

        bool stored = weaponSwitcher.UnequipWeapon(highlightedSlot);
        CloseConfirmDialog();

        if (!stored && warningText != null)
        {
            warningText.text = "Túi đồ đã đầy, không thể cất vũ khí!";
            warningText.gameObject.SetActive(true);
        }

        RefreshAllSlots();
    }

    private void RefreshAllSlots()
    {
        if (weaponSwitcher == null) return;

        for (int i = 0; i < WeaponSwitcher.TOTAL_SLOTS; i++)
        {
            SlotWidgets w = slotWidgets[i];
            if (w == null) continue;

            WeaponController wc = weaponSwitcher.GetSlotWeapon(i);
            if (wc == null)
            {
                if (w.icon != null)
                {
                    w.icon.sprite = null;
                    w.icon.enabled = false;
                }
                if (w.nameText != null)
                {
                    w.nameText.text = i == WeaponSwitcher.SLOT_UNARMED ? "TAY KHÔNG" : "TRỐNG";
                    w.nameText.color = new Color(0.7f, 0.72f, 0.76f, 0.8f);
                }
                if (w.ammoText != null)
                {
                    w.ammoText.text = i == WeaponSwitcher.SLOT_UNARMED ? "MỞ RỘNG" : "- / -";
                    w.ammoText.color = new Color(0.6f, 0.62f, 0.66f, 0.7f);
                }
            }
            else
            {
                Sprite iconSprite = GetWeaponIcon(wc);
                if (w.icon != null)
                {
                    w.icon.sprite = iconSprite;
                    w.icon.enabled = iconSprite != null;
                    w.icon.color = Color.white;
                }

                if (w.nameText != null)
                {
                    w.nameText.text = GetWeaponDisplayName(wc);
                    w.nameText.color = Color.white;
                }

                if (w.ammoText != null)
                {
                    if (wc.IsMeleeWeapon)
                    {
                        w.ammoText.text = "MELEE";
                        w.ammoText.color = normalAmmoColor;
                    }
                    else
                    {
                        int cur = wc.CurrentBullets;
                        int max = wc.MaxBulletsInMag;
                        int res = wc.GetTotalReservedAmmo();

                        w.ammoText.text = res >= 0 ? $"{cur} / {res}" : $"{cur} / \u221E";
                        if (cur <= 0) w.ammoText.color = noAmmoColor;
                        else if (max > 0 && cur <= Mathf.CeilToInt(max * 0.25f)) w.ammoText.color = lowAmmoColor;
                        else w.ammoText.color = normalAmmoColor;
                    }
                }
            }
        }

        UpdateHighlightVisuals();
    }

    private void UpdateHighlightVisuals()
    {
        for (int i = 0; i < WeaponSwitcher.TOTAL_SLOTS; i++)
        {
            SlotWidgets w = slotWidgets[i];
            if (w == null) continue;

            bool isSelected = (i == highlightedSlot);
            if (w.background != null) w.background.color = isSelected ? highlightBgColor : normalBgColor;
            if (w.border != null) w.border.color = isSelected ? highlightBorderColor : normalBorderColor;
            if (w.root != null) w.root.localScale = isSelected ? Vector3.one * 1.07f : Vector3.one;
        }
    }

    private string GetWeaponDisplayName(WeaponController weapon)
    {
        if (weapon == null) return "";
        if (weapon.weaponData != null && !string.IsNullOrEmpty(weapon.weaponData.weaponName))
            return weapon.weaponData.weaponName;
        ItemData item = weapon.GetSourceItemData();
        if (item != null && !string.IsNullOrEmpty(item.itemName))
            return item.itemName;
        return weapon.gameObject.name;
    }

    private Sprite GetWeaponIcon(WeaponController weapon)
    {
        if (weapon == null) return null;
        if (weapon.weaponData != null && weapon.weaponData.weaponIcon != null)
            return weapon.weaponData.weaponIcon;
        ItemData item = weapon.GetSourceItemData();
        return item != null ? item.itemIcon : null;
    }

    private void BuildUIIfNeeded()
    {
        if (wheelPanel != null) return;

        GameObject canvasObj = new GameObject("WeaponSlotWheelCanvas");
        canvasObj.transform.SetParent(transform, false);
        wheelCanvas = canvasObj.AddComponent<Canvas>();
        wheelCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        wheelCanvas.sortingOrder = 150;

        CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        canvasObj.AddComponent<GraphicRaycaster>();

        wheelPanel = CreateRectObject("WheelPanel", canvasObj.transform, Vector2.zero, Vector2.zero, true);
        Image dimBg = wheelPanel.AddComponent<Image>();
        dimBg.color = new Color(0f, 0f, 0f, 0.45f);

        // D-Pad '+' trung tâm giống RE
        GameObject centerCross = CreateRectObject("CenterCross", wheelPanel.transform, Vector2.zero, new Vector2(76f, 76f), false);
        Image hBar = CreateRectObject("HBar", centerCross.transform, Vector2.zero, new Vector2(54f, 12f), false).AddComponent<Image>();
        hBar.color = new Color(0.85f, 0.87f, 0.9f, 0.6f);
        Image vBar = CreateRectObject("VBar", centerCross.transform, Vector2.zero, new Vector2(12f, 54f), false).AddComponent<Image>();
        vBar.color = new Color(0.85f, 0.87f, 0.9f, 0.6f);

        for (int i = 0; i < WeaponSwitcher.TOTAL_SLOTS; i++)
        {
            slotWidgets[i] = CreateSlotCard(wheelPanel.transform, i, SlotPositions[i], SlotTags[i]);
        }

        // Hướng dẫn thao tác phía dưới
        GameObject hintObj = CreateRectObject("HintText", wheelPanel.transform, new Vector2(0f, -290f), new Vector2(900f, 44f), false);
        TextMeshProUGUI hintTmp = hintObj.AddComponent<TextMeshProUGUI>();
        hintTmp.text = "[Cuộn chuột / 1-4] Chọn ô   •   [Chuột trái] Cất về túi đồ   •   [Q] Đóng & Đổi súng";
        hintTmp.fontSize = 20f;
        hintTmp.alignment = TextAlignmentOptions.Center;
        hintTmp.color = new Color(0.92f, 0.92f, 0.92f, 0.9f);

        // Cảnh báo nếu túi đầy
        GameObject warnObj = CreateRectObject("WarningText", wheelPanel.transform, new Vector2(0f, -245f), new Vector2(700f, 36f), false);
        warningText = warnObj.AddComponent<TextMeshProUGUI>();
        warningText.fontSize = 20f;
        warningText.fontStyle = FontStyles.Bold;
        warningText.alignment = TextAlignmentOptions.Center;
        warningText.color = noAmmoColor;
        warnObj.SetActive(false);

        BuildConfirmDialog(wheelPanel.transform);
    }

    private SlotWidgets CreateSlotCard(Transform parent, int index, Vector2 anchoredPos, string tag)
    {
        GameObject cardObj = CreateRectObject($"Slot_{index}", parent, anchoredPos, new Vector2(220f, 120f), false);
        Image borderImg = cardObj.AddComponent<Image>();
        borderImg.color = normalBorderColor;

        GameObject innerObj = CreateRectObject("Inner", cardObj.transform, Vector2.zero, new Vector2(-6f, -6f), true);
        Image bgImg = innerObj.AddComponent<Image>();
        bgImg.color = normalBgColor;

        GameObject tagObj = CreateRectObject("Tag", innerObj.transform, new Vector2(0f, 40f), new Vector2(198f, 22f), false);
        TextMeshProUGUI tagTmp = tagObj.AddComponent<TextMeshProUGUI>();
        tagTmp.text = tag;
        tagTmp.fontSize = 13f;
        tagTmp.fontStyle = FontStyles.Bold;
        tagTmp.alignment = TextAlignmentOptions.Left;
        tagTmp.color = new Color(0.75f, 0.78f, 0.82f, 0.9f);

        GameObject iconObj = CreateRectObject("Icon", innerObj.transform, new Vector2(-36f, -6f), new Vector2(120f, 66f), false);
        Image iconImg = iconObj.AddComponent<Image>();
        iconImg.preserveAspect = true;
        iconImg.enabled = false;

        GameObject nameObj = CreateRectObject("Name", innerObj.transform, new Vector2(0f, -40f), new Vector2(198f, 22f), false);
        TextMeshProUGUI nameTmp = nameObj.AddComponent<TextMeshProUGUI>();
        nameTmp.fontSize = 14f;
        nameTmp.alignment = TextAlignmentOptions.Left;
        nameTmp.overflowMode = TextOverflowModes.Ellipsis;
        nameTmp.color = Color.white;

        GameObject ammoObj = CreateRectObject("Ammo", innerObj.transform, new Vector2(56f, -8f), new Vector2(92f, 36f), false);
        TextMeshProUGUI ammoTmp = ammoObj.AddComponent<TextMeshProUGUI>();
        ammoTmp.fontSize = 20f;
        ammoTmp.fontStyle = FontStyles.Bold;
        ammoTmp.alignment = TextAlignmentOptions.Right;
        ammoTmp.color = normalAmmoColor;

        return new SlotWidgets
        {
            root = cardObj.GetComponent<RectTransform>(),
            background = bgImg,
            border = borderImg,
            icon = iconImg,
            tagText = tagTmp,
            nameText = nameTmp,
            ammoText = ammoTmp
        };
    }

    private void BuildConfirmDialog(Transform parent)
    {
        confirmPanel = CreateRectObject("ConfirmStoreDialog", parent, Vector2.zero, Vector2.zero, true);
        Image overlay = confirmPanel.AddComponent<Image>();
        overlay.color = new Color(0f, 0f, 0f, 0.55f);

        GameObject box = CreateRectObject("Box", confirmPanel.transform, Vector2.zero, new Vector2(460f, 190f), false);
        Image boxBorder = box.AddComponent<Image>();
        boxBorder.color = highlightBorderColor;

        GameObject inner = CreateRectObject("Inner", box.transform, Vector2.zero, new Vector2(-6f, -6f), true);
        Image innerBg = inner.AddComponent<Image>();
        innerBg.color = new Color(0.1f, 0.11f, 0.14f, 0.98f);

        GameObject msgObj = CreateRectObject("Message", inner.transform, new Vector2(0f, 28f), new Vector2(410f, 80f), false);
        confirmMessageText = msgObj.AddComponent<TextMeshProUGUI>();
        confirmMessageText.fontSize = 21f;
        confirmMessageText.alignment = TextAlignmentOptions.Center;
        confirmMessageText.color = Color.white;

        CreateDialogButton("BtnYes", inner.transform, new Vector2(-85f, -45f), "Có", new Color(0.2f, 0.62f, 0.32f, 1f), OnConfirmStoreYes);
        CreateDialogButton("BtnNo", inner.transform, new Vector2(85f, -45f), "Không", new Color(0.65f, 0.24f, 0.24f, 1f), CloseConfirmDialog);

        confirmPanel.SetActive(false);
    }

    private void CreateDialogButton(string name, Transform parent, Vector2 pos, string label, Color bgColor, UnityEngine.Events.UnityAction onClick)
    {
        GameObject btnObj = CreateRectObject(name, parent, pos, new Vector2(130f, 42f), false);
        Image img = btnObj.AddComponent<Image>();
        img.color = bgColor;

        Button btn = btnObj.AddComponent<Button>();
        btn.targetGraphic = img;
        btn.onClick.AddListener(onClick);

        GameObject txtObj = CreateRectObject("Text", btnObj.transform, Vector2.zero, Vector2.zero, true);
        TextMeshProUGUI tmp = txtObj.AddComponent<TextMeshProUGUI>();
        tmp.text = label;
        tmp.fontSize = 20f;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = Color.white;
    }

    private GameObject CreateRectObject(string name, Transform parent, Vector2 anchoredPos, Vector2 sizeDelta, bool stretch)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform));
        obj.transform.SetParent(parent, false);
        RectTransform rt = obj.GetComponent<RectTransform>();
        if (stretch)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = sizeDelta;
        }
        else
        {
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = sizeDelta;
        }
        return obj;
    }
}
