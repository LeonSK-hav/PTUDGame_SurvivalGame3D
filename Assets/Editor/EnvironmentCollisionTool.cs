using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Công cụ Editor giúp gắn sẵn Collider và NavMeshObstacle (carving) vào toàn bộ Prefab môi trường
/// và các Scene Map (đặc biệt là Map07_PowerPlant & Map09_Border) để Player, Zombie và Động vật
/// không đi xuyên qua cây cối, nhà cửa, tòa nhà và tài nguyên.
/// </summary>
[InitializeOnLoad]
public static class EnvironmentCollisionTool
{
    private const string SessionKey = "EnvironmentCollisionTool_PrefabsChecked";

    private static readonly string[] PrefabSearchFolders =
    {
        "Assets/ForEnviroment",
        "Assets/ForAnimals/ithappy/Military_Free/Prefabs"
    };

    static EnvironmentCollisionTool()
    {
        if (SessionState.GetBool(SessionKey, false))
            return;

        EditorApplication.delayCall += RunStartupPrefabCheck;
    }

    private static void RunStartupPrefabCheck()
    {
        if (Application.isPlaying || EditorApplication.isPlayingOrWillChangePlaymode)
            return;

        SessionState.SetBool(SessionKey, true);
        ApplyToEnvironmentPrefabs(logIfNoChanges: false);
    }

    [MenuItem("Tools/Environment/Add Collision & NavMeshObstacle to Prefabs")]
    public static void MenuAddToPrefabs()
    {
        ApplyToEnvironmentPrefabs(logIfNoChanges: true);
    }

    [MenuItem("Tools/Environment/Apply Collisions to Active Scene")]
    public static void MenuApplyToActiveScene()
    {
        Scene active = SceneManager.GetActiveScene();
        if (!active.IsValid())
            return;

        EnvironmentCollisionSetup.SetupStats stats = EnvironmentCollisionSetup.ApplyCollisionsToScene(active);
        if (stats.CollidersAdded > 0 || stats.NavObstaclesAdded > 0)
        {
            EditorSceneManager.MarkSceneDirty(active);
        }

        Debug.Log($"[EnvironmentCollisionTool] Scene '{active.name}': +{stats.CollidersAdded} Colliders, +{stats.NavObstaclesAdded} NavMeshObstacles.");
    }

    private static void ApplyToEnvironmentPrefabs(bool logIfNoChanges)
    {
        List<string> validFolders = new List<string>();
        for (int i = 0; i < PrefabSearchFolders.Length; i++)
        {
            if (AssetDatabase.IsValidFolder(PrefabSearchFolders[i]))
                validFolders.Add(PrefabSearchFolders[i]);
        }

        if (validFolders.Count == 0)
            return;

        string[] guids = AssetDatabase.FindAssets("t:Prefab", validFolders.ToArray());
        int updatedPrefabs = 0;
        int totalColliders = 0;
        int totalObstacles = 0;

        for (int i = 0; i < guids.Length; i++)
        {
            string assetPath = AssetDatabase.GUIDToAssetPath(guids[i]);
            if (string.IsNullOrEmpty(assetPath))
                continue;

            GameObject prefabRoot = PrefabUtility.LoadPrefabContents(assetPath);
            if (prefabRoot == null)
                continue;

            try
            {
                // Dùng BoxCollider fallback trong Prefab nếu mesh không readable để MeshCollider luôn hợp lệ ở Runtime
                EnvironmentCollisionSetup.SetupStats stats =
                    EnvironmentCollisionSetup.ApplyCollisionsToHierarchy(prefabRoot, allowNonReadableBoxFallback: true);

                if (stats.CollidersAdded > 0 || stats.NavObstaclesAdded > 0)
                {
                    PrefabUtility.SaveAsPrefabAsset(prefabRoot, assetPath);
                    updatedPrefabs++;
                    totalColliders += stats.CollidersAdded;
                    totalObstacles += stats.NavObstaclesAdded;
                }
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(prefabRoot);
            }
        }

        if (updatedPrefabs > 0)
        {
            AssetDatabase.SaveAssets();
            Debug.Log($"[EnvironmentCollisionTool] Đã cập nhật {updatedPrefabs} Prefab môi trường: +{totalColliders} Colliders, +{totalObstacles} NavMeshObstacles.");
        }
        else if (logIfNoChanges)
        {
            Debug.Log("[EnvironmentCollisionTool] Toàn bộ Prefab môi trường đã có đầy đủ Collider & NavMeshObstacle.");
        }
    }
}
