using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Tự động chuẩn hóa kích thước 2 bộ skin Creature_Monsters_X và Mini Legion Rock Golem PBR HP Polyart
/// cho bằng các skin Zombie còn lại (~1.90m), tạo Animator Controller chuẩn cho ZombieAI,
/// và xây dựng ZombieSkinDatabase trong Assets/Resources để đa dạng hóa skin theo từng Map.
/// </summary>
[InitializeOnLoad]
public static class ZombieSystemAssetBuilder
{
    private const string SetupVersionKey = "ZombieSystemAssetBuilder_v3";
    private const string DatabaseAssetPath = "Assets/Resources/ZombieSkinDatabase.asset";

    private const string MonsterFolder = "Assets/ForZombies/Creature_Monsters_X";
    private const string MonsterControllerPath = "Assets/ForZombies/Creature_Monsters_X/Monster_X_ZombieController.controller";

    private const string GolemFolder = "Assets/ForZombies/Mini Legion Rock Golem PBR HP Polyart";
    private const string GolemControllerPath = "Assets/ForZombies/Mini Legion Rock Golem PBR HP Polyart/Animations/Golem_ZombieController.controller";

    private const string HumanZombieControllerPath = "Assets/Animations/Pistol/Zombie.controller";
    private const string ClownControllerPath = "Assets/ForZombies/Clown monster/clown monster_Animator Controller.controller";

    static ZombieSystemAssetBuilder()
    {
        if (EditorPrefs.GetBool(SetupVersionKey, false) && File.Exists(DatabaseAssetPath))
            return;

        EditorApplication.delayCall += RunInitialBuild;
    }

    private static void RunInitialBuild()
    {
        if (Application.isPlaying || EditorApplication.isPlayingOrWillChangePlaymode)
            return;

        EditorPrefs.SetBool(SetupVersionKey, true);
        BuildControllersScalePrefabsAndDatabase();
    }

    [MenuItem("Tools/SurvivalGame/Setup Zombie Skins & 4-Corner Spawners In Maps")]
    public static void MenuSetupAll()
    {
        BuildControllersScalePrefabsAndDatabase();
        BakeDiversifiedSkinsAndSpawnersIntoAllMaps();
    }

    public static void BuildControllersScalePrefabsAndDatabase()
    {
        // 1. Bật Loop Time cho animation Idle / Walk / Run của Monster_X
        EnsureFbxLoopTimes(new[]
        {
            $"{MonsterFolder}/Animation/Monster_X@Idle.FBX",
            $"{MonsterFolder}/Animation/Monster_X@Walk.FBX",
            $"{MonsterFolder}/Animation/Monster_X@Walk_Mec.FBX",
            $"{MonsterFolder}/Animation/Monster_X@Run.FBX",
            $"{MonsterFolder}/Animation/Monster_X@Run_Mec.FBX"
        });

        // 2. Tạo Animator Controller tương thích hoàn toàn với ZombieAI cho Monster_X & Golem
        RuntimeAnimatorController monsterCtrl = EnsureMonsterXController();
        RuntimeAnimatorController golemCtrl = EnsureGolemController();
        RuntimeAnimatorController humanCtrl = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(HumanZombieControllerPath);
        RuntimeAnimatorController clownCtrl = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(ClownControllerPath);

        // 3. Chỉnh kích thước 5 prefab Monster_X và 3 prefab Golem khớp chiều cao chuẩn (1.90m)
        string[] monsterPrefabs =
        {
            $"{MonsterFolder}/Prefabs/Monster_X_Black.prefab",
            $"{MonsterFolder}/Prefabs/Monster_X_Brown.prefab",
            $"{MonsterFolder}/Prefabs/Monster_X_Green.prefab",
            $"{MonsterFolder}/Prefabs/Monster_X_Purple.prefab",
            $"{MonsterFolder}/Prefabs/Monster_X_Turquoise.prefab"
        };
        CalibratePrefabs(monsterPrefabs, monsterCtrl, ZombieSkinDatabase.DefaultHumanSkinHeight);

        string[] golemPrefabs =
        {
            $"{GolemFolder}/Prefabs/HP_Golem.prefab",
            $"{GolemFolder}/Prefabs/PBR_Golem.prefab",
            $"{GolemFolder}/Prefabs/Polyart_Golem.prefab"
        };
        CalibratePrefabs(golemPrefabs, golemCtrl, ZombieSkinDatabase.DefaultHumanSkinHeight);

        // 4. Chuyển material của Kevin Iglesias Zombie sang URP Lit nếu đang dùng Standard (tránh bị hồng)
        EnsureKevinIglesiasZombieMaterialUrp();

        // 5. Tạo / cập nhật kho Resources/ZombieSkinDatabase.asset
        BuildOrUpdateDatabase(humanCtrl, clownCtrl, monsterCtrl, golemCtrl);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        ZombieSkinDatabase.ClearCache();
        Debug.Log("[ZombieSystemAssetBuilder] Đã chuẩn hóa kích thước Monster_X & Rock Golem (1.90m) và nạp đủ 16 skin vào Resources/ZombieSkinDatabase.asset.");
    }

    private static void EnsureFbxLoopTimes(string[] fbxPaths)
    {
        for (int i = 0; i < fbxPaths.Length; i++)
        {
            ModelImporter importer = AssetImporter.GetAtPath(fbxPaths[i]) as ModelImporter;
            if (importer == null) continue;

            ModelImporterClipAnimation[] clips = importer.clipAnimations;
            bool changed = false;

            if (clips == null || clips.Length == 0)
            {
                clips = importer.defaultClipAnimations;
                if (clips != null && clips.Length > 0) changed = true;
            }
            if (clips == null || clips.Length == 0) continue;

            for (int c = 0; c < clips.Length; c++)
            {
                if (!clips[c].loopTime)
                {
                    clips[c].loopTime = true;
                    changed = true;
                }
            }

            if (changed)
            {
                importer.clipAnimations = clips;
                importer.SaveAndReimport();
            }
        }
    }

    private static RuntimeAnimatorController EnsureMonsterXController()
    {
        AnimationClip idle = LoadFirstClip($"{MonsterFolder}/Animation/Monster_X@Idle.FBX");
        AnimationClip walk = LoadFirstClip($"{MonsterFolder}/Animation/Monster_X@Walk_Mec.FBX") ?? LoadFirstClip($"{MonsterFolder}/Animation/Monster_X@Walk.FBX");
        AnimationClip run = LoadFirstClip($"{MonsterFolder}/Animation/Monster_X@Run_Mec.FBX") ?? LoadFirstClip($"{MonsterFolder}/Animation/Monster_X@Run.FBX");
        AnimationClip attack = LoadFirstClip($"{MonsterFolder}/Animation/Monstrer_X@Attack(1).FBX") ?? LoadFirstClip($"{MonsterFolder}/Animation/Monster_X@Attack(2).FBX");
        AnimationClip hit = LoadFirstClip($"{MonsterFolder}/Animation/Monster_X@Get_Hit.FBX");
        AnimationClip death = LoadFirstClip($"{MonsterFolder}/Animation/Monster_X@Dead.FBX");

        return BuildStandardZombieController(MonsterControllerPath, idle, walk, run, attack, hit, death, runSpeedMultiplier: 1.0f);
    }

    private static RuntimeAnimatorController EnsureGolemController()
    {
        AnimationClip idle = AssetDatabase.LoadAssetAtPath<AnimationClip>($"{GolemFolder}/Animations/Idle.anim");
        AnimationClip walk = AssetDatabase.LoadAssetAtPath<AnimationClip>($"{GolemFolder}/Animations/Walk.anim");
        AnimationClip attack = AssetDatabase.LoadAssetAtPath<AnimationClip>($"{GolemFolder}/Animations/Attack01.anim");
        AnimationClip hit = AssetDatabase.LoadAssetAtPath<AnimationClip>($"{GolemFolder}/Animations/GetHit.anim");
        AnimationClip death = AssetDatabase.LoadAssetAtPath<AnimationClip>($"{GolemFolder}/Animations/Die.anim");

        return BuildStandardZombieController(GolemControllerPath, idle, walk, walk, attack, hit, death, runSpeedMultiplier: 1.45f);
    }

    private static AnimationClip LoadFirstClip(string fbxPath)
    {
        Object[] assets = AssetDatabase.LoadAllAssetsAtPath(fbxPath);
        if (assets == null) return null;
        for (int i = 0; i < assets.Length; i++)
        {
            if (assets[i] is AnimationClip clip && !clip.name.StartsWith("__preview__"))
            {
                return clip;
            }
        }
        return null;
    }

    private static RuntimeAnimatorController BuildStandardZombieController(
        string controllerPath,
        AnimationClip idleClip,
        AnimationClip walkClip,
        AnimationClip runClip,
        AnimationClip attackClip,
        AnimationClip hitClip,
        AnimationClip deathClip,
        float runSpeedMultiplier)
    {
        AnimatorController ctrl = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
        ctrl.AddParameter("Speed", AnimatorControllerParameterType.Float);
        ctrl.AddParameter("Run", AnimatorControllerParameterType.Bool);
        ctrl.AddParameter("Death", AnimatorControllerParameterType.Bool);
        ctrl.AddParameter("hit", AnimatorControllerParameterType.Trigger);
        ctrl.AddParameter("attack", AnimatorControllerParameterType.Trigger);

        AnimatorStateMachine sm = ctrl.layers[0].stateMachine;

        AnimatorState idleState = sm.AddState("Idle", new Vector3(100, 260, 0));
        idleState.motion = idleClip;
        sm.defaultState = idleState;

        AnimatorState walkState = sm.AddState("Walk", new Vector3(420, 160, 0));
        walkState.motion = walkClip;

        AnimatorState runState = sm.AddState("Run", new Vector3(420, 320, 0));
        runState.motion = runClip;
        runState.speed = runSpeedMultiplier;

        AnimatorState damageState = sm.AddState("damage", new Vector3(100, 40, 0));
        damageState.motion = hitClip;

        AnimatorState attackState = sm.AddState("attack", new Vector3(280, 90, 0));
        attackState.motion = attackClip;

        AnimatorState deathState = sm.AddState("Death", new Vector3(-160, -40, 0));
        deathState.motion = deathClip;

        // Idle <-> Walk
        AnimatorStateTransition iToW = idleState.AddTransition(walkState);
        iToW.hasExitTime = false;
        iToW.duration = 0.2f;
        iToW.AddCondition(AnimatorConditionMode.Greater, 0.1f, "Speed");
        iToW.AddCondition(AnimatorConditionMode.IfNot, 0f, "Run");

        AnimatorStateTransition wToI = walkState.AddTransition(idleState);
        wToI.hasExitTime = false;
        wToI.duration = 0.2f;
        wToI.AddCondition(AnimatorConditionMode.Less, 0.1f, "Speed");

        // Idle <-> Run
        AnimatorStateTransition iToR = idleState.AddTransition(runState);
        iToR.hasExitTime = false;
        iToR.duration = 0.2f;
        iToR.AddCondition(AnimatorConditionMode.Greater, 0.1f, "Speed");
        iToR.AddCondition(AnimatorConditionMode.If, 0f, "Run");

        AnimatorStateTransition rToI = runState.AddTransition(idleState);
        rToI.hasExitTime = false;
        rToI.duration = 0.2f;
        rToI.AddCondition(AnimatorConditionMode.Less, 0.1f, "Speed");

        // Walk <-> Run
        AnimatorStateTransition wToR = walkState.AddTransition(runState);
        wToR.hasExitTime = false;
        wToR.duration = 0.2f;
        wToR.AddCondition(AnimatorConditionMode.If, 0f, "Run");

        AnimatorStateTransition rToW = runState.AddTransition(walkState);
        rToW.hasExitTime = false;
        rToW.duration = 0.2f;
        rToW.AddCondition(AnimatorConditionMode.IfNot, 0f, "Run");

        // AnyState -> Death
        AnimatorStateTransition anyDeath = sm.AddAnyStateTransition(deathState);
        anyDeath.hasExitTime = false;
        anyDeath.duration = 0.2f;
        anyDeath.canTransitionToSelf = false;
        anyDeath.AddCondition(AnimatorConditionMode.If, 0f, "Death");

        // AnyState -> damage -> Idle
        AnimatorStateTransition anyHit = sm.AddAnyStateTransition(damageState);
        anyHit.hasExitTime = false;
        anyHit.duration = 0.15f;
        anyHit.canTransitionToSelf = false;
        anyHit.AddCondition(AnimatorConditionMode.If, 0f, "hit");
        anyHit.AddCondition(AnimatorConditionMode.IfNot, 0f, "Death");

        AnimatorStateTransition hitToIdle = damageState.AddTransition(idleState);
        hitToIdle.hasExitTime = true;
        hitToIdle.exitTime = 0.85f;
        hitToIdle.duration = 0.15f;

        // AnyState -> attack -> Idle
        AnimatorStateTransition anyAttack = sm.AddAnyStateTransition(attackState);
        anyAttack.hasExitTime = false;
        anyAttack.duration = 0.15f;
        anyAttack.canTransitionToSelf = false;
        anyAttack.AddCondition(AnimatorConditionMode.If, 0f, "attack");
        anyAttack.AddCondition(AnimatorConditionMode.IfNot, 0f, "Death");

        AnimatorStateTransition atkToIdle = attackState.AddTransition(idleState);
        atkToIdle.hasExitTime = true;
        atkToIdle.exitTime = 0.85f;
        atkToIdle.duration = 0.2f;

        EditorUtility.SetDirty(ctrl);
        return ctrl;
    }

    private static void CalibratePrefabs(string[] prefabPaths, RuntimeAnimatorController controller, float targetHeight)
    {
        for (int i = 0; i < prefabPaths.Length; i++)
        {
            string path = prefabPaths[i];
            GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (asset == null) continue;

            // Tạo bản đo tạm ở gốc tọa độ để đọc chiều cao Render chính xác tuyệt đối
            float measuredHeight = 0f;
            float measuredMinY = 0f;
            GameObject probe = Object.Instantiate(asset, Vector3.zero, Quaternion.identity);
            probe.hideFlags = HideFlags.HideAndDontSave;
            try
            {
                Animator probeAnim = probe.GetComponent<Animator>() ?? probe.GetComponentInChildren<Animator>(true);
                if (probeAnim != null)
                {
                    probeAnim.Update(0f);
                }
                if (ZombieSkinDatabase.TryComputeRendererBounds(probe, out Bounds b))
                {
                    measuredHeight = b.size.y;
                    measuredMinY = b.min.y;
                }
            }
            finally
            {
                Object.DestroyImmediate(probe);
            }

            if (measuredHeight <= 0.01f) continue;

            GameObject contents = PrefabUtility.LoadPrefabContents(path);
            if (contents == null) continue;

            try
            {
                bool modified = false;

                float factor = targetHeight / measuredHeight;
                if (Mathf.Abs(factor - 1f) > 0.04f)
                {
                    contents.transform.localScale *= factor;
                    modified = true;
                }

                Animator anim = contents.GetComponent<Animator>() ?? contents.GetComponentInChildren<Animator>(true);
                if (anim != null)
                {
                    if (controller != null && anim.runtimeAnimatorController != controller)
                    {
                        anim.runtimeAnimatorController = controller;
                        modified = true;
                    }
                    if (anim.applyRootMotion)
                    {
                        anim.applyRootMotion = false;
                        modified = true;
                    }
                }

                // Đưa tâm XZ về (0, *, 0) và bàn chân sát mặt sàn local Y = 0
                float scaledMinY = measuredMinY * (Mathf.Abs(factor - 1f) > 0.04f ? factor : 1f);
                if (Mathf.Abs(contents.transform.localPosition.x) > 0.001f ||
                    Mathf.Abs(contents.transform.localPosition.z) > 0.001f ||
                    Mathf.Abs(scaledMinY) > 0.02f)
                {
                    Vector3 lp = contents.transform.localPosition;
                    contents.transform.localPosition = new Vector3(0f, lp.y - scaledMinY, 0f);
                    modified = true;
                }

                if (modified)
                {
                    PrefabUtility.SaveAsPrefabAsset(contents, path);
                }
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(contents);
            }
        }
    }

    private static void BuildOrUpdateDatabase(
        RuntimeAnimatorController humanCtrl,
        RuntimeAnimatorController clownCtrl,
        RuntimeAnimatorController monsterCtrl,
        RuntimeAnimatorController golemCtrl)
    {
        if (!AssetDatabase.IsValidFolder("Assets/Resources"))
        {
            AssetDatabase.CreateFolder("Assets", "Resources");
        }

        ZombieSkinDatabase db = AssetDatabase.LoadAssetAtPath<ZombieSkinDatabase>(DatabaseAssetPath);
        if (db == null)
        {
            db = ScriptableObject.CreateInstance<ZombieSkinDatabase>();
            AssetDatabase.CreateAsset(db, DatabaseAssetPath);
        }

        db.skins.Clear();
        AddSkin(db, "SuitMan_1", "city", "Assets/ForZombies/3D Characters Zombie City Streets Lowpoly Pack - Lite/Prefabs/(P) Characters_Zombie_SuitMan_1.prefab", humanCtrl);
        AddSkin(db, "Pacient_04", "hospital", "Assets/ForZombies/3D Characters Zombie Hospital Lowpoly Pack - Lite/Prefabs/(P) Characters_Zombie_Pacient_04.prefab", humanCtrl);
        AddSkin(db, "Classic_Zombie", "classic", "Assets/Kevin Iglesias/Zombie Animations/Prefabs/Zombie.prefab", humanCtrl);

        AddSkin(db, "Clown_Set1", "clown", "Assets/ForZombies/Clown monster/prefab/base_mesh_set_1.prefab", clownCtrl);
        AddSkin(db, "Clown_Set2", "clown", "Assets/ForZombies/Clown monster/prefab/base_mesh_set_2.prefab", clownCtrl);
        AddSkin(db, "Clown_Set3", "clown", "Assets/ForZombies/Clown monster/prefab/base_mesh_set_3.prefab", clownCtrl);
        AddSkin(db, "Clown_B_Set1", "clown", "Assets/ForZombies/Clown monster/prefab/base_mesh_1_set_1.prefab", clownCtrl);
        AddSkin(db, "Clown_B_Set2", "clown", "Assets/ForZombies/Clown monster/prefab/base_mesh_1_set_2.prefab", clownCtrl);
        AddSkin(db, "Clown_B_Set3", "clown", "Assets/ForZombies/Clown monster/prefab/base_mesh_1_set_3.prefab", clownCtrl);

        AddSkin(db, "Monster_X_Black", "monster", $"{MonsterFolder}/Prefabs/Monster_X_Black.prefab", monsterCtrl);
        AddSkin(db, "Monster_X_Brown", "monster", $"{MonsterFolder}/Prefabs/Monster_X_Brown.prefab", monsterCtrl);
        AddSkin(db, "Monster_X_Green", "monster", $"{MonsterFolder}/Prefabs/Monster_X_Green.prefab", monsterCtrl);
        AddSkin(db, "Monster_X_Purple", "monster", $"{MonsterFolder}/Prefabs/Monster_X_Purple.prefab", monsterCtrl);
        AddSkin(db, "Monster_X_Turquoise", "monster", $"{MonsterFolder}/Prefabs/Monster_X_Turquoise.prefab", monsterCtrl);

        AddSkin(db, "HP_Golem", "golem", $"{GolemFolder}/Prefabs/HP_Golem.prefab", golemCtrl);
        AddSkin(db, "PBR_Golem", "golem", $"{GolemFolder}/Prefabs/PBR_Golem.prefab", golemCtrl);
        AddSkin(db, "Polyart_Golem", "golem", $"{GolemFolder}/Prefabs/Polyart_Golem.prefab", golemCtrl);

        db.healthUIPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefab/Zombie_HP_Bar.prefab");
        db.worldItemPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefab/WorldItem_Prefab.prefab");

        db.animals.Clear();
        AddAnimal(db, "Deer_001", "Hươu Nhiễm Bệnh", "Assets/ForAnimals/ithappy/Animals_FREE/Prefabs/Deer_001.prefab", 110, 10, 2.6f, 5.2f, 30, 0.55f, 1.8f);
        AddAnimal(db, "Dog_001", "Chó Hoang Zombie", "Assets/ForAnimals/ithappy/Animals_FREE/Prefabs/Dog_001.prefab", 85, 12, 2.8f, 5.6f, 25, 0.45f, 1.1f);
        AddAnimal(db, "Tiger_001", "Hổ Đột Biến", "Assets/ForAnimals/ithappy/Animals_FREE/Prefabs/Tiger_001.prefab", 160, 20, 2.8f, 6.0f, 55, 0.65f, 1.4f);
        AddAnimal(db, "Horse_001", "Ngựa Zombie", "Assets/ForAnimals/ithappy/Animals_FREE/Prefabs/Horse_001.prefab", 140, 14, 3.0f, 6.2f, 40, 0.65f, 2.0f);
        AddAnimal(db, "Chicken_001", "Gà Nhiễm Virus", "Assets/ForAnimals/ithappy/Animals_FREE/Prefabs/Chicken_001.prefab", 55, 6, 2.2f, 4.2f, 15, 0.35f, 0.7f);

        db.meatItems.Clear();
        AddMeatItem(db, "Assets/Items/Meat_01.asset");
        AddMeatItem(db, "Assets/Items/Meat_02.asset");
        AddMeatItem(db, "Assets/Items/Meat_03.asset");

        EditorUtility.SetDirty(db);
    }

    private static void AddAnimal(
        ZombieSkinDatabase db,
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
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
        if (prefab == null)
        {
            Debug.LogWarning($"[ZombieSystemAssetBuilder] Không tìm thấy Prefab Animal: {prefabPath}");
            return;
        }

        db.animals.Add(new ZombieAnimalEntry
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

    private static void AddMeatItem(ZombieSkinDatabase db, string itemPath)
    {
        ItemData item = AssetDatabase.LoadAssetAtPath<ItemData>(itemPath);
        if (item != null && !db.meatItems.Contains(item))
        {
            db.meatItems.Add(item);
        }
    }

    private static void AddSkin(ZombieSkinDatabase db, string id, string category, string prefabPath, RuntimeAnimatorController ctrl)
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
        if (prefab == null)
        {
            Debug.LogWarning($"[ZombieSystemAssetBuilder] Không tìm thấy Prefab skin: {prefabPath}");
            return;
        }

        db.skins.Add(new ZombieSkinEntry
        {
            skinId = id,
            category = category,
            skinPrefab = prefab,
            animatorController = ctrl,
            targetHeight = ZombieSkinDatabase.DefaultHumanSkinHeight
        });
    }

    private static void EnsureKevinIglesiasZombieMaterialUrp()
    {
        const string matPath = "Assets/Kevin Iglesias/Zombie Animations/Materials/ZombieMaterial.mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
        Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
        if (mat == null || urpLit == null) return;

        if (mat.shader == null || !mat.shader.name.Contains("Universal Render Pipeline"))
        {
            Texture mainTex = mat.HasProperty("_MainTex") ? mat.GetTexture("_MainTex") : null;
            Color col = mat.HasProperty("_Color") ? mat.GetColor("_Color") : Color.white;
            mat.shader = urpLit;
            if (mainTex != null && mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", mainTex);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", col);
            EditorUtility.SetDirty(mat);
        }
    }

    private static void BakeDiversifiedSkinsAndSpawnersIntoAllMaps()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        ZombieSkinDatabase db = AssetDatabase.LoadAssetAtPath<ZombieSkinDatabase>(DatabaseAssetPath);
        if (db == null) return;

        string originalScene = SceneManager.GetActiveScene().path;
        string[] targetScenes =
        {
            "Assets/Scenes/SampleScene.unity",
            "Assets/Scenes/Maps/Map01_Outskirts.unity",
            "Assets/Scenes/Maps/Map02_GasStation.unity",
            "Assets/Scenes/Maps/Map03_Police.unity",
            "Assets/Scenes/Maps/Map04_Suburbs.unity",
            "Assets/Scenes/Maps/Map05_Hospital.unity",
            "Assets/Scenes/Maps/Map06_Military.unity",
            "Assets/Scenes/Maps/Map07_PowerPlant.unity",
            "Assets/Scenes/Maps/Map08_Industrial.unity",
            "Assets/Scenes/Maps/Map09_Border.unity",
            "Assets/Scenes/Maps/Map10_Helipad.unity"
        };

        for (int s = 0; s < targetScenes.Length; s++)
        {
            string scenePath = targetScenes[s];
            if (!File.Exists(scenePath)) continue;

            Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);

            // Tạo ZombieWaveSpawner & 4 góc tường trong scene
            ZombieWaveSpawner spawner = Object.FindFirstObjectByType<ZombieWaveSpawner>();
            if (spawner == null)
            {
                GameObject spawnerObj = new GameObject("ZombieWaveSpawner");
                spawner = spawnerObj.AddComponent<ZombieWaveSpawner>();
            }
            spawner.EnsureFourCornerSpawnPoints();

            // Thay skin đa dạng cho các zombie sẵn có trong map
            ZombieAI[] zombies = Object.FindObjectsByType<ZombieAI>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < zombies.Length; i++)
            {
                ZombieAI z = zombies[i];
                if (z == null) continue;
                if (z.autoApplyTierStats) z.ApplyTierPreset(z.zombieType);

                List<ZombieSkinEntry> candidates = db.GetCandidatesForMap(scene.name, z.zombieType);
                if (candidates.Count > 0)
                {
                    ZombieSkinDatabase.ApplySkinToZombie(z, candidates[i % candidates.Count]);
                }

                z.roamEntireMap = true;
                z.wanderRadius = Mathf.Max(z.wanderRadius, 55f);
                EditorUtility.SetDirty(z.gameObject);
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        if (!string.IsNullOrEmpty(originalScene) && File.Exists(originalScene))
        {
            EditorSceneManager.OpenScene(originalScene, OpenSceneMode.Single);
        }

        Debug.Log("[ZombieSystemAssetBuilder] Đã cập nhật 4 góc spawn và đa dạng skin zombie vào SampleScene & Map 1 -> 10.");
    }
}
