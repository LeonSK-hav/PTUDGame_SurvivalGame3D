using System.Collections.Generic;
using System.IO;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Tự động nạp toàn bộ tài nguyên thật của dự án vào Resources/Map248AssetCatalog.asset
/// và cung cấp Menu Editor để dựng, bake NavMesh & gắn va chạm cứng vào 3 Scene Map 2, 4, 8.
/// </summary>
[InitializeOnLoad]
public static class Map248BuilderTool
{
    private const string CatalogVersionKey = "Map248BuilderTool_Catalog_v2";
    private const string CatalogAssetPath = "Assets/Resources/Map248AssetCatalog.asset";

    static Map248BuilderTool()
    {
        if (EditorPrefs.GetBool(CatalogVersionKey, false) && File.Exists(CatalogAssetPath))
            return;

        EditorApplication.delayCall += RunInitialCatalogBuild;
    }

    private static void RunInitialCatalogBuild()
    {
        if (Application.isPlaying || EditorApplication.isPlayingOrWillChangePlaymode)
            return;

        EditorPrefs.SetBool(CatalogVersionKey, true);
        BuildOrUpdateCatalogAsset();
    }

    [MenuItem("Tools/SurvivalGame/Bake Map 2, 4, 8 Rich Environments Into Scenes")]
    public static void MenuBakeMaps248()
    {
        BuildOrUpdateCatalogAsset();

        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        string originalScene = SceneManager.GetActiveScene().path;
        string[] targetScenes =
        {
            "Assets/Scenes/Maps/Map02_GasStation.unity",
            "Assets/Scenes/Maps/Map04_Suburbs.unity",
            "Assets/Scenes/Maps/Map08_Industrial.unity"
        };

        for (int i = 0; i < targetScenes.Length; i++)
        {
            string scenePath = targetScenes[i];
            if (!File.Exists(scenePath))
            {
                Debug.LogWarning($"[Map248BuilderTool] Không tìm thấy scene: {scenePath}");
                continue;
            }

            Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            bool changed = Map248RichEnvironmentBuilder.BuildMapIfNeeded(scene, forceRebuild: true);
            changed |= Map248RichEnvironmentBuilder.EnsurePerimeterBorderTreesForScene(scene, Map248AssetCatalog.Load(), forceRebuild: true);
            if (changed)
            {
                // Gắn Collider & NavMeshObstacle cho toàn bộ công trình/cây/thùng mới đặt
                EnvironmentCollisionSetup.ApplyCollisionsToScene(scene);

                // Bake lại NavMesh cho Terrain + toàn bộ kiến trúc mới
                NavMeshSurface surface = Object.FindFirstObjectByType<NavMeshSurface>();
                if (surface != null)
                {
                    surface.collectObjects = CollectObjects.All;
                    surface.BuildNavMesh();
                }

                // Cập nhật 4 góc spawn
                ZombieWaveSpawner spawner = Object.FindFirstObjectByType<ZombieWaveSpawner>();
                if (spawner == null)
                {
                    GameObject spObj = new GameObject("ZombieWaveSpawner");
                    spawner = spObj.AddComponent<ZombieWaveSpawner>();
                }
                spawner.EnsureFourCornerSpawnPoints();

                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                Debug.Log($"[Map248BuilderTool] Đã dựng hoàn chỉnh & lưu {scenePath}");
            }
        }

        if (!string.IsNullOrEmpty(originalScene) && File.Exists(originalScene))
        {
            EditorSceneManager.OpenScene(originalScene, OpenSceneMode.Single);
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
    }

    public static Map248AssetCatalog BuildOrUpdateCatalogAsset()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Resources"))
        {
            AssetDatabase.CreateFolder("Assets", "Resources");
        }

        Map248AssetCatalog cat = AssetDatabase.LoadAssetAtPath<Map248AssetCatalog>(CatalogAssetPath);
        if (cat == null)
        {
            cat = ScriptableObject.CreateInstance<Map248AssetCatalog>();
            AssetDatabase.CreateAsset(cat, CatalogAssetPath);
        }

        cat.worldItemPrefab = LoadPrefab("Assets/Prefab/WorldItem_Prefab.prefab");

        // 1. GasStation (Map 2)
        const string gs = "Assets/ForEnviroment/GasStation/GasStation/Prefabs";
        cat.slabFloor = LoadPrefab($"{gs}/P_RSG_Slab_Floor.prefab");
        cat.slabRoof = LoadPrefab($"{gs}/P_RSG_Slab_Roof.prefab");
        cat.slabCeiling = LoadPrefab($"{gs}/P_RSG_Slab_Ceiling.prefab");
        cat.wallStraight = LoadPrefab($"{gs}/P_RSG_Wall_Straight.prefab");
        cat.wallWindow = LoadPrefab($"{gs}/P_RSG_Wall_Window.prefab");
        cat.wallDoor = LoadPrefab($"{gs}/P_RSG_Wall_Door.prefab");
        cat.wallColumn = LoadPrefab($"{gs}/P_RSG_Wall_Column.prefab");
        cat.pavementStraight = LoadPrefab($"{gs}/P_RSG_Pavement_Straight_A.prefab");
        cat.pavementCorner = LoadPrefab($"{gs}/P_RSG_Pavement_Corner_A.prefab");
        cat.shopCounter = LoadPrefab($"{gs}/P_RSG_ShopCounter.prefab");
        cat.shelf = LoadPrefab($"{gs}/P_RSG_Shelf.prefab");
        cat.iceFreezer = LoadPrefab($"{gs}/P_RSG_IceFreezer.prefab");
        cat.cashRegister = LoadPrefab($"{gs}/P_RSG_CashRegister.prefab");
        cat.gasLamp = LoadPrefab($"{gs}/P_RSG_Lamp.prefab");
        cat.foodCan = LoadPrefab($"{gs}/P_RSG_FoodCan.prefab");
        cat.sodaCan = LoadPrefab($"{gs}/P_RSG_SodaCan.prefab");
        cat.waterBottle = LoadPrefab($"{gs}/P_RSG_WaterBottle.prefab");

        // 2. Slavic World Free Houses & Suburb Roads (Map 4)
        const string sw = "Assets/ForEnviroment/House_interior/Slavic World Free/Prefabs";
        cat.house01a = LoadPrefab($"{sw}/Town/Building/EA03_Town_House_Comp_01a_PRE.prefab");
        cat.house02a = LoadPrefab($"{sw}/Town/Building/EA03_Town_House_Comp_02a_PRE.prefab");
        cat.house03a = LoadPrefab($"{sw}/Town/Building/EA03_Town_House_Comp_03a_PRE.prefab");
        cat.house03b = LoadPrefab($"{sw}/Town/Building/EA03_Town_House_Comp_03b_PRE.prefab");
        cat.house03c = LoadPrefab($"{sw}/Town/Building/EA03_Town_House_Comp_03c_PRE.prefab");
        cat.admin01a = LoadPrefab($"{sw}/Town/Administrative/EA03_Town_Building_Administrative _01a_PRE.prefab");
        cat.admin01c = LoadPrefab($"{sw}/Town/Administrative/EA03_Town_Building_Administrative _01c_PRE.prefab");
        cat.convenience01a = LoadPrefab($"{sw}/Village/Building/Other/EA03_Bld_Village_Convenience_01a_PRE.prefab");
        cat.shed03b = LoadPrefab($"{sw}/Village/Building/Shed/EA03_Village_OutBuilding_Shed_03b_PRE.prefab");
        cat.pentHouse01a = LoadPrefab($"{sw}/Village/OutBuilding/EA03_Village_OutBuilding_PentHouse_01a_PRE.prefab");
        cat.roadCobble = LoadPrefab($"{sw}/Environment/Road/EA03_Environment_Road_Cobble_01a_PRE.prefab");
        cat.roadCobbleCorner = LoadPrefab($"{sw}/Environment/Road/EA03_Environment_Road_Cobble_Corner_01a_PRE.prefab");
        cat.roadIsland = LoadPrefab($"{sw}/Environment/RoadIsland/EA03_Environment_RoadIsland_08_PRE.prefab");

        const string tk = "Assets/ForEnviroment/ThinkixStudios/LowPolyPoliceStationFree/Prefabs";
        cat.asphaltLarge = LoadPrefab($"{tk}/Roads/TileAsphaltLarge.prefab");
        cat.asphaltSmall = LoadPrefab($"{tk}/Roads/TileAsphaltSmall.prefab");
        cat.roadBarrier = LoadPrefab($"{tk}/Props/Road_Barrier.prefab");
        cat.roadBollard = LoadPrefab($"{tk}/Props/Road_Bollard.prefab");
        cat.roadTire = LoadPrefab($"{tk}/Props/Road_Tire.prefab");

        // 3. Tyuris Industrial Pack (Map 8)
        const string ty = "Assets/ForEnviroment/Tyuris/Low_Poly_Industrial_Pack_Lite/Prefabs";
        cat.heavyFurnace = LoadPrefab($"{ty}/Buildings/HeavyFurnace.prefab");
        cat.warehouse1 = LoadPrefab($"{ty}/Buildings/Warehouse1.prefab");
        cat.silo1 = LoadPrefab($"{ty}/Silo/Silo1.prefab");
        cat.tankHorizontal1 = LoadPrefab($"{ty}/Tank/Tank_Horizontal1.prefab");
        cat.forklift = LoadPrefab($"{ty}/Vehicle/Forklift.prefab");
        cat.palletInd = LoadPrefab($"{ty}/Pallet/Pallet.prefab");
        cat.catwalk2x2 = LoadPrefab($"{ty}/Catwalk/Catwalk_2x2.prefab");
        cat.catwalkJunction = LoadPrefab($"{ty}/Catwalk/Catwalk_2x2_Junction.prefab");
        cat.catwalkSupport2m = LoadPrefab($"{ty}/Catwalk/Catwalk_Support_2m_Cross.prefab");
        cat.railingDual = LoadPrefab($"{ty}/Catwalk/Railing_Straight_Dual.prefab");
        cat.pipe4m = LoadPrefab($"{ty}/Pipe/Pipe_0.5x4.prefab");
        cat.pipe2m = LoadPrefab($"{ty}/Pipe/Pipe_0.5x2.prefab");
        cat.pipeValve = LoadPrefab($"{ty}/Pipe/Pipe_0.5x1_Valve.prefab");
        cat.pipeCorner = LoadPrefab($"{ty}/Pipe/Pipe_0.5x1_Corner.prefab");
        cat.roadStraight = LoadPrefab($"{ty}/Road/Road_Straight_Line.prefab");
        cat.roadJunction = LoadPrefab($"{ty}/Road/Road_Junction.prefab");
        cat.roadCorner = LoadPrefab($"{ty}/Road/Road_Corner_Line.prefab");
        cat.terrainConcrete = LoadPrefab($"{ty}/Terrain/Terrain_Concrete.prefab");

        // 4. TowerPack
        const string tw = "Assets/ForEnviroment/TowerPack/Perfabs";
        cat.tower1 = LoadPrefab($"{tw}/Tower1.prefab");
        cat.tower4 = LoadPrefab($"{tw}/Tower4.prefab");
        cat.tower5 = LoadPrefab($"{tw}/Tower5.prefab");
        cat.tower6 = LoadPrefab($"{tw}/Tower6.prefab");
        cat.tower7 = LoadPrefab($"{tw}/Tower7.prefab");
        cat.tower8 = LoadPrefab($"{tw}/Tower8.prefab");
        cat.tower9 = LoadPrefab($"{tw}/Tower9.prefab");
        cat.tower10 = LoadPrefab($"{tw}/Tower10.prefab");

        // 5. Polygon-Lite & Military Props
        const string pl = "Assets/ForEnviroment/Polygon-Lite Survival Collection/Prefabs";
        cat.barrelClosed = LoadPrefab($"{pl}/SM_Barrel_Closed_01_A.prefab");
        cat.barrelOpen = LoadPrefab($"{pl}/SM_Barrel_Open_01.prefab");
        cat.canister = LoadPrefab($"{pl}/SM_Canister_01.prefab");
        cat.gasCylinder1 = LoadPrefab($"{pl}/SM_GAS_CYLINDER_01.prefab");
        cat.gasCylinder2 = LoadPrefab($"{pl}/SM_GAS_CYLINDER_02.prefab");
        cat.pallet1 = LoadPrefab($"{pl}/SM_Pallet_01.prefab");
        cat.pallet3 = LoadPrefab($"{pl}/SM_Pallet_03.prefab");
        cat.tentA = LoadPrefab($"{pl}/Tent_A_01.prefab");
        cat.assembledTentA = LoadPrefab($"{pl}/Assembled_Tent_A.prefab");
        cat.bonfire = LoadPrefab($"{pl}/Bonfire_01.prefab");
        cat.workbench = LoadPrefab($"{pl}/SM_Workbench.prefab");
        cat.scrapMetal1 = LoadPrefab($"{pl}/SM_Scrap_Metal_01.prefab");
        cat.scrapMetal2 = LoadPrefab($"{pl}/SM_Scrap_Metal_02.prefab");
        cat.cement01 = LoadPrefab($"{pl}/SM_CEMENT_01.prefab");
        cat.woods02 = LoadPrefab($"{pl}/SM_Woods_02.prefab");

        const string mil = "Assets/ForAnimals/ithappy/Military_Free/Prefabs";
        cat.hummer003 = LoadPrefab($"{mil}/Vehicles/Hummer_003.prefab");
        cat.tank006 = LoadPrefab($"{mil}/Vehicles/Tank_006.prefab");
        cat.generator004 = LoadPrefab($"{mil}/Vehicles/Generator_004.prefab");
        cat.barrel005 = LoadPrefab($"{mil}/Decorations/Barrel_005.prefab");
        cat.barrier004 = LoadPrefab($"{mil}/Decorations/Barrier_004.prefab");
        cat.barrier008 = LoadPrefab($"{mil}/Decorations/Barrier_008.prefab");
        cat.barrier015 = LoadPrefab($"{mil}/Decorations/Barrier_015.prefab");
        cat.box003 = LoadPrefab($"{mil}/Decorations/Box_003.prefab");
        cat.box005 = LoadPrefab($"{mil}/Decorations/Box_005.prefab");
        cat.box022 = LoadPrefab($"{mil}/Decorations/Box_022.prefab");
        cat.hedgehog001 = LoadPrefab($"{mil}/Decorations/Hedgehog_001.prefab");
        cat.tires001 = LoadPrefab($"{mil}/Decorations/Tires_001.prefab");
        cat.tent002 = LoadPrefab($"{mil}/Buildings/Tent_002.prefab");
        cat.tower003 = LoadPrefab($"{mil}/Buildings/Tower_003.prefab");

        // 6. Trash & Atmosphere
        const string tr = "Assets/ForEnviroment/Chai,food_bins/Prefabs";
        cat.trashBin = LoadPrefab($"{tr}/TrashContainer/Prefab_TrashBin.prefab");
        cat.trashCart = LoadPrefab($"{tr}/TrashContainer/Prefab_TrashCart.prefab");
        cat.trashCartOpened = LoadPrefab($"{tr}/TrashContainer/Prefab_TrashCart_Opened.prefab");
        cat.trashBag = LoadPrefab($"{tr}/Trashbag/Prefab_TrashBag.prefab");
        cat.trashBagSpilled = LoadPrefab($"{tr}/Trashbag/Prefab_Trashbag_Spilled.prefab");
        cat.trashGroup1 = LoadPrefab($"{tr}/TrashGroup/Prefab_TrashGroup_1.prefab");
        cat.trashGroup5 = LoadPrefab($"{tr}/TrashGroup/Prefab_TrashGroup_5.prefab");
        cat.trashGroup9 = LoadPrefab($"{tr}/TrashGroup/Prefab_TrashGroup_9.prefab");
        cat.trashPile1 = LoadPrefab($"{tr}/TrashPile/Prefab_Pile1.prefab");
        cat.trashPile2 = LoadPrefab($"{tr}/TrashPile/Prefab_Pile2.prefab");
        cat.stain1 = LoadPrefab($"{tr}/Stain/Prefab_Stain1.prefab");
        cat.stain2 = LoadPrefab($"{tr}/Stain/Prefab_Stain2.prefab");
        cat.flies = LoadPrefab($"{tr}/Flies.prefab");

        // 7. Nature
        const string nat = "Assets/ForEnviroment/Trees/EssentialNaturePack/Prefabs";
        cat.pine = LoadPrefab($"{nat}/Pine.prefab");
        cat.sawtoothOak = LoadPrefab($"{nat}/SawtoothOak.prefab");
        cat.planeTree = LoadPrefab($"{nat}/PlaneTree.prefab");
        cat.ginkgoWood = LoadPrefab($"{nat}/Ginkgo_wood.prefab");
        cat.cherryBlossom = LoadPrefab($"{nat}/CherryBlossom.prefab");
        cat.japaneseCedar = LoadPrefab($"{nat}/JapaneseCedar.prefab");
        cat.japaneseCypress = LoadPrefab($"{nat}/JapaneseCypress.prefab");
        cat.littleBamboo = LoadPrefab($"{nat}/LittleBamboo.prefab");
        cat.decayedWoodC = LoadPrefab($"{nat}/Decayed_wood_C.prefab");
        cat.decayedWoodD = LoadPrefab($"{nat}/Decayed_wood_D.prefab");
        cat.decayedWoodE = LoadPrefab($"{nat}/Decayed_wood_E.prefab");
        cat.rockA = LoadPrefab($"{nat}/Rock_A.prefab");
        cat.rockB = LoadPrefab($"{nat}/Rock_B.prefab");
        cat.rockC = LoadPrefab($"{nat}/Rock_C.prefab");
        cat.rockD = LoadPrefab($"{nat}/Rock_D.prefab");

        const string tsa = "Assets/TerrainSampleAssets/Prefabs";
        cat.bushA = LoadPrefab($"{tsa}/Bush_A.prefab");
        cat.bushB = LoadPrefab($"{tsa}/Bush_B.prefab");
        cat.bushDryA = LoadPrefab($"{tsa}/BushDry_A.prefab");
        cat.fernA = LoadPrefab($"{tsa}/Fern_A.prefab");
        cat.grassA = LoadPrefab($"{tsa}/Grass_A.prefab");
        cat.grassDryA = LoadPrefab($"{tsa}/GrassDry_A.prefab");
        cat.heatherA = LoadPrefab($"{tsa}/Heather_A.prefab");

        // 8. Thematic Loot Items
        PopulateItemList(cat.map2Shirts, new[]
        {
            "Assets/Items/npc_csl_shirtopenrolled_00m_01_01.asset",
            "Assets/Items/npc_csl_shirtopenrolled_00f_01_01.asset",
            "Assets/Items/npc_csl_tshirt_00m_01_01.asset",
            "Assets/Items/npc_csl_tshirt_00f_01_01.asset"
        });
        PopulateItemList(cat.map2Pants, new[]
        {
            "Assets/Items/npc_csl_pants_00m_01_01.asset",
            "Assets/Items/npc_csl_pants_00f_01_01.asset",
            "Assets/Items/npc_csl_pants_00m_01_02.asset"
        });
        PopulateItemList(cat.map2ShotgunAmmo, new[] { "Assets/Items/12G_low.asset" });
        PopulateItemList(cat.map2Weapons, new[]
        {
            "Assets/Items/Bennelli_M4.asset",
            "Assets/Items/SM_Hammer.asset",
            "Assets/Items/Pan.asset"
        });
        PopulateItemList(cat.map2Food, new[]
        {
            "Assets/Items/Canned_food_B_01.asset",
            "Assets/Items/Small_Canned_Food_D_03.asset",
            "Assets/Items/Apple_01.asset",
            "Assets/Items/Orange_01.asset"
        });

        PopulateItemList(cat.map4Helmets, new[]
        {
            "Assets/Items/helmet_blue.asset",
            "Assets/Items/helmet_green.asset",
            "Assets/Items/helmet_grey.asset",
            "Assets/Items/helmet_red.asset",
            "Assets/Items/CowboyHat_DarkDirty.asset",
            "Assets/Items/CowboyHat_StitchedBlack.asset",
            "Assets/Items/FarmerHat_Brown.asset"
        });
        PopulateItemList(cat.map4Boots, new[]
        {
            "Assets/Items/npc_csl_shoe_01_00_01.asset",
            "Assets/Items/npc_csl_shoe_01_00_01bw.asset",
            "Assets/Items/npc_csl_shoe_01_00_02.asset",
            "Assets/Items/npc_csl_shoe_01_00_03.asset"
        });
        PopulateItemList(cat.map4Supplies, new[]
        {
            "Assets/Items/SM_Chuck_Pistol_Box_9.19.asset",
            "Assets/Items/12G_low.asset",
            "Assets/Items/Meat_01.asset",
            "Assets/Items/Canned_food_B_01.asset"
        });

        PopulateItemList(cat.map8HeavyAmmo, new[]
        {
            "Assets/Items/Ammo_9x39mm_SPP.asset",
            "Assets/Items/SM_Cartridges_9.19 (3).asset",
            "Assets/Items/12G_low.asset"
        });
        PopulateItemList(cat.map8HeavyWeapons, new[]
        {
            "Assets/Items/M249.asset",
            "Assets/Items/AK74.asset",
            "Assets/Items/M4_8.asset",
            "Assets/Items/M107.asset",
            "Assets/Items/SM_Special_Submachine_Gun_Clean.asset"
        });
        PopulateItemList(cat.map8Supplies, new[]
        {
            "Assets/Items/Meat_02.asset",
            "Assets/Items/Meat_03.asset",
            "Assets/Items/Canned_food_B_01.asset"
        });

        EditorUtility.SetDirty(cat);
        AssetDatabase.SaveAssets();
        Map248AssetCatalog.ClearCache();
        return cat;
    }

    private static GameObject LoadPrefab(string path)
    {
        return AssetDatabase.LoadAssetAtPath<GameObject>(path);
    }

    private static void PopulateItemList(List<ItemData> target, string[] paths)
    {
        target.Clear();
        for (int i = 0; i < paths.Length; i++)
        {
            ItemData item = AssetDatabase.LoadAssetAtPath<ItemData>(paths[i]);
            if (item != null && !target.Contains(item))
            {
                target.Add(item);
            }
        }
    }
}
