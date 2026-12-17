using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Quản lý chuỗi 10 Episode nhiệm vụ chính tuyến + Nhiệm vụ săn Zombie lặp lại.
/// Lắng nghe sự kiện từ ZombieAI, PlayerLevelSystem, WorldMapManager, PlayerStats và GameProgressManager.
/// </summary>
public class QuestManager : MonoBehaviour
{
    public static QuestManager Instance { get; private set; }

    [Header("Main Episodes (Để trống sẽ tự tạo 10 Episode chuẩn)")]
    public List<QuestData> episodes = new List<QuestData>();

    [Header("Repeatable Bounty")]
    public int bountyTargetKills = 10;
    public float bountyExpReward = 150f;
    public int bountyCoinReward = 80;

    private int currentEpisodeIndex = 0;
    private int bountyKillProgress = 0;
    private readonly Dictionary<string, int> objectiveProgress = new Dictionary<string, int>();

    public int CurrentEpisodeIndex => currentEpisodeIndex;
    public int BountyKillProgress => bountyKillProgress;
    public bool CanClaimBounty => bountyKillProgress >= bountyTargetKills;

    public event Action OnQuestUpdated;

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
            GameObject go = new GameObject("QuestManager");
            go.AddComponent<QuestManager>();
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
        EnsureDefaultEpisodes();
    }

    private void OnEnable()
    {
        ZombieAI.OnAnyZombieDied += HandleZombieDied;
        SceneManager.sceneLoaded += HandleSceneLoaded;
        BindDynamicListeners();
    }

    private void OnDisable()
    {
        ZombieAI.OnAnyZombieDied -= HandleZombieDied;
        SceneManager.sceneLoaded -= HandleSceneLoaded;
        UnbindDynamicListeners();
    }

    private void Start()
    {
        EnsureDefaultEpisodes();
        if (GameProgressManager.Instance != null && GameProgressManager.Instance.hasSavedState)
        {
            RestoreFromProgressManager();
        }
        BindDynamicListeners();
        SyncRetroactiveProgress();
        OnQuestUpdated?.Invoke();
    }

    public void ExportToProgressManager()
    {
        if (GameProgressManager.Instance == null) return;
        GameProgressManager.Instance.currentEpisodeIndex = currentEpisodeIndex;
        GameProgressManager.Instance.questObjectiveProgress.Clear();
        foreach (var kvp in objectiveProgress)
        {
            GameProgressManager.Instance.questObjectiveProgress[kvp.Key] = kvp.Value;
        }
    }

    public void RestoreFromProgressManager()
    {
        if (GameProgressManager.Instance == null) return;
        EnsureDefaultEpisodes();
        currentEpisodeIndex = Mathf.Clamp(GameProgressManager.Instance.currentEpisodeIndex, 0, episodes.Count);
        objectiveProgress.Clear();
        foreach (var kvp in GameProgressManager.Instance.questObjectiveProgress)
        {
            objectiveProgress[kvp.Key] = kvp.Value;
        }
        OnQuestUpdated?.Invoke();
    }

    private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (GameProgressManager.Instance != null && GameProgressManager.Instance.hasSavedState)
        {
            RestoreFromProgressManager();
        }
        BindDynamicListeners();
        SyncRetroactiveProgress();
        OnQuestUpdated?.Invoke();
    }

    private void BindDynamicListeners()
    {
        if (PlayerLevelSystem.Instance != null)
        {
            PlayerLevelSystem.Instance.OnLevelChanged -= HandleLevelChanged;
            PlayerLevelSystem.Instance.OnLevelChanged += HandleLevelChanged;
        }
        if (WorldMapManager.Instance != null)
        {
            WorldMapManager.Instance.OnMapVisited -= HandleMapVisited;
            WorldMapManager.Instance.OnMapVisited += HandleMapVisited;
        }
        if (GameProgressManager.Instance != null)
        {
            GameProgressManager.Instance.OnKeyCollected -= HandleKeyCollected;
            GameProgressManager.Instance.OnKeyCollected += HandleKeyCollected;
        }
        PlayerStats stats = FindFirstObjectByType<PlayerStats>();
        if (stats != null)
        {
            stats.OnItemEquipped -= HandleArmorEquipped;
            stats.OnItemEquipped += HandleArmorEquipped;
        }
    }

    private void UnbindDynamicListeners()
    {
        if (PlayerLevelSystem.Instance != null) PlayerLevelSystem.Instance.OnLevelChanged -= HandleLevelChanged;
        if (WorldMapManager.Instance != null) WorldMapManager.Instance.OnMapVisited -= HandleMapVisited;
        if (GameProgressManager.Instance != null) GameProgressManager.Instance.OnKeyCollected -= HandleKeyCollected;
    }

    public QuestData GetCurrentQuest()
    {
        EnsureDefaultEpisodes();
        if (currentEpisodeIndex < 0 || currentEpisodeIndex >= episodes.Count) return null;
        return episodes[currentEpisodeIndex];
    }

    public int GetObjectiveProgress(QuestObjective obj)
    {
        if (obj == null) return 0;
        SyncSingleObjective(obj);
        objectiveProgress.TryGetValue(obj.objectiveId, out int val);
        return Mathf.Clamp(val, 0, obj.targetCount);
    }

    public bool IsObjectiveComplete(QuestObjective obj)
    {
        return obj != null && GetObjectiveProgress(obj) >= obj.targetCount;
    }

    public bool CanCompleteCurrentQuest()
    {
        QuestData q = GetCurrentQuest();
        if (q == null || q.objectives == null || q.objectives.Count == 0) return false;
        foreach (QuestObjective obj in q.objectives)
        {
            if (!IsObjectiveComplete(obj)) return false;
        }
        return true;
    }

    public bool CompleteCurrentQuest()
    {
        QuestData q = GetCurrentQuest();
        if (q == null || !CanCompleteCurrentQuest()) return false;

        GrantRewards(q.expReward, q.coinReward);
        currentEpisodeIndex++;
        SyncRetroactiveProgress();
        ExportToProgressManager();
        if (GameProgressManager.Instance != null) GameProgressManager.Instance.SaveCurrentGameToLocal();
        OnQuestUpdated?.Invoke();
        return true;
    }

    public bool ClaimBountyReward()
    {
        if (!CanClaimBounty) return false;
        bountyKillProgress = 0;
        GrantRewards(bountyExpReward, bountyCoinReward);
        OnQuestUpdated?.Invoke();
        return true;
    }

    private void GrantRewards(float exp, int coins)
    {
        if (exp > 0f && PlayerLevelSystem.Instance != null)
        {
            PlayerLevelSystem.Instance.AddExp(exp);
        }

        if (coins > 0)
        {
            PlayerStats stats = FindFirstObjectByType<PlayerStats>();
            if (stats != null)
            {
                stats.coins += coins;
                stats.UpdateUI();
            }
        }
    }

    private void HandleZombieDied(ZombieAI zombie)
    {
        bountyKillProgress = Mathf.Min(bountyTargetKills, bountyKillProgress + 1);

        QuestData q = GetCurrentQuest();
        if (q != null)
        {
            foreach (QuestObjective obj in q.objectives)
            {
                if (obj.type == QuestObjectiveType.KillZombies)
                {
                    objectiveProgress.TryGetValue(obj.objectiveId, out int cur);
                    objectiveProgress[obj.objectiveId] = Mathf.Min(obj.targetCount, cur + 1);
                }
            }
        }
        OnQuestUpdated?.Invoke();
    }

    private void HandleLevelChanged(int newLevel)
    {
        SyncRetroactiveProgress();
        OnQuestUpdated?.Invoke();
    }

    private void HandleMapVisited(MapLocationData map, bool isFirstVisit)
    {
        SyncRetroactiveProgress();
        OnQuestUpdated?.Invoke();
    }

    private void HandleKeyCollected(string keyId)
    {
        SyncRetroactiveProgress();
        OnQuestUpdated?.Invoke();
    }

    private void HandleArmorEquipped(ItemData item)
    {
        QuestData q = GetCurrentQuest();
        if (q == null) return;
        foreach (QuestObjective obj in q.objectives)
        {
            if (obj.type == QuestObjectiveType.EquipArmor)
            {
                objectiveProgress[obj.objectiveId] = obj.targetCount;
            }
        }
        OnQuestUpdated?.Invoke();
    }

    public void SyncRetroactiveProgress()
    {
        QuestData q = GetCurrentQuest();
        if (q == null) return;
        foreach (QuestObjective obj in q.objectives)
        {
            SyncSingleObjective(obj);
        }
    }

    private void SyncSingleObjective(QuestObjective obj)
    {
        if (obj == null) return;
        switch (obj.type)
        {
            case QuestObjectiveType.ReachLevel:
                int lvl = PlayerLevelSystem.Instance != null ? PlayerLevelSystem.Instance.CurrentLevel : 1;
                objectiveProgress[obj.objectiveId] = Mathf.Min(obj.targetCount, lvl);
                break;

            case QuestObjectiveType.VisitMap:
                if (GameProgressManager.Instance != null && GameProgressManager.Instance.HasVisitedMap(obj.targetId))
                {
                    objectiveProgress[obj.objectiveId] = obj.targetCount;
                }
                break;

            case QuestObjectiveType.CollectKey:
                if (GameProgressManager.Instance != null && GameProgressManager.Instance.HasKey(obj.targetId))
                {
                    objectiveProgress[obj.objectiveId] = obj.targetCount;
                }
                break;

            case QuestObjectiveType.EquipArmor:
                PlayerStats stats = FindFirstObjectByType<PlayerStats>();
                if (stats != null && stats.GetAllEquippedItems().Count > 0)
                {
                    objectiveProgress[obj.objectiveId] = obj.targetCount;
                }
                break;
        }
    }

    private void EnsureDefaultEpisodes()
    {
        if (episodes != null && episodes.Count > 0) return;
        episodes = new List<QuestData>
        {
            CreateEpisode(1, "KHỞI ĐẦU SINH TỒN",
                "May mắn thay mình đã tìm được ngôi nhà trú ẩn này! Nhưng lũ xác sống vẫn đang lảng vảng bên ngoài. Hãy dọn dẹp xung quanh để làm quen vũ khí.",
                new[] { Obj("ep1_kill", "Tiêu diệt Zombie quanh khu trú ẩn", QuestObjectiveType.KillZombies, "", 5) },
                150f, 100),

            CreateEpisode(2, "CHUẨN BỊ HÀNH TRANG",
                "Đêm xuống sẽ rất nguy hiểm. Mình cần tăng cấp lên Lv.5 và mặc ít nhất một món trang bị bảo hộ (mũ, áo, quần hoặc giày) trước khi đi xa.",
                new[] {
                    Obj("ep2_lvl", "Đạt cấp độ 5", QuestObjectiveType.ReachLevel, "", 5),
                    Obj("ep2_eq", "Trang bị 1 món quần áo / giáp", QuestObjectiveType.EquipArmor, "", 1)
                },
                200f, 150),

            CreateEpisode(3, "TRINH SÁT NGOẠI Ô",
                "Bản đồ đã đánh dấu khu Rừng Ngoại Ô! Hãy mở Bản đồ [M] và di chuyển tới khám phá khu vực đầu tiên này.",
                new[] { Obj("ep3_map1", "Khám phá Map 1: Rừng Ngoại Ô", QuestObjectiveType.VisitMap, "map_01", 1) },
                300f, 200),

            CreateEpisode(4, "TIẾP TẾ TRẠM XĂNG",
                "Nguồn đạn và thuốc men đang cạn dần. Hãy rèn luyện lên Lv.10 và tiến vào Trạm Xăng Bỏ Hoang để tìm tiếp tế.",
                new[] {
                    Obj("ep4_lvl", "Đạt cấp độ 10", QuestObjectiveType.ReachLevel, "", 10),
                    Obj("ep4_map2", "Khám phá Map 2: Trạm Xăng Hoang", QuestObjectiveType.VisitMap, "map_02", 1)
                },
                500f, 300),

            CreateEpisode(5, "CHÌA KHÓA ĐẦU TIÊN",
                "Tin đồn có một nhóm lính gác giữ Thẻ Truy Cập thoát hiểm ở Đồn Cảnh Sát Cũ (Lv.15). Hãy lấy Chìa Khóa #1!",
                new[] {
                    Obj("ep5_lvl", "Đạt cấp độ 15", QuestObjectiveType.ReachLevel, "", 15),
                    Obj("ep5_key1", "Thu thập Chìa Khóa #1 (Alpha)", QuestObjectiveType.CollectKey, "key_alpha", 1)
                },
                800f, 450),

            CreateEpisode(6, "TIẾN VÀO BỆNH VIỆN",
                "Khu vực Bệnh Viện Dã Chiến (Lv.25) đang giữ Chìa Khóa #2. Cẩn thận với Boss Y Tế và nhớ mang đủ đạn dược!",
                new[] {
                    Obj("ep6_lvl", "Đạt cấp độ 25", QuestObjectiveType.ReachLevel, "", 25),
                    Obj("ep6_key2", "Thu thập Chìa Khóa #2 (Beta)", QuestObjectiveType.CollectKey, "key_beta", 1)
                },
                1500f, 700),

            CreateEpisode(7, "KHÔI PHỤC NGUỒN ĐIỆN",
                "Để mở cổng khu vực di tản, cần kích hoạt lại hệ thống ở Nhà Máy Điện (Lv.35) và lấy Chìa Khóa #3.",
                new[] {
                    Obj("ep7_lvl", "Đạt cấp độ 35", QuestObjectiveType.ReachLevel, "", 35),
                    Obj("ep7_key3", "Thu thập Chìa Khóa #3 (Gamma)", QuestObjectiveType.CollectKey, "key_gamma", 1)
                },
                2500f, 1000),

            CreateEpisode(8, "PHÁ VÒNG VÂY BIÊN GIỚI",
                "Chỉ còn một bước nữa thôi! Tiến lên Lv.45, đột phá Trạm Kiểm Soát Biên Giới và giành lấy Chìa Khóa #4 (Master).",
                new[] {
                    Obj("ep8_lvl", "Đạt cấp độ 45", QuestObjectiveType.ReachLevel, "", 45),
                    Obj("ep8_key4", "Thu thập Chìa Khóa #4 (Master)", QuestObjectiveType.CollectKey, "key_master", 1)
                },
                4000f, 1500),

            CreateEpisode(9, "GIỜ KHẮC QUYẾT ĐỊNH",
                "Đạt Lv.50 và mang theo đủ 4 Chìa Khóa để mở đường vào Bãi Đáp Di Tản!",
                new[] {
                    Obj("ep9_lvl", "Đạt cấp độ 50", QuestObjectiveType.ReachLevel, "", 50),
                    Obj("ep9_map10", "Tiến vào Map 10: Bãi Đáp Di Tản", QuestObjectiveType.VisitMap, "map_10", 1)
                },
                5000f, 2000),

            CreateEpisode(10, "THOÁT KHỎI ĐỊA NGỤC",
                "Hạ gục Boss Cuối để đoạt Chìa Khóa #5 (Ignition) và kích hoạt Điểm Thoát Hiểm tại Bãi Đáp Di Tản!",
                new[] { Obj("ep10_key5", "Thu thập Chìa Khóa #5 (Ignition)", QuestObjectiveType.CollectKey, "key_ignition", 1) },
                0f, 0)
        };
    }

    private QuestData CreateEpisode(int ep, string title, string story, QuestObjective[] objs, float exp, int coins)
    {
        QuestData q = ScriptableObject.CreateInstance<QuestData>();
        q.episodeNumber = ep;
        q.title = title;
        q.storyText = story;
        q.objectives.AddRange(objs);
        q.expReward = exp;
        q.coinReward = coins;
        return q;
    }

    private QuestObjective Obj(string id, string desc, QuestObjectiveType type, string targetId, int count)
    {
        return new QuestObjective
        {
            objectiveId = id,
            description = desc,
            type = type,
            targetId = targetId,
            targetCount = count
        };
    }
}
