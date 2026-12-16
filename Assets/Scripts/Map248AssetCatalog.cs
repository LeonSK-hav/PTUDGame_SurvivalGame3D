using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Kho Prefab & ItemData phục vụ dựng hoàn chỉnh 3 Map chưa hoàn thiện:
/// - Map 2: Trạm Xăng Bỏ Hoang (nhiều thùng tiếp tế, Áo/Quần bảo hộ, đạn Shotgun)
/// - Map 4: Khu Dân Cư Hoang Tàn (ngõ hẹp phục kích, Mũ/Giày Defense & Agility)
/// - Map 8: Khu Công Nghiệp Độc Hại (nhà máy, bồn hóa chất, đường ống, Đạn hạng nặng)
/// </summary>
[CreateAssetMenu(fileName = "Map248AssetCatalog", menuName = "SurvivalGame/Map 2 4 8 Asset Catalog")]
public class Map248AssetCatalog : ScriptableObject
{
    public const string ResourcesPath = "Map248AssetCatalog";

    [Header("World Item Prefab")]
    public GameObject worldItemPrefab;

    [Header("Gas Station Prefabs (Map 2)")]
    public GameObject slabFloor;
    public GameObject slabRoof;
    public GameObject slabCeiling;
    public GameObject wallStraight;
    public GameObject wallWindow;
    public GameObject wallDoor;
    public GameObject wallColumn;
    public GameObject pavementStraight;
    public GameObject pavementCorner;
    public GameObject shopCounter;
    public GameObject shelf;
    public GameObject iceFreezer;
    public GameObject cashRegister;
    public GameObject gasLamp;
    public GameObject foodCan;
    public GameObject sodaCan;
    public GameObject waterBottle;

    [Header("Suburbs / Town Houses (Map 4)")]
    public GameObject house01a;
    public GameObject house02a;
    public GameObject house03a;
    public GameObject house03b;
    public GameObject house03c;
    public GameObject admin01a;
    public GameObject admin01c;
    public GameObject convenience01a;
    public GameObject shed03b;
    public GameObject pentHouse01a;
    public GameObject roadCobble;
    public GameObject roadCobbleCorner;
    public GameObject roadIsland;
    public GameObject asphaltLarge;
    public GameObject asphaltSmall;
    public GameObject roadBarrier;
    public GameObject roadBollard;
    public GameObject roadTire;

    [Header("Industrial Prefabs (Map 8)")]
    public GameObject heavyFurnace;
    public GameObject warehouse1;
    public GameObject silo1;
    public GameObject tankHorizontal1;
    public GameObject forklift;
    public GameObject palletInd;
    public GameObject catwalk2x2;
    public GameObject catwalkJunction;
    public GameObject catwalkSupport2m;
    public GameObject railingDual;
    public GameObject pipe4m;
    public GameObject pipe2m;
    public GameObject pipeValve;
    public GameObject pipeCorner;
    public GameObject roadStraight;
    public GameObject roadJunction;
    public GameObject roadCorner;
    public GameObject terrainConcrete;

    [Header("TowerPack Buildings (Map 4 & Map 8)")]
    public GameObject tower1;
    public GameObject tower4;
    public GameObject tower5;
    public GameObject tower6;
    public GameObject tower7;
    public GameObject tower8;
    public GameObject tower9;
    public GameObject tower10;

    [Header("Survival & Military Props")]
    public GameObject barrelClosed;
    public GameObject barrelOpen;
    public GameObject canister;
    public GameObject gasCylinder1;
    public GameObject gasCylinder2;
    public GameObject pallet1;
    public GameObject pallet3;
    public GameObject tentA;
    public GameObject assembledTentA;
    public GameObject bonfire;
    public GameObject workbench;
    public GameObject scrapMetal1;
    public GameObject scrapMetal2;
    public GameObject cement01;
    public GameObject woods02;
    public GameObject hummer003;
    public GameObject tank006;
    public GameObject generator004;
    public GameObject barrel005;
    public GameObject barrier004;
    public GameObject barrier008;
    public GameObject barrier015;
    public GameObject box003;
    public GameObject box005;
    public GameObject box022;
    public GameObject hedgehog001;
    public GameObject tires001;
    public GameObject tent002;
    public GameObject tower003;

    [Header("Trash & Atmosphere")]
    public GameObject trashBin;
    public GameObject trashCart;
    public GameObject trashCartOpened;
    public GameObject trashBag;
    public GameObject trashBagSpilled;
    public GameObject trashGroup1;
    public GameObject trashGroup5;
    public GameObject trashGroup9;
    public GameObject trashPile1;
    public GameObject trashPile2;
    public GameObject stain1;
    public GameObject stain2;
    public GameObject flies;

    [Header("Nature & Foliage")]
    public GameObject pine;
    public GameObject sawtoothOak;
    public GameObject planeTree;
    public GameObject ginkgoWood;
    public GameObject cherryBlossom;
    public GameObject japaneseCedar;
    public GameObject japaneseCypress;
    public GameObject littleBamboo;
    public GameObject decayedWoodC;
    public GameObject decayedWoodD;
    public GameObject decayedWoodE;
    public GameObject rockA;
    public GameObject rockB;
    public GameObject rockC;
    public GameObject rockD;
    public GameObject bushA;
    public GameObject bushB;
    public GameObject bushDryA;
    public GameObject fernA;
    public GameObject grassA;
    public GameObject grassDryA;
    public GameObject heatherA;

    [Header("Loot Items - Map 2 (Áo/Quần, Đạn Shotgun)")]
    public List<ItemData> map2Shirts = new List<ItemData>();
    public List<ItemData> map2Pants = new List<ItemData>();
    public List<ItemData> map2ShotgunAmmo = new List<ItemData>();
    public List<ItemData> map2Weapons = new List<ItemData>();
    public List<ItemData> map2Food = new List<ItemData>();

    [Header("Loot Items - Map 4 (Mũ/Giày Defense & Agility)")]
    public List<ItemData> map4Helmets = new List<ItemData>();
    public List<ItemData> map4Boots = new List<ItemData>();
    public List<ItemData> map4Supplies = new List<ItemData>();

    [Header("Loot Items - Map 8 (Đạn Hạng Nặng & Vũ Khí Cao)")]
    public List<ItemData> map8HeavyAmmo = new List<ItemData>();
    public List<ItemData> map8HeavyWeapons = new List<ItemData>();
    public List<ItemData> map8Supplies = new List<ItemData>();

    private static Map248AssetCatalog cachedCatalog;

    public static Map248AssetCatalog Load()
    {
        if (cachedCatalog == null)
        {
            cachedCatalog = Resources.Load<Map248AssetCatalog>(ResourcesPath);
        }
        return cachedCatalog;
    }

    public static void ClearCache()
    {
        cachedCatalog = null;
    }
}

/// <summary>
/// Tự động dựng hoàn chỉnh 3 bản đồ Map 2, Map 4, Map 8 bằng toàn bộ tài nguyên thật của dự án
/// khi Scene được load (Runtime) hoặc khi chạy từ công cụ Editor.
/// </summary>
public static class Map248RichEnvironmentBuilder
{
    public const string BuiltMarkerName = "RichEnv_Built_Map248";

    // Tắt tự động dựng map & trồng cây rìa khi vào game để giữ nguyên 100% map do bạn tự xây dựng trong Editor.
    public static bool EnableRuntimeAutoBuild = false;

    private static void RegisterRuntimeHook()
    {
        if (!EnableRuntimeAutoBuild) return;
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        TryBuildSceneAtRuntime(SceneManager.GetActiveScene());
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        TryBuildSceneAtRuntime(scene);
    }

    private static void TryBuildSceneAtRuntime(Scene scene)
    {
        if (!scene.IsValid() || !scene.isLoaded || scene.name == "StartScene")
            return;

        bool builtRichMap = false;
        if (IsTargetMap(scene.name))
        {
            builtRichMap = BuildMapIfNeeded(scene, forceRebuild: false);
        }

        bool addedPerimeterTrees = EnsurePerimeterBorderTreesForScene(scene, Map248AssetCatalog.Load(), forceRebuild: false);

        if (builtRichMap || addedPerimeterTrees)
        {
            // Gắn va chạm + NavMeshObstacle + vùng cấm nhà ngay sau khi dựng môi trường & hàng cây 4 rìa
            EnvironmentCollisionSetup.ApplyCollisionsToScene(scene);
        }
    }

    public static bool IsTargetMap(string sceneName)
    {
        if (string.IsNullOrEmpty(sceneName)) return false;
        string lower = sceneName.ToLowerInvariant();
        return lower.Contains("map02") || lower.Contains("gas") ||
               lower.Contains("map04") || lower.Contains("suburbs") ||
               lower.Contains("map08") || lower.Contains("industrial");
    }

    public static bool BuildMapIfNeeded(Scene scene, bool forceRebuild)
    {
        if (!scene.IsValid() || !scene.isLoaded || !IsTargetMap(scene.name))
            return false;

        Map248AssetCatalog cat = Map248AssetCatalog.Load();
        if (cat == null)
        {
            Debug.LogWarning("[Map248Builder] Chưa tìm thấy Resources/Map248AssetCatalog.asset.");
            return false;
        }

        if (!forceRebuild && FindObjectInSceneByName(scene, BuiltMarkerName) != null)
            return false;

        Transform mapRoot = FindOrCreateMapRoot(scene);
        ClearPlaceholderEnvironmentAndLoot(scene, mapRoot);

        GameObject envRoot = new GameObject("Environment");
        envRoot.transform.SetParent(mapRoot, false);

        GameObject lootRoot = new GameObject("Loot_Thematic");
        lootRoot.transform.SetParent(mapRoot, false);

        GameObject marker = new GameObject(BuiltMarkerName);
        marker.transform.SetParent(mapRoot, false);

        string lower = scene.name.ToLowerInvariant();
        if (lower.Contains("map02") || lower.Contains("gas"))
        {
            BuildMap02GasStation(cat, envRoot.transform, lootRoot.transform);
        }
        else if (lower.Contains("map04") || lower.Contains("suburbs"))
        {
            BuildMap04Suburbs(cat, envRoot.transform, lootRoot.transform);
        }
        else if (lower.Contains("map08") || lower.Contains("industrial"))
        {
            BuildMap08Industrial(cat, envRoot.transform, lootRoot.transform);
        }

        return true;
    }

    private static Transform FindOrCreateMapRoot(Scene scene)
    {
        string targetName = $"Map_{scene.name}";
        GameObject[] roots = scene.GetRootGameObjects();
        for (int i = 0; i < roots.Length; i++)
        {
            if (roots[i].name == targetName || roots[i].name.StartsWith("Map_"))
                return roots[i].transform;
        }

        GameObject created = new GameObject(targetName);
        SceneManager.MoveGameObjectToScene(created, scene);
        return created.transform;
    }

    private static GameObject FindObjectInSceneByName(Scene scene, string objName)
    {
        GameObject[] roots = scene.GetRootGameObjects();
        for (int i = 0; i < roots.Length; i++)
        {
            Transform found = FindChildRecursive(roots[i].transform, objName);
            if (found != null) return found.gameObject;
        }
        return null;
    }

    private static Transform FindChildRecursive(Transform parent, string name)
    {
        if (parent.name == name) return parent;
        for (int i = 0; i < parent.childCount; i++)
        {
            Transform res = FindChildRecursive(parent.GetChild(i), name);
            if (res != null) return res;
        }
        return null;
    }

    private static void ClearPlaceholderEnvironmentAndLoot(Scene scene, Transform mapRoot)
    {
        // Xóa marker & môi trường cũ (không chạm Terrain, Border_*, Player, ExtractionPoint_Home, Zombies)
        string[] clearNames = { BuiltMarkerName, "Environment", "Loot_Thematic" };
        for (int n = 0; n < clearNames.Length; n++)
        {
            GameObject existing = FindObjectInSceneByName(scene, clearNames[n]);
            while (existing != null)
            {
                DestroySafe(existing);
                existing = FindObjectInSceneByName(scene, clearNames[n]);
            }
        }

        // Dọn WorldItem cũ ngẫu nhiên trong Map để thay bằng bộ Loot chuẩn theo bảng thiết kế
        WorldItem[] oldItems = Object.FindObjectsByType<WorldItem>(FindObjectsSortMode.None);
        for (int i = 0; i < oldItems.Length; i++)
        {
            if (oldItems[i] != null && oldItems[i].gameObject.scene == scene)
            {
                DestroySafe(oldItems[i].gameObject);
            }
        }
    }

    #region Map 2: Trạm Xăng Bỏ Hoang (Nhiều thùng tiếp tế | Áo/Quần bảo hộ, đạn Shotgun)

    private static void BuildMap02GasStation(Map248AssetCatalog cat, Transform envRoot, Transform lootRoot)
    {
        Random.InitState(2026);
        Transform roads = CreateGroup("Roads", envRoot);
        Transform station = CreateGroup("GasStation_Complex", envRoot);
        Transform supplies = CreateGroup("SupplyCrates_And_Vehicles", envRoot);
        Transform nature = CreateGroup("Nature_And_Debris", envRoot);

        // 1. Trục đường nhựa xuyên trạm xăng (từ khu vực spawn đi qua trung tâm lên phía Bắc)
        float roadStep = MeasurePrefabSize(cat.roadStraight, new Vector3(6f, 0.2f, 8f)).z;
        roadStep = Mathf.Clamp(roadStep, 5f, 16f);
        for (float z = -58f; z <= 58f; z += roadStep)
        {
            if (Mathf.Abs(z - 12f) < roadStep * 0.5f)
            {
                PlaceGround(cat.roadJunction ?? cat.roadStraight, roads, -2f, z, 0f, 1f, 0.03f);
            }
            else
            {
                PlaceGround(cat.roadStraight, roads, -2f, z, 0f, 1f, 0.03f);
            }
        }
        for (float x = -54f; x <= 54f; x += roadStep)
        {
            if (Mathf.Abs(x + 2f) < roadStep * 0.6f) continue;
            PlaceGround(cat.roadStraight, roads, x, 12f, 90f, 1f, 0.03f);
        }

        // 2. Cửa hàng Trạm Xăng (GasStation Prefabs) tại (x = 18, z = 12)
        BuildModularGasStationStore(cat, station, new Vector3(18f, 0f, 12f));

        // Khu trụ bơm xăng & bồn nhiên liệu có mái che ngay mặt đường (x = 7, z = 2)
        BuildFuelCanopyAndTanks(cat, station, new Vector3(7f, 0f, -2f));

        // 3. Cụm bồn xăng công nghiệp & xe bỏ hoang bên cạnh trạm xăng
        PlaceGround(cat.tankHorizontal1, supplies, 32f, 22f, 90f, 1.3f);
        PlaceGround(cat.tankHorizontal1, supplies, 32f, 29f, 90f, 1.3f);
        PlaceGround(cat.silo1, supplies, 36f, 8f, 0f, 1.15f);
        PlaceGround(cat.hummer003, supplies, 4f, -14f, 35f, 1.0f);
        PlaceGround(cat.hummer003, supplies, -14f, 24f, -125f, 1.0f);
        PlaceGround(cat.forklift, supplies, 28f, -4f, -40f, 1.0f);
        PlaceGround(cat.generator004, supplies, 26f, 22f, 0f, 1.0f);

        // 4. NHIỀU THÙNG TIẾP TẾ & KHO BÃI (đặc trưng của Map 2!)
        Vector3[] supplyClusters =
        {
            new Vector3(11f, 0f, -12f),
            new Vector3(24f, 0f, -10f),
            new Vector3(-16f, 0f, -6f),
            new Vector3(-24f, 0f, 18f),
            new Vector3(8f, 0f, 32f),
            new Vector3(-12f, 0f, 38f),
            new Vector3(32f, 0f, -24f),
            new Vector3(-34f, 0f, -18f),
            new Vector3(22f, 0f, 38f),
            new Vector3(-36f, 0f, 36f)
        };

        GameObject[] supplyPrefabs =
        {
            cat.barrelClosed, cat.barrelOpen, cat.canister, cat.gasCylinder1, cat.gasCylinder2,
            cat.pallet1, cat.pallet3, cat.box003, cat.box005, cat.box022, cat.barrel005
        };

        for (int c = 0; c < supplyClusters.Length; c++)
        {
            Vector3 center = supplyClusters[c];
            if (IsNearPlayerSpawn(center.x, center.z)) continue;

            PlaceGround(cat.pallet1 ?? cat.pallet3, supplies, center.x, center.z, Random.Range(0f, 180f));
            for (int k = 0; k < 5; k++)
            {
                GameObject prop = PickNonNull(supplyPrefabs);
                if (prop == null) continue;
                float ox = Random.Range(-3.2f, 3.2f);
                float oz = Random.Range(-3.2f, 3.2f);
                PlaceGround(prop, supplies, center.x + ox, center.z + oz, Random.Range(0f, 360f));
            }

            // Đặt vật phẩm tiếp tế (Áo/Quần bảo hộ & Đạn Shotgun) cạnh mỗi cụm thùng tiếp tế
            if (c % 2 == 0)
            {
                SpawnLootFromList(cat.worldItemPrefab, cat.map2ShotgunAmmo, lootRoot, center + new Vector3(1.2f, 0.5f, 0f), 12);
                SpawnLootFromList(cat.worldItemPrefab, cat.map2Shirts, lootRoot, center + new Vector3(-1.2f, 0.5f, 0.8f), 1);
            }
            else
            {
                SpawnLootFromList(cat.worldItemPrefab, cat.map2Pants, lootRoot, center + new Vector3(0.8f, 0.5f, -1.1f), 1);
                SpawnLootFromList(cat.worldItemPrefab, cat.map2Food, lootRoot, center + new Vector3(-0.9f, 0.5f, 0.9f), 1);
            }
        }

        // Thùng tiếp tế & vũ khí hiếm trong/gần Cửa hàng Trạm Xăng
        SpawnLootFromList(cat.worldItemPrefab, cat.map2Weapons, lootRoot, new Vector3(17f, 0.7f, 12f), 1);
        SpawnLootFromList(cat.worldItemPrefab, cat.map2ShotgunAmmo, lootRoot, new Vector3(19f, 0.7f, 10f), 16);
        SpawnLootFromList(cat.worldItemPrefab, cat.map2Shirts, lootRoot, new Vector3(7f, 0.7f, -2f), 1);
        SpawnLootFromList(cat.worldItemPrefab, cat.map2Pants, lootRoot, new Vector3(9f, 0.7f, -2f), 1);

        // Trại nhỏ của người sống sót bỏ lại & chướng ngại vật ven đường
        PlaceGround(cat.assembledTentA ?? cat.tentA, supplies, -26f, -28f, 30f);
        PlaceGround(cat.bonfire, supplies, -23f, -25f, 0f);
        PlaceGround(cat.workbench, supplies, -29f, -25f, 45f);
        PlaceGround(cat.roadBarrier ?? cat.barrier004, supplies, -4f, -24f, 15f);
        PlaceGround(cat.roadBarrier ?? cat.barrier008, supplies, 2f, 24f, -10f);
        PlaceGround(cat.trashCart ?? cat.trashBin, supplies, 13f, 19f, 0f);
        PlaceGround(cat.trashGroup1 ?? cat.trashPile1, supplies, 11f, 20f, 35f);

        // 5. Cây cối ngoại ô, đá, cỏ mọc hoang quanh rìa
        ScatterNature(cat, nature, new[] { cat.pine, cat.sawtoothOak, cat.planeTree }, 42, minDistFromCenterRoad: 12f);
        ScatterSmallProps(cat, nature, new[] { cat.rockA, cat.rockB, cat.rockC, cat.bushA, cat.bushDryA, cat.grassDryA, cat.trashBag, cat.roadTire }, 55);
    }

    private static void BuildModularGasStationStore(Map248AssetCatalog cat, Transform parent, Vector3 origin)
    {
        float slabSize = MeasurePrefabSize(cat.slabFloor, new Vector3(4f, 0.2f, 4f)).x;
        slabSize = Mathf.Clamp(slabSize, 2.5f, 6f);
        float wallH = MeasurePrefabSize(cat.wallStraight, new Vector3(4f, 3.5f, 0.4f)).y;
        wallH = Mathf.Clamp(wallH, 2.8f, 5f);

        // Lưới sàn 3x2 (rộng 3 ô, sâu 2 ô)
        for (int ix = -1; ix <= 1; ix++)
        {
            for (int iz = 0; iz <= 1; iz++)
            {
                float wx = origin.x + ix * slabSize;
                float wz = origin.z + iz * slabSize;
                PlaceGround(cat.slabFloor, parent, wx, wz, 0f, 1f, 0.02f);
                PlaceAtHeight(cat.slabRoof ?? cat.slabCeiling, parent, wx, wallH + 0.1f, wz, 0f, 1f);
            }
        }

        // Tường sau & 2 tường bên
        for (int ix = -1; ix <= 1; ix++)
        {
            PlaceGround(cat.wallStraight, parent, origin.x + ix * slabSize, origin.z + 1.5f * slabSize, 0f);
            // Mặt trước: ô giữa có cửa ra vào, 2 bên là tường kính
            GameObject frontPiece = ix == 0 ? (cat.wallDoor ?? cat.wallStraight) : (cat.wallWindow ?? cat.wallStraight);
            PlaceGround(frontPiece, parent, origin.x + ix * slabSize, origin.z - 0.5f * slabSize, 0f);
        }

        for (int iz = 0; iz <= 1; iz++)
        {
            float wz = origin.z + iz * slabSize;
            PlaceGround(cat.wallWindow ?? cat.wallStraight, parent, origin.x - 1.5f * slabSize, wz, 90f);
            PlaceGround(cat.wallStraight, parent, origin.x + 1.5f * slabSize, wz, 90f);
        }

        // Nội thất cửa hàng tiện lợi trạm xăng
        PlaceGround(cat.shopCounter, parent, origin.x - slabSize * 0.6f, origin.z + slabSize * 0.8f, 0f);
        PlaceGround(cat.cashRegister, parent, origin.x - slabSize * 0.6f, origin.z + slabSize * 0.8f, 0f, 1f, 0.9f);
        PlaceGround(cat.shelf, parent, origin.x + slabSize * 0.8f, origin.z + slabSize * 0.9f, 90f);
        PlaceGround(cat.shelf, parent, origin.x + slabSize * 0.8f, origin.z + slabSize * 0.1f, 90f);
        PlaceGround(cat.iceFreezer, parent, origin.x - slabSize * 1.1f, origin.z - slabSize * 0.8f, 0f);
        PlaceGround(cat.gasLamp, parent, origin.x, origin.z - slabSize * 0.9f, 0f);
    }

    private static void BuildFuelCanopyAndTanks(Map248AssetCatalog cat, Transform parent, Vector3 origin)
    {
        float slabSize = MeasurePrefabSize(cat.slabCeiling ?? cat.slabRoof, new Vector3(4f, 0.3f, 4f)).x;
        slabSize = Mathf.Clamp(slabSize, 2.5f, 6f);

        for (int ix = 0; ix <= 1; ix++)
        {
            for (int iz = 0; iz <= 1; iz++)
            {
                float wx = origin.x + (ix - 0.5f) * slabSize;
                float wz = origin.z + (iz - 0.5f) * slabSize;
                PlaceGround(cat.pavementStraight ?? cat.slabFloor, parent, wx, wz, 0f, 1f, 0.02f);
                PlaceAtHeight(cat.slabCeiling ?? cat.slabRoof, parent, wx, 3.8f, wz, 0f, 1f);
            }
        }

        // 4 cột đỡ mái che trạm xăng
        PlaceGround(cat.wallColumn, parent, origin.x - slabSize * 0.8f, origin.z - slabSize * 0.8f, 0f);
        PlaceGround(cat.wallColumn, parent, origin.x + slabSize * 0.8f, origin.z - slabSize * 0.8f, 0f);
        PlaceGround(cat.wallColumn, parent, origin.x - slabSize * 0.8f, origin.z + slabSize * 0.8f, 0f);
        PlaceGround(cat.wallColumn, parent, origin.x + slabSize * 0.8f, origin.z + slabSize * 0.8f, 0f);

        // Các trụ tiếp tế nhiên liệu / bình khí giữa mái che
        PlaceGround(cat.gasCylinder1 ?? cat.canister, parent, origin.x - 1.2f, origin.z, 0f, 1.3f);
        PlaceGround(cat.gasCylinder2 ?? cat.canister, parent, origin.x + 1.2f, origin.z, 0f, 1.3f);
        PlaceGround(cat.gasLamp, parent, origin.x, origin.z + slabSize, 0f);
    }

    #endregion

    #region Map 4: Khu Dân Cư Hoang Tàn (Ngõ hẹp, nhiều zombie phục kích | Mũ/Giày Defense & Agility)

    private static void BuildMap04Suburbs(Map248AssetCatalog cat, Transform envRoot, Transform lootRoot)
    {
        Random.InitState(4040);
        Transform roads = CreateGroup("Town_Roads_And_Alleys", envRoot);
        Transform houses = CreateGroup("Suburb_Houses_NarrowAlleys", envRoot);
        Transform cover = CreateGroup("Ambush_Barricades_And_Trash", envRoot);
        Transform nature = CreateGroup("Overgrown_Trees_And_Weeds", envRoot);

        // 1. Hai trục phố chính & ngã tư tạo mạng lưới ngõ hẹp phục kích
        float tileStep = MeasurePrefabSize(cat.asphaltLarge ?? cat.roadCobble, new Vector3(8f, 0.2f, 8f)).x;
        tileStep = Mathf.Clamp(tileStep, 5f, 14f);

        for (float z = -54f; z <= 54f; z += tileStep)
        {
            PlaceGround(cat.asphaltLarge ?? cat.roadCobble, roads, 0f, z, 0f, 1f, 0.03f);
        }
        for (float x = -54f; x <= 54f; x += tileStep)
        {
            if (Mathf.Abs(x) < tileStep * 0.6f) continue;
            PlaceGround(cat.asphaltLarge ?? cat.roadCobble, roads, x, 0f, 90f, 1f, 0.03f);
            PlaceGround(cat.roadCobble ?? cat.asphaltSmall, roads, x, 26f, 90f, 1f, 0.03f);
        }

        // 2. Dãy nhà dân san sát tạo thành NGÕ HẸP (cách nhau 3.6m - 4.2m vừa đủ chạy qua nhưng rất dễ bị zombie phục kích)
        GameObject[] housePrefabs =
        {
            cat.house01a, cat.house02a, cat.house03a, cat.house03b, cat.house03c,
            cat.convenience01a, cat.admin01a, cat.admin01c, cat.shed03b, cat.pentHouse01a
        };

        // Khu Tây Nam, Tây Bắc, Đông Nam, Đông Bắc: mỗi khu xếp 3-4 nhà sát nhau tạo các con ngõ hẹp xen kẽ
        Vector4[] houseSlots =
        {
            // Cụm phố Tây Bắc (ngõ hẹp dọc/ngang quanh x = -22..-42, z = 12..42)
            new Vector4(-16f, 12f, 90f, 0),
            new Vector4(-30f, 12f, 90f, 1),
            new Vector4(-44f, 13f, 90f, 2),
            new Vector4(-17f, 38f, -90f, 3),
            new Vector4(-32f, 39f, -90f, 4),
            new Vector4(-46f, 38f, 180f, 5),

            // Cụm phố Đông Bắc (ngõ hẹp quanh x = 16..46, z = 12..42)
            new Vector4(16f, 12f, -90f, 6),
            new Vector4(31f, 13f, -90f, 0),
            new Vector4(45f, 12f, 180f, 7),
            new Vector4(17f, 38f, 90f, 2),
            new Vector4(32f, 39f, 90f, 3),
            new Vector4(46f, 38f, 0f, 8),

            // Cụm phố Đông Nam & Tây Nam (giữ khoảng trống an toàn cho Player spawn ở (0, -46))
            new Vector4(-24f, -14f, 0f, 1),
            new Vector4(-38f, -14f, 0f, 4),
            new Vector4(-26f, -32f, 180f, 9),
            new Vector4(-42f, -32f, 90f, 5),
            new Vector4(22f, -14f, 180f, 2),
            new Vector4(36f, -14f, 180f, 6),
            new Vector4(24f, -32f, 0f, 7),
            new Vector4(40f, -32f, -90f, 0)
        };

        for (int i = 0; i < houseSlots.Length; i++)
        {
            Vector4 slot = houseSlots[i];
            if (IsNearPlayerSpawn(slot.x, slot.y)) continue;

            GameObject prefab = housePrefabs[Mathf.Abs((int)slot.w) % housePrefabs.Length] ?? PickNonNull(housePrefabs);
            if (prefab == null) continue;
            PlaceGround(prefab, houses, slot.x, slot.y, slot.z);

            // Giấu Mũ & Giày (Defense & Agility) trong các ngõ hẹp & trước hiên nhà để khuyến khích khám phá ngõ
            if (i % 3 == 0)
            {
                SpawnLootFromList(cat.worldItemPrefab, cat.map4Helmets, lootRoot, new Vector3(slot.x + 5.5f, 0.5f, slot.y + 3.5f), 1);
            }
            else if (i % 3 == 1)
            {
                SpawnLootFromList(cat.worldItemPrefab, cat.map4Boots, lootRoot, new Vector3(slot.x - 5.5f, 0.5f, slot.y - 3.5f), 1);
            }
            else
            {
                SpawnLootFromList(cat.worldItemPrefab, cat.map4Supplies, lootRoot, new Vector3(slot.x, 0.5f, slot.y + 6.5f), 8);
            }
        }

        // Đặt thêm vài tòa nhà cao tầng hoang tàn ở 4 góc rìa khu dân cư (TowerPack)
        PlaceGround(cat.tower6, houses, -54f, 52f, 45f, 1f);
        PlaceGround(cat.tower9, houses, 54f, 52f, -45f, 1f);
        PlaceGround(cat.tower10, houses, 54f, -48f, -135f, 1f);

        // 3. Chướng ngại vật, thùng rác, xe chắn ngõ hẹp (vừa tạo không khí tàn phá vừa tạo góc khuất phục kích)
        GameObject[] alleyClutter =
        {
            cat.roadBarrier, cat.barrier004, cat.barrier008, cat.tires001, cat.roadTire,
            cat.trashBin, cat.trashCartOpened, cat.trashBagSpilled, cat.trashGroup1,
            cat.trashGroup5, cat.trashPile1, cat.pallet1, cat.woods02, cat.box005
        };

        for (int i = 0; i < 42; i++)
        {
            float px = Random.Range(-48f, 48f);
            float pz = Random.Range(-40f, 48f);
            if (IsNearPlayerSpawn(px, pz)) continue;
            GameObject prop = PickNonNull(alleyClutter);
            if (prop != null)
            {
                PlaceGround(prop, cover, px, pz, Random.Range(0f, 360f));
            }
        }

        PlaceGround(cat.hummer003, cover, 4f, -18f, 70f);
        PlaceGround(cat.hummer003, cover, -6f, 22f, -105f);
        PlaceGround(cat.gasLamp, cover, -7f, -10f, 0f);
        PlaceGround(cat.gasLamp, cover, 7f, 14f, 180f);
        PlaceGround(cat.gasLamp, cover, -7f, 34f, 0f);

        // 4. Cây mọc xen kẽ khu dân cư bỏ hoang
        ScatterNature(cat, nature, new[] { cat.cherryBlossom, cat.planeTree, cat.ginkgoWood, cat.japaneseCedar, cat.littleBamboo }, 34, 8f);
        ScatterSmallProps(cat, nature, new[] { cat.fernA, cat.grassA, cat.heatherA, cat.rockA, cat.rockB, cat.flies }, 55);
    }

    #endregion

    #region Map 8: Khu Công Nghiệp Độc Hại (Mật độ Zombie dày đặc cày Lv | EXP cao + Đạn hạng nặng)

    private static void BuildMap08Industrial(Map248AssetCatalog cat, Transform envRoot, Transform lootRoot)
    {
        Random.InitState(8080);
        Transform roads = CreateGroup("Industrial_Roads", envRoot);
        Transform plants = CreateGroup("Factories_Silos_Pipes", envRoot);
        Transform toxic = CreateGroup("ToxicBarrels_And_Military", envRoot);
        Transform nature = CreateGroup("DeadTrees_And_Wasteland", envRoot);

        // Bật sương mù xanh lục độc hại dịu nhẹ tạo đúng chất "Khu Công Nghiệp Độc Hại"
        RenderSettings.fog = true;
        RenderSettings.fogColor = new Color(0.28f, 0.36f, 0.24f);
        RenderSettings.fogDensity = 0.0085f;

        // 1. Đường bê tông / nhựa khu công nghiệp dạng chữ thập rộng rãi để kiting đàn Zombie dày đặc
        float roadStep = MeasurePrefabSize(cat.roadStraight, new Vector3(6f, 0.2f, 8f)).z;
        roadStep = Mathf.Clamp(roadStep, 5f, 16f);

        for (float z = -56f; z <= 56f; z += roadStep)
        {
            PlaceGround(Mathf.Abs(z) < roadStep * 0.6f ? (cat.roadJunction ?? cat.roadStraight) : cat.roadStraight, roads, 0f, z, 0f, 1f, 0.03f);
        }
        for (float x = -56f; x <= 56f; x += roadStep)
        {
            if (Mathf.Abs(x) < roadStep * 0.6f) continue;
            PlaceGround(cat.roadStraight, roads, x, 0f, 90f, 1f, 0.03f);
            PlaceGround(cat.roadStraight, roads, x, 28f, 90f, 1f, 0.03f);
        }

        // 2. Tổ hợp Lò nung, Nhà xưởng, Silo & Bồn chứa chất độc (Tyuris + TowerPack)
        PlaceGround(cat.heavyFurnace, plants, -24f, 16f, 90f, 1.35f);
        PlaceGround(cat.heavyFurnace, plants, 24f, -14f, -90f, 1.35f);
        PlaceGround(cat.warehouse1, plants, 26f, 16f, -90f, 1.25f);
        PlaceGround(cat.warehouse1, plants, -26f, -14f, 90f, 1.25f);

        // Cụm bồn silo hóa chất & ống dẫn
        Vector3[] siloPositions =
        {
            new Vector3(-38f, 0f, 34f), new Vector3(-30f, 0f, 34f),
            new Vector3(30f, 0f, 38f), new Vector3(38f, 0f, 38f),
            new Vector3(-38f, 0f, -32f)
        };
        for (int i = 0; i < siloPositions.Length; i++)
        {
            PlaceGround(cat.silo1, plants, siloPositions[i].x, siloPositions[i].z, 0f, 1.35f);
        }

        // Bồn chứa hóa chất nằm ngang + ống dẫn van công nghiệp
        PlaceGround(cat.tankHorizontal1, plants, -16f, 38f, 0f, 1.3f);
        PlaceGround(cat.tankHorizontal1, plants, -16f, 45f, 0f, 1.3f);
        PlaceGround(cat.tankHorizontal1, plants, 18f, -34f, 90f, 1.3f);
        PlaceGround(cat.tankHorizontal1, plants, 26f, -34f, 90f, 1.3f);

        // Đường ống dẫn độc hại nối các khu
        for (float px = -20f; px <= -8f; px += 4f)
        {
            PlaceGround(cat.pipe4m, plants, px, 26f, 90f, 1.4f, 0.5f);
        }
        PlaceGround(cat.pipeValve, plants, -12f, 26f, 90f, 1.4f, 0.5f);
        PlaceGround(cat.pipeCorner, plants, -6f, 26f, 0f, 1.4f, 0.5f);

        // Sàn thao tác Catwalk ở bãi hóa chất
        PlaceGround(cat.catwalk2x2, plants, 14f, 14f, 0f, 1.5f, 1.5f);
        PlaceGround(cat.catwalkJunction ?? cat.catwalk2x2, plants, 17f, 14f, 0f, 1.5f, 1.5f);
        PlaceGround(cat.catwalkSupport2m, plants, 14f, 14f, 0f, 1.5f);

        // Tháp ống khói / nhà máy cao tầng ở 4 phía (TowerPack)
        PlaceGround(cat.tower1, plants, -52f, 48f, 0f, 1f);
        PlaceGround(cat.tower4, plants, 52f, 48f, 0f, 1f);
        PlaceGround(cat.tower7, plants, 52f, -44f, 0f, 1f);
        PlaceGround(cat.tower8, plants, -52f, -44f, 0f, 1f);

        // 3. Hàng rào quân sự cách ly vùng độc hại & Xe cơ giới bỏ lại
        PlaceGround(cat.tank006, toxic, 8f, -16f, -35f, 1.0f);
        PlaceGround(cat.tank006, toxic, -10f, 36f, 145f, 1.0f);
        PlaceGround(cat.forklift, toxic, 14f, 4f, 25f, 1.0f);
        PlaceGround(cat.forklift, toxic, -15f, -6f, -65f, 1.0f);
        PlaceGround(cat.generator004, toxic, 16f, -24f, 0f, 1.0f);
        PlaceGround(cat.tower003, toxic, 44f, 10f, -90f, 1.0f);
        PlaceGround(cat.tent002, toxic, -44f, 8f, 90f, 1.0f);

        // Rải dày thùng hóa chất, phuy rỉ sét, vệt bẩn độc hại, ruồi nhặng
        GameObject[] toxicProps =
        {
            cat.barrel005, cat.barrelClosed, cat.barrelOpen, cat.canister,
            cat.scrapMetal1, cat.scrapMetal2, cat.cement01, cat.palletInd ?? cat.pallet1,
            cat.barrier015, cat.hedgehog001, cat.box003, cat.box022, cat.trashGroup9 ?? cat.trashGroup1
        };

        for (int i = 0; i < 54; i++)
        {
            float px = Random.Range(-52f, 52f);
            float pz = Random.Range(-48f, 52f);
            if (IsNearPlayerSpawn(px, pz)) continue;
            PlaceGround(PickNonNull(toxicProps), toxic, px, pz, Random.Range(0f, 360f));
        }

        // 4. Đạn hạng nặng & Vũ khí hạng nặng (dồi dào quanh kho & xe bọc thép để cày Lv 40 -> 50)
        Vector3[] heavyLootSpots =
        {
            new Vector3(8f, 0.5f, -12f),
            new Vector3(-16f, 0.5f, -8f),
            new Vector3(18f, 0.5f, 12f),
            new Vector3(-18f, 0.5f, 16f),
            new Vector3(12f, 0.5f, 34f),
            new Vector3(-12f, 0.5f, 32f),
            new Vector3(32f, 0.5f, -18f),
            new Vector3(-34f, 0.5f, -22f),
            new Vector3(0f, 0.5f, 22f),
            new Vector3(0f, 0.5f, -24f)
        };

        for (int i = 0; i < heavyLootSpots.Length; i++)
        {
            Vector3 p = heavyLootSpots[i];
            SpawnLootFromList(cat.worldItemPrefab, cat.map8HeavyAmmo, lootRoot, p, 24);
            if (i % 3 == 0)
            {
                SpawnLootFromList(cat.worldItemPrefab, cat.map8HeavyWeapons, lootRoot, p + new Vector3(1.5f, 0f, 1f), 1);
            }
            if (i % 2 == 0)
            {
                SpawnLootFromList(cat.worldItemPrefab, cat.map8Supplies, lootRoot, p + new Vector3(-1.4f, 0f, 0.8f), 1);
            }
        }

        // 5. Cây khô chết chóc, bụi gai & vết hóa chất dưới đất
        ScatterNature(cat, nature, new[] { cat.decayedWoodC, cat.decayedWoodD, cat.decayedWoodE, cat.rockC, cat.rockD }, 34, 9f);
        ScatterSmallProps(cat, nature, new[] { cat.bushDryA, cat.grassDryA, cat.stain1, cat.stain2, cat.flies, cat.trashBag }, 65);
    }

    #endregion

    #region 4-Side Perimeter Border Trees (Lấp đầy cây cối 4 phía rìa mọi Map)

    public const string PerimeterTreesHolderName = "PerimeterBorderTrees";

    public static bool EnsurePerimeterBorderTreesForScene(Scene scene, Map248AssetCatalog cat, bool forceRebuild = false)
    {
        if (!scene.IsValid() || !scene.isLoaded || cat == null || scene.name == "StartScene")
            return false;

        if (Object.FindFirstObjectByType<PlayerController>() == null)
            return false;

        GameObject existing = FindObjectInSceneByName(scene, PerimeterTreesHolderName);
        if (existing != null)
        {
            if (!forceRebuild) return false;
            DestroySafe(existing);
        }

        if (!ZombieAI.TryGetPlayableMapBounds(out float minX, out float maxX, out float minZ, out float maxZ, margin: 1.5f))
            return false;

        // Lấy danh sách tọa độ cần chừa trống (Player, Extraction, Escape, MyHouse, 4 góc spawn Zombie)
        List<Vector3> avoidPoints = new List<Vector3>();
        PlayerController pc = Object.FindFirstObjectByType<PlayerController>();
        if (pc != null) avoidPoints.Add(pc.transform.position);
        ExtractionPoint ext = Object.FindFirstObjectByType<ExtractionPoint>();
        if (ext != null) avoidPoints.Add(ext.transform.position);
        EscapePoint esc = Object.FindFirstObjectByType<EscapePoint>();
        if (esc != null) avoidPoints.Add(esc.transform.position);
        GameObject myHouse = FindObjectInSceneByName(scene, "MyHouse");
        if (myHouse != null) avoidPoints.Add(myHouse.transform.position);

        float cornerInset = 7f;
        Vector3[] cornerZones =
        {
            new Vector3(minX + cornerInset, 0f, maxZ - cornerInset),
            new Vector3(maxX - cornerInset, 0f, maxZ - cornerInset),
            new Vector3(minX + cornerInset, 0f, minZ + cornerInset),
            new Vector3(maxX - cornerInset, 0f, minZ + cornerInset)
        };

        string lowerScene = scene.name.ToLowerInvariant();
        GameObject[] treePrefabs = GetPerimeterTreePrefabs(cat, lowerScene);
        GameObject[] accentPrefabs = GetPerimeterAccentPrefabs(cat, lowerScene);

        Transform mapRoot = FindOrCreateMapRoot(scene);
        GameObject holder = new GameObject(PerimeterTreesHolderName);
        holder.transform.SetParent(mapRoot, false);

        Random.InitState(scene.name.GetHashCode() ^ 9941);

        // Hàng 1 sát tường (cách tường 3m - 6.5m, mỗi ~7.2m đặt 1 cây) & Hàng 2 lùi vào (8m - 13m, mỗi ~10.5m)
        PlaceEdgeStrip(holder.transform, treePrefabs, accentPrefabs, minX, maxX, isHorizontal: true, fixedCoord: maxZ - 4.5f, jitterDepth: 2.2f, step: 7.2f, avoidPoints, cornerZones, scaleMin: 0.95f, scaleMax: 1.45f);
        PlaceEdgeStrip(holder.transform, treePrefabs, accentPrefabs, minX, maxX, isHorizontal: true, fixedCoord: maxZ - 10.5f, jitterDepth: 2.5f, step: 10.5f, avoidPoints, cornerZones, scaleMin: 0.85f, scaleMax: 1.30f);

        PlaceEdgeStrip(holder.transform, treePrefabs, accentPrefabs, minX, maxX, isHorizontal: true, fixedCoord: minZ + 4.5f, jitterDepth: 2.2f, step: 7.2f, avoidPoints, cornerZones, scaleMin: 0.95f, scaleMax: 1.45f);
        PlaceEdgeStrip(holder.transform, treePrefabs, accentPrefabs, minX, maxX, isHorizontal: true, fixedCoord: minZ + 10.5f, jitterDepth: 2.5f, step: 10.5f, avoidPoints, cornerZones, scaleMin: 0.85f, scaleMax: 1.30f);

        PlaceEdgeStrip(holder.transform, treePrefabs, accentPrefabs, minZ + 8f, maxZ - 8f, isHorizontal: false, fixedCoord: minX + 4.5f, jitterDepth: 2.2f, step: 7.2f, avoidPoints, cornerZones, scaleMin: 0.95f, scaleMax: 1.45f);
        PlaceEdgeStrip(holder.transform, treePrefabs, accentPrefabs, minZ + 12f, maxZ - 12f, isHorizontal: false, fixedCoord: minX + 10.5f, jitterDepth: 2.5f, step: 10.5f, avoidPoints, cornerZones, scaleMin: 0.85f, scaleMax: 1.30f);

        PlaceEdgeStrip(holder.transform, treePrefabs, accentPrefabs, minZ + 8f, maxZ - 8f, isHorizontal: false, fixedCoord: maxX - 4.5f, jitterDepth: 2.2f, step: 7.2f, avoidPoints, cornerZones, scaleMin: 0.95f, scaleMax: 1.45f);
        PlaceEdgeStrip(holder.transform, treePrefabs, accentPrefabs, minZ + 12f, maxZ - 12f, isHorizontal: false, fixedCoord: maxX - 10.5f, jitterDepth: 2.5f, step: 10.5f, avoidPoints, cornerZones, scaleMin: 0.85f, scaleMax: 1.30f);

        EnvironmentCollisionSetup.ApplyCollisionsToHierarchy(holder, !Application.isEditor || Application.isPlaying);
        return true;
    }

    private static void PlaceEdgeStrip(
        Transform parent,
        GameObject[] treePrefabs,
        GameObject[] accentPrefabs,
        float startAlong,
        float endAlong,
        bool isHorizontal,
        float fixedCoord,
        float jitterDepth,
        float step,
        List<Vector3> avoidPoints,
        Vector3[] cornerZones,
        float scaleMin,
        float scaleMax)
    {
        for (float u = startAlong + 2f; u <= endAlong - 2f; u += step)
        {
            float along = u + Random.Range(-step * 0.25f, step * 0.25f);
            float across = fixedCoord + Random.Range(-jitterDepth, jitterDepth);

            float x = isHorizontal ? along : across;
            float z = isHorizontal ? across : along;
            Vector3 candidate = new Vector3(x, 0f, z);

            if (ShouldSkipPerimeterTreePos(candidate, avoidPoints, cornerZones))
                continue;

            GameObject tree = PickNonNull(treePrefabs);
            if (tree != null)
            {
                PlaceGround(tree, parent, x, z, Random.Range(0f, 360f), Random.Range(scaleMin, scaleMax));
            }

            // Xen kẽ thêm bụi cỏ / đá dưới gốc cây cho tự nhiên
            if (accentPrefabs != null && accentPrefabs.Length > 0 && Random.value < 0.65f)
            {
                GameObject accent = PickNonNull(accentPrefabs);
                if (accent != null)
                {
                    PlaceGround(accent, parent, x + Random.Range(-2.2f, 2.2f), z + Random.Range(-2.2f, 2.2f), Random.Range(0f, 360f), Random.Range(0.9f, 1.25f));
                }
            }
        }
    }

    private static bool ShouldSkipPerimeterTreePos(Vector3 pos, List<Vector3> avoidPoints, Vector3[] cornerZones)
    {
        if (EnvironmentCollisionSetup.IsPointInsideAnyHouse(pos, 3.0f))
            return true;

        for (int i = 0; i < cornerZones.Length; i++)
        {
            float dx = pos.x - cornerZones[i].x;
            float dz = pos.z - cornerZones[i].z;
            if (dx * dx + dz * dz < 64f) // Cách góc spawn zombie >= 8m
                return true;
        }

        for (int i = 0; i < avoidPoints.Count; i++)
        {
            float dx = pos.x - avoidPoints[i].x;
            float dz = pos.z - avoidPoints[i].z;
            if (dx * dx + dz * dz < 144f) // Cách Player / Extraction / Escape / MyHouse >= 12m
                return true;
        }

        return false;
    }

    private static GameObject[] GetPerimeterTreePrefabs(Map248AssetCatalog cat, string lowerScene)
    {
        if (lowerScene.Contains("map08") || lowerScene.Contains("industrial") ||
            lowerScene.Contains("map07") || lowerScene.Contains("power") ||
            lowerScene.Contains("map09") || lowerScene.Contains("border") ||
            lowerScene.Contains("map10") || lowerScene.Contains("helipad"))
        {
            return new[] { cat.pine, cat.japaneseCypress, cat.decayedWoodC, cat.decayedWoodD, cat.decayedWoodE };
        }

        if (lowerScene.Contains("map04") || lowerScene.Contains("suburbs"))
        {
            return new[] { cat.cherryBlossom, cat.planeTree, cat.ginkgoWood, cat.japaneseCedar, cat.pine, cat.sawtoothOak };
        }

        return new[] { cat.pine, cat.sawtoothOak, cat.planeTree, cat.japaneseCedar, cat.ginkgoWood };
    }

    private static GameObject[] GetPerimeterAccentPrefabs(Map248AssetCatalog cat, string lowerScene)
    {
        if (lowerScene.Contains("map08") || lowerScene.Contains("industrial") || lowerScene.Contains("map09") || lowerScene.Contains("map10"))
        {
            return new[] { cat.rockC, cat.rockD, cat.bushDryA, cat.grassDryA };
        }

        return new[] { cat.rockA, cat.rockB, cat.bushA, cat.bushB, cat.fernA };
    }

    #endregion

    #region Placement & Loot Helpers

    private static void ScatterNature(Map248AssetCatalog cat, Transform parent, GameObject[] prefabs, int count, float minDistFromCenterRoad)
    {
        for (int i = 0; i < count; i++)
        {
            float x = Random.Range(-62f, 62f);
            float z = Random.Range(-60f, 62f);
            if (IsNearPlayerSpawn(x, z)) continue;
            if (Mathf.Abs(x) < minDistFromCenterRoad && Mathf.Abs(z) < 55f) continue;

            GameObject prefab = PickNonNull(prefabs);
            if (prefab == null) continue;
            PlaceGround(prefab, parent, x, z, Random.Range(0f, 360f), Random.Range(0.85f, 1.35f));
        }
    }

    private static void ScatterSmallProps(Map248AssetCatalog cat, Transform parent, GameObject[] prefabs, int count)
    {
        for (int i = 0; i < count; i++)
        {
            float x = Random.Range(-56f, 56f);
            float z = Random.Range(-54f, 56f);
            if (IsNearPlayerSpawn(x, z)) continue;

            GameObject prefab = PickNonNull(prefabs);
            if (prefab == null) continue;
            PlaceGround(prefab, parent, x, z, Random.Range(0f, 360f), 1f);
        }
    }

    private static void SpawnLootFromList(GameObject worldItemPrefab, List<ItemData> pool, Transform parent, Vector3 pos, int amount)
    {
        if (worldItemPrefab == null || pool == null || pool.Count == 0) return;

        ItemData chosen = pool[Random.Range(0, pool.Count)];
        if (chosen == null) return;

        Vector3 spawnPos = pos;
        spawnPos.y = SampleTerrainHeight(pos.x, pos.z) + Mathf.Max(0.35f, pos.y);

        GameObject prefab = chosen.worldItemPrefab != null ? chosen.worldItemPrefab : worldItemPrefab;
        GameObject obj = InstantiateAsset(prefab, parent);
        if (obj == null) return;

        obj.name = $"Loot_{chosen.itemName}";
        obj.transform.position = spawnPos;
        obj.transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);

        WorldItem wi = obj.GetComponent<WorldItem>() ?? obj.AddComponent<WorldItem>();
        wi.itemData = chosen;
        wi.count = chosen.ammoType != AmmoType.None ? amount : 1;
    }

    private static GameObject PlaceGround(GameObject prefab, Transform parent, float x, float z, float yawDeg, float scale = 1f, float yOffset = 0f)
    {
        if (prefab == null) return null;

        GameObject obj = InstantiateAsset(prefab, parent);
        if (obj == null) return null;

        obj.transform.localScale *= scale;
        obj.transform.rotation = Quaternion.Euler(0f, yawDeg, 0f);

        float groundY = SampleTerrainHeight(x, z);
        float bottomOffset = EstimateLocalBottomOffset(obj);
        obj.transform.position = new Vector3(x, groundY - bottomOffset + yOffset, z);
        return obj;
    }

    private static GameObject PlaceAtHeight(GameObject prefab, Transform parent, float x, float localHeightOffset, float z, float yawDeg, float scale = 1f)
    {
        if (prefab == null) return null;

        GameObject obj = InstantiateAsset(prefab, parent);
        if (obj == null) return null;

        obj.transform.localScale *= scale;
        obj.transform.rotation = Quaternion.Euler(0f, yawDeg, 0f);

        float groundY = SampleTerrainHeight(x, z);
        obj.transform.position = new Vector3(x, groundY + localHeightOffset, z);
        return obj;
    }

    private static GameObject InstantiateAsset(GameObject prefab, Transform parent)
    {
#if UNITY_EDITOR
        if (!Application.isPlaying)
        {
            GameObject editorObj = UnityEditor.PrefabUtility.InstantiatePrefab(prefab, parent) as GameObject;
            if (editorObj != null) return editorObj;
        }
#endif
        return Object.Instantiate(prefab, parent);
    }

    private static float EstimateLocalBottomOffset(GameObject obj)
    {
        MeshFilter[] mfs = obj.GetComponentsInChildren<MeshFilter>(true);
        if (mfs.Length == 0) return 0f;

        float minOffset = float.MaxValue;
        Vector3 rootPos = obj.transform.position;
        for (int i = 0; i < mfs.Length; i++)
        {
            if (mfs[i] == null || mfs[i].sharedMesh == null) continue;
            Bounds mb = mfs[i].sharedMesh.bounds;
            Vector3 worldMin = mfs[i].transform.TransformPoint(mb.center) - new Vector3(0f, Mathf.Abs(mfs[i].transform.TransformVector(new Vector3(0f, mb.extents.y, 0f)).y), 0f);
            float relY = worldMin.y - rootPos.y;
            if (relY < minOffset) minOffset = relY;
        }

        if (minOffset == float.MaxValue) return 0f;
        // Chỉ bù trừ nếu tâm pivot bị lệch khỏi đáy đáng kể (tránh đẩy nhầm prefab đã chuẩn pivot đáy)
        return Mathf.Abs(minOffset) > 0.12f ? minOffset : 0f;
    }

    private static Vector3 MeasurePrefabSize(GameObject prefab, Vector3 fallback)
    {
        if (prefab == null) return fallback;
        MeshFilter[] mfs = prefab.GetComponentsInChildren<MeshFilter>(true);
        if (mfs.Length == 0) return fallback;

        Bounds combined = default;
        bool hasAny = false;
        for (int i = 0; i < mfs.Length; i++)
        {
            if (mfs[i] == null || mfs[i].sharedMesh == null) continue;
            Bounds b = mfs[i].sharedMesh.bounds;
            Vector3 scale = mfs[i].transform.lossyScale;
            Vector3 worldSize = new Vector3(
                Mathf.Abs(b.size.x * scale.x),
                Mathf.Abs(b.size.y * scale.y),
                Mathf.Abs(b.size.z * scale.z));
            Bounds wb = new Bounds(mfs[i].transform.TransformPoint(b.center), worldSize);
            if (!hasAny) { combined = wb; hasAny = true; }
            else combined.Encapsulate(wb);
        }

        return hasAny && combined.size.sqrMagnitude > 0.01f ? combined.size : fallback;
    }

    private static float SampleTerrainHeight(float x, float z)
    {
        Terrain t = Terrain.activeTerrain;
        if (t != null)
        {
            return t.SampleHeight(new Vector3(x, 0f, z)) + t.transform.position.y;
        }
        return 0f;
    }

    private static bool IsNearPlayerSpawn(float x, float z)
    {
        // Chừa vùng an toàn quanh Player (0, -46) và ExtractionPoint_Home (-7, -46)
        return x >= -16f && x <= 12f && z >= -56f && z <= -34f;
    }

    private static Transform CreateGroup(string name, Transform parent)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        return go.transform;
    }

    private static GameObject PickNonNull(GameObject[] arr)
    {
        if (arr == null || arr.Length == 0) return null;
        for (int attempt = 0; attempt < 8; attempt++)
        {
            GameObject pick = arr[Random.Range(0, arr.Length)];
            if (pick != null) return pick;
        }
        for (int i = 0; i < arr.Length; i++)
        {
            if (arr[i] != null) return arr[i];
        }
        return null;
    }

    private static void DestroySafe(GameObject go)
    {
        if (go == null) return;
        if (Application.isPlaying)
        {
            go.SetActive(false);
            Object.Destroy(go);
        }
        else
        {
            Object.DestroyImmediate(go);
        }
    }

    #endregion
}
