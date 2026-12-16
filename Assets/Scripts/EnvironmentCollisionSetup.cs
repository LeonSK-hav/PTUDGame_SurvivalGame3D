using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

/// <summary>
/// Tự động kiểm tra và gắn Collider (chặn Player & Động vật) cùng NavMeshObstacle (chặn Zombie)
/// cho cây cối, nhà cửa, tòa nhà, công trình và tài nguyên môi trường trong các Map (bao gồm Map 7 & Map 9).
/// Hoạt động tự động khi vào game (Runtime) và cũng có thể chạy trực tiếp từ Editor Menu.
/// </summary>
public static class EnvironmentCollisionSetup
{
    public struct SetupStats
    {
        public int CollidersAdded;
        public int NavObstaclesAdded;
        public int SkippedObjects;
    }

    private static readonly string[] SkipSubtreeTypeNames =
    {
        "PlayerController",
        "PlayerHealth",
        "ZombieAI",
        "CreatureMover",
        "WorldItem",
        "EscapeKeyPickup",
        "EscapePoint",
        "ExtractionPoint",
        "WeaponController",
        "MeleeController"
    };

    private static readonly string[] NonBlockingFoliageOrDecalWords =
    {
        "grass", "fern", "heather", "viola", "moss", "flower", "petal",
        "stain", "decal", "puddle", "paper", "flies", "smoke", "fog",
        "cloud", "water", "leaf", "leaves", "foliage"
    };

    private static readonly string[] GroundSurfaceWords =
    {
        "ground", "floor", "road", "pavement", "sidewalk", "tile", "terrain",
        "path", "carpet", "rug", "platform", "slab", "deck",
        "stair", "stairs", "step", "steps", "ramp", "porch", "terrace", "balcony", "ladder", "bridge"
    };

    private static readonly string[] TreeWords =
    {
        "tree", "pine", "oak", "birch", "spruce", "fir", "willow", "palm",
        "cherryblossom", "bamboo", "eurya", "laurel", "trunk", "sapling", "cypress"
    };

    private static readonly string[] HouseStructureKeywords =
    {
        "thehouse", "lowpolyhouse", "town_house", "town_building", "ea_room",
        "house_comp", "outbuilding", "convenience", "hangar", "warehouse",
        "controlroom", "assembled_tent", "tent_a"
    };

    private static readonly List<Bounds> houseNoZombieBounds = new List<Bounds>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStaticRegistry()
    {
        houseNoZombieBounds.Clear();
    }

    public static bool IsPointInsideAnyHouse(Vector3 worldPos, float margin = 1.2f)
    {
        for (int i = 0; i < houseNoZombieBounds.Count; i++)
        {
            Bounds b = houseNoZombieBounds[i];
            if (worldPos.x >= b.min.x - margin && worldPos.x <= b.max.x + margin &&
                worldPos.z >= b.min.z - margin && worldPos.z <= b.max.z + margin)
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>
    /// Nếu điểm đích (ví dụ Player đang trốn trong nhà) nằm bên trong một ngôi nhà,
    /// đẩy điểm đích của Zombie ra rìa ngoài gần nhất của ngôi nhà để Zombie không chui vào nhà.
    /// </summary>
    public static Vector3 ClampOutsideHouses(Vector3 targetPos, Vector3 zombiePos, float margin = 1.5f)
    {
        Vector3 result = targetPos;
        for (int i = 0; i < houseNoZombieBounds.Count; i++)
        {
            Bounds b = houseNoZombieBounds[i];
            float minX = b.min.x - margin;
            float maxX = b.max.x + margin;
            float minZ = b.min.z - margin;
            float maxZ = b.max.z + margin;

            if (result.x >= minX && result.x <= maxX &&
                result.z >= minZ && result.z <= maxZ)
            {
                // Tìm cạnh gần nhất phía ngoài theo hướng từ tâm nhà ra Zombie (hoặc cạnh gần nhất)
                float dLeft = Mathf.Abs(result.x - minX);
                float dRight = Mathf.Abs(maxX - result.x);
                float dBottom = Mathf.Abs(result.z - minZ);
                float dTop = Mathf.Abs(maxZ - result.z);

                // Ưu tiên phía mặt nhà mà Zombie đang đứng nếu Zombie đã ở ngoài
                if (zombiePos.x < minX) result.x = minX;
                else if (zombiePos.x > maxX) result.x = maxX;
                else if (zombiePos.z < minZ) result.z = minZ;
                else if (zombiePos.z > maxZ) result.z = maxZ;
                else
                {
                    float minD = Mathf.Min(Mathf.Min(dLeft, dRight), Mathf.Min(dBottom, dTop));
                    if (Mathf.Approximately(minD, dLeft)) result.x = minX;
                    else if (Mathf.Approximately(minD, dRight)) result.x = maxX;
                    else if (Mathf.Approximately(minD, dBottom)) result.z = minZ;
                    else result.z = maxZ;
                }
            }
        }
        return result;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void RegisterSceneHook()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;

        Scene activeScene = SceneManager.GetActiveScene();
        if (activeScene.IsValid() && activeScene.isLoaded)
        {
            ApplyCollisionsToScene(activeScene);
        }
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.IsValid() && scene.isLoaded)
        {
            ApplyCollisionsToScene(scene);
        }
    }

    /// <summary>
    /// Duyệt toàn bộ đối tượng trong Scene và bổ sung Collider + NavMeshObstacle cho môi trường còn thiếu va chạm.
    /// </summary>
    public static SetupStats ApplyCollisionsToScene(Scene scene)
    {
        SetupStats stats = new SetupStats();
        if (!scene.IsValid() || !scene.isLoaded)
            return stats;

        houseNoZombieBounds.Clear();
        string lowerScene = scene.name.ToLowerInvariant();
        bool isHomeScene = lowerScene.Contains("sample") || lowerScene.Contains("home");

        GameObject[] roots = scene.GetRootGameObjects();
        for (int i = 0; i < roots.Length; i++)
        {
            ProcessRootHierarchy(roots[i], ref stats, allowNonReadableBoxFallback: !Application.isEditor || Application.isPlaying);
            if (Application.isPlaying && isHomeScene)
            {
                RegisterHouseExclusionZonesInHierarchy(roots[i], ref stats);
            }
        }

        return stats;
    }

    private static void RegisterHouseExclusionZonesInHierarchy(GameObject root, ref SetupStats stats)
    {
        if (root == null || ShouldSkipSubtree(root))
            return;

        Transform[] transforms = root.GetComponentsInChildren<Transform>(true);
        for (int i = 0; i < transforms.Length; i++)
        {
            Transform tr = transforms[i];
            if (tr == null) continue;

            if (!IsHouseStructureName(tr.name))
                continue;

            // Tránh đăng ký trùng nếu cha trực tiếp cũng là một house structure đã đăng ký
            if (tr.parent != null && IsHouseAncestor(tr.parent))
                continue;

            if (!TryComputeHierarchyMeshBounds(tr, out Bounds bounds))
                continue;

            if (bounds.size.x < 2f || bounds.size.z < 2f || bounds.size.y < 1.5f)
                continue;

            houseNoZombieBounds.Add(bounds);

            // Tạo vùng NavMeshObstacle (KHÔNG gắn Collider!) để Player đi qua cửa bình thường,
            // còn NavMeshAgent (Zombie) bị khoét NavMesh không thể bước vào nhà.
            if (tr.Find("ZombieHouseExclusionObstacle") == null)
            {
                GameObject blocker = new GameObject("ZombieHouseExclusionObstacle");
                blocker.transform.SetParent(tr, true);
                blocker.transform.position = bounds.center;
                blocker.transform.rotation = Quaternion.identity;

                Vector3 worldLossy = AbsVector(blocker.transform.lossyScale);
                Vector3 invScale = new Vector3(
                    1f / Mathf.Max(0.01f, worldLossy.x),
                    1f / Mathf.Max(0.01f, worldLossy.y),
                    1f / Mathf.Max(0.01f, worldLossy.z));

                NavMeshObstacle obs = blocker.AddComponent<NavMeshObstacle>();
                obs.shape = NavMeshObstacleShape.Box;
                obs.center = Vector3.zero;
                obs.size = Vector3.Scale(new Vector3(bounds.size.x + 0.6f, Mathf.Max(3.5f, bounds.size.y), bounds.size.z + 0.6f), invScale);
                obs.carving = true;
                obs.carveOnlyStationary = false;
                stats.NavObstaclesAdded++;
            }
        }
    }

    private static bool IsHouseAncestor(Transform t)
    {
        while (t != null)
        {
            if (IsHouseStructureName(t.name))
                return true;
            t = t.parent;
        }
        return false;
    }

    private static bool IsHouseStructureName(string name)
    {
        if (string.IsNullOrEmpty(name)) return false;
        string lower = name.ToLowerInvariant();
        for (int i = 0; i < HouseStructureKeywords.Length; i++)
        {
            if (lower.Contains(HouseStructureKeywords[i]))
                return true;
        }
        return false;
    }

    private static bool TryComputeHierarchyMeshBounds(Transform root, out Bounds combined)
    {
        combined = default;
        bool hasAny = false;
        MeshFilter[] mfs = root.GetComponentsInChildren<MeshFilter>(true);
        for (int i = 0; i < mfs.Length; i++)
        {
            MeshFilter mf = mfs[i];
            if (mf == null || mf.sharedMesh == null) continue;

            Bounds mb = mf.sharedMesh.bounds;
            Vector3 worldCenter = mf.transform.TransformPoint(mb.center);
            Vector3 worldSize = GetApproxWorldSize(mf.transform, mb.size);
            Bounds wb = new Bounds(worldCenter, worldSize);
            if (!hasAny)
            {
                combined = wb;
                hasAny = true;
            }
            else
            {
                combined.Encapsulate(wb);
            }
        }
        return hasAny;
    }

    /// <summary>
    /// Áp dụng va chạm cho một Prefab hoặc một nhánh GameObject (dùng chung cho cả Editor tool và Runtime).
    /// </summary>
    public static SetupStats ApplyCollisionsToHierarchy(GameObject root, bool allowNonReadableBoxFallback)
    {
        SetupStats stats = new SetupStats();
        if (root == null)
            return stats;

        ProcessRootHierarchy(root, ref stats, allowNonReadableBoxFallback);
        return stats;
    }

    private static void ProcessRootHierarchy(GameObject root, ref SetupStats stats, bool allowNonReadableBoxFallback)
    {
        if (root == null || ShouldSkipSubtree(root))
        {
            stats.SkippedObjects++;
            return;
        }

        HashSet<Renderer> ignoredLodRenderers = CollectSecondaryLodRenderers(root);
        MeshFilter[] meshFilters = root.GetComponentsInChildren<MeshFilter>(true);
        Collider[] existingColliders = root.GetComponentsInChildren<Collider>(true);

        // Bước 1: Đảm bảo các vật thể môi trường vững chắc đều có Collider (chặn Player & CreatureMover).
        for (int i = 0; i < meshFilters.Length; i++)
        {
            MeshFilter mf = meshFilters[i];
            if (mf == null || mf.sharedMesh == null)
                continue;

            GameObject go = mf.gameObject;
            if (ShouldSkipSubtree(go) || IsInsideSkippedAncestor(go.transform, root.transform))
            {
                stats.SkippedObjects++;
                continue;
            }

            MeshRenderer mr = go.GetComponent<MeshRenderer>();
            if (mr == null || ignoredLodRenderers.Contains(mr))
                continue;

            if (HasAnyTriggerInSelf(go))
                continue;

            string lowerName = go.name.ToLowerInvariant();
            if (ContainsAnyToken(lowerName, NonBlockingFoliageOrDecalWords))
                continue;

            Vector3 worldSize = GetApproxWorldSize(mf.transform, mf.sharedMesh.bounds.size);
            float maxDim = Mathf.Max(worldSize.x, Mathf.Max(worldSize.y, worldSize.z));
            if (maxDim < 0.35f)
                continue;

            // Bỏ qua nếu chính GameObject đã có Collider hoặc có Collider bao phủ từ prefab cha trực tiếp.
            if (go.GetComponent<Collider>() != null || HasPrefabLevelAncestorCollider(go.transform, root.transform))
                continue;

            if (TryAddColliderForMesh(go, mf.sharedMesh, worldSize, allowNonReadableBoxFallback))
            {
                stats.CollidersAdded++;
            }
        }

        // Bước 2: Đảm bảo các vật cản đứng vững có NavMeshObstacle (carving = true) để Zombie (NavMeshAgent) né được.
        Collider[] allColliders = root.GetComponentsInChildren<Collider>(true);

        for (int i = 0; i < allColliders.Length; i++)
        {
            Collider col = allColliders[i];
            if (col == null || col.isTrigger)
                continue;

            GameObject go = col.gameObject;
            if (go.GetComponent<TerrainCollider>() != null)
                continue;

            if (ShouldSkipSubtree(go) || IsInsideSkippedAncestor(go.transform, root.transform))
                continue;

            if (HasNavMeshObstacleInHierarchy(go.transform, root.transform))
                continue;

            // Bỏ qua container rỗng (như TheFences root) có collider mặc định nhưng chứa các thanh con Fence_1 có collider riêng
            if (go.GetComponent<MeshFilter>() == null && go.GetComponent<MeshRenderer>() == null && HasChildColliders(go.transform))
                continue;

            string lowerName = go.name.ToLowerInvariant();
            if (ContainsAnyToken(lowerName, NonBlockingFoliageOrDecalWords) ||
                ContainsAnyToken(lowerName, GroundSurfaceWords))
                continue;

            if (!TryGetLocalObstacleVolume(col, out NavMeshObstacleShape shape, out Vector3 localCenter, out Vector3 localSize, out float worldHeight, out float bottomY))
                continue;

            // Bỏ qua các tấm phẳng sát đất (đường, sàn, nền) hoặc vật thể quá thấp
            float maxHoriz = Mathf.Max(
                Mathf.Abs(localSize.x * col.transform.lossyScale.x),
                Mathf.Abs(localSize.z * col.transform.lossyScale.z));

            if (worldHeight < 0.4f)
                continue;

            if (worldHeight < 0.5f && maxHoriz > 2.5f)
                continue;

            // Chỉ bỏ qua mái che / tán lá nằm hẳn trên cao (> 1.85m so với mặt đáy công trình cục bộ hoặc mặt đất ngay dưới nó)
            float localBaseY = EstimateLocalGroundOrPrefabBaseY(col.transform, bottomY);
            if (bottomY - localBaseY > 1.85f)
                continue;

            NavMeshObstacle obstacle = go.AddComponent<NavMeshObstacle>();
            obstacle.shape = shape;
            obstacle.center = localCenter;
            if (shape == NavMeshObstacleShape.Capsule)
            {
                obstacle.radius = Mathf.Max(0.15f, Mathf.Max(localSize.x, localSize.z) * 0.5f);
                obstacle.height = Mathf.Max(0.5f, localSize.y);
            }
            else
            {
                // Đảm bảo tường mỏng / hàng rào (Fence_1) có bề dày NavMeshObstacle tối thiểu 0.65m theo world space để Zombie không lọt qua
                Vector3 absScale = AbsVector(col.transform.lossyScale);
                float minLocalX = 0.65f / Mathf.Max(0.01f, absScale.x);
                float minLocalZ = 0.65f / Mathf.Max(0.01f, absScale.z);
                obstacle.size = new Vector3(
                    Mathf.Max(localSize.x, minLocalX),
                    Mathf.Max(localSize.y, 1.0f / Mathf.Max(0.01f, absScale.y)),
                    Mathf.Max(localSize.z, minLocalZ));
            }

            obstacle.carving = true;
            obstacle.carveOnlyStationary = false;
            obstacle.carvingMoveThreshold = 0.1f;
            obstacle.carvingTimeToStationary = 0.2f;
            stats.NavObstaclesAdded++;
        }

        // Phòng trường hợp prefab cây hoặc vật thể có Collider đã tắt/bỏ sót MeshFilter ở cấp khác
        if (existingColliders.Length == 0 && allColliders.Length == 0)
        {
            stats.SkippedObjects++;
        }
    }

    private static bool TryAddColliderForMesh(GameObject go, Mesh mesh, Vector3 worldSize, bool allowNonReadableBoxFallback)
    {
        bool isTree = IsTreeObject(go);
        Bounds bounds = mesh.bounds;

        if (isTree && worldSize.y >= 1.0f)
        {
            CapsuleCollider cap = go.AddComponent<CapsuleCollider>();
            cap.direction = 1; // Y-axis
            cap.center = bounds.center;
            cap.height = Mathf.Max(0.5f, bounds.size.y);
            float avgLocalHoriz = (bounds.size.x + bounds.size.z) * 0.5f;
            // Tán cây rất rộng nên thân cây chỉ chiếm ~14% bề ngang tán (giới hạn 0.12 - 0.65m theo world space)
            Vector3 absScale = AbsVector(go.transform.lossyScale);
            float horizScale = Mathf.Max(0.01f, (absScale.x + absScale.z) * 0.5f);
            float trunkWorldRadius = Mathf.Clamp((avgLocalHoriz * horizScale) * 0.14f, 0.15f, 0.65f);
            cap.radius = trunkWorldRadius / horizScale;
            return true;
        }

        // Bề mặt đất/sàn phẳng rộng không cần MeshCollider phức tạp nếu Mesh không readable -> dùng BoxCollider
        Rigidbody rb = go.GetComponent<Rigidbody>();
        bool hasDynamicRb = rb != null && !rb.isKinematic;
        bool canUseMeshCollider = !hasDynamicRb && (!allowNonReadableBoxFallback || mesh.isReadable);

        if (canUseMeshCollider)
        {
            MeshCollider mc = go.AddComponent<MeshCollider>();
            mc.sharedMesh = mesh;
            mc.convex = false;
            return true;
        }

        BoxCollider box = go.AddComponent<BoxCollider>();
        box.center = bounds.center;
        box.size = new Vector3(
            Mathf.Max(0.05f, bounds.size.x),
            Mathf.Max(0.05f, bounds.size.y),
            Mathf.Max(0.05f, bounds.size.z));
        return true;
    }

    private static bool TryGetLocalObstacleVolume(
        Collider col,
        out NavMeshObstacleShape shape,
        out Vector3 localCenter,
        out Vector3 localSize,
        out float worldHeight,
        out float bottomY)
    {
        shape = NavMeshObstacleShape.Box;
        localCenter = Vector3.zero;
        localSize = Vector3.one;
        worldHeight = 0f;
        bottomY = col.transform.position.y;

        Vector3 absScale = AbsVector(col.transform.lossyScale);
        float sy = Mathf.Max(0.001f, absScale.y);

        if (col is CapsuleCollider cap)
        {
            shape = NavMeshObstacleShape.Capsule;
            localCenter = cap.center;
            float d = Mathf.Max(0.2f, cap.radius * 2f);
            localSize = new Vector3(d, Mathf.Max(0.4f, cap.height), d);
            worldHeight = cap.height * sy;
            bottomY = col.transform.TransformPoint(cap.center).y - worldHeight * 0.5f;
            return true;
        }

        if (col is SphereCollider sph)
        {
            shape = NavMeshObstacleShape.Capsule;
            localCenter = sph.center;
            float d = Mathf.Max(0.2f, sph.radius * 2f);
            localSize = new Vector3(d, d, d);
            worldHeight = d * sy;
            bottomY = col.transform.TransformPoint(sph.center).y - worldHeight * 0.5f;
            return true;
        }

        if (col is BoxCollider box)
        {
            shape = NavMeshObstacleShape.Box;
            localCenter = box.center;
            localSize = box.size;
            worldHeight = Mathf.Abs(box.size.y) * sy;
            bottomY = col.transform.TransformPoint(box.center).y - worldHeight * 0.5f;
            return true;
        }

        if (col is MeshCollider mc && mc.sharedMesh != null)
        {
            shape = NavMeshObstacleShape.Box;
            Bounds mb = mc.sharedMesh.bounds;
            localCenter = mb.center;
            localSize = mb.size;
            worldHeight = GetApproxWorldSize(col.transform, mb.size).y;
            bottomY = col.transform.TransformPoint(mb.center).y - worldHeight * 0.5f;
            return true;
        }

        Bounds wb = col.bounds;
        if (wb.size.sqrMagnitude > 0.001f)
        {
            shape = NavMeshObstacleShape.Box;
            localCenter = col.transform.InverseTransformPoint(wb.center);
            localSize = new Vector3(
                wb.size.x / Mathf.Max(0.001f, absScale.x),
                wb.size.y / sy,
                wb.size.z / Mathf.Max(0.001f, absScale.z));
            worldHeight = wb.size.y;
            bottomY = wb.min.y;
            return true;
        }

        return false;
    }

    private static float EstimateLocalGroundOrPrefabBaseY(Transform colTransform, float fallbackBottomY)
    {
        // Tìm prefab root cục bộ (dừng trước thư mục cấp Map/Environment)
        Transform prefabRoot = colTransform;
        Transform cursor = colTransform.parent;
        while (cursor != null && !IsSceneGroupContainerName(cursor.name))
        {
            prefabRoot = cursor;
            cursor = cursor.parent;
        }

        float minY = fallbackBottomY;
        MeshFilter[] siblingMeshes = prefabRoot.GetComponentsInChildren<MeshFilter>(true);
        for (int i = 0; i < siblingMeshes.Length; i++)
        {
            MeshFilter mf = siblingMeshes[i];
            if (mf == null || mf.sharedMesh == null)
                continue;
            Bounds mb = mf.sharedMesh.bounds;
            float halfH = GetApproxWorldSize(mf.transform, mb.size).y * 0.5f;
            float candidate = mf.transform.TransformPoint(mb.center).y - halfH;
            if (candidate < minY)
                minY = candidate;
        }

        // So sánh thêm với độ cao Terrain ngay bên dưới đối tượng nếu có
        Terrain terrain = Terrain.activeTerrain;
        if (terrain != null)
        {
            Vector3 wp = colTransform.position;
            float terrainY = terrain.SampleHeight(wp) + terrain.transform.position.y;
            if (terrainY < minY && (minY - terrainY) < 20f)
                minY = terrainY;
        }

        return minY;
    }

    private static bool IsSceneGroupContainerName(string name)
    {
        if (string.IsNullOrEmpty(name))
            return false;
        string lower = name.ToLowerInvariant();
        return lower.StartsWith("map_") || lower == "environment" || lower == "props" ||
               lower == "trees" || lower == "buildings" || lower == "houses" || lower == "obstacles";
    }

    private static HashSet<Renderer> CollectSecondaryLodRenderers(GameObject root)
    {
        HashSet<Renderer> ignored = new HashSet<Renderer>();
        LODGroup[] lodGroups = root.GetComponentsInChildren<LODGroup>(true);
        for (int i = 0; i < lodGroups.Length; i++)
        {
            LOD[] lods = lodGroups[i].GetLODs();
            for (int lodIndex = 1; lodIndex < lods.Length; lodIndex++)
            {
                Renderer[] renderers = lods[lodIndex].renderers;
                if (renderers == null) continue;
                for (int r = 0; r < renderers.Length; r++)
                {
                    if (renderers[r] != null)
                        ignored.Add(renderers[r]);
                }
            }
        }
        return ignored;
    }

    private static bool ShouldSkipSubtree(GameObject go)
    {
        if (go == null)
            return true;

        if (go.CompareTag("Player") || go.CompareTag("MainCamera"))
            return true;

        int layer = go.layer;
        if (layer == LayerMask.NameToLayer("UI") ||
            layer == LayerMask.NameToLayer("Ignore Raycast"))
            return true;

        if (go.GetComponent<Camera>() != null ||
            go.GetComponent<Light>() != null ||
            go.GetComponent<Canvas>() != null ||
            go.GetComponent<RectTransform>() != null ||
            go.GetComponent<ParticleSystem>() != null ||
            go.GetComponent<CharacterController>() != null ||
            go.GetComponent<NavMeshAgent>() != null)
            return true;

        MonoBehaviour[] behaviours = go.GetComponents<MonoBehaviour>();
        for (int i = 0; i < behaviours.Length; i++)
        {
            if (behaviours[i] == null) continue;
            string typeName = behaviours[i].GetType().Name;
            for (int j = 0; j < SkipSubtreeTypeNames.Length; j++)
            {
                if (string.Equals(typeName, SkipSubtreeTypeNames[j], StringComparison.Ordinal))
                    return true;
            }
        }

        return false;
    }

    private static bool IsInsideSkippedAncestor(Transform current, Transform stopAt)
    {
        Transform t = current.parent;
        while (t != null)
        {
            if (ShouldSkipSubtree(t.gameObject))
                return true;
            if (t == stopAt)
                break;
            t = t.parent;
        }
        return false;
    }

    private static bool HasPrefabLevelAncestorCollider(Transform current, Transform sceneRoot)
    {
        Transform t = current.parent;
        while (t != null && !IsSceneGroupContainerName(t.name))
        {
            Collider col = t.GetComponent<Collider>();
            if (col != null && !col.isTrigger && !(col is TerrainCollider))
                return true;

            if (t == sceneRoot)
                break;
            t = t.parent;
        }
        return false;
    }

    private static bool HasNavMeshObstacleInHierarchy(Transform current, Transform sceneRoot)
    {
        if (current.GetComponent<NavMeshObstacle>() != null)
            return true;

        Transform t = current.parent;
        while (t != null && !IsSceneGroupContainerName(t.name))
        {
            if (t.GetComponent<NavMeshObstacle>() != null)
                return true;

            if (t == sceneRoot)
                break;
            t = t.parent;
        }

        return false;
    }

    private static bool HasAnyTriggerInSelf(GameObject go)
    {
        Collider[] cols = go.GetComponents<Collider>();
        for (int i = 0; i < cols.Length; i++)
        {
            if (cols[i] != null && cols[i].isTrigger)
                return true;
        }
        return false;
    }

    private static bool IsTreeObject(GameObject go)
    {
        if (go.GetComponent<Tree>() != null || go.GetComponentInParent<Tree>() != null)
            return true;

        Transform t = go.transform;
        int depth = 0;
        while (t != null && depth < 3)
        {
            string lower = t.name.ToLowerInvariant();
            if ((lower.Contains("tree") && !lower.Contains("street")) || ContainsAnyToken(lower, TreeWords))
                return true;
            t = t.parent;
            depth++;
        }
        return false;
    }

    private static bool ContainsAnyToken(string lowerText, string[] tokens)
    {
        for (int i = 0; i < tokens.Length; i++)
        {
            string token = tokens[i];
            int idx = lowerText.IndexOf(token, StringComparison.Ordinal);
            while (idx >= 0)
            {
                bool leftOk = idx == 0 || !char.IsLetter(lowerText[idx - 1]);
                int end = idx + token.Length;
                bool rightOk = end >= lowerText.Length || !char.IsLetter(lowerText[end]);
                if (leftOk && rightOk)
                    return true;
                idx = lowerText.IndexOf(token, idx + 1, StringComparison.Ordinal);
            }
        }
        return false;
    }

    private static bool HasChildColliders(Transform parent)
    {
        for (int i = 0; i < parent.childCount; i++)
        {
            Transform c = parent.GetChild(i);
            if (c != null && c.GetComponentInChildren<Collider>(true) != null)
                return true;
        }
        return false;
    }

    private static Vector3 GetApproxWorldSize(Transform tr, Vector3 localSize)
    {
        Vector3 sx = tr.TransformVector(new Vector3(localSize.x, 0f, 0f));
        Vector3 sy = tr.TransformVector(new Vector3(0f, localSize.y, 0f));
        Vector3 sz = tr.TransformVector(new Vector3(0f, 0f, localSize.z));
        return new Vector3(
            Mathf.Abs(sx.x) + Mathf.Abs(sy.x) + Mathf.Abs(sz.x),
            Mathf.Abs(sx.y) + Mathf.Abs(sy.y) + Mathf.Abs(sz.y),
            Mathf.Abs(sx.z) + Mathf.Abs(sy.z) + Mathf.Abs(sz.z));
    }

    private static Vector3 AbsVector(Vector3 v)
    {
        return new Vector3(Mathf.Abs(v.x), Mathf.Abs(v.y), Mathf.Abs(v.z));
    }
}
