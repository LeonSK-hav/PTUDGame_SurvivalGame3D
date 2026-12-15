using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class PlayerLevelSystem : MonoBehaviour
{
    public static PlayerLevelSystem Instance { get; private set; }

    public event System.Action<int> OnLevelChanged;

    [Header("Level Settings")]
    public int maxLevel = 50;
    public int level = 1;
    public float currentExp = 0f;
    public float expToNextLevel = 100f;
    public int CurrentLevel => level;

    public static float GetExpRequiredForLevel(int currentLv)
    {
        int delta = Mathf.Max(0, currentLv - 1);
        return 100f + 35f * delta + 2f * delta * delta;
    }

    [Header("UI References")]
    public Slider expSlider;
    public TextMeshProUGUI expText;
    public TextMeshProUGUI levelText;

    private PlayerStats playerStats;
    private PlayerHealth playerHealth;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }

        Instance = this;
        maxLevel = Mathf.Max(1, maxLevel);
        level = Mathf.Clamp(level, 1, maxLevel);
        expToNextLevel = GetExpRequiredForLevel(level);
        currentExp = level >= maxLevel ? expToNextLevel : Mathf.Clamp(currentExp, 0f, expToNextLevel);
        playerStats = GetComponent<PlayerStats>();
        playerHealth = GetComponent<PlayerHealth>();

        if (expSlider == null)
        {
            expSlider = UIManager.FindSceneComponent<Slider>(
                gameObject.scene, "Canvas", "Panel", "Level_Bar");
        }

        if (expText == null)
        {
            expText = UIManager.FindSceneComponent<TextMeshProUGUI>(
                gameObject.scene, "Canvas", "Panel", "Level_Bar", "txtexp");
        }

        if (levelText == null)
        {
            levelText = UIManager.FindSceneComponent<TextMeshProUGUI>(
                gameObject.scene, "Canvas", "Panel", "txtLevel");
        }
    }

    private void Start()
    {
        UpdateLevelUI();
    }

    public void AddExp(float amount)
    {
        if (float.IsNaN(amount) || float.IsInfinity(amount) || amount <= 0f)
        {
            Debug.LogWarning($"EXP reward must be a positive finite value. Received: {amount}", this);
            return;
        }

        if (level >= maxLevel)
        {
            currentExp = expToNextLevel;
            UpdateLevelUI();
            return;
        }

        currentExp += amount;
        while (level < maxLevel && currentExp >= expToNextLevel)
        {
            currentExp -= expToNextLevel;
            LevelUp();
        }

        if (level >= maxLevel)
        {
            currentExp = expToNextLevel;
        }
        UpdateLevelUI();
    }

    public void AddExperience(float amount)
    {
        AddExp(amount);
    }

    private void LevelUp()
    {
        level = Mathf.Min(maxLevel, level + 1);
        expToNextLevel = GetExpRequiredForLevel(level);
        currentExp = Mathf.Round(currentExp);

        if (playerStats != null)
        {
            playerStats.AddBaseStatsOnLevelUp(20f, 5f, 2f, 2f);
        }
        else
        {
            Debug.LogError("Không tìm thấy PlayerStats để cộng chỉ số khi lên cấp.", this);
        }

        if (playerHealth != null)
        {
            playerHealth.SyncMaxHealth();
        }
        else
        {
            Debug.LogError("Không tìm thấy PlayerHealth để đồng bộ HP khi lên cấp.", this);
        }

        Debug.Log($"Chúc mừng! Bạn đã lên level {level}");
        OnLevelChanged?.Invoke(level);
    }

    public void RestoreLevelState(int savedLevel, float savedExp, float savedExpToNext)
    {
        level = Mathf.Clamp(savedLevel, 1, maxLevel);
        expToNextLevel = GetExpRequiredForLevel(level);
        currentExp = level >= maxLevel ? expToNextLevel : Mathf.Clamp(savedExp, 0f, expToNextLevel);
        UpdateLevelUI();
        OnLevelChanged?.Invoke(level);
    }

    public void UpdateLevelUI()
    {
        bool isMax = level >= maxLevel;

        if (expSlider != null)
        {
            expSlider.maxValue = Mathf.Max(1f, expToNextLevel);
            expSlider.value = isMax ? expSlider.maxValue : currentExp;
        }

        if (expText != null)
        {
            expText.text = isMax ? "MAX" : $"{Mathf.FloorToInt(currentExp)} / {Mathf.RoundToInt(expToNextLevel)}";
        }

        if (levelText != null)
        {
            levelText.text = isMax ? $"Lv.{level} (MAX)" : $"Lv.{level}";
        }
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }
}