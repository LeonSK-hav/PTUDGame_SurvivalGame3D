using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class IntegrateHomeAndDayNightTool
{
    private const string MainScenePath = "Assets/Scenes/SampleScene.unity";
    private const string SourceScenePath = "Assets/Scenes/(12-12-26)SampleScene 3.unity";
    private static readonly Vector3 TargetHousePosition = new Vector3(559.851074f, 1.0799998f, 501.328094f);

    [MenuItem("Tools/Integrate Home & DayNight Into SampleScene")]
    public static void Run()
    {
        Scene mainScene = EditorSceneManager.OpenScene(MainScenePath, OpenSceneMode.Single);
        Scene sourceScene = EditorSceneManager.OpenScene(SourceScenePath, OpenSceneMode.Additive);

        try
        {
            Canvas mainCanvas = FindMainHudCanvas(mainScene);
            if (mainCanvas == null)
            {
                Debug.LogError("[IntegrateHome] Could not find main HUD Canvas in SampleScene.");
                return;
            }

            Camera mainCamera = FindMainCamera(mainScene);
            Transform playerRoot = FindPlayerRoot(mainScene);
            Light mainSun = FindDirectionalLight(mainScene);

            // 1. Hide btnCamera and btnChangeWeapon in mainCanvas
            HideUiObject(mainCanvas.transform, "btnCamera");
            HideUiObject(mainCanvas.transform, "btnChangeWeapon");

            // 2. Migrate MyHouse (contains TheHouse, fences, Furnitures: Bed, Chest, etc.)
            RemoveIfExistsInScene(mainScene, "MyHouse");
            GameObject myHouse = FindRootByName(sourceScene, "MyHouse");
            if (myHouse != null)
            {
                SceneManager.MoveGameObjectToScene(myHouse, mainScene);
                PlaceHouseAtTarget(myHouse, TargetHousePosition);
            }
            else
            {
                Debug.LogError("[IntegrateHome] MyHouse not found in SampleScene 3.");
            }

            // 3. Migrate HealthBarCanvas and HealthBarManager
            RemoveIfExistsInScene(mainScene, "HealthBarCanvas");
            RemoveIfExistsInScene(mainScene, "HealthBarManager");

            GameObject healthBarCanvasObj = FindRootByName(sourceScene, "HealthBarCanvas");
            Canvas healthBarCanvas = null;
            if (healthBarCanvasObj != null)
            {
                SceneManager.MoveGameObjectToScene(healthBarCanvasObj, mainScene);
                healthBarCanvas = healthBarCanvasObj.GetComponent<Canvas>();
            }
            else
            {
                Debug.LogWarning("[IntegrateHome] HealthBarCanvas not found in SampleScene 3.");
            }

            GameObject healthBarManagerObj = FindRootByName(sourceScene, "HealthBarManager");
            if (healthBarManagerObj != null)
            {
                SceneManager.MoveGameObjectToScene(healthBarManagerObj, mainScene);
                ObjectHealthBarManager manager = healthBarManagerObj.GetComponent<ObjectHealthBarManager>();
                if (manager != null)
                {
                    SerializedObject so = new SerializedObject(manager);
                    SetObjectRef(so, "playerCamera", mainCamera);
                    SetObjectRef(so, "playerRoot", playerRoot);
                    SetObjectRef(so, "uiCanvas", healthBarCanvas != null ? healthBarCanvas : mainCanvas);
                    so.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(manager);
                }
            }
            else
            {
                Debug.LogWarning("[IntegrateHome] HealthBarManager not found in SampleScene 3.");
            }

            // 4. Migrate UI elements from sourceScene Canvas into mainCanvas
            Canvas sourceCanvas = FindSourceHudCanvas(sourceScene);
            GameObject timeTextObj = MigrateUiChild(sourceCanvas, mainCanvas, mainScene, "TimeTextUI");
            GameObject warningTextObj = MigrateUiChild(sourceCanvas, mainCanvas, mainScene, "WarningTextUI");
            GameObject bedPromptObj = MigrateUiChild(sourceCanvas, mainCanvas, mainScene, "BedPromptText");
            GameObject fenceWarningObj = MigrateUiChild(sourceCanvas, mainCanvas, mainScene, "FenceDamageWarningText");
            GameObject sleepDialogObj = MigrateUiChild(sourceCanvas, mainCanvas, mainScene, "SleepWarningDialog");
            GameObject sleepFadeObj = MigrateUiChild(sourceCanvas, mainCanvas, mainScene, "SleepFadePanel");

            // Position TimeTextUI cleanly in the top-right space freed by btnCamera & btnChangeWeapon
            if (timeTextObj != null)
            {
                RectTransform rt = timeTextObj.GetComponent<RectTransform>();
                if (rt != null)
                {
                    rt.anchorMin = new Vector2(0.5f, 0.5f);
                    rt.anchorMax = new Vector2(0.5f, 0.5f);
                    rt.pivot = new Vector2(0.5f, 0.5f);
                    rt.anchoredPosition = new Vector2(785f, 466f);
                    rt.sizeDelta = new Vector2(300f, 60f);
                }

                TextMeshProUGUI tmp = timeTextObj.GetComponent<TextMeshProUGUI>();
                if (tmp != null)
                {
                    tmp.alignment = TextAlignmentOptions.Center;
                }
                EditorUtility.SetDirty(timeTextObj);
            }

            // 5. Migrate DayAndNightCycle onto mainScene's Directional Light
            DayAndNightCycle srcDayNight = FindComponentInScene<DayAndNightCycle>(sourceScene);
            if (srcDayNight != null && mainSun != null)
            {
                DayAndNightCycle dstDayNight = mainSun.GetComponent<DayAndNightCycle>();
                if (dstDayNight == null)
                {
                    dstDayNight = mainSun.gameObject.AddComponent<DayAndNightCycle>();
                }
                EditorUtility.CopySerialized(srcDayNight, dstDayNight);

                SerializedObject so = new SerializedObject(dstDayNight);
                SetObjectRef(so, "sun", mainSun);
                SetObjectRef(so, "timeTextUI", timeTextObj != null ? timeTextObj.GetComponent<TextMeshProUGUI>() : null);
                SetObjectRef(so, "warningTextUI", warningTextObj != null ? warningTextObj.GetComponent<TextMeshProUGUI>() : null);
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(dstDayNight);

                if (dstDayNight.skyboxMaterial != null)
                {
                    RenderSettings.skybox = dstDayNight.skyboxMaterial;
                }
            }
            else
            {
                Debug.LogWarning("[IntegrateHome] Could not migrate DayAndNightCycle (missing source component or main Directional Light).");
            }

            // 6. Re-wire BedInteraction inside MyHouse
            BedInteraction bedInteraction = myHouse != null ? myHouse.GetComponentInChildren<BedInteraction>(true) : null;
            if (bedInteraction != null)
            {
                SerializedObject so = new SerializedObject(bedInteraction);
                SetObjectRef(so, "promptPanel", bedPromptObj);
                SetObjectRef(so, "promptText", bedPromptObj != null ? bedPromptObj.GetComponent<TextMeshProUGUI>() : null);
                SetObjectRef(so, "sleepFadePanel", sleepFadeObj);
                SetObjectRef(so, "sleepFadeCanvasGroup", sleepFadeObj != null ? sleepFadeObj.GetComponent<CanvasGroup>() : null);
                TextMeshProUGUI sleepWellTmp = sleepFadeObj != null ? FindChildComponent<TextMeshProUGUI>(sleepFadeObj.transform, "SleepWellText") : null;
                SetObjectRef(so, "sleepWellText", sleepWellTmp);
                SetObjectRef(so, "playerCamera", mainCamera);
                SetObjectRef(so, "playerRoot", playerRoot);
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(bedInteraction);
            }
            else
            {
                Debug.LogWarning("[IntegrateHome] BedInteraction not found inside MyHouse.");
            }

            // 7. Re-wire FenceHealth inside MyHouse
            FenceHealth fenceHealth = myHouse != null ? myHouse.GetComponentInChildren<FenceHealth>(true) : null;
            if (fenceHealth != null)
            {
                SerializedObject so = new SerializedObject(fenceHealth);
                SetObjectRef(so, "damageWarningPanel", fenceWarningObj);
                SetObjectRef(so, "damageWarningText", fenceWarningObj != null ? fenceWarningObj.GetComponent<TextMeshProUGUI>() : null);
                SetObjectRef(so, "warningDialogPanel", sleepDialogObj);
                TextMeshProUGUI dialogTmp = sleepDialogObj != null ? FindChildComponent<TextMeshProUGUI>(sleepDialogObj.transform, "WarningDialogText") : null;
                Button confirmBtn = sleepDialogObj != null ? FindChildComponent<Button>(sleepDialogObj.transform, "ConfirmSleepButton") : null;
                Button cancelBtn = sleepDialogObj != null ? FindChildComponent<Button>(sleepDialogObj.transform, "CancelSleepButton") : null;
                SetObjectRef(so, "warningDialogText", dialogTmp);
                SetObjectRef(so, "confirmSleepButton", confirmBtn);
                SetObjectRef(so, "cancelSleepButton", cancelBtn);
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(fenceHealth);
            }
            else
            {
                Debug.LogWarning("[IntegrateHome] FenceHealth not found inside MyHouse.");
            }

            EditorSceneManager.MarkSceneDirty(mainScene);
            EditorSceneManager.SaveScene(mainScene);
            Debug.Log("[IntegrateHome] Successfully integrated Home, Fence, Bed, Chest, Day-Night, and UI into SampleScene!");
        }
        finally
        {
            if (sourceScene.IsValid() && sourceScene.isLoaded)
            {
                EditorSceneManager.CloseScene(sourceScene, true);
            }
        }
    }

    private static void PlaceHouseAtTarget(GameObject myHouse, Vector3 targetPos)
    {
        myHouse.transform.position = targetPos;
        Renderer[] renderers = myHouse.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length > 0)
        {
            Bounds bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
            {
                bounds.Encapsulate(renderers[i].bounds);
            }

            Vector3 currentBottomCenter = new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
            Vector3 offset = targetPos - currentBottomCenter;
            myHouse.transform.position += offset;
            Debug.Log($"[IntegrateHome] Placed MyHouse at {myHouse.transform.position} (bounds bottom-center aligned to {targetPos}).");
        }
        else
        {
            Debug.Log($"[IntegrateHome] Placed MyHouse at {myHouse.transform.position}.");
        }
        EditorUtility.SetDirty(myHouse.transform);
    }

    private static GameObject MigrateUiChild(Canvas sourceCanvas, Canvas mainCanvas, Scene mainScene, string objectName)
    {
        if (sourceCanvas == null) return null;

        Transform existing = mainCanvas.transform.Find(objectName);
        if (existing != null)
        {
            Object.DestroyImmediate(existing.gameObject);
        }

        Transform srcTransform = FindChildRecursive(sourceCanvas.transform, objectName);
        if (srcTransform == null)
        {
            Debug.LogWarning($"[IntegrateHome] UI object '{objectName}' not found in SampleScene 3 Canvas.");
            return null;
        }

        GameObject go = srcTransform.gameObject;
        go.transform.SetParent(null, false);
        SceneManager.MoveGameObjectToScene(go, mainScene);
        go.transform.SetParent(mainCanvas.transform, false);
        EditorUtility.SetDirty(go);
        return go;
    }

    private static void HideUiObject(Transform canvasTransform, string objectName)
    {
        Transform t = FindChildRecursive(canvasTransform, objectName);
        if (t != null)
        {
            t.gameObject.SetActive(false);
            EditorUtility.SetDirty(t.gameObject);
            Debug.Log($"[IntegrateHome] Hid UI object '{objectName}'.");
        }
        else
        {
            Debug.LogWarning($"[IntegrateHome] UI object '{objectName}' not found to hide.");
        }
    }

    private static void RemoveIfExistsInScene(Scene scene, string rootName)
    {
        GameObject existing = FindRootByName(scene, rootName);
        if (existing != null)
        {
            Object.DestroyImmediate(existing);
        }
    }

    private static GameObject FindRootByName(Scene scene, string name)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            if (root.name == name) return root;
        }
        return null;
    }

    private static Canvas FindMainHudCanvas(Scene scene)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            if (root.name == "Canvas" && (FindChildRecursive(root.transform, "btnCamera") != null || FindChildRecursive(root.transform, "btnInventory") != null))
            {
                return root.GetComponent<Canvas>();
            }
        }
        return FindComponentInScene<Canvas>(scene);
    }

    private static Canvas FindSourceHudCanvas(Scene scene)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            if (FindChildRecursive(root.transform, "TimeTextUI") != null)
            {
                return root.GetComponent<Canvas>();
            }
        }
        return null;
    }

    private static Camera FindMainCamera(Scene scene)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            foreach (Camera cam in root.GetComponentsInChildren<Camera>(true))
            {
                if (cam.CompareTag("MainCamera") || cam.gameObject.name == "Main Camera")
                {
                    return cam;
                }
            }
        }
        return FindComponentInScene<Camera>(scene);
    }

    private static Transform FindPlayerRoot(Scene scene)
    {
        CharacterController cc = FindComponentInScene<CharacterController>(scene);
        return cc != null ? cc.transform : null;
    }

    private static Light FindDirectionalLight(Scene scene)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            foreach (Light light in root.GetComponentsInChildren<Light>(true))
            {
                if (light.type == LightType.Directional) return light;
            }
        }
        return null;
    }

    private static T FindComponentInScene<T>(Scene scene) where T : Component
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            T comp = root.GetComponentInChildren<T>(true);
            if (comp != null) return comp;
        }
        return null;
    }

    private static Transform FindChildRecursive(Transform parent, string name)
    {
        if (parent.name == name) return parent;
        for (int i = 0; i < parent.childCount; i++)
        {
            Transform found = FindChildRecursive(parent.GetChild(i), name);
            if (found != null) return found;
        }
        return null;
    }

    private static T FindChildComponent<T>(Transform parent, string name) where T : Component
    {
        Transform t = FindChildRecursive(parent, name);
        return t != null ? t.GetComponent<T>() : null;
    }

    [MenuItem("Tools/Create Map Boundary Walls")]
    public static void CreateMapBoundaryWalls()
    {
        Scene activeScene = SceneManager.GetActiveScene();
        RemoveIfExistsInScene(activeScene, "MapBoundaryWalls");

        // Regularized rectangle from user's 4 approximate corners:
        // (452.7, 570.2), (449.7, 421.9), (654.9, 571.3), (656.2, 419.5)
        float minX = 451.2f;
        float maxX = 655.55f;
        float minZ = 420.7f;
        float maxZ = 570.75f;
        float baseY = 1.08f;

        float width = maxX - minX;
        float depth = maxZ - minZ;
        float centerX = (minX + maxX) * 0.5f;
        float centerZ = (minZ + maxZ) * 0.5f;
        float wallHeight = 50f;
        float wallCenterY = baseY + 15f; // Covers terrain dips below 1.08 and high jumps above
        float thickness = 4f;

        GameObject root = new GameObject("MapBoundaryWalls");
        Undo.RegisterCreatedObjectUndo(root, "Create Map Boundary Walls");

        CreateBoundaryWall(root.transform, "Wall_North",
            new Vector3(centerX, wallCenterY, maxZ + thickness * 0.5f),
            new Vector3(width + thickness * 2f, wallHeight, thickness));

        CreateBoundaryWall(root.transform, "Wall_South",
            new Vector3(centerX, wallCenterY, minZ - thickness * 0.5f),
            new Vector3(width + thickness * 2f, wallHeight, thickness));

        CreateBoundaryWall(root.transform, "Wall_West",
            new Vector3(minX - thickness * 0.5f, wallCenterY, centerZ),
            new Vector3(thickness, wallHeight, depth + thickness * 2f));

        CreateBoundaryWall(root.transform, "Wall_East",
            new Vector3(maxX + thickness * 0.5f, wallCenterY, centerZ),
            new Vector3(thickness, wallHeight, depth + thickness * 2f));

        EditorSceneManager.MarkSceneDirty(activeScene);
        Selection.activeGameObject = root;
        Debug.Log($"[IntegrateHome] Created MapBoundaryWalls rectangle: X=[{minX}, {maxX}], Z=[{minZ}, {maxZ}].");
    }

    private static void CreateBoundaryWall(Transform parent, string name, Vector3 position, Vector3 size)
    {
        GameObject wall = new GameObject(name);
        wall.transform.SetParent(parent, false);
        wall.transform.position = position;

        BoxCollider col = wall.AddComponent<BoxCollider>();
        col.isTrigger = false;
        col.size = size;

        NavMeshObstacle obstacle = wall.AddComponent<NavMeshObstacle>();
        obstacle.shape = NavMeshObstacleShape.Box;
        obstacle.size = size;
        obstacle.carving = true;
    }

    [MenuItem("Tools/Migrate TheFences Into SampleScene")]
    public static void MigrateTheFences()
    {
        Scene mainScene = SceneManager.GetActiveScene();
        if (mainScene.path != MainScenePath)
        {
            Debug.LogWarning($"[IntegrateHome] Active scene is '{mainScene.path}', expected '{MainScenePath}'. Proceeding anyway on active scene.");
        }

        Scene sourceScene = EditorSceneManager.OpenScene(SourceScenePath, OpenSceneMode.Additive);
        try
        {
            RemoveIfExistsInScene(mainScene, "TheFences");

            GameObject theFences = FindRootByName(sourceScene, "TheFences");
            if (theFences == null)
            {
                Debug.LogError("[IntegrateHome] TheFences not found in SampleScene 3.");
                return;
            }

            SceneManager.MoveGameObjectToScene(theFences, mainScene);

            GameObject myHouse = FindRootByName(mainScene, "MyHouse");
            if (myHouse != null)
            {
                theFences.transform.position = myHouse.transform.position;
                theFences.transform.rotation = myHouse.transform.rotation;
                theFences.transform.localScale = myHouse.transform.localScale;
            }

            Canvas mainCanvas = FindMainHudCanvas(mainScene);
            if (mainCanvas != null)
            {
                Transform fenceWarningTr = FindChildRecursive(mainCanvas.transform, "FenceDamageWarningText");
                Transform sleepDialogTr = FindChildRecursive(mainCanvas.transform, "SleepWarningDialog");
                GameObject fenceWarningObj = fenceWarningTr != null ? fenceWarningTr.gameObject : null;
                GameObject sleepDialogObj = sleepDialogTr != null ? sleepDialogTr.gameObject : null;

                FenceHealth fenceHealth = theFences.GetComponentInChildren<FenceHealth>(true);
                if (fenceHealth != null)
                {
                    SerializedObject so = new SerializedObject(fenceHealth);
                    SetObjectRef(so, "damageWarningPanel", fenceWarningObj);
                    SetObjectRef(so, "damageWarningText", fenceWarningObj != null ? fenceWarningObj.GetComponent<TextMeshProUGUI>() : null);
                    SetObjectRef(so, "warningDialogPanel", sleepDialogObj);
                    TextMeshProUGUI dialogTmp = sleepDialogObj != null ? FindChildComponent<TextMeshProUGUI>(sleepDialogObj.transform, "WarningDialogText") : null;
                    Button confirmBtn = sleepDialogObj != null ? FindChildComponent<Button>(sleepDialogObj.transform, "ConfirmSleepButton") : null;
                    Button cancelBtn = sleepDialogObj != null ? FindChildComponent<Button>(sleepDialogObj.transform, "CancelSleepButton") : null;
                    SetObjectRef(so, "warningDialogText", dialogTmp);
                    SetObjectRef(so, "confirmSleepButton", confirmBtn);
                    SetObjectRef(so, "cancelSleepButton", cancelBtn);
                    so.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(fenceHealth);
                }
            }

            EditorUtility.SetDirty(theFences);
            EditorSceneManager.MarkSceneDirty(mainScene);
            Debug.Log("[IntegrateHome] Successfully migrated TheFences into SampleScene and wired FenceHealth!");
        }
        finally
        {
            if (sourceScene.IsValid() && sourceScene.isLoaded)
            {
                EditorSceneManager.CloseScene(sourceScene, true);
            }
        }
    }

    [MenuItem("Tools/Scale MyHouse (0.6x - Keep Ground Position)")]
    public static void ScaleMyHouseToFitPlayer()
    {
        Scene activeScene = SceneManager.GetActiveScene();
        GameObject myHouse = FindRootByName(activeScene, "MyHouse");
        if (myHouse == null)
        {
            Debug.LogError("[IntegrateHome] MyHouse not found in active scene.");
            return;
        }

        if (!TryGetRendererBounds(myHouse, out Bounds oldBounds))
        {
            Debug.LogError("[IntegrateHome] No Renderers found under MyHouse.");
            return;
        }

        Vector3 oldBottomCenter = new Vector3(oldBounds.center.x, oldBounds.min.y, oldBounds.center.z);

        Undo.RecordObject(myHouse.transform, "Scale MyHouse 0.6x");
        myHouse.transform.localScale = myHouse.transform.localScale * 0.6f;
        Physics.SyncTransforms();

        if (TryGetRendererBounds(myHouse, out Bounds newBounds))
        {
            Vector3 newBottomCenter = new Vector3(newBounds.center.x, newBounds.min.y, newBounds.center.z);
            myHouse.transform.position += (oldBottomCenter - newBottomCenter);
        }

        EditorUtility.SetDirty(myHouse.transform);
        EditorSceneManager.MarkSceneDirty(activeScene);
        Debug.Log($"[IntegrateHome] Scaled MyHouse to {myHouse.transform.localScale} and kept ground alignment at {oldBottomCenter}.");
    }

    [MenuItem("Tools/Scale Chest & Furniture Only (0.55x)")]
    public static void ScaleFurnituresOnly()
    {
        Scene activeScene = SceneManager.GetActiveScene();
        GameObject myHouse = FindRootByName(activeScene, "MyHouse");
        if (myHouse == null)
        {
            Debug.LogError("[IntegrateHome] MyHouse not found in active scene.");
            return;
        }

        Transform furnitures = FindChildRecursive(myHouse.transform, "Furnitures");
        if (furnitures == null)
        {
            Debug.LogError("[IntegrateHome] Furnitures not found under MyHouse.");
            return;
        }

        for (int i = 0; i < furnitures.childCount; i++)
        {
            Transform item = furnitures.GetChild(i);
            if (!TryGetRendererBounds(item.gameObject, out Bounds oldBounds)) continue;
            float oldMinY = oldBounds.min.y;

            Undo.RecordObject(item, "Scale Furniture 0.55x");
            item.localScale = item.localScale * 0.55f;
            Physics.SyncTransforms();

            if (TryGetRendererBounds(item.gameObject, out Bounds newBounds))
            {
                item.position += new Vector3(0f, oldMinY - newBounds.min.y, 0f);
            }
            EditorUtility.SetDirty(item);
        }

        EditorSceneManager.MarkSceneDirty(activeScene);
        Debug.Log("[IntegrateHome] Scaled all items in Furnitures by 0.55x while keeping them on the floor.");
    }

    private static bool TryGetRendererBounds(GameObject root, out Bounds bounds)
    {
        Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0)
        {
            bounds = default;
            return false;
        }

        bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
        {
            bounds.Encapsulate(renderers[i].bounds);
        }
        return true;
    }

    private static void SetObjectRef(SerializedObject so, string propName, Object value)
    {
        SerializedProperty prop = so.FindProperty(propName);
        if (prop != null)
        {
            prop.objectReferenceValue = value;
        }
        else
        {
            Debug.LogWarning($"[IntegrateHome] SerializedProperty '{propName}' not found on {so.targetObject.GetType().Name}.");
        }
    }
}
