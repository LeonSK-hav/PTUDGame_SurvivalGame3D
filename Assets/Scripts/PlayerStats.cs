using System.Collections.Generic;
using UnityEngine;
using TMPro;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public class PlayerStats : MonoBehaviour
{
    [Header("Thông tin cơ bản")]
    public string playerName = "PlayerName"; 

    [Header("UI References")]
    public TextMeshProUGUI nameText;  
    public TextMeshProUGUI coinText;  
    public Button btnChangeName;
    public GameObject nameInputPanel;
    public TMP_InputField nameInputField;
    public GameObject notificationPanel;
    [Header("Vàng")]
    public int coins = 200;

    [Header("Thuộc tính cơ bản (Gốc)")]
    public float baseMaxHp = 100f;
    public float baseDamage = 10f;
    public float baseDefense = 5f;
    public float baseAgility = 10f;

    [Header("Thuộc tính hiện tại (Đã cộng dồn trang bị)")]
    public float currentMaxHp;
    public float currentDamage;
    public float currentDefense;
    public float currentAgility;

    [Header("Cân bằng chỉ số")]
    [Tooltip("Giảm sát thương tối đa từ Defense (0.75 = tối đa 75%)")]
    [Range(0f, 0.9f)] public float maxDamageReduction = 0.75f;
    [Tooltip("Hệ số tăng tốc độ di chuyển tối đa từ Agility (1.6 = +60%)")]
    [Min(1f)] public float maxMoveSpeedMultiplier = 1.6f;

    private readonly Dictionary<EquipmentType, ItemData> equippedItems = new Dictionary<EquipmentType, ItemData>();

    public event System.Action<ItemData> OnItemEquipped;
    private const string PlayerNamePrefsKey = "SurvivalGame_PlayerName";

    public bool setPlayerName(string newName)
    {
        if (string.IsNullOrWhiteSpace(newName))
        {
            return false;
        }

        playerName = newName.Trim();
        PlayerPrefs.SetString(PlayerNamePrefsKey, playerName);
        PlayerPrefs.Save();

        if (GameProgressManager.Instance != null)
        {
            GameProgressManager.Instance.savedPlayerName = playerName;
            GameProgressManager.Instance.SaveToLocal();
        }

        UpdateUI();
        PlayerProfileUI profileUI = FindFirstObjectByType<PlayerProfileUI>(FindObjectsInactive.Include);
        if (profileUI != null)
        {
            profileUI.UpdateProfileUI();
        }
        return true;
    }

    public void OpenNamePanel()
    {
        ResolveUIReferences();

        if (nameInputPanel == null)
        {
            Debug.LogWarning("[PlayerStats] Không tìm thấy panel nhập tên!", this);
            return;
        }

        nameInputPanel.SetActive(true);

        if (UIManager.Instance != null)
        {
            UIManager.Instance.SetUIOpen(nameInputPanel, true);
        }

        if (nameInputField == null)
        {
            Debug.LogWarning("[PlayerStats] Không tìm thấy ô nhập tên!", this);
            return;
        }

        nameInputField.text = playerName == "PlayerName" ? string.Empty : playerName;
        nameInputField.Select();
        nameInputField.ActivateInputField();

        if (EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(nameInputField.gameObject);
        }
    }

    public void CloseNamePanel()
    {
        ResolveUIReferences();

        if (nameInputField != null)
        {
            nameInputField.DeactivateInputField();
        }

        if (nameInputPanel != null)
        {
            nameInputPanel.SetActive(false);
            if (UIManager.Instance != null)
            {
                UIManager.Instance.SetUIOpen(nameInputPanel, false);
            }
        }

        if (UIManager.Instance != null)
        {
            UIManager.Instance.SetGameplayCursor();
        }
    }

    public void btnChangeNameClicked()
    {
        ResolveUIReferences();

        if (nameInputField != null)
        {
            string newName = nameInputField.text;
            if (string.IsNullOrWhiteSpace(newName) && nameInputField.textComponent != null)
            {
                newName = nameInputField.textComponent.text;
            }
            if (!string.IsNullOrEmpty(newName))
            {
                newName = newName.Replace("\u200B", "").Trim();
            }

            if (setPlayerName(newName))
            {
                CloseNamePanel();
            }
            else
            {
                if (UIManager.Instance != null)
                {
                    UIManager.Instance.ShowNotification(notificationPanel, "Tên người chơi không hợp lệ!", 3f);
                }
            }
        }
    }

    private void ResolveUIReferences()
    {
        if (nameText == null)
        {
            nameText = UIManager.FindSceneComponent<TextMeshProUGUI>(
                gameObject.scene, "Canvas", "Panel", "txtName");
        }

        if (coinText == null)
        {
            coinText = UIManager.FindSceneComponent<TextMeshProUGUI>(
                gameObject.scene, "Canvas", "Panel", "txtCoin");
        }

        if (nameInputPanel == null)
        {
            nameInputPanel = UIManager.FindSceneObjectByName(gameObject.scene, "InputName panel");
        }

        if (nameInputField == null)
        {
            nameInputField = UIManager.FindSceneComponentByName<TMP_InputField>(
                gameObject.scene, "InputName");
        }

        if (btnChangeName == null)
        {
            btnChangeName = UIManager.FindSceneComponentByName<Button>(
                gameObject.scene, "btnChangeName");
        }

        if (btnChangeName != null && btnChangeName.onClick.GetPersistentEventCount() == 0)
        {
            btnChangeName.onClick.RemoveListener(btnChangeNameClicked);
            btnChangeName.onClick.AddListener(btnChangeNameClicked);
        }

        if (nameInputField != null)
        {
            nameInputField.onSubmit.RemoveListener(OnNameInputSubmit);
            nameInputField.onSubmit.AddListener(OnNameInputSubmit);
        }
    }

    private void OnNameInputSubmit(string _)
    {
        btnChangeNameClicked();
    }

    private void Awake()
    {
        ResolveUIReferences();
    }

    private void Start()
    {
        if (GameProgressManager.Instance != null && !string.IsNullOrWhiteSpace(GameProgressManager.Instance.savedPlayerName) && GameProgressManager.Instance.savedPlayerName != "PlayerName")
        {
            playerName = GameProgressManager.Instance.savedPlayerName;
        }
        else if (PlayerPrefs.HasKey(PlayerNamePrefsKey))
        {
            string saved = PlayerPrefs.GetString(PlayerNamePrefsKey, "");
            if (!string.IsNullOrWhiteSpace(saved))
            {
                playerName = saved;
            }
        }

        RecalculateStats();
        UpdateUI();

        ResolveUIReferences();

        bool isNewPlayer = string.IsNullOrWhiteSpace(playerName) || playerName == "PlayerName";
        if (nameInputPanel != null && (nameInputPanel.activeSelf || isNewPlayer))
        {
            OpenNamePanel();
        }
    }

    public void UpdateUI()
    {
        if (nameText != null)
        {
            nameText.text = $"{playerName}";
        }
        if (coinText != null)
        {
            coinText.text = $"{coins}";
        }
    }

    // Hàm nhận yêu cầu tăng chỉ số khi PlayerLevelSystem gọi lúc lên cấp
    public void AddBaseStatsOnLevelUp(float hpInc, float dmgInc, float defInc, float agiInc)
    {
        baseMaxHp += hpInc;
        baseDamage += dmgInc;
        baseDefense += defInc;
        baseAgility += agiInc;

        RecalculateStats();
    }

    public ItemData GetEquippedItem(EquipmentType slotType)
    {
        equippedItems.TryGetValue(slotType, out ItemData item);
        return item;
    }

    public List<ItemData> GetAllEquippedItems()
    {
        return new List<ItemData>(equippedItems.Values);
    }

    public bool TryEquipItem(ItemData item, out ItemData previousItem)
    {
        previousItem = null;
        if (item == null || item.itemType != ItemType.Equipment || item.equipmentType == EquipmentType.None)
        {
            return false;
        }

        PlayerLevelSystem levelSystem = GetComponent<PlayerLevelSystem>();
        if (levelSystem == null)
        {
            levelSystem = PlayerLevelSystem.Instance;
        }

        if (levelSystem != null && item.requiredLevel > levelSystem.CurrentLevel)
        {
            Debug.LogWarning($"[PlayerStats] Cần Level {item.requiredLevel} để trang bị {item.itemName}!", this);
            return false;
        }

        equippedItems.TryGetValue(item.equipmentType, out previousItem);
        equippedItems[item.equipmentType] = item;

        RecalculateStats();
        SyncHealthIfPresent();
        OnItemEquipped?.Invoke(item);
        return true;
    }

    public ItemData UnequipSlot(EquipmentType slotType)
    {
        if (!equippedItems.TryGetValue(slotType, out ItemData removed))
        {
            return null;
        }

        equippedItems.Remove(slotType);
        RecalculateStats();
        SyncHealthIfPresent();
        return removed;
    }

    public void EquipItem(ItemData item)
    {
        TryEquipItem(item, out _);
    }

    public void UnequipItem(ItemData item)
    {
        if (item == null) return;

        if (equippedItems.TryGetValue(item.equipmentType, out ItemData current) && current == item)
        {
            UnequipSlot(item.equipmentType);
        }
    }

    public void RecalculateStats()
    {
        float bonusHp = 0f;
        float bonusDamage = 0f;
        float bonusDefense = 0f;
        float bonusAgility = 0f;

        foreach (var kvp in equippedItems)
        {
            ItemData eq = kvp.Value;
            if (eq == null) continue;

            bonusHp += eq.healAmount;
            bonusDamage += eq.damageBonus;
            bonusDefense += eq.defenseBonus;
            bonusAgility += eq.agilityBonus;
        }

        currentMaxHp = Mathf.Max(1f, baseMaxHp + bonusHp);
        currentDamage = Mathf.Max(0f, baseDamage + bonusDamage);
        currentDefense = Mathf.Max(0f, baseDefense + bonusDefense);
        currentAgility = Mathf.Max(0f, baseAgility + bonusAgility);
    }

    /// <summary>
    /// Tỉ lệ giảm sát thương nhận vào dựa trên currentDefense: def / (def + 100), giới hạn bởi maxDamageReduction.
    /// </summary>
    public float GetDamageReductionRatio()
    {
        float def = Mathf.Max(0f, currentDefense);
        return Mathf.Min(maxDamageReduction, def / (def + 100f));
    }

    /// <summary>
    /// Hệ số tốc độ di chuyển dựa trên currentAgility (mốc chuẩn 10 = 1.0x, mỗi điểm vượt thêm +1.5%).
    /// </summary>
    public float GetMoveSpeedMultiplier()
    {
        float bonusAgility = Mathf.Max(0f, currentAgility - 10f);
        return Mathf.Min(maxMoveSpeedMultiplier, 1f + bonusAgility * 0.015f);
    }

    private void SyncHealthIfPresent()
    {
        PlayerHealth health = GetComponent<PlayerHealth>();
        if (health != null)
        {
            health.SyncMaxHealth();
        }
    }
}