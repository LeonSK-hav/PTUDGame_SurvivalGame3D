using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using Unity.AI.Navigation;

/// <summary>
/// Công cụ Editor tự động tạo hàng loạt 10 Scene Map nhỏ (120m x 120m ~ 1/4 Terrain)
/// dựa trên SampleScene làm khuôn mẫu (giữ nguyên Player, HUD, Inventory, Shop, UIManager),
/// tự động đặt cây cối, nhà cửa low-poly, props sinh tồn, Zombie, Loot, ExtractionPoint,
/// EscapeKeyPickup, EscapePoint, bake NavMesh và thêm vào Build Settings.
/// </summary>
public static class MapSceneGenerator
{
    private const string TemplateScenePath = "Assets/Scenes/SampleScene.unity";
    private const string OutputFolder = "Assets/Scenes/Maps";
    private const string TerrainDataFolder = "Assets/TerrainData/Maps";
    private const float MapSize = 150f;

    private struct MapSpec
    {
        public string sceneName;
        public string displayName;
        public Color groundColor;
        public Color ambientTint;
        public string theme; // forest, gas, police, suburbs, hospital, military, power, industrial, border, helipad
        public int normalZombies;
        public int mediumZombies;
        public bool hasBoss;
        public string keyId;
        public string keyName;
        public bool isEndgame;
    }

    private static readonly MapSpec[] Specs = new MapSpec[]
    {
        new MapSpec { sceneName = "Map01_Outskirts",  displayName = "1. Rừng Ngoại Ô",      groundColor = new Color(0.24f, 0.36f, 0.19f), ambientTint = new Color(0.75f, 0.85f, 0.72f), theme = "forest",     normalZombies = 6, mediumZombies = 0, hasBoss = false },
        new MapSpec { sceneName = "Map02_GasStation", displayName = "2. Trạm Xăng Hoang",   groundColor = new Color(0.32f, 0.31f, 0.27f), ambientTint = new Color(0.85f, 0.80f, 0.70f), theme = "gas",        normalZombies = 5, mediumZombies = 2, hasBoss = false },
        new MapSpec { sceneName = "Map03_Police",     displayName = "3. Đồn Cảnh Sát Cũ",   groundColor = new Color(0.26f, 0.28f, 0.32f), ambientTint = new Color(0.72f, 0.78f, 0.88f), theme = "police",     normalZombies = 5, mediumZombies = 3, hasBoss = true, keyId = "key_alpha",    keyName = "Chìa Khóa #1 (Alpha)" },
        new MapSpec { sceneName = "Map04_Suburbs",    displayName = "4. Khu Dân Cư Tàn",    groundColor = new Color(0.28f, 0.32f, 0.23f), ambientTint = new Color(0.82f, 0.82f, 0.76f), theme = "suburbs",    normalZombies = 6, mediumZombies = 3, hasBoss = false },
        new MapSpec { sceneName = "Map05_Hospital",   displayName = "5. Bệnh Viện Dã Chiến",groundColor = new Color(0.33f, 0.35f, 0.34f), ambientTint = new Color(0.76f, 0.86f, 0.84f), theme = "hospital",   normalZombies = 5, mediumZombies = 4, hasBoss = true, keyId = "key_beta",     keyName = "Chìa Khóa #2 (Beta)" },
        new MapSpec { sceneName = "Map06_Military",   displayName = "6. Kho Quân Sự",       groundColor = new Color(0.27f, 0.29f, 0.22f), ambientTint = new Color(0.78f, 0.76f, 0.68f), theme = "military",   normalZombies = 5, mediumZombies = 5, hasBoss = false },
        new MapSpec { sceneName = "Map07_PowerPlant", displayName = "7. Nhà Máy Điện",      groundColor = new Color(0.24f, 0.25f, 0.26f), ambientTint = new Color(0.72f, 0.75f, 0.82f), theme = "power",      normalZombies = 6, mediumZombies = 5, hasBoss = true, keyId = "key_gamma",    keyName = "Chìa Khóa #3 (Gamma)" },
        new MapSpec { sceneName = "Map08_Industrial", displayName = "8. Khu Công Nghiệp",   groundColor = new Color(0.25f, 0.27f, 0.20f), ambientTint = new Color(0.75f, 0.82f, 0.62f), theme = "industrial", normalZombies = 8, mediumZombies = 6, hasBoss = false },
        new MapSpec { sceneName = "Map09_Border",     displayName = "9. Trạm Biên Giới",    groundColor = new Color(0.29f, 0.27f, 0.24f), ambientTint = new Color(0.84f, 0.74f, 0.65f), theme = "border",     normalZombies = 6, mediumZombies = 6, hasBoss = true, keyId = "key_master",   keyName = "Chìa Khóa #4 (Master)" },
        new MapSpec { sceneName = "Map10_Helipad",    displayName = "10. Bãi Đáp Di Tản",   groundColor = new Color(0.22f, 0.24f, 0.27f), ambientTint = new Color(0.88f, 0.80f, 0.70f), theme = "helipad",    normalZombies = 7, mediumZombies = 6, hasBoss = true, keyId = "key_ignition", keyName = "Chìa Khóa #5 (Ignition)", isEndgame = true }
    };

    [MenuItem("Tools/SurvivalGame/Generate All 10 Small Map Scenes")]
    public static void GenerateAll10Maps()
    {
        if (!File.Exists(TemplateScenePath))
        {
            EditorUtility.DisplayDialog("Lỗi", $"Không tìm thấy scene mẫu: {TemplateScenePath}", "OK");
            return;
        }

        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
        {
            return;
        }

        if (!AssetDatabase.IsValidFolder(OutputFolder))
        {
            Directory.CreateDirectory(OutputFolder);
            AssetDatabase.Refresh();
        }

        List<string> generatedPaths = new List<string>();

        try
        {
            for (int i = 0; i < Specs.Length; i++)
            {
                MapSpec spec = Specs[i];
                EditorUtility.DisplayProgressBar("Đang tạo 10 Map nhỏ...", $"Đang dựng {spec.displayName} ({i + 1}/10)", (float)i / Specs.Length);

                string targetPath = $"{OutputFolder}/{spec.sceneName}.unity";
                Scene scene = EditorSceneManager.OpenScene(TemplateScenePath, OpenSceneMode.Single);

                BuildSmallMapInScene(spec, i);

                EditorSceneManager.SaveScene(scene, targetPath);
                generatedPaths.Add(targetPath);
            }

            UpdateBuildSettings(generatedPaths);
            EditorSceneManager.OpenScene(TemplateScenePath, OpenSceneMode.Single);
        }
        finally
        {
            EditorUtility.ClearProgressBar();
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        EditorUtility.DisplayDialog(
            "Hoàn tất!",
            $"Đã tạo thành công {generatedPaths.Count} Map nhỏ (120m x 120m) tại {OutputFolder}/, bake NavMesh và tự động thêm vào Build Settings!",
            "Tuyệt vời!");
    }

    private static void BuildSmallMapInScene(MapSpec spec, int seedOffset)
    {
        Random.InitState(1000 + seedOffset * 77);

        // 1. Tìm Zombie mẫu trước khi dọn scene
        ZombieAI zombieTemplate = Object.FindFirstObjectByType<ZombieAI>(FindObjectsInactive.Include);
        GameObject zombieTemplateClone = null;
        if (zombieTemplate != null)
        {
            zombieTemplateClone = Object.Instantiate(zombieTemplate.gameObject);
            zombieTemplateClone.SetActive(false);
        }

        // Xóa tất cả Zombie cũ và Terrain cũ của SampleScene
        foreach (ZombieAI z in Object.FindObjectsByType<ZombieAI>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (zombieTemplateClone != null && z.gameObject == zombieTemplateClone) continue;
            Object.DestroyImmediate(z.gameObject);
        }

        foreach (Terrain t in Object.FindObjectsByType<Terrain>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            Object.DestroyImmediate(t.gameObject);
        }

        foreach (WorldItem wi in Object.FindObjectsByType<WorldItem>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            Object.DestroyImmediate(wi.gameObject);
        }

        // 2. Tạo Terrain thật 150m x 150m (~1/4 Terrain chuẩn) có sẵn TerrainData & TerrainLayers để tô đất/cọ cây
        GameObject mapRoot = new GameObject($"Map_{spec.sceneName}");
        GameObject terrainObj = CreateThemedTerrain(spec);
        terrainObj.transform.SetParent(mapRoot.transform, true);

        // Tường rào bao quanh map nhỏ để Player không rơi khỏi bản đồ
        float half = MapSize * 0.5f;
        Color fenceColor = new Color(0.22f, 0.22f, 0.24f);
        CreateBox("Border_N", mapRoot.transform, new Vector3(0f, 2f, half), new Vector3(MapSize, 4f, 1.5f), fenceColor).isStatic = true;
        CreateBox("Border_S", mapRoot.transform, new Vector3(0f, 2f, -half), new Vector3(MapSize, 4f, 1.5f), fenceColor).isStatic = true;
        CreateBox("Border_E", mapRoot.transform, new Vector3(half, 2f, 0f), new Vector3(1.5f, 4f, MapSize), fenceColor).isStatic = true;
        CreateBox("Border_W", mapRoot.transform, new Vector3(-half, 2f, 0f), new Vector3(1.5f, 4f, MapSize), fenceColor).isStatic = true;

        // 3. Đặt Player ở đầu Map (0, 1.2, -46)
        PlayerController player = Object.FindFirstObjectByType<PlayerController>(FindObjectsInactive.Include);
        if (player != null)
        {
            CharacterController cc = player.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
            player.transform.position = new Vector3(0f, 1.2f, -46f);
            player.transform.rotation = Quaternion.identity;
            if (cc != null) cc.enabled = true;
        }

        // Chỉnh nhẹ ánh sáng theo chủ đề map
        Light mainLight = Object.FindFirstObjectByType<Light>();
        if (mainLight != null && mainLight.type == LightType.Directional)
        {
            mainLight.color = spec.ambientTint;
        }

        // 4. Đặt điểm rút lui ExtractionPoint ([E] Về Ngôi Nhà) gần điểm xuất phát
        GameObject extractObj = new GameObject("ExtractionPoint_Home");
        extractObj.transform.SetParent(mapRoot.transform);
        extractObj.transform.position = new Vector3(-7f, 0f, -46f);
        extractObj.AddComponent<ExtractionPoint>();
        CreateBox("ExtractPad", extractObj.transform, new Vector3(0f, 0.1f, 0f), new Vector3(3.5f, 0.2f, 3.5f), new Color(0.15f, 0.85f, 0.35f));
        CreateBox("ExtractBeacon", extractObj.transform, new Vector3(0f, 2.5f, 0f), new Vector3(0.4f, 5f, 0.4f), new Color(0.2f, 1f, 0.45f));

        // 5. Dựng môi trường nhà cửa / cây cối / props theo từng chủ đề
        GameObject envRoot = new GameObject("Environment");
        envRoot.transform.SetParent(mapRoot.transform);
        BuildThemedEnvironment(envRoot.transform, spec);

        // 6. Bake NavMesh cho Terrain + công trình
        NavMeshSurface surface = terrainObj.AddComponent<NavMeshSurface>();
        surface.collectObjects = CollectObjects.All;
        surface.BuildNavMesh();

        // 7. Spawn Zombie (Normal, Medium, Boss)
        if (zombieTemplateClone != null)
        {
            SpawnZombies(mapRoot.transform, zombieTemplateClone, spec);
            Object.DestroyImmediate(zombieTemplateClone);
        }

        // 8. Spawn Loot (đạn, máu, giáp)
        SpawnThemedLoot(mapRoot.transform, spec);

        // 9. Đặt Chìa Khóa (nếu map có Key) và Điểm Thoát Hiểm (nếu là Map 10)
        if (!string.IsNullOrEmpty(spec.keyId))
        {
            GameObject keyObj = new GameObject($"EscapeKey_{spec.keyId}");
            keyObj.transform.SetParent(mapRoot.transform);
            keyObj.transform.position = new Vector3(0f, 0.8f, 36f);
            EscapeKeyPickup keyPickup = keyObj.AddComponent<EscapeKeyPickup>();
            keyPickup.keyId = spec.keyId;
            keyPickup.keyDisplayName = spec.keyName;
            CreateBox("KeyMesh", keyObj.transform, Vector3.zero, new Vector3(0.7f, 0.7f, 0.7f), new Color(1f, 0.84f, 0.15f));
            CreateBox("KeyBeam", keyObj.transform, new Vector3(0f, 2.5f, 0f), new Vector3(0.22f, 5f, 0.22f), new Color(1f, 0.9f, 0.3f));
        }

        if (spec.isEndgame)
        {
            GameObject escapeObj = new GameObject("EscapePoint_Helipad");
            escapeObj.transform.SetParent(mapRoot.transform);
            escapeObj.transform.position = new Vector3(0f, 0f, 46f);
            escapeObj.AddComponent<EscapePoint>();
            CreateBox("HelipadBase", escapeObj.transform, new Vector3(0f, 0.15f, 0f), new Vector3(10f, 0.3f, 10f), new Color(0.2f, 0.22f, 0.26f));
            CreateBox("Helipad_H_L", escapeObj.transform, new Vector3(-1.5f, 0.32f, 0f), new Vector3(0.6f, 0.05f, 4.5f), new Color(1f, 0.85f, 0.1f));
            CreateBox("Helipad_H_R", escapeObj.transform, new Vector3(1.5f, 0.32f, 0f), new Vector3(0.6f, 0.05f, 4.5f), new Color(1f, 0.85f, 0.1f));
            CreateBox("Helipad_H_M", escapeObj.transform, new Vector3(0f, 0.32f, 0f), new Vector3(3f, 0.05f, 0.6f), new Color(1f, 0.85f, 0.1f));
        }
    }

    private static void BuildThemedEnvironment(Transform parent, MapSpec spec)
    {
        // Luôn rải cây cối xung quanh rìa map cho tự nhiên
        int treeCount = spec.theme == "forest" ? 36 : spec.theme == "suburbs" ? 22 : 14;
        for (int i = 0; i < treeCount; i++)
        {
            float x = Random.Range(-52f, 52f);
            float z = Random.Range(-42f, 48f);
            if (Mathf.Abs(x) < 10f && Mathf.Abs(z) < 48f) continue; // Chừa lối đi chính giữa
            CreateLowPolyTree(parent, new Vector3(x, 0f, z), Random.Range(0.9f, 1.45f));
        }

        // Đặt thêm các bụi cỏ có sẵn trong TerrainSampleAssets nếu tìm thấy
        PlaceExistingPrefabScatter(parent, "Assets/TerrainSampleAssets/Prefabs/Bush_A.prefab", 16);
        PlaceExistingPrefabScatter(parent, "Assets/ForEnviroment/Polygon-Lite Survival Collection/Prefabs/SM_Barrel_Closed_01_A.prefab", 6);
        PlaceExistingPrefabScatter(parent, "Assets/ForEnviroment/Polygon-Lite Survival Collection/Prefabs/SM_Pallet_01.prefab", 5);

        switch (spec.theme)
        {
            case "forest":
                PlaceExistingPrefab(parent, "Assets/ForEnviroment/Polygon-Lite Survival Collection/Prefabs/Tent_A_01.prefab", new Vector3(-12f, 0f, 5f), Quaternion.Euler(0f, 35f, 0f));
                PlaceExistingPrefab(parent, "Assets/ForEnviroment/Polygon-Lite Survival Collection/Prefabs/Bonfire_01.prefab", new Vector3(-9f, 0f, 8f), Quaternion.identity);
                CreateLowPolyHouse(parent, new Vector3(16f, 0f, 18f), new Vector3(8f, 4.5f, 7f), new Color(0.48f, 0.33f, 0.22f), new Color(0.32f, 0.18f, 0.12f));
                break;

            case "gas":
                CreateLowPolyHouse(parent, new Vector3(-14f, 0f, 10f), new Vector3(10f, 4.5f, 8f), new Color(0.75f, 0.72f, 0.65f), new Color(0.65f, 0.2f, 0.18f));
                CreateBox("GasCanopy", parent, new Vector3(10f, 4.2f, 6f), new Vector3(12f, 0.6f, 8f), new Color(0.78f, 0.22f, 0.2f));
                CreateBox("Pump_1", parent, new Vector3(7f, 1f, 6f), new Vector3(1.2f, 2f, 1f), new Color(0.85f, 0.85f, 0.85f));
                CreateBox("Pump_2", parent, new Vector3(13f, 1f, 6f), new Vector3(1.2f, 2f, 1f), new Color(0.85f, 0.85f, 0.85f));
                break;

            case "police":
                CreateLowPolyHouse(parent, new Vector3(0f, 0f, 26f), new Vector3(16f, 6f, 11f), new Color(0.55f, 0.58f, 0.65f), new Color(0.2f, 0.25f, 0.35f));
                CreateBox("Barricade_1", parent, new Vector3(-6f, 0.6f, 8f), new Vector3(5f, 1.2f, 0.8f), new Color(0.35f, 0.35f, 0.38f));
                CreateBox("Barricade_2", parent, new Vector3(6f, 0.6f, 12f), new Vector3(5f, 1.2f, 0.8f), new Color(0.35f, 0.35f, 0.38f));
                break;

            case "suburbs":
                CreateLowPolyHouse(parent, new Vector3(-18f, 0f, -8f), new Vector3(9f, 5f, 8f), new Color(0.76f, 0.7f, 0.6f), new Color(0.55f, 0.28f, 0.2f));
                CreateLowPolyHouse(parent, new Vector3(18f, 0f, 4f), new Vector3(9f, 5f, 8f), new Color(0.66f, 0.72f, 0.75f), new Color(0.3f, 0.32f, 0.36f));
                CreateLowPolyHouse(parent, new Vector3(-16f, 0f, 22f), new Vector3(10f, 5f, 8f), new Color(0.78f, 0.65f, 0.55f), new Color(0.45f, 0.24f, 0.18f));
                CreateLowPolyHouse(parent, new Vector3(17f, 0f, 28f), new Vector3(9f, 5f, 8f), new Color(0.7f, 0.74f, 0.64f), new Color(0.35f, 0.26f, 0.2f));
                break;

            case "hospital":
                CreateLowPolyHouse(parent, new Vector3(0f, 0f, 26f), new Vector3(18f, 7f, 12f), new Color(0.88f, 0.9f, 0.92f), new Color(0.65f, 0.18f, 0.18f));
                PlaceExistingPrefab(parent, "Assets/ForEnviroment/Polygon-Lite Survival Collection/Prefabs/Assembled_Tent_A.prefab", new Vector3(-16f, 0f, 0f), Quaternion.identity);
                PlaceExistingPrefab(parent, "Assets/ForEnviroment/Polygon-Lite Survival Collection/Prefabs/Assembled_Tent_A.prefab", new Vector3(16f, 0f, 6f), Quaternion.Euler(0f, 180f, 0f));
                break;

            case "military":
            case "industrial":
                CreateBox("Warehouse_L", parent, new Vector3(-18f, 3.5f, 8f), new Vector3(12f, 7f, 16f), new Color(0.35f, 0.38f, 0.32f));
                CreateBox("Warehouse_R", parent, new Vector3(18f, 3.5f, 20f), new Vector3(12f, 7f, 16f), new Color(0.38f, 0.36f, 0.32f));
                CreateBox("Container_1", parent, new Vector3(-4f, 1.5f, -5f), new Vector3(3f, 3f, 7f), new Color(0.62f, 0.25f, 0.22f));
                CreateBox("Container_2", parent, new Vector3(6f, 1.5f, 10f), new Vector3(3f, 3f, 7f), new Color(0.22f, 0.38f, 0.56f));
                break;

            case "power":
                CreateBox("Reactor_1", parent, new Vector3(-15f, 5f, 16f), new Vector3(8f, 10f, 8f), new Color(0.42f, 0.44f, 0.48f));
                CreateBox("Reactor_2", parent, new Vector3(15f, 5f, 16f), new Vector3(8f, 10f, 8f), new Color(0.42f, 0.44f, 0.48f));
                CreateBox("ControlRoom", parent, new Vector3(0f, 3f, 28f), new Vector3(14f, 6f, 8f), new Color(0.35f, 0.38f, 0.42f));
                break;

            case "border":
                CreateBox("GateWall_L", parent, new Vector3(-18f, 3f, 18f), new Vector3(24f, 6f, 2f), new Color(0.42f, 0.41f, 0.39f));
                CreateBox("GateWall_R", parent, new Vector3(18f, 3f, 18f), new Vector3(24f, 6f, 2f), new Color(0.42f, 0.41f, 0.39f));
                CreateBox("Watchtower", parent, new Vector3(-10f, 4f, 24f), new Vector3(4f, 8f, 4f), new Color(0.35f, 0.33f, 0.3f));
                break;

            case "helipad":
                CreateBox("Hangar_L", parent, new Vector3(-20f, 4f, 12f), new Vector3(10f, 8f, 18f), new Color(0.32f, 0.35f, 0.4f));
                CreateBox("Hangar_R", parent, new Vector3(20f, 4f, 12f), new Vector3(10f, 8f, 18f), new Color(0.32f, 0.35f, 0.4f));
                break;
        }
    }

    private static void SpawnZombies(Transform parent, GameObject template, MapSpec spec)
    {
        for (int i = 0; i < spec.normalZombies; i++)
        {
            SpawnOneZombie(parent, template, ZombieType.Normal, new Vector3(Random.Range(-32f, 32f), 0.2f, Random.Range(-18f, 34f)), $"Zombie_Normal_{i + 1}");
        }

        for (int i = 0; i < spec.mediumZombies; i++)
        {
            SpawnOneZombie(parent, template, ZombieType.Medium, new Vector3(Random.Range(-28f, 28f), 0.2f, Random.Range(0f, 38f)), $"Zombie_Medium_{i + 1}");
        }

        if (spec.hasBoss)
        {
            SpawnOneZombie(parent, template, ZombieType.Boss, new Vector3(0f, 0.2f, 32f), $"Zombie_Boss_{spec.sceneName}");
        }
    }

    private static void SpawnOneZombie(Transform parent, GameObject template, ZombieType type, Vector3 pos, string objName)
    {
        GameObject zObj = Object.Instantiate(template, pos, Quaternion.Euler(0f, 180f, 0f), parent);
        zObj.name = objName;
        zObj.SetActive(true);
        ZombieAI ai = zObj.GetComponent<ZombieAI>();
        if (ai != null)
        {
            ai.zombieType = type;
            ai.autoApplyTierStats = true;
        }
    }

    private static void SpawnThemedLoot(Transform parent, MapSpec spec)
    {
        string[] candidateItems = new string[]
        {
            "Assets/Items/SM_Chuck_Pistol_Box_9.19.asset",
            "Assets/Items/12G_low.asset",
            "Assets/Items/Ammo_9x39mm_SPP.asset",
            "Assets/Items/Apple_01.asset",
            "Assets/Items/Meat_01.asset",
            "Assets/Items/helmet_blue.asset",
            "Assets/Items/npc_csl_pants_00f_01_01.asset",
            "Assets/Items/npc_csl_shirtopenrolled_00f_01_01.asset",
            "Assets/Items/npc_csl_shoe_01_00_01.asset"
        };

        int spawnCount = 4 + (spec.mediumZombies > 0 ? 2 : 0);
        for (int i = 0; i < spawnCount; i++)
        {
            string path = candidateItems[Random.Range(0, candidateItems.Length)];
            ItemData item = AssetDatabase.LoadAssetAtPath<ItemData>(path);
            if (item == null) continue;

            Vector3 pos = new Vector3(Random.Range(-25f, 25f), 0.5f, Random.Range(-25f, 32f));
            GameObject lootObj;
            if (item.worldItemPrefab != null)
            {
                lootObj = (GameObject)PrefabUtility.InstantiatePrefab(item.worldItemPrefab, parent);
                lootObj.transform.position = pos;
            }
            else
            {
                lootObj = CreateBox($"Loot_{item.itemName}", parent, pos, Vector3.one * 0.6f, Color.cyan);
            }

            WorldItem wi = lootObj.GetComponent<WorldItem>();
            if (wi == null) wi = lootObj.AddComponent<WorldItem>();
            wi.itemData = item;
            wi.count = item.itemType == ItemType.Consumable && item.ammoType != AmmoType.None ? 12 : 1;
        }
    }

    private static void PlaceExistingPrefabScatter(Transform parent, string prefabPath, int count)
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
        if (prefab == null) return;

        for (int i = 0; i < count; i++)
        {
            Vector3 pos = new Vector3(Random.Range(-48f, 48f), 0f, Random.Range(-44f, 46f));
            GameObject obj = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            obj.transform.position = pos;
            obj.transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
        }
    }

    private static void PlaceExistingPrefab(Transform parent, string prefabPath, Vector3 pos, Quaternion rot)
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
        if (prefab == null) return;
        GameObject obj = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        obj.transform.position = pos;
        obj.transform.rotation = rot;
    }

    private static void CreateLowPolyTree(Transform parent, Vector3 pos, float scale)
    {
        GameObject tree = new GameObject("LowPolyTree");
        tree.transform.SetParent(parent);
        tree.transform.position = pos;

        GameObject trunk = CreateBox("Trunk", tree.transform, new Vector3(0f, 1.5f * scale, 0f), new Vector3(0.55f * scale, 3f * scale, 0.55f * scale), new Color(0.38f, 0.25f, 0.14f));
        trunk.isStatic = true;

        GameObject leaves1 = CreateBox("Leaves_Lower", tree.transform, new Vector3(0f, 3.6f * scale, 0f), new Vector3(2.8f * scale, 2.2f * scale, 2.8f * scale), new Color(0.15f, 0.42f, 0.18f));
        leaves1.isStatic = true;

        GameObject leaves2 = CreateBox("Leaves_Upper", tree.transform, new Vector3(0f, 5.2f * scale, 0f), new Vector3(1.8f * scale, 1.8f * scale, 1.8f * scale), new Color(0.19f, 0.5f, 0.22f));
        leaves2.isStatic = true;
    }

    private static void CreateLowPolyHouse(Transform parent, Vector3 pos, Vector3 size, Color wallColor, Color roofColor)
    {
        GameObject house = new GameObject("LowPolyHouse");
        house.transform.SetParent(parent);
        house.transform.position = pos;

        GameObject walls = CreateBox("Walls", house.transform, new Vector3(0f, size.y * 0.5f, 0f), size, wallColor);
        walls.isStatic = true;

        GameObject roof = CreateBox("Roof", house.transform, new Vector3(0f, size.y + 0.6f, 0f), new Vector3(size.x + 1f, 1.2f, size.z + 1f), roofColor);
        roof.isStatic = true;
    }

    private static GameObject CreateBox(string name, Transform parent, Vector3 localPos, Vector3 scale, Color color)
    {
        GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
        box.name = name;
        box.transform.SetParent(parent, false);
        box.transform.localPosition = localPos;
        box.transform.localScale = scale;

        Renderer rend = box.GetComponent<Renderer>();
        if (rend != null)
        {
            rend.sharedMaterial = GetOrCreateMaterial(color);
        }

        return box;
    }

    private static GameObject CreateThemedTerrain(MapSpec spec)
    {
        if (!AssetDatabase.IsValidFolder("Assets/TerrainData"))
        {
            AssetDatabase.CreateFolder("Assets", "TerrainData");
        }
        if (!AssetDatabase.IsValidFolder(TerrainDataFolder))
        {
            AssetDatabase.CreateFolder("Assets/TerrainData", "Maps");
        }

        string tdPath = $"{TerrainDataFolder}/TerrainData_{spec.sceneName}.asset";
        if (File.Exists(tdPath))
        {
            AssetDatabase.DeleteAsset(tdPath);
        }

        TerrainData terrainData = new TerrainData();
        terrainData.heightmapResolution = 257;
        terrainData.alphamapResolution = 256;
        terrainData.baseMapResolution = 256;
        terrainData.size = new Vector3(MapSize, 80f, MapSize);
        terrainData.terrainLayers = GetOrderedTerrainLayersForTheme(spec.theme);

        AssetDatabase.CreateAsset(terrainData, tdPath);

        GameObject terrainObj = Terrain.CreateTerrainGameObject(terrainData);
        terrainObj.name = $"Terrain_{spec.sceneName}";
        terrainObj.transform.position = new Vector3(-MapSize * 0.5f, 0f, -MapSize * 0.5f);
        terrainObj.isStatic = true;
        return terrainObj;
    }

    private static TerrainLayer[] GetOrderedTerrainLayersForTheme(string theme)
    {
        string primaryPath = "Assets/Polyeler/EssentialNaturePack/Terrain/Forest_GreenGround.terrainlayer";
        switch (theme)
        {
            case "gas":
            case "border":
                primaryPath = "Assets/Polyeler/EssentialNaturePack/Terrain/Forest_Ground.terrainlayer";
                break;
            case "police":
            case "hospital":
            case "power":
            case "helipad":
                primaryPath = "Assets/TerrainSampleAssets/TerrainLayers/Rock_TerrainLayer.terrainlayer";
                break;
            case "industrial":
                primaryPath = "Assets/TerrainSampleAssets/TerrainLayers/Muddy_TerrainLayer.terrainlayer";
                break;
            case "military":
                primaryPath = "Assets/TerrainSampleAssets/TerrainLayers/Grass_Dry_TerrainLayer.terrainlayer";
                break;
        }

        string[] candidatePaths = new string[]
        {
            primaryPath,
            "Assets/Polyeler/EssentialNaturePack/Terrain/Forest_GreenGround.terrainlayer",
            "Assets/Polyeler/EssentialNaturePack/Terrain/Forest_Road.terrainlayer",
            "Assets/Polyeler/EssentialNaturePack/Terrain/Forest_Ground.terrainlayer",
            "Assets/Polyeler/EssentialNaturePack/Terrain/Forest_Leaves.terrainlayer",
            "Assets/TerrainSampleAssets/TerrainLayers/Rock_TerrainLayer.terrainlayer",
            "Assets/TerrainSampleAssets/TerrainLayers/Muddy_TerrainLayer.terrainlayer",
            "Assets/TerrainSampleAssets/TerrainLayers/Grass_Dry_TerrainLayer.terrainlayer"
        };

        List<TerrainLayer> layers = new List<TerrainLayer>();
        HashSet<TerrainLayer> added = new HashSet<TerrainLayer>();

        foreach (string path in candidatePaths)
        {
            TerrainLayer layer = AssetDatabase.LoadAssetAtPath<TerrainLayer>(path);
            if (layer != null && added.Add(layer))
            {
                layers.Add(layer);
            }
        }

        return layers.ToArray();
    }

    private static Material GetOrCreateMaterial(Color color)
    {
        const string matFolder = "Assets/Materials/GeneratedMaps";
        if (!AssetDatabase.IsValidFolder("Assets/Materials"))
        {
            AssetDatabase.CreateFolder("Assets", "Materials");
        }
        if (!AssetDatabase.IsValidFolder(matFolder))
        {
            AssetDatabase.CreateFolder("Assets/Materials", "GeneratedMaps");
        }

        Color32 c32 = color;
        string matPath = $"{matFolder}/Mat_{c32.r:X2}{c32.g:X2}{c32.b:X2}.mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
        if (mat == null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            mat = new Material(shader);
            mat.color = color;
            AssetDatabase.CreateAsset(mat, matPath);
        }
        return mat;
    }

    private static void UpdateBuildSettings(List<string> newScenePaths)
    {
        List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        HashSet<string> existing = new HashSet<string>();
        foreach (var s in scenes) existing.Add(s.path);

        foreach (string path in newScenePaths)
        {
            if (!existing.Contains(path))
            {
                scenes.Add(new EditorBuildSettingsScene(path, true));
                existing.Add(path);
            }
        }

        EditorBuildSettings.scenes = scenes.ToArray();
    }
}
