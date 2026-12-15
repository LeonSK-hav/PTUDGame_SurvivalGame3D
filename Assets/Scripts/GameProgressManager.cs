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
    public int savedLevel = 1;
    public float savedCurrentExp = 0f;
    public float savedExpToNextLevel = 100f;
    public int savedCoins = 1000;
    public float savedBaseMaxHp = 100f;
    public float savedBaseDamage = 10f;
    public float savedBaseDefense = 5f;
    public float savedBaseAgility = 10f;
    public float savedCurrentHp = 100f;

    // Inventory, armor, weapons
    public readonly List<SavedInventorySlot> savedInventory = new List<SavedInventorySlot>();
    public readonly List<ItemData> savedEquippedArmor = new List<ItemData>();
    public readonly SavedWeaponSlot[] savedWeaponSlots = new SavedWeaponSlot[WeaponSwitcher.TOTAL_SLOTS];
    public int savedSelectedWeaponSlot = 0;

    // World Map, Keys & Quests
    public string currentMapId = "home";
    public string homeSceneName = "SampleScene";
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
        homeSceneName = SceneManager.GetActiveScene().name;
        SceneManager.sceneLoaded += HandleSceneLoaded;
        ZombieAI.OnAnyZombieDied += HandleZombieDied;
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            ZombieAI.OnAnyZombieDied -= HandleZombieDied;
            Instance = null;
        }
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
            savedCoins = stats.coins;
            savedBaseMaxHp = stats.baseMaxHp;
            savedBaseDamage = stats.baseDamage;
            savedBaseDefense = stats.baseDefense;
            savedBaseAgility = stats.baseAgility;

            savedEquippedArmor.Clear();
            savedEquippedArmor.AddRange(stats.GetAllEquippedItems());
        }

        PlayerHealth health = FindFirstObjectByType<PlayerHealth>();
        if (health != null)
        {
            savedCurrentHp = health.CurrentHealth;
        }

        InventoryManager inv = InventoryManager.Instance != null ? InventoryManager.Instance : FindFirstObjectByType<InventoryManager>();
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

        hasSavedState = true;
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

        PlayerStats stats = FindFirstObjectByType<PlayerStats>();
        if (stats != null)
        {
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

        PlayerLevelSystem lvl = PlayerLevelSystem.Instance != null ? PlayerLevelSystem.Instance : FindFirstObjectByType<PlayerLevelSystem>();
        if (lvl != null)
        {
            lvl.RestoreLevelState(savedLevel, savedCurrentExp, savedExpToNextLevel);
        }

        PlayerHealth health = FindFirstObjectByType<PlayerHealth>();
        if (health != null)
        {
            float maxHp = stats != null ? stats.currentMaxHp : health.maxHP;
            health.RestoreHealth(savedCurrentHp, maxHp);
        }

        InventoryManager inv = InventoryManager.Instance != null ? InventoryManager.Instance : FindFirstObjectByType<InventoryManager>();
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
}
