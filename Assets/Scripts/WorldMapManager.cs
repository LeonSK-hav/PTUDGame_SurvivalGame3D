using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Quản lý danh sách Ngôi Nhà + 10 Map khám phá (mở khóa mỗi 5 Level từ Lv 5 -> Lv 50),
/// kiểm tra điều kiện mở khóa (Level + Keys) và xử lý di chuyển giữa các khu vực.
/// </summary>
public class WorldMapManager : MonoBehaviour
{
    public static WorldMapManager Instance { get; private set; }

    [Header("Map Catalog (Để trống sẽ tự tạo bộ 10 Map mặc định Lv 5 -> Lv 50)")]
    public List<MapLocationData> mapLocations = new List<MapLocationData>();
    [Tooltip("Số giờ trong ngày bị trừ/trôi qua mỗi lần đi map nhỏ và quay về nhà")]
    public float explorationTimeCostHours = 3f;

    public event Action<MapLocationData, bool> OnMapVisited;
    public event Action OnMapListUpdated;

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
            GameObject go = new GameObject("WorldMapManager");
            go.AddComponent<WorldMapManager>();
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

        EnsureDefaultMapsIfEmpty();
    }

    private void Start()
    {
        if (PlayerLevelSystem.Instance != null)
        {
            PlayerLevelSystem.Instance.OnLevelChanged += HandleLevelChanged;
        }
        SceneManager.sceneLoaded += HandleSceneLoaded;
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            if (PlayerLevelSystem.Instance != null)
            {
                PlayerLevelSystem.Instance.OnLevelChanged -= HandleLevelChanged;
            }
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            Instance = null;
        }
    }

    private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (PlayerLevelSystem.Instance != null)
        {
            PlayerLevelSystem.Instance.OnLevelChanged -= HandleLevelChanged;
            PlayerLevelSystem.Instance.OnLevelChanged += HandleLevelChanged;
        }
        OnMapListUpdated?.Invoke();
    }

    private void HandleLevelChanged(int newLevel)
    {
        OnMapListUpdated?.Invoke();
    }

    public bool IsInHome()
    {
        if (GameProgressManager.Instance == null) return true;
        return string.IsNullOrEmpty(GameProgressManager.Instance.currentMapId) ||
               GameProgressManager.Instance.currentMapId == "home";
    }

    public MapLocationData GetCurrentMap()
    {
        string id = GameProgressManager.Instance != null ? GameProgressManager.Instance.currentMapId : "home";
        return GetMapById(id);
    }

    public MapLocationData GetMapById(string mapId)
    {
        EnsureDefaultMapsIfEmpty();
        for (int i = 0; i < mapLocations.Count; i++)
        {
            if (mapLocations[i] != null && mapLocations[i].mapId == mapId)
            {
                return mapLocations[i];
            }
        }
        return null;
    }

    public bool IsMapUnlocked(MapLocationData map, out string lockReason)
    {
        lockReason = "";
        if (map == null) return false;
        if (map.isHome) return true;

        int playerLevel = PlayerLevelSystem.Instance != null ? PlayerLevelSystem.Instance.CurrentLevel : 1;
        if (playerLevel < map.requiredLevel)
        {
            lockReason = $"Yêu cầu Lv.{map.requiredLevel}";
            return false;
        }

        if (map.requiredKeyIds != null && map.requiredKeyIds.Count > 0 && GameProgressManager.Instance != null)
        {
            int missing = 0;
            foreach (string keyId in map.requiredKeyIds)
            {
                if (!GameProgressManager.Instance.HasKey(keyId)) missing++;
            }
            if (missing > 0)
            {
                lockReason = $"Thiếu {missing} Chìa Khóa";
                return false;
            }
        }

        return true;
    }

    public bool HasVisitedMap(string mapId)
    {
        if (GameProgressManager.Instance == null) return mapId == "home";
        return GameProgressManager.Instance.HasVisitedMap(mapId);
    }

    public bool CanTravelToMap(MapLocationData targetMap, bool allowReturnHomeFromExtraction, out string blockReason)
    {
        blockReason = "";
        if (targetMap == null) return false;

        if (!IsMapUnlocked(targetMap, out blockReason))
        {
            return false;
        }

        bool isCurrentlyOnExplorationMap = GameProgressManager.Instance != null && GameProgressManager.Instance.currentMapId != "home";
        if (targetMap.isHome && isCurrentlyOnExplorationMap && !allowReturnHomeFromExtraction)
        {
            blockReason = "Đang ở khu vực khám phá! Hãy tìm Cổng Thoát [E] trên map để trở về Nhà.";
            return false;
        }

        // Khóa đi khám phá map nếu hiện tại >= 14:00 (vì +3 tiếng sẽ chạm mốc 17:00)
        if (!targetMap.isHome)
        {
            float currentHour = DayAndNightCycle.CurrentHourOfDay;
            if (currentHour + explorationTimeCostHours >= 17f || currentHour < 5f)
            {
                int curH = Mathf.FloorToInt(currentHour);
                int curM = Mathf.FloorToInt((currentHour - curH) * 60f);
                blockReason = $"Hiện tại là {curH:00}:{curM:00} (sau 14:00, nếu đi 3 tiếng sẽ quá 17:00). Hãy ngủ qua ngày mới trước khi đi farm!";
                return false;
            }
        }

        return true;
    }

    public void TravelToMap(MapLocationData targetMap, bool allowReturnHomeFromExtraction = false)
    {
        if (targetMap == null) return;
        if (!CanTravelToMap(targetMap, allowReturnHomeFromExtraction, out string reason))
        {
            Debug.LogWarning($"[WorldMap] Không thể di chuyển tới {targetMap.mapName}: {reason}");
            return;
        }

        if (GameProgressManager.Instance == null)
        {
            GameObject gp = new GameObject("GameProgressManager");
            gp.AddComponent<GameProgressManager>();
        }

        if (GameProgressManager.Instance != null)
        {
            bool goingToExploreMap = !targetMap.isHome;
            GameProgressManager.Instance.CaptureCurrentState();
            GameProgressManager.Instance.currentMapId = targetMap.mapId;
            if (goingToExploreMap)
            {
                DayAndNightCycle.AdvanceSharedHours(explorationTimeCostHours);
            }
        }

        bool isFirstVisit = GameProgressManager.Instance != null &&
                            GameProgressManager.Instance.MarkMapVisited(targetMap.mapId);

        if (!string.IsNullOrEmpty(targetMap.sceneName) &&
            Application.CanStreamedLevelBeLoaded(targetMap.sceneName) &&
            targetMap.sceneName != SceneManager.GetActiveScene().name)
        {
            SceneManager.LoadScene(targetMap.sceneName);
        }

        OnMapVisited?.Invoke(targetMap, isFirstVisit);
        OnMapListUpdated?.Invoke();
    }

    public void ReturnHome()
    {
        MapLocationData home = GetMapById("home");
        if (home != null)
        {
            TravelToMap(home, allowReturnHomeFromExtraction: true);
        }
    }

    private void EnsureDefaultMapsIfEmpty()
    {
        if (mapLocations != null && mapLocations.Count > 0) return;
        mapLocations = new List<MapLocationData>();

        string homeScene = SceneManager.GetActiveScene().name;
        if (string.IsNullOrEmpty(homeScene)) homeScene = "Home";

        mapLocations.Add(CreateRuntimeMap("home", "Ngôi Nhà Trú Ẩn", true, homeScene, 1, null, "", 1, 0,
            new Vector2(0f, 0f), "Căn cứ an toàn cố định. Có Shop, Kho đồ và điểm nghỉ ngơi."));

        mapLocations.Add(CreateRuntimeMap("map_01", "1. Rừng Ngoại Ô", false, "Map01_Outskirts", 5, null, "", 1, 25,
            new Vector2(210f, 110f), "Khu rừng rìa thành phố. Zombie cấp thường, phù hợp làm quen chiến đấu và tìm tiếp tế."));

        mapLocations.Add(CreateRuntimeMap("map_02", "2. Trạm Xăng Hoang", false, "Map02_GasStation", 10, null, "", 2, 30,
            new Vector2(-210f, 110f), "Trạm xăng bị bỏ hoang. Xuất hiện Zombie Medium, có áo giáp và đạn Shotgun."));

        mapLocations.Add(CreateRuntimeMap("map_03", "3. Đồn Cảnh Sát Cũ", false, "Map03_Police", 15, null, "key_alpha", 2, 35,
            new Vector2(0f, 220f), "Cảnh báo Mini-Boss! Tiêu diệt Boss Cảnh Sát để thu thập Chìa Khóa #1 (Alpha)."));

        mapLocations.Add(CreateRuntimeMap("map_04", "4. Khu Dân Cư Tàn", false, "Map04_Suburbs", 20, null, "", 2, 40,
            new Vector2(360f, -10f), "Khu phố đổ nát. Nguồn mũ, giày tăng tốc độ và đạn dược."));

        mapLocations.Add(CreateRuntimeMap("map_05", "5. Bệnh Viện Dã Chiến", false, "Map05_Hospital", 25, null, "key_beta", 3, 45,
            new Vector2(-360f, -10f), "Cảnh báo Boss Y Tế! Nhiều thuốc hồi máu và giữ Chìa Khóa #2 (Beta)."));

        mapLocations.Add(CreateRuntimeMap("map_06", "6. Kho Quân Sự", false, "Map06_Military", 30, null, "", 3, 45,
            new Vector2(240f, -155f), "Kho vũ khí quân đội bỏ lại. Nguồn đạn Sniper / Rifle dồi dào."));

        mapLocations.Add(CreateRuntimeMap("map_07", "7. Nhà Máy Điện", false, "Map07_PowerPlant", 35, null, "key_gamma", 3, 50,
            new Vector2(-240f, -155f), "Cảnh báo Boss Kỹ Sư! Hạ Boss để lấy Chìa Khóa #3 (Gamma)."));

        mapLocations.Add(CreateRuntimeMap("map_08", "8. Khu Công Nghiệp", false, "Map08_Industrial", 40, null, "", 3, 55,
            new Vector2(440f, 175f), "Mật độ zombie dày đặc, nguồn cày EXP nhanh nhất trước ngưỡng Lv 50."));

        mapLocations.Add(CreateRuntimeMap("map_09", "9. Trạm Biên Giới", false, "Map09_Border", 45, null, "key_master", 3, 60,
            new Vector2(-440f, 175f), "Cảnh báo Boss Chỉ Huy! Trạm gác cuối cùng giữ Chìa Khóa #4 (Master)."));

        mapLocations.Add(CreateRuntimeMap("map_10", "10. Bãi Đáp Di Tản", false, "Map10_Helipad", 50,
            new[] { "key_alpha", "key_beta", "key_gamma", "key_master" }, "key_ignition", 3, 60,
            new Vector2(0f, -265f), "Khu vực cuối cùng (Lv 50 + 4 Chìa Khóa). Hạ Boss Cuối lấy Chìa Khóa #5 để thoát hiểm!"));
    }

    private MapLocationData CreateRuntimeMap(
        string id, string title, bool home, string scene, int reqLvl,
        string[] reqKeys, string rewardKey, int loot, int mins, Vector2 pos, string desc)
    {
        MapLocationData data = ScriptableObject.CreateInstance<MapLocationData>();
        data.mapId = id;
        data.mapName = title;
        data.isHome = home;
        data.sceneName = scene;
        data.requiredLevel = reqLvl;
        if (reqKeys != null) data.requiredKeyIds.AddRange(reqKeys);
        data.rewardKeyId = rewardKey;
        data.lootTier = loot;
        data.travelMinutesInGame = mins;
        data.mapPosition = pos;
        data.description = desc;
        return data;
    }
}
