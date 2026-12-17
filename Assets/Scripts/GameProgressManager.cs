using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Lưu trữ và đồng bộ toàn bộ tiến trình của người chơi xuyên suốt các Scene (Ngôi Nhà <-> 10 Map khám phá):
/// Level/EXP, Coins, Stats, HP, Inventory, Trang bị bảo hộ, 4 Slot vũ khí, Map đã khám phá, Keys và Quest.
/// </summary>
public class GameProgressManager : MonoBehaviour
{
    public static GameProgressManager Instance { get; private set; }

    [Serializable]
    public struct SavedInventorySlot
    {
        public ItemData itemData;
        public int count;
    }

    [Serializable]
    public struct SavedWeaponSlot
    {
        public ItemData itemData;
        public int currentBullets;
        public bool hasWeapon;
    }

    public bool hasSavedState { get; private set; }

    // Player stats & level
    public string savedPlayerName = "PlayerName";
    public int savedLevel = 1;
    public float savedCurrentExp = 0f;
    public float savedExpToNextLevel = 100f;
    public int savedCoins = 200;
    public float savedBaseMaxHp = 100f;
    public float savedBaseDamage = 10f;
    public float savedBaseDefense = 5f;
    public float savedBaseAgility = 10f;
    public float savedCurrentHp = 100f;
    public int savedSurvivalDays = 1;

    // Inventory, armor, weapons
    public readonly List<SavedInventorySlot> savedInventory = new List<SavedInventorySlot>();
    public readonly List<ItemData> savedEquippedArmor = new List<ItemData>();
    public readonly SavedWeaponSlot[] savedWeaponSlots = new SavedWeaponSlot[WeaponSwitcher.TOTAL_SLOTS];
    public int savedSelectedWeaponSlot = 0;

    // World Map, Keys & Quests
    public string currentMapId = "home";
    public string homeSceneName = "Home";
    public readonly HashSet<string> visitedMapIds = new HashSet<string>();
    public readonly HashSet<string> collectedKeyIds = new HashSet<string>();
    public readonly HashSet<string> defeatedBossKeys = new HashSet<string>();
    [Serializable]
    public class SceneZombieState
    {
        public bool hasInitialized;
        public int lastSpawnedDay;
        public int aliveNormal;
        public int aliveMedium;
        public int aliveBoss;
    }

    public readonly Dictionary<string, SceneZombieState> sceneZombieStates = new Dictionary<string, SceneZombieState>();
    public int totalZombiesKilled = 0;
    public int currentEpisodeIndex = 0;
    public readonly Dictionary<string, int> questObjectiveProgress = new Dictionary<string, int>();

    public event Action<string> OnKeyCollected;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void AutoBootstrap()
    {
        SceneManager.sceneLoaded -= OnSceneLoadedBootstrap;
        SceneManager.sceneLoaded += OnSceneLoadedBootstrap;
        TrySpawnInActiveScene();
    }

    private static void OnSceneLoadedBootstrap(Scene scene, LoadSceneMode mode)
    {
        TrySpawnInActiveScene();
    }

    private static void TrySpawnInActiveScene()
    {
        if (Instance == null && FindFirstObjectByType<PlayerController>() != null)
        {
            GameObject go = new GameObject("GameProgressManager");
            go.AddComponent<GameProgressManager>();
        }
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        visitedMapIds.Add("home");
        homeSceneName = "Home";
        SceneManager.sceneLoaded += HandleSceneLoaded;
        ZombieAI.OnAnyZombieDied += HandleZombieDied;
        DayAndNightCycle.OnNewDayStarted += HandleNewDayAutoSave;
        InvokeRepeating(nameof(PeriodicAutoSave), 15f, 15f);
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            CancelInvoke(nameof(PeriodicAutoSave));
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            ZombieAI.OnAnyZombieDied -= HandleZombieDied;
            DayAndNightCycle.OnNewDayStarted -= HandleNewDayAutoSave;
            Instance = null;
        }
    }

    private void HandleNewDayAutoSave(int newDay)
    {
        savedSurvivalDays = Mathf.Max(1, newDay);
        SaveCurrentGameToLocal();
    }

    private void PeriodicAutoSave()
    {
        Scene active = SceneManager.GetActiveScene();
        if (!active.IsValid() || active.name == "StartScene") return;
        if (FindFirstObjectByType<PlayerController>() == null) return;
        SaveCurrentGameToLocal();
    }

    private void OnApplicationPause(bool pauseStatus)
    {
        if (pauseStatus)
        {
            PeriodicAutoSave();
        }
    }

    private void OnApplicationQuit()
    {
        PeriodicAutoSave();
    }

    private void HandleZombieDied(ZombieAI zombie)
    {
        totalZombiesKilled++;
    }

    public bool HasKey(string keyId)
    {
        return !string.IsNullOrEmpty(keyId) && collectedKeyIds.Contains(keyId);
    }

    public bool IsBossKeyDefeatedOrCollected(string keyId)
    {
        return !string.IsNullOrEmpty(keyId) && (collectedKeyIds.Contains(keyId) || defeatedBossKeys.Contains(keyId));
    }

    public void MarkBossDefeatedForKey(string keyId)
    {
        if (!string.IsNullOrEmpty(keyId))
        {
            defeatedBossKeys.Add(keyId);
        }
    }

    public int CollectedKeyCount => collectedKeyIds.Count;

    public bool CollectKey(string keyId)
    {
        if (string.IsNullOrEmpty(keyId)) return false;
        if (collectedKeyIds.Add(keyId))
        {
            Debug.Log($"<color=yellow><b>[GameProgress] Đã thu thập chìa khóa: {keyId} ({collectedKeyIds.Count}/5)</b></color>");
            OnKeyCollected?.Invoke(keyId);
            return true;
        }
        return false;
    }

    public bool HasVisitedMap(string mapId)
    {
        return !string.IsNullOrEmpty(mapId) && visitedMapIds.Contains(mapId);
    }

    public bool MarkMapVisited(string mapId)
    {
        if (string.IsNullOrEmpty(mapId)) return false;
        return visitedMapIds.Add(mapId);
    }

    public bool TryGetSceneZombieState(string sceneName, out SceneZombieState state)
    {
        if (string.IsNullOrEmpty(sceneName))
        {
            state = null;
            return false;
        }
        return sceneZombieStates.TryGetValue(sceneName, out state);
    }

    public void SaveSceneZombieState(string sceneName, bool initialized, int lastDay, int normal, int medium, int boss)
    {
        if (string.IsNullOrEmpty(sceneName)) return;
        sceneZombieStates[sceneName] = new SceneZombieState
        {
            hasInitialized = initialized,
            lastSpawnedDay = lastDay,
            aliveNormal = Mathf.Max(0, normal),
            aliveMedium = Mathf.Max(0, medium),
            aliveBoss = Mathf.Max(0, boss)
        };
    }

    public void ResetAllProgress()
    {
        hasSavedState = false;
        savedPlayerName = "PlayerName";
        savedLevel = 1;
        savedCurrentExp = 0f;
        savedExpToNextLevel = 100f;
        savedCoins = 200;
        savedBaseMaxHp = 100f;
        savedBaseDamage = 10f;
        savedBaseDefense = 5f;
        savedBaseAgility = 10f;
        savedCurrentHp = 100f;
        savedSurvivalDays = 1;
        PlayerPrefs.DeleteKey("SurvivalGame_PlayerName");
        savedInventory.Clear();
        savedEquippedArmor.Clear();
        Array.Clear(savedWeaponSlots, 0, savedWeaponSlots.Length);
        savedSelectedWeaponSlot = 0;
        currentMapId = "home";
        visitedMapIds.Clear();
        visitedMapIds.Add("home");
        collectedKeyIds.Clear();
        defeatedBossKeys.Clear();
        totalZombiesKilled = 0;
        sceneZombieStates.Clear();
        currentEpisodeIndex = 0;
        questObjectiveProgress.Clear();
    }

    /// <summary>
    /// Chụp lại toàn bộ trạng thái hiện tại của Player trước khi chuyển sang Scene khác
    /// </summary>
    public void CaptureCurrentState()
    {
        PlayerLevelSystem lvl = PlayerLevelSystem.Instance != null ? PlayerLevelSystem.Instance : FindFirstObjectByType<PlayerLevelSystem>();
        if (lvl != null)
        {
            savedLevel = lvl.level;
            savedCurrentExp = lvl.currentExp;
            savedExpToNextLevel = lvl.expToNextLevel;
        }

        PlayerStats stats = FindFirstObjectByType<PlayerStats>();
        if (stats != null)
        {
            savedPlayerName = stats.playerName;
            savedCoins = stats.coins;
            savedBaseMaxHp = stats.baseMaxHp;
            savedBaseDamage = stats.baseDamage;
            savedBaseDefense = stats.baseDefense;
            savedBaseAgility = stats.baseAgility;

            savedEquippedArmor.Clear();
            savedEquippedArmor.AddRange(stats.GetAllEquippedItems());
        }

        savedSurvivalDays = Mathf.Max(1, DayAndNightCycle.SharedCurrentDay);

        PlayerHealth health = FindFirstObjectByType<PlayerHealth>();
        if (health != null)
        {
            savedCurrentHp = health.CurrentHealth;
        }

        InventoryManager inv = InventoryManager.Instance != null ? InventoryManager.Instance : FindFirstObjectByType<InventoryManager>(FindObjectsInactive.Include);
        if (inv != null && inv.slots != null)
        {
            savedInventory.Clear();
            for (int i = 0; i < inv.slots.Count; i++)
            {
                var slot = inv.slots[i];
                savedInventory.Add(new SavedInventorySlot
                {
                    itemData = slot != null ? slot.itemData : null,
                    count = slot != null ? slot.count : 0
                });
            }
        }

        WeaponSwitcher switcher = WeaponSwitcher.Instance != null ? WeaponSwitcher.Instance : FindFirstObjectByType<WeaponSwitcher>();
        if (switcher != null)
        {
            savedSelectedWeaponSlot = switcher.CurrentWeaponIndex;
            for (int i = 0; i < WeaponSwitcher.TOTAL_SLOTS; i++)
            {
                WeaponController wc = switcher.GetSlotWeapon(i);
                if (wc != null)
                {
                    savedWeaponSlots[i] = new SavedWeaponSlot
                    {
                        hasWeapon = true,
                        itemData = wc.GetSourceItemData(),
                        currentBullets = wc.currentBullets
                    };
                }
                else
                {
                    savedWeaponSlots[i] = default;
                }
            }
        }

        if (ZombieWaveSpawner.Instance != null)
        {
            ZombieWaveSpawner.Instance.SaveStateToProgressManager();
        }

        if (QuestManager.Instance != null)
        {
            QuestManager.Instance.ExportToProgressManager();
        }

        hasSavedState = true;
        SaveToLocal();
    }

    public void SaveCurrentGameToLocal()
    {
        if (FindFirstObjectByType<PlayerStats>() != null)
        {
            CaptureCurrentState();
        }
        else if (hasSavedState)
        {
            SaveToLocal();
        }
    }

    private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (!hasSavedState) return;
        StartCoroutine(RestoreAfterFrame());
    }

    private IEnumerator RestoreAfterFrame()
    {
        yield return null;
        RestoreToCurrentScene();
    }

    public void RestoreToCurrentScene()
    {
        if (!hasSavedState) return;

        PlayerLevelSystem lvl = PlayerLevelSystem.Instance != null ? PlayerLevelSystem.Instance : FindFirstObjectByType<PlayerLevelSystem>();
        if (lvl != null)
        {
            lvl.RestoreLevelState(savedLevel, savedCurrentExp, savedExpToNextLevel);
        }

        PlayerStats stats = FindFirstObjectByType<PlayerStats>();
        if (stats != null)
        {
            if (!string.IsNullOrWhiteSpace(savedPlayerName) && savedPlayerName != "PlayerName")
            {
                stats.playerName = savedPlayerName;
            }
            stats.coins = savedCoins;
            stats.baseMaxHp = savedBaseMaxHp;
            stats.baseDamage = savedBaseDamage;
            stats.baseDefense = savedBaseDefense;
            stats.baseAgility = savedBaseAgility;
            stats.RecalculateStats();
            stats.UpdateUI();

            foreach (ItemData eq in savedEquippedArmor)
            {
                if (eq != null) stats.TryEquipItem(eq, out _);
            }
        }

        PlayerHealth health = FindFirstObjectByType<PlayerHealth>();
        if (health != null)
        {
            float maxHp = stats != null ? stats.currentMaxHp : health.maxHP;
            health.RestoreHealth(savedCurrentHp, maxHp);
        }

        InventoryManager inv = InventoryManager.Instance != null ? InventoryManager.Instance : FindFirstObjectByType<InventoryManager>(FindObjectsInactive.Include);
        if (inv != null && savedInventory.Count > 0)
        {
            inv.InitSlotsIfNeeded();
            for (int i = 0; i < inv.slots.Count && i < savedInventory.Count; i++)
            {
                inv.slots[i].itemData = savedInventory[i].itemData;
                inv.slots[i].count = savedInventory[i].count;
            }
            inv.RefreshUI();
        }

        WeaponSwitcher switcher = WeaponSwitcher.Instance != null ? WeaponSwitcher.Instance : FindFirstObjectByType<WeaponSwitcher>();
        if (switcher != null)
        {
            for (int i = 0; i < WeaponSwitcher.TOTAL_SLOTS; i++)
            {
                if (switcher.GetSlotWeapon(i) != null)
                {
                    // Xóa vũ khí mặc định mà không trả về Inventory
                    switcher.weapons[i].gameObject.SetActive(false);
                    if (!switcher.IsTemplate(switcher.weapons[i]))
                    {
                        Destroy(switcher.weapons[i].gameObject);
                    }
                    switcher.weapons[i] = null;
                }

                SavedWeaponSlot savedSlot = savedWeaponSlots[i];
                if (savedSlot.hasWeapon && savedSlot.itemData != null)
                {
                    if (switcher.EquipWeaponFromInventory(savedSlot.itemData))
                    {
                        WeaponController equippedWc = switcher.GetSlotWeapon(i);
                        if (equippedWc != null && !equippedWc.IsMeleeWeapon)
                        {
                            equippedWc.SetSavedBullets(savedSlot.currentBullets);
                        }
                    }
                }
            }

            switcher.SelectSlotFromWheel(savedSelectedWeaponSlot);
        }
    }

    #region Local JSON Persistence

    [Serializable]
    private class LocalSaveData
    {
        public string playerName;
        public int level;
        public float currentExp;
        public float expToNextLevel;
        public int coins;
        public float baseMaxHp;
        public float baseDamage;
        public float baseDefense;
        public float baseAgility;
        public float currentHp;
        public int survivalDays;
        public int totalZombiesKilled;
        public int currentEpisodeIndex;
        public int selectedWeaponSlot;
        public List<string> visitedMapIds = new List<string>();
        public List<string> collectedKeyIds = new List<string>();
        public List<string> defeatedBossKeys = new List<string>();
        public List<LocalSaveInventorySlot> inventory = new List<LocalSaveInventorySlot>();
        public List<string> equippedArmorNames = new List<string>();
        public List<LocalSaveWeaponSlot> weaponSlots = new List<LocalSaveWeaponSlot>();
        public List<LocalSaveQuestProgress> questProgress = new List<LocalSaveQuestProgress>();
    }

    [Serializable]
    private class LocalSaveInventorySlot
    {
        public string itemAssetName;
        public int count;
    }

    [Serializable]
    private class LocalSaveWeaponSlot
    {
        public bool hasWeapon;
        public string itemAssetName;
        public int currentBullets;
    }

    [Serializable]
    private class LocalSaveQuestProgress
    {
        public string key;
        public int value;
    }

    public static string SaveFilePath => System.IO.Path.Combine(Application.persistentDataPath, "survival_save.json");

    public static bool HasLocalSave()
    {
        return System.IO.File.Exists(SaveFilePath);
    }

    public static void DeleteLocalSave()
    {
        if (System.IO.File.Exists(SaveFilePath))
        {
            System.IO.File.Delete(SaveFilePath);
        }
    }

    public void SaveToLocal()
    {
        try
        {
            LocalSaveData data = new LocalSaveData
            {
                playerName = savedPlayerName,
                level = savedLevel,
                currentExp = savedCurrentExp,
                expToNextLevel = savedExpToNextLevel,
                coins = savedCoins,
                baseMaxHp = savedBaseMaxHp,
                baseDamage = savedBaseDamage,
                baseDefense = savedBaseDefense,
                baseAgility = savedBaseAgility,
                currentHp = savedCurrentHp,
                survivalDays = Mathf.Max(1, savedSurvivalDays),
                totalZombiesKilled = totalZombiesKilled,
                currentEpisodeIndex = currentEpisodeIndex,
                selectedWeaponSlot = savedSelectedWeaponSlot,
                visitedMapIds = new List<string>(visitedMapIds),
                collectedKeyIds = new List<string>(collectedKeyIds),
                defeatedBossKeys = new List<string>(defeatedBossKeys)
            };

            for (int i = 0; i < savedInventory.Count; i++)
            {
                var s = savedInventory[i];
                data.inventory.Add(new LocalSaveInventorySlot
                {
                    itemAssetName = s.itemData != null ? s.itemData.name : "",
                    count = s.count
                });
            }

            for (int i = 0; i < savedEquippedArmor.Count; i++)
            {
                if (savedEquippedArmor[i] != null)
                {
                    data.equippedArmorNames.Add(savedEquippedArmor[i].name);
                }
            }

            for (int i = 0; i < savedWeaponSlots.Length; i++)
            {
                var w = savedWeaponSlots[i];
                data.weaponSlots.Add(new LocalSaveWeaponSlot
                {
                    hasWeapon = w.hasWeapon,
                    itemAssetName = w.itemData != null ? w.itemData.name : "",
                    currentBullets = w.currentBullets
                });
            }

            foreach (var kvp in questObjectiveProgress)
            {
                data.questProgress.Add(new LocalSaveQuestProgress { key = kvp.Key, value = kvp.Value });
            }

            string json = JsonUtility.ToJson(data, true);
            System.IO.File.WriteAllText(SaveFilePath, json);
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"[GameProgress] Lỗi lưu file local: {ex.Message}");
        }
    }

    public bool LoadFromLocal()
    {
        if (!HasLocalSave()) return false;

        try
        {
            string json = System.IO.File.ReadAllText(SaveFilePath);
            LocalSaveData data = JsonUtility.FromJson<LocalSaveData>(json);
            if (data == null) return false;

            GameItemCatalog catalog = GameItemCatalog.Load();
            ItemData ResolveItem(string assetName)
            {
                if (string.IsNullOrEmpty(assetName)) return null;
                if (catalog != null)
                {
                    ItemData found = catalog.FindByAssetName(assetName);
                    if (found != null) return found;
                }
                return Resources.Load<ItemData>($"Items/{assetName}");
            }

            savedPlayerName = string.IsNullOrWhiteSpace(data.playerName) ? "PlayerName" : data.playerName;
            if (savedPlayerName != "PlayerName")
            {
                PlayerPrefs.SetString("SurvivalGame_PlayerName", savedPlayerName);
            }
            savedLevel = Mathf.Max(1, data.level);
            savedCurrentExp = Mathf.Max(0f, data.currentExp);
            savedExpToNextLevel = Mathf.Max(1f, data.expToNextLevel);
            savedCoins = Mathf.Max(0, data.coins);
            savedBaseMaxHp = Mathf.Max(20f, data.baseMaxHp);
            savedBaseDamage = Mathf.Max(1f, data.baseDamage);
            savedBaseDefense = Mathf.Max(0f, data.baseDefense);
            savedBaseAgility = Mathf.Max(1f, data.baseAgility);
            savedCurrentHp = Mathf.Max(1f, data.currentHp);
            savedSurvivalDays = Mathf.Max(1, data.survivalDays);
            totalZombiesKilled = Mathf.Max(0, data.totalZombiesKilled);
            currentEpisodeIndex = Mathf.Max(0, data.currentEpisodeIndex);
            savedSelectedWeaponSlot = data.selectedWeaponSlot;
            currentMapId = "home";

            visitedMapIds.Clear();
            visitedMapIds.Add("home");
            if (data.visitedMapIds != null)
            {
                for (int i = 0; i < data.visitedMapIds.Count; i++) visitedMapIds.Add(data.visitedMapIds[i]);
            }

            collectedKeyIds.Clear();
            if (data.collectedKeyIds != null)
            {
                for (int i = 0; i < data.collectedKeyIds.Count; i++) collectedKeyIds.Add(data.collectedKeyIds[i]);
            }

            defeatedBossKeys.Clear();
            if (data.defeatedBossKeys != null)
            {
                for (int i = 0; i < data.defeatedBossKeys.Count; i++) defeatedBossKeys.Add(data.defeatedBossKeys[i]);
            }

            savedInventory.Clear();
            if (data.inventory != null)
            {
                for (int i = 0; i < data.inventory.Count; i++)
                {
                    var s = data.inventory[i];
                    savedInventory.Add(new SavedInventorySlot
                    {
                        itemData = ResolveItem(s.itemAssetName),
                        count = s.count
                    });
                }
            }

            savedEquippedArmor.Clear();
            if (data.equippedArmorNames != null)
            {
                for (int i = 0; i < data.equippedArmorNames.Count; i++)
                {
                    ItemData eq = ResolveItem(data.equippedArmorNames[i]);
                    if (eq != null) savedEquippedArmor.Add(eq);
                }
            }

            Array.Clear(savedWeaponSlots, 0, savedWeaponSlots.Length);
            if (data.weaponSlots != null)
            {
                for (int i = 0; i < data.weaponSlots.Count && i < savedWeaponSlots.Length; i++)
                {
                    var w = data.weaponSlots[i];
                    savedWeaponSlots[i] = new SavedWeaponSlot
                    {
                        hasWeapon = w.hasWeapon,
                        itemData = ResolveItem(w.itemAssetName),
                        currentBullets = w.currentBullets
                    };
                }
            }

            questObjectiveProgress.Clear();
            if (data.questProgress != null)
            {
                for (int i = 0; i < data.questProgress.Count; i++)
                {
                    questObjectiveProgress[data.questProgress[i].key] = data.questProgress[i].value;
                }
            }

            DayAndNightCycle.RestoreDayCount(savedSurvivalDays);
            hasSavedState = true;
            return true;
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"[GameProgress] Lỗi đọc file local: {ex.Message}");
            return false;
        }
    }

    #endregion
}
