using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class ZombieSkinEntry
{
    public string skinId;
    public string category; // "city", "hospital", "clown", "monster", "golem"
    public GameObject skinPrefab;
    public RuntimeAnimatorController animatorController;
    [Tooltip("Chiều cao chuẩn (mét) khi Zombie ở cấp Normal (Scale = 1) để đồng bộ với các skin còn lại.")]
    public float targetHeight = 1.90f;
}

[Serializable]
public class ZombieAnimalEntry
{
    public string animalId;
    public string displayName;
    public GameObject animalPrefab;
    public int maxHealth = 90;
    public int damage = 9;
    public float walkSpeed = 2.5f;
    public float runSpeed = 5.0f;
    public int expReward = 25;
    public float colliderRadius = 0.55f;
    public float colliderHeight = 1.6f;
}

/// <summary>
/// Kho lưu trữ danh sách Skin Zombie (bao gồm City Streets, Hospital, Clown Monster,
/// Creature_Monsters_X và Mini Legion Rock Golem PBR HP Polyart) đặt trong Resources
/// để tự động đồng bộ kích thước và phân phối đa dạng skin theo từng Map.
/// </summary>
[CreateAssetMenu(fileName = "ZombieSkinDatabase", menuName = "SurvivalGame/Zombie Skin Database")]
public class ZombieSkinDatabase : ScriptableObject
{
    public const string ResourcesLoadPath = "ZombieSkinDatabase";
    public const float DefaultHumanSkinHeight = 1.90f;

    [Header("Skin Catalog (Tự động nạp trong Editor)")]
    public List<ZombieSkinEntry> skins = new List<ZombieSkinEntry>();

    [Header("Zombie Animal & Meat Drop Catalog")]
    public List<ZombieAnimalEntry> animals = new List<ZombieAnimalEntry>();
    public List<ItemData> meatItems = new List<ItemData>();

    [Header("Shared Prefab References")]
    public GameObject healthUIPrefab;
    public GameObject worldItemPrefab;

    private static ZombieSkinDatabase cachedInstance;

    public static ZombieSkinDatabase Load()
    {
        if (cachedInstance == null)
        {
            cachedInstance = Resources.Load<ZombieSkinDatabase>(ResourcesLoadPath);
        }
        return cachedInstance;
    }

    public static void ClearCache()
    {
        cachedInstance = null;
    }

    public ZombieSkinEntry PickSkinForMap(string sceneName, ZombieType tier, System.Random rng = null)
    {
        List<ZombieSkinEntry> candidates = GetCandidatesForMap(sceneName, tier);
        if (candidates.Count == 0)
            return null;

        int index = rng != null ? rng.Next(0, candidates.Count) : UnityEngine.Random.Range(0, candidates.Count);
        return candidates[index];
    }

    public List<ZombieSkinEntry> GetCandidatesForMap(string sceneName, ZombieType tier)
    {
        List<ZombieSkinEntry> valid = new List<ZombieSkinEntry>();
        for (int i = 0; i < skins.Count; i++)
        {
            if (skins[i] != null && skins[i].skinPrefab != null)
            {
                valid.Add(skins[i]);
            }
        }

        if (valid.Count == 0)
            return valid;

        string lowerScene = string.IsNullOrEmpty(sceneName) ? "" : sceneName.ToLowerInvariant();
        HashSet<string> preferredCategories = GetPreferredCategories(lowerScene, tier);

        List<ZombieSkinEntry> filtered = new List<ZombieSkinEntry>();
        for (int i = 0; i < valid.Count; i++)
        {
            if (preferredCategories.Contains(valid[i].category))
            {
                filtered.Add(valid[i]);
            }
        }

        return filtered.Count > 0 ? filtered : valid;
    }

    /// <summary>
    /// Tạo danh sách lựa chọn skin xen kẽ đều giữa các bộ (City, Hospital, Classic, Clown, Monster_X, Golem)
    /// giúp dù ở map đầu vẫn thấy đa dạng toàn bộ các dòng skin thay vì trùng lặp một loại.
    /// </summary>
    public List<ZombieSkinEntry> BuildBalancedSkinSequence(string sceneName, ZombieType tier, int count)
    {
        List<ZombieSkinEntry> result = new List<ZombieSkinEntry>();
        List<ZombieSkinEntry> pool = GetCandidatesForMap(sceneName, tier);
        if (pool.Count == 0 || count <= 0)
            return result;

        // Gom theo category để mỗi vòng xoay đều đặn các dòng skin khác nhau
        Dictionary<string, List<ZombieSkinEntry>> byCategory = new Dictionary<string, List<ZombieSkinEntry>>();
        List<string> categories = new List<string>();
        for (int i = 0; i < pool.Count; i++)
        {
            string cat = string.IsNullOrEmpty(pool[i].category) ? "other" : pool[i].category;
            if (!byCategory.TryGetValue(cat, out List<ZombieSkinEntry> list))
            {
                list = new List<ZombieSkinEntry>();
                byCategory[cat] = list;
                categories.Add(cat);
            }
            list.Add(pool[i]);
        }

        while (result.Count < count)
        {
            ShuffleList(categories);
            for (int c = 0; c < categories.Count && result.Count < count; c++)
            {
                List<ZombieSkinEntry> catList = byCategory[categories[c]];
                int pick = UnityEngine.Random.Range(0, catList.Count);
                result.Add(catList[pick]);
            }
        }

        return result;
    }

    private static void ShuffleList<T>(List<T> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = UnityEngine.Random.Range(0, i + 1);
            T tmp = list[i];
            list[i] = list[j];
            list[j] = tmp;
        }
    }

    private static HashSet<string> GetPreferredCategories(string lowerScene, ZombieType tier)
    {
        // Mở toàn bộ các dòng skin trên mọi map (kể cả map đầu) để đảm bảo đa dạng phong phú
        HashSet<string> categories = new HashSet<string>
        {
            "city",
            "hospital",
            "classic",
            "clown",
            "monster",
            "golem"
        };

        // Riêng Boss cấp cao ở map cuối ưu tiên Golem, Monster và Clown ngầu hơn nếu muốn, vẫn giữ đa dạng nếu không phải Boss
        if (tier == ZombieType.Boss && (lowerScene.Contains("map07") || lowerScene.Contains("map09") || lowerScene.Contains("map10")))
        {
            categories.Clear();
            categories.Add("golem");
            categories.Add("monster");
            categories.Add("clown");
        }

        return categories;
    }

    /// <summary>
    /// Thay skin cho một ZombieAI, tự động chuẩn hóa chiều cao khớp các skin chuẩn
    /// và đồng bộ Animator + hiệu ứng nháy đỏ khi trúng đạn.
    /// </summary>
    public static bool ApplySkinToZombie(ZombieAI zombie, ZombieSkinEntry entry)
    {
        if (zombie == null || entry == null || entry.skinPrefab == null)
            return false;

        Transform root = zombie.transform;

        // 1. Vô hiệu hóa / xóa Animator cũ ở Root (tránh xung đột Avatar với skin mới)
        Animator rootAnim = zombie.GetComponent<Animator>();
        if (rootAnim != null)
        {
            rootAnim.enabled = false;
            if (Application.isPlaying)
                Destroy(rootAnim);
            else
                DestroyImmediate(rootAnim);
        }

        // 2. Xóa các model/xương skin cũ dưới Root
        for (int i = root.childCount - 1; i >= 0; i--)
        {
            Transform child = root.GetChild(i);
            if (child == null) continue;
            if (child.GetComponent<Canvas>() != null) continue;

            bool isVisualOrRig = child.GetComponentInChildren<Renderer>(true) != null ||
                                 child.GetComponentInChildren<Animator>(true) != null ||
                                 IsLikelyRigName(child.name);
            if (isVisualOrRig)
            {
                if (Application.isPlaying)
                {
                    child.gameObject.SetActive(false);
                    Destroy(child.gameObject);
                }
                else
                {
                    DestroyImmediate(child.gameObject);
                }
            }
        }

        // 3. Sinh skin mới làm con của ZombieAI
        GameObject skinInstance = Instantiate(entry.skinPrefab, root, false);
        skinInstance.name = $"Skin_{entry.skinId}";
        skinInstance.transform.localPosition = Vector3.zero;
        skinInstance.transform.localRotation = Quaternion.identity;

        Animator skinAnim = skinInstance.GetComponent<Animator>();
        if (skinAnim == null)
        {
            skinAnim = skinInstance.GetComponentInChildren<Animator>(true);
        }
        if (skinAnim == null)
        {
            skinAnim = skinInstance.AddComponent<Animator>();
        }

        if (entry.animatorController != null)
        {
            skinAnim.runtimeAnimatorController = entry.animatorController;
        }
        skinAnim.applyRootMotion = false;
        skinAnim.cullingMode = AnimatorCullingMode.AlwaysAnimate;

        // 4. Chuẩn hóa kích thước skin về chiều cao chuẩn (~1.90m khi Zombie ở Scale 1)
        // Đặc biệt cần thiết cho Creature_Monsters_X và Mini Legion Rock Golem PBR HP Polyart
        CalibrateChildSkinSizeAndFeet(root, skinInstance.transform, entry.targetHeight > 0.5f ? entry.targetHeight : DefaultHumanSkinHeight);

        zombie.RefreshVisualAndAnimator(skinAnim);
        return true;
    }

    public static void CalibrateChildSkinSizeAndFeet(Transform zombieRoot, Transform skinTransform, float desiredLocalHeight)
    {
        if (skinTransform == null)
            return;

        // Đo Bounds thực tế theo hệ tọa độ thế giới
        if (!TryComputeRendererBounds(skinTransform.gameObject, out Bounds bounds))
            return;

        float parentScaleY = zombieRoot != null ? Mathf.Max(0.01f, Mathf.Abs(zombieRoot.lossyScale.y)) : 1f;
        float currentLocalHeight = bounds.size.y / parentScaleY;

        if (currentLocalHeight > 0.01f)
        {
            float factor = desiredLocalHeight / currentLocalHeight;
            // Áp dụng tỉ lệ nếu chênh lệch đáng kể (> 4%)
            if (Mathf.Abs(factor - 1f) > 0.04f)
            {
                skinTransform.localScale *= factor;
                TryComputeRendererBounds(skinTransform.gameObject, out bounds);
            }
        }

        // Đưa bàn chân chạm đúng mặt sàn gốc của Zombie (local y = 0)
        float rootWorldY = zombieRoot != null ? zombieRoot.position.y : 0f;
        float footOffsetWorld = bounds.min.y - rootWorldY;
        if (Mathf.Abs(footOffsetWorld) > 0.01f && Mathf.Abs(footOffsetWorld) < 15f)
        {
            skinTransform.localPosition -= new Vector3(0f, footOffsetWorld / parentScaleY, 0f);
        }
    }

    public static bool TryComputeRendererBounds(GameObject target, out Bounds combinedBounds)
    {
        combinedBounds = default;
        if (target == null) return false;

        Renderer[] renderers = target.GetComponentsInChildren<Renderer>(true);
        bool hasBounds = false;
        for (int i = 0; i < renderers.Length; i++)
        {
            Renderer r = renderers[i];
            if (r == null || r is ParticleSystemRenderer) continue;

            Bounds b = r.bounds;
            if (b.size.sqrMagnitude <= 0.00001f && r is SkinnedMeshRenderer smr && smr.sharedMesh != null)
            {
                // Dự phòng khi Renderer vừa Instantiate chưa cập nhật bounds
                Mesh tempMesh = new Mesh();
                smr.BakeMesh(tempMesh);
                Bounds localB = tempMesh.bounds;
                DestroyImmediate(tempMesh);
                b = TransformBounds(r.transform.localToWorldMatrix, localB);
            }

            if (b.size.sqrMagnitude <= 0.00001f) continue;

            if (!hasBounds)
            {
                combinedBounds = b;
                hasBounds = true;
            }
            else
            {
                combinedBounds.Encapsulate(b);
            }
        }
        return hasBounds;
    }

    private static Bounds TransformBounds(Matrix4x4 matrix, Bounds localBounds)
    {
        Vector3 center = matrix.MultiplyPoint3x4(localBounds.center);
        Vector3 ext = localBounds.extents;
        Vector3 axisX = matrix.MultiplyVector(new Vector3(ext.x, 0f, 0f));
        Vector3 axisY = matrix.MultiplyVector(new Vector3(0f, ext.y, 0f));
        Vector3 axisZ = matrix.MultiplyVector(new Vector3(0f, 0f, ext.z));
        Vector3 worldExt = new Vector3(
            Mathf.Abs(axisX.x) + Mathf.Abs(axisY.x) + Mathf.Abs(axisZ.x),
            Mathf.Abs(axisX.y) + Mathf.Abs(axisY.y) + Mathf.Abs(axisZ.y),
            Mathf.Abs(axisX.z) + Mathf.Abs(axisY.z) + Mathf.Abs(axisZ.z));
        return new Bounds(center, worldExt * 2f);
    }

    private static bool IsLikelyRigName(string objName)
    {
        if (string.IsNullOrEmpty(objName)) return false;
        string lower = objName.ToLowerInvariant();
        return lower == "root" || lower == "hips" || lower == "armature" ||
               lower == "metarig" || lower.Contains("bip01") || lower.Contains("zombie") ||
               lower.Contains("base_mesh") || lower.Contains("monster") || lower.Contains("golem") ||
               lower.StartsWith("skin_");
    }
}
