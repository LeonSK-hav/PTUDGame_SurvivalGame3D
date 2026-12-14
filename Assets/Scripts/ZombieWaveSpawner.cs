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
    public int maxAliveZombies = 90;
    public int maxAliveZombiesKeyMap = 115;

    [Header("4 Corner Spawn Points (Tự động tìm hoặc tạo ở 4 góc tường)")]
    public Transform[] cornerSpawnPoints = new Transform[4];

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
    private static void AutoBootstrapSpawner()
    {
        Scene active = SceneManager.GetActiveScene();
        if (!active.IsValid() || active.name == "StartScene")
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
        DiversifyExistingSceneZombies();

        int currentDay = DayAndNightCycle.Instance != null ? DayAndNightCycle.Instance.CurrentDay : 1;
        lastSpawnedDay = currentDay;

        if (spawnInitialWaveOnStart)
        {
            // Ở đầu ngày đầu tiên vào Map, sinh thêm một đợt từ 4 góc tường theo Level & loại Map
            SpawnWaveAtCorners(currentDay, isInitialWave: true);
        }
    }

    private void HandleNewDayStarted(int newDay)
    {
        if (!hasInitializedMap)
            return;

        if (newDay <= lastSpawnedDay)
            return;

        lastSpawnedDay = newDay;
        SpawnWaveAtCorners(newDay, isInitialWave: false);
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

            Vector3 placedPos = SnapPointToWalkableMap(rawCorners[i]);
            corner.position = placedPos;
        }
    }

    /// <summary>
    /// Vô từng Map thay skin đa dạng cho các Zombie đặt sẵn trên Scene (giữ nguyên Boss rơi Chìa khóa).
    /// </summary>
    private void DiversifyExistingSceneZombies()
    {
        ZombieSkinDatabase db = ZombieSkinDatabase.Load();
        if (db == null || db.skins == null || db.skins.Count == 0)
            return;

        string sceneName = SceneManager.GetActiveScene().name;
        ZombieAI[] zombies = FindObjectsByType<ZombieAI>(FindObjectsSortMode.None);
        List<ZombieSkinEntry> balancedSkins = db.BuildBalancedSkinSequence(sceneName, ZombieType.Normal, Mathf.Max(zombies.Length, db.skins.Count));
        int skinCursor = 0;

        for (int i = 0; i < zombies.Length; i++)
        {
            ZombieAI z = zombies[i];
            if (z == null || z.GetComponent<ZombieWaveTag>() != null)
                continue;

            // Sửa tên hiển thị nếu scene mẫu cũ bị dính tên Boss cho Zombie thường
            if (z.autoApplyTierStats)
            {
                z.ApplyTierPreset(z.zombieType);
            }

            if (z.zombieType == ZombieType.Boss)
            {
                ZombieSkinEntry bossSkin = db.PickSkinForMap(sceneName, ZombieType.Boss);
                if (bossSkin != null) ZombieSkinDatabase.ApplySkinToZombie(z, bossSkin);
            }
            else if (balancedSkins.Count > 0)
            {
                ZombieSkinDatabase.ApplySkinToZombie(z, balancedSkins[skinCursor % balancedSkins.Count]);
                skinCursor++;
            }

            z.roamEntireMap = true;
            z.wanderRadius = Mathf.Max(z.wanderRadius, 60f);
            z.gameObject.AddComponent<ZombieWaveTag>();
        }
    }

    /// <summary>
    /// Sinh một đợt Zombie ngẫu nhiên tại 4 góc tường dựa theo Player Level (Max Lv = 50) & độ khó Key Map (3, 5, 7, 9, 10).
    /// </summary>
    public void SpawnWaveAtCorners(int dayNumber, bool isInitialWave)
    {
        EnsureFourCornerSpawnPoints();

        int playerLevel = PlayerLevelSystem.Instance != null
            ? Mathf.Clamp(PlayerLevelSystem.Instance.CurrentLevel, 1, 50)
            : 1;

        string sceneName = SceneManager.GetActiveScene().name;
        bool isKeyMap = IsKeyDifficultyMap(sceneName);
        int aliveCount = CountAliveZombies();
        int cap = isKeyMap ? maxAliveZombiesKeyMap : maxAliveZombies;
        int remainingSlots = Mathf.Max(0, cap - aliveCount);
        if (remainingSlots <= 0)
        {
            Debug.Log($"[ZombieWaveSpawner] Đã đạt giới hạn {cap} zombie sống trên map, bỏ qua đợt ngày {dayNumber}.");
            return;
        }

        // Tính số lượng & tỉ lệ theo Level 1 -> 50 + hệ số Map có chìa khóa:
        // Bắt đầu từ Lv 1 tối thiểu 20 con mỗi đợt tại 4 góc tường, tăng dần lên 40 con ở Lv 50
        float levelT = (playerLevel - 1) / 49f;
        float baseWaveCount = Mathf.Lerp(20f, 40f, levelT);
        if (isKeyMap) baseWaveCount *= 1.25f;

        int cornerSpawnCount = Mathf.Clamp(Mathf.RoundToInt(baseWaveCount), Mathf.Min(20, remainingSlots), remainingSlots);

        GetTierProbabilities(playerLevel, isKeyMap, out float bossChance, out float mediumChance);

        ZombieSkinDatabase db = ZombieSkinDatabase.Load();
        Transform playerTransform = FindPlayerTransform();
        PlayerHealth playerHealth = playerTransform != null ? playerTransform.GetComponentInParent<PlayerHealth>() : FindFirstObjectByType<PlayerHealth>();

        List<ZombieSkinEntry> balancedPool = db != null
            ? db.BuildBalancedSkinSequence(sceneName, ZombieType.Normal, cornerSpawnCount + 24)
            : null;
        int skinCursor = 0;

        int spawned = 0;
        int bossSpawned = 0;
        int mediumSpawned = 0;

        // 1. Sinh đợt chính từ 4 góc tường
        for (int i = 0; i < cornerSpawnCount; i++)
        {
            Transform corner = PickValidCornerSpawnPoint(playerTransform);
            if (corner == null) continue;

            Vector3 spawnPos = corner.position + new Vector3(Random.Range(-4.5f, 4.5f), 0f, Random.Range(-4.5f, 4.5f));
            spawnPos = SnapPointToWalkableMap(spawnPos);

            ZombieType tier = RollZombieTier(bossChance, mediumChance);
            if (tier == ZombieType.Boss) bossSpawned++;
            else if (tier == ZombieType.Medium) mediumSpawned++;

            ZombieSkinEntry skin = PickBalancedOrTierSkin(db, sceneName, tier, balancedPool, ref skinCursor);
            ZombieAI zombie = CreateSpawnedZombie(spawnPos, tier, isKeyMap, skin, playerTransform, playerHealth, dayNumber, i + 1);
            if (zombie != null) spawned++;
        }

        // 2. Khi mới vào map rộng: rải thêm 1 lớp Zombie đi tuần khắp bản đồ (từ 20 con ở Lv 1 -> 32 con ở Lv 50)
        int roamSpawned = 0;
        if (isInitialWave)
        {
            int slotsLeft = Mathf.Max(0, cap - (aliveCount + spawned));
            int roamTargetCount = Mathf.Clamp(
                Mathf.RoundToInt(Mathf.Lerp(20f, 32f, levelT) * (isKeyMap ? 1.25f : 1f)),
                0,
                slotsLeft);

            for (int i = 0; i < roamTargetCount; i++)
            {
                if (!TryFindRandomMapWideSpawnPos(playerTransform, out Vector3 roamPos))
                    continue;

                ZombieType tier = RollZombieTier(bossChance, mediumChance);
                if (tier == ZombieType.Boss) bossSpawned++;
                else if (tier == ZombieType.Medium) mediumSpawned++;

                ZombieSkinEntry skin = PickBalancedOrTierSkin(db, sceneName, tier, balancedPool, ref skinCursor);
                ZombieAI zombie = CreateSpawnedZombie(roamPos, tier, isKeyMap, skin, playerTransform, playerHealth, dayNumber, cornerSpawnCount + i + 1);
                if (zombie != null)
                {
                    spawned++;
                    roamSpawned++;
                }
            }
        }

        Debug.Log($"<color=orange>[ZombieWaveSpawner] Ngày {dayNumber} | Lv.{playerLevel} | KeyMap={isKeyMap}: Đã sinh {spawned} zombie (4 góc={spawned - roamSpawned}, Rải map={roamSpawned} | Boss={bossSpawned} [{bossChance * 100f:0}%], Trung={mediumSpawned} [{mediumChance * 100f:0}%]).</color>");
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

    private bool TryFindRandomMapWideSpawnPos(Transform playerTransform, out Vector3 spawnPos)
    {
        spawnPos = Vector3.zero;
        if (!ZombieAI.TryGetPlayableMapBounds(out float minX, out float maxX, out float minZ, out float maxZ, margin: cornerInsetFromWall))
            return false;

        for (int attempt = 0; attempt < 15; attempt++)
        {
            Vector3 candidate = new Vector3(Random.Range(minX, maxX), 0f, Random.Range(minZ, maxZ));
            if (EnvironmentCollisionSetup.IsPointInsideAnyHouse(candidate, 2.5f))
                continue;

            Vector3 snapped = SnapPointToWalkableMap(candidate);
            if (EnvironmentCollisionSetup.IsPointInsideAnyHouse(snapped, 2.0f))
                continue;

            if (playerTransform != null && Vector3.Distance(snapped, playerTransform.position) < Mathf.Max(20f, minSpawnDistanceFromPlayer))
                continue;

            spawnPos = snapped;
            return true;
        }

        return false;
    }

    public static void GetTierProbabilities(int playerLevel, bool isKeyMap, out float bossChance, out float mediumChance)
    {
        int clampedLv = Mathf.Clamp(playerLevel, 1, 50);
        float t = (clampedLv - 1) / 49f;

        // Cân bằng tới Max Level 50:
        // - Lv 1..7 ở map thường: chưa random Boss (0%), chỉ Normal & Medium nhẹ
        // - Từ Lv 8 trở lên (hoặc Map Chìa Khóa): tỉ lệ Boss & Medium tăng dần tới Lv 50
        if (clampedLv < 8 && !isKeyMap)
        {
            bossChance = 0f;
        }
        else
        {
            bossChance = Mathf.Lerp(0.02f, 0.24f, t) + (isKeyMap ? 0.07f : 0f);
        }

        mediumChance = Mathf.Lerp(0.12f, 0.48f, t) + (isKeyMap ? 0.06f : 0f);

        // Đảm bảo tổng tỉ lệ không vượt 0.90 để luôn giữ lại tối thiểu 10% Zombie Thường
        float totalHighTier = bossChance + mediumChance;
        if (totalHighTier > 0.90f)
        {
            float scale = 0.90f / totalHighTier;
            bossChance *= scale;
            mediumChance *= scale;
        }
    }

    private static ZombieType RollZombieTier(float bossChance, float mediumChance)
    {
        float roll = Random.value;
        if (roll < bossChance) return ZombieType.Boss;
        if (roll < bossChance + mediumChance) return ZombieType.Medium;
        return ZombieType.Normal;
    }

    private static bool IsKeyDifficultyMap(string sceneName)
    {
        if (!string.IsNullOrEmpty(sceneName))
        {
            string lower = sceneName.ToLowerInvariant();
            if (lower.Contains("map03") || lower.Contains("police") ||
                lower.Contains("map05") || lower.Contains("hospital") ||
                lower.Contains("map07") || lower.Contains("power") ||
                lower.Contains("map09") || lower.Contains("border") ||
                lower.Contains("map10") || lower.Contains("helipad"))
            {
                return true;
            }
        }

        if (WorldMapManager.Instance != null)
        {
            MapLocationData currentMap = WorldMapManager.Instance.GetCurrentMap();
            if (currentMap != null && !currentMap.isHome && !string.IsNullOrEmpty(currentMap.rewardKeyId))
            {
                return true;
            }
        }

        return false;
    }

    private ZombieAI CreateSpawnedZombie(
        Vector3 spawnPos,
        ZombieType tier,
        bool isKeyMap,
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
        ai.autoApplyTierStats = false; // Tự gọi ngay dưới để áp dụng cân bằng Key Map trước Start()
        ai.target = playerTransform;
        ai.playerHealth = playerHealth;
        ai.healthUIPrefab = cachedHealthUIPrefab;
        ai.defaultWorldItemPrefab = cachedWorldItemPrefab;
        ai.availableDropPool = cachedDropPool;
        ai.roamEntireMap = true;
        ai.constrainToTerrainBounds = true;

        ai.ApplyTierPreset(tier);

        // Map có chìa khóa (Map 3, 5, 7, 9, 10) tăng nhẹ độ cứng cáp và sát thương của zombie sinh ra
        if (isKeyMap)
        {
            ai.maxHealth = Mathf.RoundToInt(ai.maxHealth * 1.15f);
            ai.currentHealth = ai.maxHealth;
            ai.damageAmount = Mathf.RoundToInt(ai.damageAmount * 1.10f);
        }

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
            if (all[i] != null && all[i].currentHealth > 0) count++;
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
