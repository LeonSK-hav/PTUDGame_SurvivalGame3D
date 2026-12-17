using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

/// <summary>
/// Quản lý 4 điểm sinh Zombie tại 4 góc tường của mỗi Map, đa dạng hóa skin theo từng Map,
/// sinh đợt Zombie theo Level (1 -> 50, Map có chìa khóa 3/5/7/9/10 khó hơn) và sinh thêm mỗi ngày mới.
/// </summary>
public class ZombieWaveSpawner : MonoBehaviour
{
    public static ZombieWaveSpawner Instance { get; private set; }

    [Header("Spawn Settings")]
    public bool spawnInitialWaveOnStart = true;
    public float cornerInsetFromWall = 8f;
    public float minSpawnDistanceFromPlayer = 18f;
    public int maxAliveZombies = 50;
    public int maxAliveZombiesKeyMap = 85;

    [Header("4 Corner Spawn Points (Tự động tìm hoặc tạo ở 4 góc tường)")]
    public Transform[] cornerSpawnPoints = new Transform[4];

    public struct MapDistributionProfile
    {
        public string mapLabel;
        public int milestoneLevel;
        public bool isKeyMap;
        public float normalChance;
        public float mediumChance;
        public float bossChance;
        public int minCornerWave;
        public int maxCornerWave;
        public int initialRoamCount;
        public int maxAliveCap;
        public int maxRandomBossPerMap;
        public float hpMultiplier;
        public float damageMultiplier;
        public float expMultiplier;
        public bool hasNamedBoss;
        public string bossTitle;
        public int bossMaxHp;
        public int bossDamage;
        public float bossScale;
        public int bossExp;
        public float bossHordeRadius;
        public float bossRunSpeed;
    }

    private int lastSpawnedDay = -1;
    private bool hasInitializedMap = false;
    private GameObject cachedHealthUIPrefab;
    private GameObject cachedWorldItemPrefab;
    private ItemData[] cachedDropPool;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        Instance = null;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void RegisterSceneHook()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        AutoBootstrapSpawnerForScene(SceneManager.GetActiveScene());
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        AutoBootstrapSpawnerForScene(scene);
    }

    private static void AutoBootstrapSpawnerForScene(Scene active)
    {
        if (!active.IsValid() || !active.isLoaded || active.name == "StartScene")
            return;

        if (FindFirstObjectByType<PlayerController>() == null)
            return;

        if (FindFirstObjectByType<ZombieWaveSpawner>() == null)
        {
            GameObject go = new GameObject("ZombieWaveSpawner");
            go.AddComponent<ZombieWaveSpawner>();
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
    }

    private void OnEnable()
    {
        DayAndNightCycle.OnNewDayStarted += HandleNewDayStarted;
    }

    private void OnDisable()
    {
        DayAndNightCycle.OnNewDayStarted -= HandleNewDayStarted;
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
        StartCoroutine(InitializeSpawnerRoutine());
    }

    private IEnumerator InitializeSpawnerRoutine()
    {
        // Chờ 1 frame để EnvironmentCollisionSetup và DayAndNightCycle hoàn tất khởi tạo scene
        yield return null;

        if (hasInitializedMap)
            yield break;
        hasInitializedMap = true;

        CacheSharedReferencesFromSceneOrDb();
        EnsureFourCornerSpawnPoints();

        string sceneName = SceneManager.GetActiveScene().name;
        int currentDay = DayAndNightCycle.Instance != null ? DayAndNightCycle.Instance.CurrentDay : 1;

        if (GameProgressManager.Instance != null &&
            GameProgressManager.Instance.TryGetSceneZombieState(sceneName, out var savedState) &&
            savedState != null &&
            savedState.hasInitialized)
        {
            DiversifyExistingSceneZombies(clearRegularSceneZombies: true);
            RestoreSavedZombies(savedState, currentDay);
            lastSpawnedDay = savedState.lastSpawnedDay;

            if (currentDay > lastSpawnedDay)
            {
                lastSpawnedDay = currentDay;
                SpawnWaveAtCorners(currentDay, isInitialWave: false);
            }

            SpawnZombieAnimalsAcrossMap(currentDay, isInitialWave: true);
            SaveStateToProgressManager();
            yield break;
        }

        DiversifyExistingSceneZombies(clearRegularSceneZombies: false);

        lastSpawnedDay = currentDay;

        if (spawnInitialWaveOnStart)
        {
            // Ở đầu ngày đầu tiên vào Map, sinh thêm một đợt từ 4 góc tường theo Level & loại Map
            SpawnWaveAtCorners(currentDay, isInitialWave: true);
        }

        // Sinh thêm các Zombie Động Vật rải khắp map để cung cấp nguồn thịt (Meat) cho người chơi
        SpawnZombieAnimalsAcrossMap(currentDay, isInitialWave: true);
        SaveStateToProgressManager();
    }

    public void SaveStateToProgressManager()
    {
        if (GameProgressManager.Instance == null || !hasInitializedMap)
            return;

        string sceneName = SceneManager.GetActiveScene().name;
        int normal = 0, medium = 0, boss = 0;
        ZombieAI[] all = FindObjectsByType<ZombieAI>(FindObjectsSortMode.None);
        for (int i = 0; i < all.Length; i++)
        {
            ZombieAI z = all[i];
            if (z == null || z.isZombieAnimal || z.currentHealth <= 0) continue;
            if (z.guaranteedBossDropItem != null) continue; // Named Key Boss được quản lý riêng qua defeatedBossKeys

            switch (z.zombieType)
            {
                case ZombieType.Boss: boss++; break;
                case ZombieType.Medium: medium++; break;
                default: normal++; break;
            }
        }

        GameProgressManager.Instance.SaveSceneZombieState(sceneName, true, lastSpawnedDay, normal, medium, boss);
    }

    private void RestoreSavedZombies(GameProgressManager.SceneZombieState savedState, int currentDay)
    {
        if (savedState == null) return;

        string sceneName = SceneManager.GetActiveScene().name;
        int playerLevel = PlayerLevelSystem.Instance != null
            ? Mathf.Clamp(PlayerLevelSystem.Instance.CurrentLevel, 1, 50)
            : 1;
        MapDistributionProfile profile = GetDistributionProfileForScene(sceneName, playerLevel);

        ZombieSkinDatabase db = ZombieSkinDatabase.Load();
        Transform playerTransform = FindPlayerTransform();
        PlayerHealth playerHealth = playerTransform != null ? playerTransform.GetComponentInParent<PlayerHealth>() : FindFirstObjectByType<PlayerHealth>();

        int totalToRestore = savedState.aliveNormal + savedState.aliveMedium + savedState.aliveBoss;
        if (totalToRestore <= 0) return;

        List<ZombieSkinEntry> balancedPool = db != null
            ? db.BuildBalancedSkinSequence(sceneName, ZombieType.Normal, totalToRestore + 8)
            : null;
        int skinCursor = 0;

        int cap = Mathf.Max(1, profile.maxAliveCap);
        int aliveNow = CountAliveZombies();
        int slotsLeft = Mathf.Max(0, cap - aliveNow);

        void SpawnTierBatch(ZombieType tier, int count)
        {
            for (int i = 0; i < count && slotsLeft > 0; i++)
            {
                if (!TryFindRandomMapWideSpawnPos(playerTransform, out Vector3 pos))
                {
                    Transform corner = PickValidCornerSpawnPoint(playerTransform);
                    if (corner == null) continue;
                    pos = SnapPointToWalkableMap(corner.position + new Vector3(Random.Range(-8f, 8f), 0f, Random.Range(-8f, 8f)));
                }

                ZombieSkinEntry skin = PickBalancedOrTierSkin(db, sceneName, tier, balancedPool, ref skinCursor);
                if (CreateSpawnedZombie(pos, tier, profile, skin, playerTransform, playerHealth, currentDay, i + 1) != null)
                {
                    slotsLeft--;
                }
            }
        }

        SpawnTierBatch(ZombieType.Boss, Mathf.Min(savedState.aliveBoss, Mathf.Max(0, profile.maxRandomBossPerMap)));
        SpawnTierBatch(ZombieType.Medium, savedState.aliveMedium);
        SpawnTierBatch(ZombieType.Normal, savedState.aliveNormal);

        Debug.Log($"<color=cyan>[ZombieWaveSpawner] Khôi phục {totalToRestore} zombie còn sót lại tại {profile.mapLabel} (Ngày {savedState.lastSpawnedDay}).</color>");
    }

    private void HandleNewDayStarted(int newDay)
    {
        if (!hasInitializedMap)
            return;

        if (newDay <= lastSpawnedDay)
            return;

        lastSpawnedDay = newDay;
        SpawnWaveAtCorners(newDay, isInitialWave: false);
        SpawnZombieAnimalsAcrossMap(newDay, isInitialWave: false);
        SaveStateToProgressManager();
    }

    private void CacheSharedReferencesFromSceneOrDb()
    {
        ZombieSkinDatabase db = ZombieSkinDatabase.Load();
        if (db != null)
        {
            if (cachedHealthUIPrefab == null) cachedHealthUIPrefab = db.healthUIPrefab;
            if (cachedWorldItemPrefab == null) cachedWorldItemPrefab = db.worldItemPrefab;
        }

        ZombieAI[] existing = FindObjectsByType<ZombieAI>(FindObjectsSortMode.None);
        for (int i = 0; i < existing.Length; i++)
        {
            if (existing[i] == null) continue;
            if (cachedHealthUIPrefab == null && existing[i].healthUIPrefab != null)
                cachedHealthUIPrefab = existing[i].healthUIPrefab;
            if (cachedWorldItemPrefab == null && existing[i].defaultWorldItemPrefab != null)
                cachedWorldItemPrefab = existing[i].defaultWorldItemPrefab;
            if ((cachedDropPool == null || cachedDropPool.Length == 0) && existing[i].availableDropPool != null && existing[i].availableDropPool.Length > 0)
                cachedDropPool = existing[i].availableDropPool;
        }
    }

    /// <summary>
    /// Tạo hoặc cập nhật 4 điểm sinh Zombie nằm tại 4 góc tường bao quanh bản đồ.
    /// </summary>
    public void EnsureFourCornerSpawnPoints()
    {
        if (!ZombieAI.TryGetPlayableMapBounds(out float minX, out float maxX, out float minZ, out float maxZ, margin: cornerInsetFromWall))
        {
            return;
        }

        Transform holder = transform.Find("ZombieSpawnPoints");
        if (holder == null)
        {
            GameObject existingHolder = GameObject.Find("ZombieSpawnPoints");
            if (existingHolder != null)
            {
                holder = existingHolder.transform;
            }
            else
            {
                GameObject holderObj = new GameObject("ZombieSpawnPoints");
                holderObj.transform.SetParent(transform, false);
                holder = holderObj.transform;
            }
        }

        string[] cornerNames = { "Corner_NW", "Corner_NE", "Corner_SW", "Corner_SE" };
        Vector3[] rawCorners =
        {
            new Vector3(minX, 0f, maxZ),
            new Vector3(maxX, 0f, maxZ),
            new Vector3(minX, 0f, minZ),
            new Vector3(maxX, 0f, minZ)
        };

        if (cornerSpawnPoints == null || cornerSpawnPoints.Length != 4)
        {
            cornerSpawnPoints = new Transform[4];
        }

        for (int i = 0; i < 4; i++)
        {
            Transform corner = cornerSpawnPoints[i];
            if (corner == null)
            {
                corner = holder.Find(cornerNames[i]);
                if (corner == null)
                {
                    GameObject cObj = new GameObject(cornerNames[i]);
                    cObj.transform.SetParent(holder, true);
                    corner = cObj.transform;
                }
                cornerSpawnPoints[i] = corner;
            }

            Vector3 rawCenter = new Vector3((minX + maxX) * 0.5f, 0f, (minZ + maxZ) * 0.5f);
            Vector3 placedPos = SnapPointToWalkableMap(rawCorners[i]);
            // Đẩy điểm spawn vào phía trong đấu trường ~8m để không bị dính sát 2 bức tường đối diện
            Vector3 inwardTarget = Vector3.MoveTowards(placedPos, new Vector3(rawCenter.x, placedPos.y, rawCenter.z), 8f);
            if (NavMesh.SamplePosition(inwardTarget, out NavMeshHit inwardHit, 8f, NavMesh.AllAreas) &&
                !EnvironmentCollisionSetup.IsPointInsideAnyHouse(inwardHit.position, 1.2f))
            {
                placedPos = inwardHit.position;
            }
            corner.position = placedPos;
        }
    }

    /// <summary>
    /// Vô từng Map đồng bộ lại cấp độ/tên Boss theo bảng phân bổ Map & thay skin đa dạng (giữ nguyên Chìa khóa).
    /// </summary>
    private void DiversifyExistingSceneZombies(bool clearRegularSceneZombies = false)
    {
        ZombieSkinDatabase db = ZombieSkinDatabase.Load();
        string sceneName = SceneManager.GetActiveScene().name;
        int playerLevel = PlayerLevelSystem.Instance != null
            ? Mathf.Clamp(PlayerLevelSystem.Instance.CurrentLevel, 1, 50)
            : 1;

        MapDistributionProfile profile = GetDistributionProfileForScene(sceneName, playerLevel);
        ZombieAI[] zombies = FindObjectsByType<ZombieAI>(FindObjectsSortMode.None);
        List<ZombieSkinEntry> balancedSkins = db != null
            ? db.BuildBalancedSkinSequence(sceneName, ZombieType.Normal, Mathf.Max(zombies.Length, db.skins.Count))
            : null;
        int skinCursor = 0;
        bool configuredSignatureBoss = false;

        string keyAssetName = GetKeyItemAssetNameForScene(sceneName);
        ItemData expectedKeyItem = LoadKeyOrCardItem(keyAssetName);
        bool bossKeyAlreadyClaimed = expectedKeyItem != null &&
                                     !string.IsNullOrEmpty(expectedKeyItem.keyId) &&
                                     GameProgressManager.Instance != null &&
                                     GameProgressManager.Instance.IsBossKeyDefeatedOrCollected(expectedKeyItem.keyId);

        for (int i = 0; i < zombies.Length; i++)
        {
            ZombieAI z = zombies[i];
            if (z == null || z.GetComponent<ZombieWaveTag>() != null)
                continue;

            bool isKeyHolder = z.guaranteedBossDropItem != null;
            if ((z.zombieType == ZombieType.Boss || isKeyHolder) && profile.hasNamedBoss && !configuredSignatureBoss)
            {
                if (bossKeyAlreadyClaimed)
                {
                    Destroy(z.gameObject);
                    configuredSignatureBoss = true;
                    continue;
                }

                if (z.guaranteedBossDropItem == null && expectedKeyItem != null)
                {
                    z.guaranteedBossDropItem = expectedKeyItem;
                }
                if (sceneName.ToLowerInvariant().Contains("map09") || sceneName.ToLowerInvariant().Contains("border"))
                {
                    if (z.secondaryBossDropItem == null)
                    {
                        z.secondaryBossDropItem = LoadKeyOrCardItem("Card_Security");
                    }
                }

                z.ConfigureNamedMapBoss(
                    profile.bossTitle,
                    profile.bossMaxHp,
                    profile.bossDamage,
                    profile.bossScale,
                    profile.bossExp,
                    profile.bossHordeRadius,
                    profile.bossRunSpeed);

                // Nếu Boss Key đặt sẵn nằm trong/dưới sàn tòa nhà, đẩy ra ngoài sân để không bị kẹt hoặc rơi Key xuống dưới đất
                if (IsPointUnderBuildingOrRoof(z.transform.position))
                {
                    Transform pTr = FindPlayerTransform();
                    if (TryFindRandomMapWideSpawnPos(pTr, out Vector3 outdoorPos) ||
                        (cornerSpawnPoints != null && cornerSpawnPoints.Length > 0 && cornerSpawnPoints[0] != null && (outdoorPos = cornerSpawnPoints[0].position) != Vector3.zero))
                    {
                        z.transform.position = outdoorPos;
                        NavMeshAgent bAgent = z.GetComponent<NavMeshAgent>();
                        if (bAgent != null && bAgent.enabled)
                        {
                            bAgent.Warp(outdoorPos);
                        }
                    }
                }
                configuredSignatureBoss = true;
            }
            else
            {
                if (clearRegularSceneZombies && !z.isZombieAnimal)
                {
                    Destroy(z.gameObject);
                    continue;
                }

                // Ép đúng phân bổ loại Zombie cho các map đặc trưng (ví dụ Map 1 chỉ có Normal; Map 2/4/8 không có Boss)
                ZombieType targetTier = z.zombieType;
                if (profile.bossChance <= 0f && targetTier == ZombieType.Boss)
                    targetTier = profile.mediumChance > 0f ? ZombieType.Medium : ZombieType.Normal;
                if (profile.mediumChance <= 0f && targetTier == ZombieType.Medium)
                    targetTier = ZombieType.Normal;

                if (z.autoApplyTierStats || targetTier != z.zombieType)
                {
                    z.ApplyTierPreset(targetTier);
                }

                ApplyProfileStatMultipliers(z, profile);
            }

            if (db != null)
            {
                if (z.zombieType == ZombieType.Boss)
                {
                    ZombieSkinEntry bossSkin = db.PickSkinForMap(sceneName, ZombieType.Boss);
                    if (bossSkin != null) ZombieSkinDatabase.ApplySkinToZombie(z, bossSkin);
                }
                else if (balancedSkins != null && balancedSkins.Count > 0)
                {
                    ZombieSkinDatabase.ApplySkinToZombie(z, balancedSkins[skinCursor % balancedSkins.Count]);
                    skinCursor++;
                }
            }

            z.roamEntireMap = true;
            z.wanderRadius = Mathf.Max(z.wanderRadius, 60f);
            z.gameObject.AddComponent<ZombieWaveTag>();
        }

        // Đảm bảo các Map Chìa Khóa (3, 5, 7, 9, 10) luôn có Boss đại diện nếu trên scene chưa có (chỉ sinh 1 lần nếu chưa lấy Key)
        if (profile.hasNamedBoss && !configuredSignatureBoss && !bossKeyAlreadyClaimed)
        {
            Transform playerTransform = FindPlayerTransform();
            PlayerHealth playerHealth = playerTransform != null ? playerTransform.GetComponentInParent<PlayerHealth>() : FindFirstObjectByType<PlayerHealth>();
            if (TryFindRandomMapWideSpawnPos(playerTransform, out Vector3 bossPos) ||
                (cornerSpawnPoints != null && cornerSpawnPoints.Length > 0 && cornerSpawnPoints[0] != null && (bossPos = cornerSpawnPoints[0].position) != Vector3.zero))
            {
                ZombieSkinEntry bossSkin = db != null ? db.PickSkinForMap(sceneName, ZombieType.Boss) : null;
                ZombieAI mapBoss = CreateSpawnedZombie(bossPos, ZombieType.Boss, profile, bossSkin, playerTransform, playerHealth, 1, 0);
                if (mapBoss != null)
                {
                    if (expectedKeyItem != null)
                    {
                        mapBoss.guaranteedBossDropItem = expectedKeyItem;
                    }
                    if (sceneName.ToLowerInvariant().Contains("map09") || sceneName.ToLowerInvariant().Contains("border"))
                    {
                        mapBoss.secondaryBossDropItem = LoadKeyOrCardItem("Card_Security");
                    }
                    mapBoss.ConfigureNamedMapBoss(
                        profile.bossTitle,
                        profile.bossMaxHp,
                        profile.bossDamage,
                        profile.bossScale,
                        profile.bossExp,
                        profile.bossHordeRadius,
                        profile.bossRunSpeed);
                    if (bossSkin != null) ZombieSkinDatabase.ApplySkinToZombie(mapBoss, bossSkin);
                    mapBoss.name = $"Zombie_{profile.bossTitle}";
                }
            }
        }
    }

    private static string GetKeyItemAssetNameForScene(string sceneName)
    {
        if (string.IsNullOrEmpty(sceneName)) return "";
        string lower = sceneName.ToLowerInvariant();
        if (lower.Contains("map03") || lower.Contains("police")) return "Key_1_Alpha";
        if (lower.Contains("map05") || lower.Contains("hospital")) return "Key_2_Beta";
        if (lower.Contains("map07") || lower.Contains("power")) return "Key_3_Gamma";
        if (lower.Contains("map09") || lower.Contains("border")) return "Key_4_Master";
        if (lower.Contains("map10") || lower.Contains("helipad")) return "Key_5_Ignition";
        return "";
    }

    private static ItemData LoadKeyOrCardItem(string itemName)
    {
        if (string.IsNullOrEmpty(itemName)) return null;
        ItemData res = Resources.Load<ItemData>($"Items/{itemName}");
        if (res != null) return res;
#if UNITY_EDITOR
        return UnityEditor.AssetDatabase.LoadAssetAtPath<ItemData>($"Assets/Items/{itemName}.asset");
#else
        return null;
#endif
    }

    /// <summary>
    /// Sinh một đợt Zombie ngẫu nhiên tại 4 góc tường dựa theo bảng phân bổ từng Map (Giai đoạn 1-3) & Player Level (Max Lv = 50).
    /// </summary>
    public void SpawnWaveAtCorners(int dayNumber, bool isInitialWave)
    {
        EnsureFourCornerSpawnPoints();

        int playerLevel = PlayerLevelSystem.Instance != null
            ? Mathf.Clamp(PlayerLevelSystem.Instance.CurrentLevel, 1, 50)
            : 1;

        string sceneName = SceneManager.GetActiveScene().name;
        MapDistributionProfile profile = GetDistributionProfileForScene(sceneName, playerLevel);

        int aliveCount = CountAliveZombies();
        int cap = profile.maxAliveCap > 0 ? profile.maxAliveCap : maxAliveZombies;
        int remainingSlots = Mathf.Max(0, cap - aliveCount);
        if (remainingSlots <= 0)
        {
            Debug.Log($"[ZombieWaveSpawner] Đã đạt giới hạn {cap} zombie sống trên {profile.mapLabel}, bỏ qua đợt ngày {dayNumber}.");
            return;
        }

        // Nội suy số lượng sinh theo Player Level (1 -> 50) trong khung quy định của từng Map
        float levelT = (playerLevel - 1) / 49f;
        int desiredCornerCount = Mathf.RoundToInt(Mathf.Lerp(profile.minCornerWave, profile.maxCornerWave, levelT));
        int cornerSpawnCount = Mathf.Clamp(desiredCornerCount, 0, remainingSlots);
        int currentRandomBosses = CountAliveRandomBosses();

        ZombieSkinDatabase db = ZombieSkinDatabase.Load();
        Transform playerTransform = FindPlayerTransform();
        PlayerHealth playerHealth = playerTransform != null ? playerTransform.GetComponentInParent<PlayerHealth>() : FindFirstObjectByType<PlayerHealth>();

        List<ZombieSkinEntry> balancedPool = db != null
            ? db.BuildBalancedSkinSequence(sceneName, ZombieType.Normal, cornerSpawnCount + profile.initialRoamCount + 16)
            : null;
        int skinCursor = 0;

        int spawned = 0;
        int normalSpawned = 0;
        int mediumSpawned = 0;
        int bossSpawned = 0;

        // 1. Sinh đợt chính từ 4 góc tường
        for (int i = 0; i < cornerSpawnCount; i++)
        {
            Transform corner = PickValidCornerSpawnPoint(playerTransform);
            if (corner == null) continue;

            Vector3 spawnPos = corner.position + new Vector3(Random.Range(-8f, 8f), 0f, Random.Range(-8f, 8f));
            spawnPos = SnapPointToWalkableMap(spawnPos);
            if (TryFindRandomMapWideSpawnPos(playerTransform, out Vector3 widePos) && Random.value < 0.35f)
            {
                spawnPos = widePos;
            }

            ZombieType tier = RollZombieTierWithBossCap(profile, ref currentRandomBosses);
            if (tier == ZombieType.Boss) bossSpawned++;
            else if (tier == ZombieType.Medium) mediumSpawned++;
            else normalSpawned++;

            ZombieSkinEntry skin = PickBalancedOrTierSkin(db, sceneName, tier, balancedPool, ref skinCursor);
            ZombieAI zombie = CreateSpawnedZombie(spawnPos, tier, profile, skin, playerTransform, playerHealth, dayNumber, i + 1);
            if (zombie != null) spawned++;
        }

        // 2. Khi mới vào map rộng: rải thêm lớp Zombie đi tuần khắp bản đồ (ngoài nhà, cách xa Player)
        int roamSpawned = 0;
        if (isInitialWave && profile.initialRoamCount > 0)
        {
            int slotsLeft = Mathf.Max(0, cap - (aliveCount + spawned));
            int roamTargetCount = Mathf.Clamp(profile.initialRoamCount, 0, slotsLeft);

            for (int i = 0; i < roamTargetCount; i++)
            {
                if (!TryFindRandomMapWideSpawnPos(playerTransform, out Vector3 roamPos))
                    continue;

                ZombieType tier = RollZombieTierWithBossCap(profile, ref currentRandomBosses);
                if (tier == ZombieType.Boss) bossSpawned++;
                else if (tier == ZombieType.Medium) mediumSpawned++;
                else normalSpawned++;

                ZombieSkinEntry skin = PickBalancedOrTierSkin(db, sceneName, tier, balancedPool, ref skinCursor);
                ZombieAI zombie = CreateSpawnedZombie(roamPos, tier, profile, skin, playerTransform, playerHealth, dayNumber, cornerSpawnCount + i + 1);
                if (zombie != null)
                {
                    spawned++;
                    roamSpawned++;
                }
            }
        }

        Debug.Log($"<color=orange>[ZombieWaveSpawner] {profile.mapLabel} (Mốc Lv.{profile.milestoneLevel}) | Ngày {dayNumber} | Player Lv.{playerLevel}: Sinh {spawned} zombie (Normal={normalSpawned}, Medium={mediumSpawned}, Boss={bossSpawned} | 4 góc={spawned - roamSpawned}, Rải map={roamSpawned}).</color>");
    }

    /// <summary>
    /// Sinh một ít Zombie Động Vật (Hươu, Chó, Hổ, Ngựa, Gà) rải khắp bản đồ để người chơi săn lấy Thịt.
    /// </summary>
    public void SpawnZombieAnimalsAcrossMap(int dayNumber, bool isInitialWave)
    {
        int aliveAnimals = CountAliveZombieAnimals();
        const int maxAliveAnimals = 10;
        if (aliveAnimals >= maxAliveAnimals)
            return;

        int desiredCount = isInitialWave ? Random.Range(5, 9) : Random.Range(2, 5);
        int spawnCount = Mathf.Min(desiredCount, maxAliveAnimals - aliveAnimals);
        if (spawnCount <= 0)
            return;

        List<ZombieAnimalEntry> animalCatalog = new List<ZombieAnimalEntry>();
        List<ItemData> meatCatalog = new List<ItemData>();

        ZombieSkinDatabase db = ZombieSkinDatabase.Load();
        if (db != null)
        {
            if (db.animals != null)
            {
                for (int i = 0; i < db.animals.Count; i++)
                {
                    if (db.animals[i] != null && db.animals[i].animalPrefab != null)
                        animalCatalog.Add(db.animals[i]);
                }
            }
            if (db.meatItems != null)
            {
                for (int i = 0; i < db.meatItems.Count; i++)
                {
                    if (db.meatItems[i] != null)
                        meatCatalog.Add(db.meatItems[i]);
                }
            }
        }

#if UNITY_EDITOR
        if (animalCatalog.Count == 0)
        {
            AddEditorFallbackAnimal(animalCatalog, "Deer_001", "Hươu Nhiễm Bệnh", "Assets/ForAnimals/ithappy/Animals_FREE/Prefabs/Deer_001.prefab", 110, 10, 2.6f, 5.2f, 30, 0.55f, 1.8f);
            AddEditorFallbackAnimal(animalCatalog, "Dog_001", "Chó Hoang Zombie", "Assets/ForAnimals/ithappy/Animals_FREE/Prefabs/Dog_001.prefab", 85, 12, 2.8f, 5.6f, 25, 0.45f, 1.1f);
            AddEditorFallbackAnimal(animalCatalog, "Tiger_001", "Hổ Đột Biến", "Assets/ForAnimals/ithappy/Animals_FREE/Prefabs/Tiger_001.prefab", 160, 20, 2.8f, 6.0f, 55, 0.65f, 1.4f);
            AddEditorFallbackAnimal(animalCatalog, "Horse_001", "Ngựa Zombie", "Assets/ForAnimals/ithappy/Animals_FREE/Prefabs/Horse_001.prefab", 140, 14, 3.0f, 6.2f, 40, 0.65f, 2.0f);
            AddEditorFallbackAnimal(animalCatalog, "Chicken_001", "Gà Nhiễm Virus", "Assets/ForAnimals/ithappy/Animals_FREE/Prefabs/Chicken_001.prefab", 55, 6, 2.2f, 4.2f, 15, 0.35f, 0.7f);
        }
        if (meatCatalog.Count == 0)
        {
            string[] meatPaths = { "Assets/Items/Meat_01.asset", "Assets/Items/Meat_02.asset", "Assets/Items/Meat_03.asset" };
            for (int i = 0; i < meatPaths.Length; i++)
            {
                ItemData meat = UnityEditor.AssetDatabase.LoadAssetAtPath<ItemData>(meatPaths[i]);
                if (meat != null) meatCatalog.Add(meat);
            }
        }
#endif

        if (animalCatalog.Count == 0)
            return;

        Transform playerTransform = FindPlayerTransform();
        PlayerHealth playerHealth = playerTransform != null ? playerTransform.GetComponentInParent<PlayerHealth>() : FindFirstObjectByType<PlayerHealth>();
        ItemData[] meatPool = meatCatalog.ToArray();

        int spawnedCount = 0;
        for (int i = 0; i < spawnCount; i++)
        {
            Vector3 spawnPos;
            if (!TryFindRandomMapWideSpawnPos(playerTransform, out spawnPos))
            {
                Transform fallbackCorner = PickValidCornerSpawnPoint(playerTransform);
                if (fallbackCorner == null) continue;
                spawnPos = SnapPointToWalkableMap(fallbackCorner.position + new Vector3(Random.Range(-5f, 5f), 0f, Random.Range(-5f, 5f)));
            }

            ZombieAnimalEntry entry = animalCatalog[Random.Range(0, animalCatalog.Count)];
            ZombieAI animalAI = CreateZombieAnimal(spawnPos, entry, meatPool, playerTransform, playerHealth, dayNumber, i + 1);
            if (animalAI != null) spawnedCount++;
        }

        if (spawnedCount > 0)
        {
            Debug.Log($"<color=#90EE90>[ZombieWaveSpawner] Ngày {dayNumber}: Đã thả {spawnedCount} Zombie Động Vật vào bản đồ (rơi thịt Meat).</color>");
        }
    }

#if UNITY_EDITOR
    private static void AddEditorFallbackAnimal(
        List<ZombieAnimalEntry> list,
        string id,
        string displayName,
        string prefabPath,
        int hp,
        int dmg,
        float walkSpd,
        float runSpd,
        int exp,
        float colRadius,
        float colHeight)
    {
        GameObject prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
        if (prefab == null) return;
        list.Add(new ZombieAnimalEntry
        {
            animalId = id,
            displayName = displayName,
            animalPrefab = prefab,
            maxHealth = hp,
            damage = dmg,
            walkSpeed = walkSpd,
            runSpeed = runSpd,
            expReward = exp,
            colliderRadius = colRadius,
            colliderHeight = colHeight
        });
    }
#endif

    private ZombieAI CreateZombieAnimal(
        Vector3 spawnPos,
        ZombieAnimalEntry entry,
        ItemData[] meatPool,
        Transform playerTransform,
        PlayerHealth playerHealth,
        int dayNumber,
        int indexInWave)
    {
        if (entry == null || entry.animalPrefab == null)
            return null;

        GameObject animalObj = Instantiate(entry.animalPrefab, spawnPos, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
        animalObj.name = $"ZombieAnimal_Day{dayNumber}_{entry.animalId}_{indexInWave}";

        // Disable the prefab's player controller; its RequireComponent dependencies must stay attached.
        CharacterController charCtrl = animalObj.GetComponent<CharacterController>();
        if (charCtrl != null)
        {
            charCtrl.enabled = false;
        }

        MonoBehaviour[] behaviours = animalObj.GetComponentsInChildren<MonoBehaviour>(true);
        for (int i = 0; i < behaviours.Length; i++)
        {
            MonoBehaviour mb = behaviours[i];
            if (mb == null) continue;
            string typeName = mb.GetType().Name;
            if (typeName == "CreatureMover" || typeName == "MovePlayerInput")
            {
                mb.enabled = false;
            }
        }

        CapsuleCollider cap = animalObj.GetComponent<CapsuleCollider>();
        if (cap == null) cap = animalObj.AddComponent<CapsuleCollider>();
        cap.center = new Vector3(0f, entry.colliderHeight * 0.5f, 0f);
        cap.radius = Mathf.Max(0.25f, entry.colliderRadius);
        cap.height = Mathf.Max(0.6f, entry.colliderHeight);

        NavMeshAgent navAgent = animalObj.GetComponent<NavMeshAgent>();
        if (navAgent == null) navAgent = animalObj.AddComponent<NavMeshAgent>();
        navAgent.radius = Mathf.Min(0.45f, cap.radius);
        navAgent.height = cap.height;
        navAgent.stoppingDistance = 1.4f;
        navAgent.angularSpeed = 140f;
        navAgent.acceleration = 8f;

        ZombieAI ai = animalObj.AddComponent<ZombieAI>();
        ai.autoApplyTierStats = false;
        ai.target = playerTransform;
        ai.playerHealth = playerHealth;
        ai.healthUIPrefab = cachedHealthUIPrefab;
        ai.defaultWorldItemPrefab = cachedWorldItemPrefab;
        ai.availableDropPool = cachedDropPool;
        ai.roamEntireMap = true;
        ai.constrainToTerrainBounds = true;

        ai.ConfigureAsZombieAnimal(
            entry.displayName,
            entry.maxHealth,
            entry.damage,
            entry.walkSpeed,
            entry.runSpeed,
            entry.expReward,
            meatPool);

        Animator anim = animalObj.GetComponent<Animator>() ?? animalObj.GetComponentInChildren<Animator>();
        ai.RefreshVisualAndAnimator(anim);

        if (navAgent.enabled && NavMesh.SamplePosition(spawnPos, out NavMeshHit hit, 10f, NavMesh.AllAreas))
        {
            navAgent.Warp(hit.position);
        }

        animalObj.AddComponent<ZombieWaveTag>();
        return ai;
    }

    private ZombieSkinEntry PickBalancedOrTierSkin(
        ZombieSkinDatabase db,
        string sceneName,
        ZombieType tier,
        List<ZombieSkinEntry> balancedPool,
        ref int skinCursor)
    {
        if (db == null) return null;
        if (tier == ZombieType.Boss)
        {
            return db.PickSkinForMap(sceneName, ZombieType.Boss);
        }
        if (balancedPool != null && balancedPool.Count > 0)
        {
            ZombieSkinEntry entry = balancedPool[skinCursor % balancedPool.Count];
            skinCursor++;
            return entry;
        }
        return db.PickSkinForMap(sceneName, tier);
    }

    private static bool IsPointUnderBuildingOrRoof(Vector3 worldPos)
    {
        float baseY = worldPos.y;
        if (Terrain.activeTerrain != null)
        {
            baseY = Terrain.activeTerrain.SampleHeight(worldPos) + Terrain.activeTerrain.transform.position.y;
        }

        Vector3 skyOrigin = new Vector3(worldPos.x, baseY + 60f, worldPos.z);
        if (Physics.Raycast(skyOrigin, Vector3.down, out RaycastHit topHit, 100f, ~0, QueryTriggerInteraction.Ignore))
        {
            if (topHit.collider != null && topHit.collider.GetComponent<TerrainCollider>() == null)
            {
                if (topHit.point.y - baseY > 0.6f)
                {
                    return true;
                }
            }
        }
        return false;
    }

    private bool TryFindRandomMapWideSpawnPos(Transform playerTransform, out Vector3 spawnPos)
    {
        spawnPos = Vector3.zero;
        if (!ZombieAI.TryGetPlayableMapBounds(out float minX, out float maxX, out float minZ, out float maxZ, margin: cornerInsetFromWall))
            return false;

        for (int attempt = 0; attempt < 25; attempt++)
        {
            Vector3 candidate = new Vector3(Random.Range(minX, maxX), 0f, Random.Range(minZ, maxZ));
            if (EnvironmentCollisionSetup.IsPointInsideAnyHouse(candidate, 2.5f) || IsPointUnderBuildingOrRoof(candidate))
                continue;

            Vector3 snapped = SnapPointToWalkableMap(candidate);
            if (EnvironmentCollisionSetup.IsPointInsideAnyHouse(snapped, 2.0f) || IsPointUnderBuildingOrRoof(snapped))
                continue;

            if (playerTransform != null && Vector3.Distance(snapped, playerTransform.position) < Mathf.Max(20f, minSpawnDistanceFromPlayer))
                continue;

            spawnPos = snapped;
            return true;
        }

        return false;
    }

    public static MapDistributionProfile GetDistributionProfileForScene(string sceneName, int playerLevel)
    {
        int clampedLv = Mathf.Clamp(playerLevel, 1, 50);
        string lower = string.IsNullOrEmpty(sceneName) ? "" : sceneName.ToLowerInvariant();

        // Map 1 (Lv 5): Zombie Normal, đường ngắn dễ làm quen
        if (lower.Contains("map01") || lower.Contains("outskirts"))
        {
            return new MapDistributionProfile
            {
                mapLabel = "1. Khu Rừng Ngoại Ô",
                milestoneLevel = 5,
                isKeyMap = false,
                normalChance = 1.00f,
                mediumChance = 0.00f,
                bossChance = 0.00f,
                minCornerWave = 8,
                maxCornerWave = 14,
                initialRoamCount = 6,
                maxAliveCap = 35,
                maxRandomBossPerMap = 0,
                hpMultiplier = 1.0f,
                damageMultiplier = 1.0f,
                expMultiplier = 1.0f
            };
        }

        // Map 2 (Lv 10): Xuất hiện Zombie Medium, nhiều thùng tiếp tế
        if (lower.Contains("map02") || lower.Contains("gas"))
        {
            return new MapDistributionProfile
            {
                mapLabel = "2. Trạm Xăng Bỏ Hoang",
                milestoneLevel = 10,
                isKeyMap = false,
                normalChance = 0.75f,
                mediumChance = 0.25f,
                bossChance = 0.00f,
                minCornerWave = 10,
                maxCornerWave = 16,
                initialRoamCount = 8,
                maxAliveCap = 45,
                maxRandomBossPerMap = 0,
                hpMultiplier = 1.0f,
                damageMultiplier = 1.0f,
                expMultiplier = 1.0f
            };
        }

        // Map 3 (Lv 15, Key #1 Alpha): Có Mini-Boss Cảnh Sát
        if (lower.Contains("map03") || lower.Contains("police"))
        {
            return new MapDistributionProfile
            {
                mapLabel = "3. Đồn Cảnh Sát Cũ [Key #1]",
                milestoneLevel = 15,
                isKeyMap = true,
                normalChance = 0.62f,
                mediumChance = 0.35f,
                bossChance = 0.03f,
                minCornerWave = 12,
                maxCornerWave = 18,
                initialRoamCount = 8,
                maxAliveCap = 50,
                maxRandomBossPerMap = 1,
                hpMultiplier = 1.12f,
                damageMultiplier = 1.08f,
                expMultiplier = 1.05f,
                hasNamedBoss = true,
                bossTitle = "★ MINI-BOSS CẢNH SÁT ★",
                bossMaxHp = 450,
                bossDamage = 26,
                bossScale = 1.45f,
                bossExp = 180,
                bossHordeRadius = 18f,
                bossRunSpeed = 5.3f
            };
        }

        // Map 4 (Lv 20): Ngõ hẹp, nhiều zombie phục kích
        if (lower.Contains("map04") || lower.Contains("suburbs"))
        {
            return new MapDistributionProfile
            {
                mapLabel = "4. Khu Dân Cư Hoang Tàn",
                milestoneLevel = 20,
                isKeyMap = false,
                normalChance = 0.50f,
                mediumChance = 0.50f,
                bossChance = 0.00f,
                minCornerWave = 14,
                maxCornerWave = 20,
                initialRoamCount = 10,
                maxAliveCap = 55,
                maxRandomBossPerMap = 0,
                hpMultiplier = 1.05f,
                damageMultiplier = 1.05f,
                expMultiplier = 1.05f
            };
        }

        // Map 5 (Lv 25, Key #2 Beta): Có Boss Y Tế (trâu máu)
        if (lower.Contains("map05") || lower.Contains("hospital"))
        {
            return new MapDistributionProfile
            {
                mapLabel = "5. Bệnh Viện Dã Chiến [Key #2]",
                milestoneLevel = 25,
                isKeyMap = true,
                normalChance = 0.45f,
                mediumChance = 0.48f,
                bossChance = 0.07f,
                minCornerWave = 14,
                maxCornerWave = 22,
                initialRoamCount = 10,
                maxAliveCap = 60,
                maxRandomBossPerMap = 1,
                hpMultiplier = 1.15f,
                damageMultiplier = 1.08f,
                expMultiplier = 1.10f,
                hasNamedBoss = true,
                bossTitle = "★ BOSS Y TẾ ★",
                bossMaxHp = 880,
                bossDamage = 30,
                bossScale = 1.70f,
                bossExp = 280,
                bossHordeRadius = 24f,
                bossRunSpeed = 5.5f
            };
        }

        // Map 6 (Lv 30): Nguồn đạn Sniper / Rifle dồi dào
        if (lower.Contains("map06") || lower.Contains("military"))
        {
            return new MapDistributionProfile
            {
                mapLabel = "6. Nhà Kho Quân Sự",
                milestoneLevel = 30,
                isKeyMap = false,
                normalChance = 0.40f,
                mediumChance = 0.52f,
                bossChance = 0.08f,
                minCornerWave = 16,
                maxCornerWave = 24,
                initialRoamCount = 12,
                maxAliveCap = 65,
                maxRandomBossPerMap = 1,
                hpMultiplier = 1.08f,
                damageMultiplier = 1.08f,
                expMultiplier = 1.10f
            };
        }

        // Map 7 (Lv 35, Key #3 Gamma): Có Boss Kỹ Sư
        if (lower.Contains("map07") || lower.Contains("power"))
        {
            return new MapDistributionProfile
            {
                mapLabel = "7. Nhà Máy Điện [Key #3]",
                milestoneLevel = 35,
                isKeyMap = true,
                normalChance = 0.35f,
                mediumChance = 0.55f,
                bossChance = 0.10f,
                minCornerWave = 16,
                maxCornerWave = 26,
                initialRoamCount = 12,
                maxAliveCap = 70,
                maxRandomBossPerMap = 2,
                hpMultiplier = 1.15f,
                damageMultiplier = 1.10f,
                expMultiplier = 1.15f,
                hasNamedBoss = true,
                bossTitle = "★ BOSS KỸ SƯ ★",
                bossMaxHp = 820,
                bossDamage = 38,
                bossScale = 1.75f,
                bossExp = 340,
                bossHordeRadius = 28f,
                bossRunSpeed = 5.8f
            };
        }

        // Map 8 (Lv 40): Mật độ Zombie Medium/Normal dày đặc để cày Lv
        if (lower.Contains("map08") || lower.Contains("industrial"))
        {
            return new MapDistributionProfile
            {
                mapLabel = "8. Khu Công Nghiệp Độc Hại",
                milestoneLevel = 40,
                isKeyMap = false,
                normalChance = 0.40f,
                mediumChance = 0.60f,
                bossChance = 0.00f,
                minCornerWave = 20,
                maxCornerWave = 28,
                initialRoamCount = 14,
                maxAliveCap = 80,
                maxRandomBossPerMap = 0,
                hpMultiplier = 1.05f,
                damageMultiplier = 1.05f,
                expMultiplier = 1.25f
            };
        }

        // Map 9 (Lv 45, Key #4 Master): Có Boss Chỉ Huy
        if (lower.Contains("map09") || lower.Contains("border"))
        {
            return new MapDistributionProfile
            {
                mapLabel = "9. Trạm Kiểm Soát Biên Giới [Key #4]",
                milestoneLevel = 45,
                isKeyMap = true,
                normalChance = 0.25f,
                mediumChance = 0.60f,
                bossChance = 0.15f,
                minCornerWave = 18,
                maxCornerWave = 28,
                initialRoamCount = 14,
                maxAliveCap = 75,
                maxRandomBossPerMap = 2,
                hpMultiplier = 1.18f,
                damageMultiplier = 1.12f,
                expMultiplier = 1.20f,
                hasNamedBoss = true,
                bossTitle = "★ BOSS CHỈ HUY ★",
                bossMaxHp = 1050,
                bossDamage = 44,
                bossScale = 1.82f,
                bossExp = 420,
                bossHordeRadius = 35f,
                bossRunSpeed = 6.0f
            };
        }

        // Map 10 (Lv 50 Endgame, Key #5 Ignition): Đánh Boss Cuối (Apex)
        if (lower.Contains("map10") || lower.Contains("helipad"))
        {
            return new MapDistributionProfile
            {
                mapLabel = "10. Bãi Đáp Trực Thăng (Endgame) [Key #5]",
                milestoneLevel = 50,
                isKeyMap = true,
                normalChance = 0.20f,
                mediumChance = 0.60f,
                bossChance = 0.20f,
                minCornerWave = 20,
                maxCornerWave = 30,
                initialRoamCount = 15,
                maxAliveCap = 85,
                maxRandomBossPerMap = 2,
                hpMultiplier = 1.20f,
                damageMultiplier = 1.15f,
                expMultiplier = 1.25f,
                hasNamedBoss = true,
                bossTitle = "★ BOSS CUỐI (APEX) ★",
                bossMaxHp = 1400,
                bossDamage = 52,
                bossScale = 1.95f,
                bossExp = 650,
                bossHordeRadius = 42f,
                bossRunSpeed = 6.3f
            };
        }

        // Ngôi Nhà / SampleScene: Ngày đầu Lv.1 sinh 5 con, tăng dần theo Level, Cap tối đa 50
        GetTierProbabilities(clampedLv, false, out float homeBoss, out float homeMed);
        if (clampedLv < 8)
        {
            homeMed = 0f;
            homeBoss = 0f;
        }
        else if (clampedLv < 20)
        {
            homeBoss = 0f;
        }

        return new MapDistributionProfile
        {
            mapLabel = "Ngôi Nhà Trú Ẩn",
            milestoneLevel = clampedLv,
            isKeyMap = false,
            normalChance = Mathf.Max(0.10f, 1f - homeBoss - homeMed),
            mediumChance = homeMed,
            bossChance = homeBoss,
            minCornerWave = 5,
            maxCornerWave = 18,
            initialRoamCount = 0,
            maxAliveCap = 50,
            maxRandomBossPerMap = clampedLv >= 20 ? 1 : 0,
            hpMultiplier = 1.0f,
            damageMultiplier = 1.0f,
            expMultiplier = 1.0f
        };
    }

    public static void GetTierProbabilities(int playerLevel, bool isKeyMap, out float bossChance, out float mediumChance)
    {
        int clampedLv = Mathf.Clamp(playerLevel, 1, 50);
        float t = (clampedLv - 1) / 49f;

        if (clampedLv < 8 && !isKeyMap)
        {
            bossChance = 0f;
        }
        else
        {
            bossChance = Mathf.Lerp(0.02f, 0.24f, t) + (isKeyMap ? 0.07f : 0f);
        }

        mediumChance = clampedLv < 8 && !isKeyMap
            ? 0f
            : Mathf.Lerp(0.15f, 0.48f, t) + (isKeyMap ? 0.06f : 0f);

        float totalHighTier = bossChance + mediumChance;
        if (totalHighTier > 0.90f)
        {
            float scale = 0.90f / totalHighTier;
            bossChance *= scale;
            mediumChance *= scale;
        }
    }

    private static ZombieType RollZombieTierWithBossCap(MapDistributionProfile profile, ref int currentRandomBosses)
    {
        ZombieType tier = RollZombieTier(profile.bossChance, profile.mediumChance);
        if (tier == ZombieType.Boss)
        {
            if (profile.maxRandomBossPerMap <= 0 || currentRandomBosses >= profile.maxRandomBossPerMap)
            {
                return profile.mediumChance > 0f ? ZombieType.Medium : ZombieType.Normal;
            }
            currentRandomBosses++;
        }
        return tier;
    }

    private int CountAliveRandomBosses()
    {
        ZombieAI[] all = FindObjectsByType<ZombieAI>(FindObjectsSortMode.None);
        int count = 0;
        for (int i = 0; i < all.Length; i++)
        {
            ZombieAI z = all[i];
            if (z != null && !z.isZombieAnimal && z.currentHealth > 0 && z.zombieType == ZombieType.Boss && z.guaranteedBossDropItem == null)
            {
                count++;
            }
        }
        return count;
    }

    private static ZombieType RollZombieTier(float bossChance, float mediumChance)
    {
        float roll = Random.value;
        if (roll < bossChance) return ZombieType.Boss;
        if (roll < bossChance + mediumChance) return ZombieType.Medium;
        return ZombieType.Normal;
    }

    private static void ApplyProfileStatMultipliers(ZombieAI ai, MapDistributionProfile profile)
    {
        if (ai == null) return;
        if (Mathf.Abs(profile.hpMultiplier - 1f) > 0.001f)
        {
            ai.maxHealth = Mathf.Max(20, Mathf.RoundToInt(ai.maxHealth * profile.hpMultiplier));
            ai.currentHealth = ai.maxHealth;
        }
        if (Mathf.Abs(profile.damageMultiplier - 1f) > 0.001f)
        {
            ai.damageAmount = Mathf.Max(1, Mathf.RoundToInt(ai.damageAmount * profile.damageMultiplier));
        }
        if (Mathf.Abs(profile.expMultiplier - 1f) > 0.001f)
        {
            ai.expReward = Mathf.Max(10, Mathf.RoundToInt(ai.expReward * profile.expMultiplier));
        }
    }

    private ZombieAI CreateSpawnedZombie(
        Vector3 spawnPos,
        ZombieType tier,
        MapDistributionProfile profile,
        ZombieSkinEntry skin,
        Transform playerTransform,
        PlayerHealth playerHealth,
        int dayNumber,
        int indexInWave)
    {
        GameObject zObj = new GameObject($"Zombie_Day{dayNumber}_{tier}_{indexInWave}");
        zObj.transform.position = spawnPos;
        zObj.transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);

        CapsuleCollider cap = zObj.AddComponent<CapsuleCollider>();
        cap.center = new Vector3(0f, 1.0f, 0f);
        cap.radius = 0.35f;
        cap.height = 2.0f;

        NavMeshAgent navAgent = zObj.AddComponent<NavMeshAgent>();
        navAgent.radius = 0.35f;
        navAgent.height = 2.0f;
        navAgent.stoppingDistance = 1.5f;
        navAgent.angularSpeed = 120f;
        navAgent.acceleration = 8f;

        ZombieAI ai = zObj.AddComponent<ZombieAI>();
        ai.autoApplyTierStats = false; // Tự gọi ngay dưới để áp dụng cân bằng theo Map trước Start()
        ai.target = playerTransform;
        ai.playerHealth = playerHealth;
        ai.healthUIPrefab = cachedHealthUIPrefab;
        ai.defaultWorldItemPrefab = cachedWorldItemPrefab;
        ai.availableDropPool = cachedDropPool;
        ai.roamEntireMap = true;
        ai.constrainToTerrainBounds = true;

        ai.ApplyTierPreset(tier);
        ApplyProfileStatMultipliers(ai, profile);

        if (skin != null)
        {
            ZombieSkinDatabase.ApplySkinToZombie(ai, skin);
        }

        if (navAgent.enabled && NavMesh.SamplePosition(spawnPos, out NavMeshHit hit, 10f, NavMesh.AllAreas))
        {
            navAgent.Warp(hit.position);
        }

        zObj.AddComponent<ZombieWaveTag>();
        return ai;
    }

    private Transform PickValidCornerSpawnPoint(Transform playerTransform)
    {
        List<Transform> valid = new List<Transform>();
        List<Transform> fallback = new List<Transform>();

        for (int i = 0; i < cornerSpawnPoints.Length; i++)
        {
            Transform c = cornerSpawnPoints[i];
            if (c == null) continue;
            fallback.Add(c);
            if (playerTransform == null || Vector3.Distance(c.position, playerTransform.position) >= minSpawnDistanceFromPlayer)
            {
                valid.Add(c);
            }
        }

        if (valid.Count > 0) return valid[Random.Range(0, valid.Count)];
        if (fallback.Count > 0) return fallback[Random.Range(0, fallback.Count)];
        return null;
    }

    private Vector3 SnapPointToWalkableMap(Vector3 pos)
    {
        if (EnvironmentCollisionSetup.IsPointInsideAnyHouse(pos, 1.5f))
        {
            pos = EnvironmentCollisionSetup.ClampOutsideHouses(pos, transform.position, 2.0f);
        }

        if (Terrain.activeTerrain != null)
        {
            pos.y = Terrain.activeTerrain.SampleHeight(pos) + Terrain.activeTerrain.transform.position.y;
        }

        if (NavMesh.SamplePosition(pos, out NavMeshHit navHit, 18f, NavMesh.AllAreas))
        {
            if (!EnvironmentCollisionSetup.IsPointInsideAnyHouse(navHit.position, 1.2f))
            {
                return navHit.position;
            }
        }

        // Dự phòng nếu góc tường ở ngoài vùng NavMesh đã bake: tìm điểm NavMesh gần nhất trong bán kính rộng hơn
        if (NavMesh.SamplePosition(pos, out NavMeshHit wideHit, 60f, NavMesh.AllAreas))
        {
            if (!EnvironmentCollisionSetup.IsPointInsideAnyHouse(wideHit.position, 1.2f))
            {
                return wideHit.position;
            }
        }

        return pos;
    }

    private int CountAliveZombies()
    {
        ZombieAI[] all = FindObjectsByType<ZombieAI>(FindObjectsSortMode.None);
        int count = 0;
        for (int i = 0; i < all.Length; i++)
        {
            if (all[i] != null && !all[i].isZombieAnimal && all[i].currentHealth > 0) count++;
        }
        return count;
    }

    private int CountAliveZombieAnimals()
    {
        ZombieAI[] all = FindObjectsByType<ZombieAI>(FindObjectsSortMode.None);
        int count = 0;
        for (int i = 0; i < all.Length; i++)
        {
            if (all[i] != null && all[i].isZombieAnimal && all[i].currentHealth > 0) count++;
        }
        return count;
    }

    private Transform FindPlayerTransform()
    {
        PlayerController pc = FindFirstObjectByType<PlayerController>();
        if (pc != null) return pc.transform;
        GameObject obj = GameObject.FindGameObjectWithTag("Player");
        return obj != null ? obj.transform : null;
    }
}

/// <summary>
/// Marker tránh đổi skin lặp lại nhiều lần cho Zombie đã được xử lý trong Scene.
/// </summary>
public class ZombieWaveTag : MonoBehaviour { }
