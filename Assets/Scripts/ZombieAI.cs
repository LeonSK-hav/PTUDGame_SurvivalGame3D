using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.UI;
using TMPro;

public enum ZombieType
{
    Normal,   // Cấp 1: Zombie Thường (Xuất hiện nhiều nhất, +20 EXP)
    Medium,   // Cấp 2: Zombie Trung (Đột biến, chạy cực nhanh, cắn đau, hú gọi bầy, +50 EXP)
    Boss      // Cấp 3: Zombie Boss (Level Max, khổng lồ x1.7, siêu trâu 600 HP, lực cắn 35, cuồng nộ, triệu tập đàn, +200 EXP)
}

public class ZombieAI : MonoBehaviour
{
    public static event System.Action<ZombieAI> OnAnyZombieDied;

    [Header("Zombie Tier / Level System")]
    public ZombieType zombieType = ZombieType.Normal;
    public bool autoApplyTierStats = true; // Tự động áp dụng bộ chỉ số theo Cấp độ khi Start
    public string customZombieName = "";   // Tên hiển thị trên thanh máu (để trống sẽ tự sinh theo cấp độ)

    [Header("Tier Special Features")]
    public float callHordeRadius = 0f;     // Bán kính gọi bầy đàn hỗ trợ khi phát hiện player hoặc trúng đạn
    public bool isEnraged = false;         // Trạng thái Cuồng Nộ (dành cho Boss khi máu < 50%)
    [Tooltip("Vật phẩm Thẻ / Chìa khóa chắc chắn rơi ra khi Boss này chết (vẫn rớt dù Drop Pool trống)")]
    public ItemData guaranteedBossDropItem;
    [Tooltip("Vật phẩm phụ chắc chắn rơi ra (VD: Card_Security ở Boss Map 9)")]
    public ItemData secondaryBossDropItem;
    private bool hasCalledHorde = false;

    [Header("Target & Movement")]
    public Transform target;
    public PlayerHealth playerHealth;
    public bool Runner = false;

    public float walkSpeed = 2f;
    public float runSpeed = 3.5f;

    [Header("Health")]
    public int currentHealth;
    public int maxHealth = 100;
    public int expReward = 20;

    [Header("UI Health Bar Prefab")]
    public GameObject healthUIPrefab;       // Kéo Prefab "Zombie_HP_Bar" vào đây
    private GameObject instantiatedHealthUI;// Bản sao thanh máu riêng của con zombie này
    private Slider healthSlider;            
    private TextMeshProUGUI healthText;     
    public Vector3 headOffset = new Vector3(0, 2.2f, 0); // Khoảng cách từ gốc zombie lên đầu
    private bool isHealthBarVisible = false;

    [Header("UI Display Durations (Giới hạn thời gian hiển thị)")]
    public float healthBarDisplayDuration = 3.5f; // Thời gian hiển thị thanh máu sau mỗi lần bị bắn (giây)
    public float nameDisplayDuration = 2.0f;      // Thời gian hiển thị tên loại zombie sau khi bắn (giây)
    private float healthBarHideTimer = 0f;
    private float nameHideTimer = 0f;

    [Header("Combat")]
    public int damageAmount = 10;
    public float attackDistance = 2f;
    public float attackCooldown = 1.2f;
    public float hitDuration = 0.4f;

    [Header("Detection & Movement")]
    public float detectionRange = 15f;    // Vùng phát hiện player giới hạn trong khoảng nhỏ
    public float loseTargetRange = 25f;   // Khoảng cách mất dấu player
    private bool isAggroed = false;

    [Header("Wander Settings (Di chuyển ngẫu nhiên)")]
    public bool enableWander = true;      // Cho phép zombie di chuyển ngẫu nhiên khi chưa phát hiện player
    public bool roamEntireMap = true;     // Cho phép zombie đi xa, đi khắp bản đồ (trừ trong nhà)
    public float wanderRadius = 45f;      // Bán kính di chuyển ngẫu nhiên
    public float minWanderWaitTime = 1.5f;// Thời gian đứng nghỉ tối thiểu giữa các lần đi
    public float maxWanderWaitTime = 4.5f;// Thời gian đứng nghỉ tối đa
    public float wanderSpeed = 1.8f;      // Tốc độ di chuyển khi đi dạo/tuần tra
    public float wanderMoveTimeoutDuration = 22f; // Thời gian tối đa cho một chặng tuần tra dài
    
    [Header("Ground & Map Boundary (Đi trên mặt đất & Giới hạn Map)")]
    public bool enableGroundSnapping = true;       // Bám sát bề mặt mặt đất/địa hình
    public LayerMask groundLayerMask = ~0;        // Layer quét mặt đất (mặc định quét tất cả)
    public float groundOffsetY = 0f;              // Tinh chỉnh độ cao tiếp xúc chân với mặt đất
    public bool constrainToTerrainBounds = true;  // Không cho zombie đi ra khỏi giới hạn Terrain/Map
    public float terrainBoundaryMargin = 4f;      // Khoảng cách an toàn cách mép Terrain/Tường
    
    private Vector3 initialPosition;      // Vị trí xuất phát của zombie
    private float wanderTimer = 0f;
    private float wanderMoveTimeout = 0f;
    private bool isWaitingAtPoint = false;
    private bool defaultTierRunner = false;
    private bool isNightChaseActive = false;
    private bool isFrozenBySleep = false;
    private float preFreezeAnimSpeed = 1f;

    [Header("Hit Flash Effect (Red on Damage)")]
    public Color hitColor = Color.red;    // Hiệu ứng màu đỏ biểu thị zombie bị trừ máu (theo commit cũ)
    public float flashDuration = 0.2f;

    [Header("Item Drop System (Cơ chế rơi đồ khi chết)")]
    public bool enableItemDrop = true;
    public ItemData[] availableDropPool;       // Danh sách vật phẩm có thể rơi (tự động nạp nếu để trống)
    public GameObject defaultWorldItemPrefab;  // Prefab rơi ra thế giới (mặc định WorldItem_Prefab)
    [Range(0, 4)] public int maxDropLimit = 4; // Giới hạn số lượng rơi tối đa (tối đa 4 món)
    private bool hasDroppedLoot = false;

    [Header("Zombie Animal & Meat Drop")]
    public bool isZombieAnimal = false;
    public ItemData[] guaranteedMeatPool;
    public int minMeatDrop = 1;
    public int maxMeatDrop = 3;

    float nextAttackTime;
    private float nextChaseRepathTime = 0f;
    private Vector3 lastChaseDestination = Vector3.zero;
    private Coroutine hitCoroutine;

    private NavMeshAgent agent;
    private CapsuleCollider col;
    Animator anim;

    bool dead;
    bool hit;
    private Camera mainCamera;
    private Canvas mainCanvas;

    private struct MaterialColorData
    {
        public Material material;
        public Color originalColor;
        public string propName;
    }

    private List<MaterialColorData> materialColorDataList = new List<MaterialColorData>();
    private Coroutine flashCoroutine;
    private readonly HashSet<string> cachedAnimParams = new HashSet<string>();

    // Cache ranh giới bản đồ theo từng scene (hỗ trợ cả MapBoundaryWalls, Border_N/S/E/W và Terrain)
    private static string cachedBoundsSceneName = "";
    private static bool hasCachedMapBounds = false;
    private static float cachedMinX, cachedMaxX, cachedMinZ, cachedMaxZ;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStaticMapBoundsCache()
    {
        cachedBoundsSceneName = "";
        hasCachedMapBounds = false;
        OnAnyZombieDied = null;
    }

    private void Awake()
    {
        CacheAnimator(GetComponent<Animator>() ?? GetComponentInChildren<Animator>());
        agent = GetComponent<NavMeshAgent>();
        col = GetComponent<CapsuleCollider>();

        // Áp dụng bộ chỉ số theo Cấp độ nếu bật tính năng tự động
        if (autoApplyTierStats)
        {
            ApplyTierPreset(zombieType);
        }
        else
        {
            defaultTierRunner = Runner;
        }
    }

    public void RefreshVisualAndAnimator(Animator preferredAnimator = null)
    {
        Animator targetAnim = preferredAnimator != null ? preferredAnimator : (GetComponent<Animator>() ?? GetComponentInChildren<Animator>());
        CacheAnimator(targetAnim);
        if (flashCoroutine != null)
        {
            StopCoroutine(flashCoroutine);
            flashCoroutine = null;
        }
        InitializeHitFlashMaterials();
    }

    private void CacheAnimator(Animator targetAnim)
    {
        anim = targetAnim;
        cachedAnimParams.Clear();
        if (anim != null)
        {
            anim.applyRootMotion = false;
            if (anim.runtimeAnimatorController != null)
            {
                AnimatorControllerParameter[] parameters = anim.parameters;
                for (int i = 0; i < parameters.Length; i++)
                {
                    cachedAnimParams.Add(parameters[i].name);
                }
            }
        }
    }

    private void SafeSetAnimBool(string paramName, bool value)
    {
        if (anim != null && anim.isActiveAndEnabled && cachedAnimParams.Contains(paramName))
            anim.SetBool(paramName, value);
    }

    private void SafeSetAnimFloat(string paramName, float value)
    {
        if (anim != null && anim.isActiveAndEnabled && cachedAnimParams.Contains(paramName))
            anim.SetFloat(paramName, value);
    }

    private void SafeSetAnimTrigger(string paramName)
    {
        if (anim != null && anim.isActiveAndEnabled && cachedAnimParams.Contains(paramName))
            anim.SetTrigger(paramName);
    }

    private void UpdateLocomotionAnimation(bool isRunning, float speedValue)
    {
        SafeSetAnimBool("Run", isRunning);
        SafeSetAnimFloat("Speed", speedValue);

        // Hỗ trợ Animator của gói Animal FREE (dùng 2 tham số float: Vert và State)
        if (cachedAnimParams.Contains("Vert"))
        {
            float vert = speedValue > 0.15f ? (isRunning ? 1f : 0.6f) : 0f;
            SafeSetAnimFloat("Vert", vert);
        }
        if (cachedAnimParams.Contains("State"))
        {
            SafeSetAnimFloat("State", (speedValue > 0.15f && isRunning) ? 1f : 0f);
        }
    }

    bool IsAgentReady()
    {
        return agent != null && agent.enabled && agent.isOnNavMesh;
    }

    void SetAgentStopped(bool stopped)
    {
        if (IsAgentReady())
        {
            agent.isStopped = stopped;
        }
    }

    bool TryPlaceOnNavMesh()
    {
        if (agent == null || !agent.enabled) return false;
        if (agent.isOnNavMesh) return true;

        if (NavMesh.SamplePosition(transform.position, out NavMeshHit navHit, 5f, NavMesh.AllAreas))
        {
            agent.Warp(navHit.position);
            return agent.isOnNavMesh;
        }

        return false;
    }

    private void Start()
    {
        if (guaranteedBossDropItem != null && !string.IsNullOrEmpty(guaranteedBossDropItem.keyId) &&
            GameProgressManager.Instance != null &&
            GameProgressManager.Instance.IsBossKeyDefeatedOrCollected(guaranteedBossDropItem.keyId))
        {
            Destroy(gameObject);
            return;
        }

        currentHealth = maxHealth;

        // Khởi tạo tường va chạm ranh giới map Terrain và đặt zombie tiếp đất chính xác
        EnsureTerrainBoundaries();
        SnapToGroundImmediate();

        initialPosition = transform.position;
        wanderTimer = Random.Range(0.5f, minWanderWaitTime);

        // Tự động tìm Player / PlayerHealth nếu chưa gán trong Inspector
        if (playerHealth == null)
        {
            if (target != null)
            {
                playerHealth = target.GetComponentInParent<PlayerHealth>();
            }
            if (playerHealth == null)
            {
                playerHealth = FindFirstObjectByType<PlayerHealth>();
            }
        }

        if (target == null)
        {
            if (playerHealth != null)
            {
                target = playerHealth.transform;
            }
            else
            {
                GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
                if (playerObj != null) target = playerObj.transform;
            }
        }

        if (target == null)
        {
            Debug.LogError($"{name} requires a target Transform.", this);
            enabled = false;
            return;
        }

        if (playerHealth == null)
        {
            Debug.LogError($"{name} requires a PlayerHealth reference.", this);
            enabled = false;
            return;
        }

        mainCamera = Camera.main;

        // Lưu trữ Renderers và Material để đổi màu đỏ khi nhận sát thương
        InitializeHitFlashMaterials();

        // Tự động tìm Canvas chính trong Scene (ưu tiên root Canvas ScreenSpaceOverlay đang active)
        Canvas[] canvases = FindObjectsByType<Canvas>(FindObjectsSortMode.None);
        foreach (var canvas in canvases)
        {
            if (canvas.renderMode == RenderMode.ScreenSpaceOverlay && canvas.isRootCanvas && canvas.isActiveAndEnabled)
            {
                mainCanvas = canvas;
                break;
            }
        }
        if (mainCanvas == null && canvases.Length > 0)
        {
            foreach (var c in canvases)
            {
                if (c.isRootCanvas && c.isActiveAndEnabled) { mainCanvas = c; break; }
            }
        }
        if (mainCanvas == null && canvases.Length > 0) mainCanvas = canvases[0];

        // Tự động sinh ra bản sao thanh máu riêng cho zombie này
        if (healthUIPrefab != null && mainCanvas != null)
        {
            instantiatedHealthUI = Instantiate(healthUIPrefab, mainCanvas.transform, false);

            // Xóa triệt để component PlayerHealth nếu có dính vào prefab để tránh bị đè lại 100/100 khi kích hoạt lần đầu
            PlayerHealth[] phComponents = instantiatedHealthUI.GetComponentsInChildren<PlayerHealth>(true);
            foreach (var ph in phComponents)
            {
                if (ph != null) Destroy(ph);
            }

            // Hủy bỏ CanvasScaler và GraphicRaycaster để không xung đột scale và không cản tia bắn đạn
            var childRaycaster = instantiatedHealthUI.GetComponent<GraphicRaycaster>();
            if (childRaycaster != null) Destroy(childRaycaster);

            var childScaler = instantiatedHealthUI.GetComponent<CanvasScaler>();
            if (childScaler != null) Destroy(childScaler);

            // Giữ Canvas làm Sub-Canvas và ưu tiên thứ tự vẽ lên trên
            var childCanvas = instantiatedHealthUI.GetComponent<Canvas>();
            if (childCanvas != null)
            {
                childCanvas.overrideSorting = true;
                childCanvas.sortingOrder = 50;
            }

            // Chuẩn hóa Anchor và Pivot về chính giữa (0.5, 0.5) để ghim chuẩn tâm thanh máu
            RectTransform rt = instantiatedHealthUI.GetComponent<RectTransform>();
            if (rt != null)
            {
                rt.anchorMin = new Vector2(0.5f, 0.5f);
                rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                // Giữ tỉ lệ chuẩn gọn gàng (Vector3.one) để không bị dính tràn vào panel khác
                rt.localScale = Vector3.one;
            }

            healthSlider = instantiatedHealthUI.GetComponentInChildren<Slider>(true);
            healthText = instantiatedHealthUI.GetComponentInChildren<TextMeshProUGUI>(true);
            if (healthText != null)
            {
                healthText.fontSize = 14f;
                healthText.alignment = TextAlignmentOptions.Center;
                RectTransform textRt = healthText.GetComponent<RectTransform>();
                if (textRt != null)
                {
                    textRt.anchoredPosition = Vector2.zero;
                }
            }

            // Mặc định ban đầu ẩn thanh máu
            instantiatedHealthUI.SetActive(false);
            isHealthBarVisible = false;
            UpdateHealthUI();
        }

        // Kiểm tra tầm phát hiện ban đầu theo quy tắc Ngày / Đêm
        isAggroed = false;
        isNightChaseActive = DayAndNightCycle.IsNightGlobal;
        Vector3 startFlat = target.position - transform.position;
        startFlat.y = 0f;
        float initialHorizDistance = startFlat.magnitude;

        if (!BedInteraction.IsSleepingGlobal && (DayAndNightCycle.IsNightGlobal || initialHorizDistance <= detectionRange))
        {
            TriggerAggro();
            if (DayAndNightCycle.IsNightGlobal) Runner = true;
            if (TryPlaceOnNavMesh())
            {
                agent.speed = Runner ? runSpeed : walkSpeed;
                Vector3 initChase = EnvironmentCollisionSetup.ClampOutsideHouses(ClampToTerrainBounds(target.position), transform.position, 1.6f);
                agent.SetDestination(ClampToTerrainBounds(initChase));
                lastChaseDestination = initChase;
            }
        }
        else if (enableWander)
        {
            // Ban ngày khi Player ở xa: đi tuần tra ngẫu nhiên trên bản đồ
            StartNewWander();
        }
        else
        {
            SetAgentStopped(true);
        }
    }

    /// <summary>
    /// Áp dụng bộ chỉ số cân bằng cho 3 cấp độ Zombie
    /// </summary>
    public void ApplyTierPreset(ZombieType type)
    {
        zombieType = type;
        switch (type)
        {
            case ZombieType.Normal:
                if (!isZombieAnimal && (string.IsNullOrEmpty(customZombieName) || customZombieName.Contains("BOSS") || customZombieName.Contains("Trung Cấp")))
                    customZombieName = "Zombie Thường";
                maxHealth = 100;
                currentHealth = maxHealth;
                damageAmount = 10;
                walkSpeed = 2f;
                runSpeed = 3.5f;
                Runner = false;
                wanderSpeed = 1.6f;
                wanderRadius = Mathf.Max(wanderRadius, 40f);
                attackDistance = 2f;
                attackCooldown = 1.2f;
                hitDuration = 0.4f;
                detectionRange = 8f;
                loseTargetRange = 14f;
                expReward = 20;
                callHordeRadius = 0f;
                if (!isZombieAnimal) transform.localScale = Vector3.one;
                break;

            case ZombieType.Medium:
                if (!isZombieAnimal && (string.IsNullOrEmpty(customZombieName) || customZombieName.Contains("BOSS") || customZombieName == "Zombie Thường"))
                    customZombieName = "[Trung Cấp] Zombie Nhanh";
                maxHealth = 180;
                currentHealth = maxHealth;
                damageAmount = 18;
                walkSpeed = 2.8f;
                runSpeed = 5.2f; // Chạy nhanh vượt trội
                Runner = true;   // Luôn kích hoạt hoạt ảnh chạy
                wanderSpeed = 2.2f;
                wanderRadius = Mathf.Max(wanderRadius, 50f);
                attackDistance = 2f;
                attackCooldown = 0.85f; // Cắn dồn dập, nhanh hơn
                hitDuration = 0.2f;     // Kháng khựng tốt hơn khi trúng đạn
                detectionRange = 10f;   // Ban ngày chỉ phát hiện ở khoảng gần
                loseTargetRange = 18f;
                expReward = 50;         // Thưởng 50 EXP
                callHordeRadius = 10f;  // Hú gọi đồng bọn xung quanh
                if (!isZombieAnimal) transform.localScale = new Vector3(1.15f, 1.15f, 1.15f);
                break;

            case ZombieType.Boss:
                if (!isZombieAnimal && (string.IsNullOrEmpty(customZombieName) || customZombieName == "Zombie Thường" || customZombieName.Contains("Trung Cấp")))
                    customZombieName = "★ BOSS ZOMBIE CHÚA ★";
                maxHealth = 600;        // Máu trâu gấp 6 lần thường
                currentHealth = maxHealth;
                damageAmount = 35;       // Cực kỳ nguy hiểm
                walkSpeed = 3.2f;
                runSpeed = 5.8f;        // Áp sát vũ bão
                Runner = true;
                wanderSpeed = 2.4f;
                wanderRadius = Mathf.Max(wanderRadius, 60f);
                attackDistance = 2.8f;  // Tầm với xa hơn do thể hình to lớn
                attackCooldown = 0.9f;
                hitDuration = 0.08f;    // Miễn nhiễm gần như hoàn toàn với việc bị bắn làm khựng lại
                detectionRange = 13f;   // Ban ngày cần đến gần hoặc bắn trúng mới aggro
                loseTargetRange = 22f;
                expReward = 200;        // Thưởng 200 EXP cực khủng
                callHordeRadius = 20f;  // Triệu tập đàn Zombie xung quanh
                if (!isZombieAnimal) transform.localScale = new Vector3(1.7f, 1.7f, 1.7f); // Thể hình khổng lồ áp đảo
                break;
        }

        defaultTierRunner = Runner;

        if (agent != null)
        {
            agent.speed = Runner ? runSpeed : walkSpeed;
        }
    }

    public void ConfigureAsZombieAnimal(string animalDisplayName, int animalHp, int animalDamage, float animalWalkSpeed, float animalRunSpeed, int animalExp, ItemData[] meatDrops)
    {
        isZombieAnimal = true;
        customZombieName = animalDisplayName;
        ApplyTierPreset(ZombieType.Normal);
        isZombieAnimal = true;
        customZombieName = animalDisplayName;
        maxHealth = Mathf.Max(50, animalHp);
        currentHealth = maxHealth;
        damageAmount = Mathf.Max(4, animalDamage);
        walkSpeed = animalWalkSpeed;
        runSpeed = animalRunSpeed;
        wanderSpeed = animalWalkSpeed;
        expReward = Mathf.Max(15, animalExp);
        callHordeRadius = 0f;
        guaranteedMeatPool = meatDrops;
        minMeatDrop = 1;
        maxMeatDrop = 3;
        defaultTierRunner = false;
        if (agent != null) agent.speed = walkSpeed;
        UpdateHealthUI();
    }

    /// <summary>
    /// Cấu hình Boss đặc trưng theo từng Map (Mini-Boss Cảnh Sát, Boss Y Tế, Boss Kỹ Sư, Boss Chỉ Huy, Boss Cuối Apex).
    /// </summary>
    public void ConfigureNamedMapBoss(
        string bossTitle,
        int overrideMaxHp,
        int overrideDamage,
        float overrideScale,
        int overrideExp,
        float overrideHordeRadius = 25f,
        float overrideRunSpeed = 5.8f)
    {
        autoApplyTierStats = false;
        customZombieName = bossTitle;
        ApplyTierPreset(ZombieType.Boss);
        customZombieName = bossTitle;
        maxHealth = Mathf.Max(100, overrideMaxHp);
        currentHealth = maxHealth;
        damageAmount = Mathf.Max(5, overrideDamage);
        expReward = Mathf.Max(20, overrideExp);
        callHordeRadius = overrideHordeRadius;
        runSpeed = overrideRunSpeed;
        transform.localScale = new Vector3(overrideScale, overrideScale, overrideScale);

        if (agent != null)
        {
            agent.speed = Runner ? runSpeed : walkSpeed;
        }
        UpdateHealthUI();
    }

    [ContextMenu("Apply Tier Preset")]
    private void ContextApplyPreset() => ApplyTierPreset(zombieType);

    [ContextMenu("Set To Normal Tier")]
    private void ContextSetNormal() => ApplyTierPreset(ZombieType.Normal);

    [ContextMenu("Set To Medium Tier")]
    private void ContextSetMedium() => ApplyTierPreset(ZombieType.Medium);

    [ContextMenu("Set To Boss Tier")]
    private void ContextSetBoss() => ApplyTierPreset(ZombieType.Boss);

    // Kích hoạt trạng thái truy đuổi và gọi đàn nếu có tính năng
    private void TriggerAggro()
    {
        isAggroed = true;
        if (!hasCalledHorde && callHordeRadius > 0f)
        {
            hasCalledHorde = true;
            AlertNearbyZombies(callHordeRadius);
        }
    }

    /// <summary>
    /// Hú gọi và kích động các Zombie lân cận cùng lao vào tấn công Player
    /// </summary>
    public void AlertNearbyZombies(float radius)
    {
        if (radius <= 0f) return;

        Collider[] hits = Physics.OverlapSphere(transform.position, radius);
        for (int i = 0; i < hits.Length; i++)
        {
            ZombieAI ally = hits[i].GetComponent<ZombieAI>() ?? hits[i].GetComponentInParent<ZombieAI>();
            if (ally != null && ally != this && !ally.dead)
            {
                ally.AlertByAlly(target);
            }
        }
    }

    public void AlertByAlly(Transform playerTarget)
    {
        if (dead || BedInteraction.IsSleepingGlobal) return;
        if (!isAggroed)
        {
            isAggroed = true;
            if (target == null && playerTarget != null) target = playerTarget;
            if (TryPlaceOnNavMesh() && target != null)
            {
                SetAgentStopped(false);
                agent.speed = Runner ? runSpeed : walkSpeed;
                Vector3 chasePos = EnvironmentCollisionSetup.ClampOutsideHouses(ClampToTerrainBounds(target.position), transform.position, 1.6f);
                agent.SetDestination(chasePos);
                SafeSetAnimBool("Run", Runner);
            }
        }
    }

    // Khởi tạo danh sách material để tạo hiệu ứng nhấp nháy đỏ khi bị bắn
    void InitializeHitFlashMaterials()
    {
        if (!Application.isPlaying) return;

        materialColorDataList.Clear();
        Renderer[] renderers = GetComponentsInChildren<Renderer>();
        foreach (var rend in renderers)
        {
            if (rend is ParticleSystemRenderer) continue;

            foreach (var mat in rend.materials)
            {
                if (mat == null) continue;

                string prop = null;
                if (mat.HasProperty("_BaseColor")) prop = "_BaseColor";
                else if (mat.HasProperty("_Color")) prop = "_Color";

                if (prop != null)
                {
                    materialColorDataList.Add(new MaterialColorData
                    {
                        material = mat,
                        originalColor = mat.GetColor(prop),
                        propName = prop
                    });
                }
            }
        }
    }

    // Dùng LateUpdate để ghim chuẩn xác thanh máu lên đầu Zombie
    void LateUpdate()
    {
        if (instantiatedHealthUI == null) return;

        // Xử lý đếm ngược giới hạn thời gian hiển thị thanh máu và tên loại zombie
        if (isHealthBarVisible && !dead)
        {
            // Đếm ngược thời gian hiển thị tên loại zombie
            if (nameHideTimer > 0f)
            {
                nameHideTimer -= Time.deltaTime;
                if (nameHideTimer <= 0f)
                {
                    UpdateHealthUI(); // Hết thời gian tên -> tự thu gọn chỉ còn số máu
                }
            }

            // Đếm ngược thời gian hiển thị toàn bộ thanh máu
            healthBarHideTimer -= Time.deltaTime;
            if (healthBarHideTimer <= 0f)
            {
                isHealthBarVisible = false;
                if (instantiatedHealthUI.activeSelf)
                {
                    instantiatedHealthUI.SetActive(false);
                }
                return;
            }
        }

        // Chỉ hiển thị và cập nhật vị trí thanh máu nếu zombie đang trong thời gian hiển thị
        if (!isHealthBarVisible || dead)
        {
            if (instantiatedHealthUI.activeSelf) instantiatedHealthUI.SetActive(false);
            return;
        }

        if (mainCamera == null) mainCamera = Camera.main;
        if (mainCamera == null || mainCanvas == null) return;

        // 1. Xác định vị trí đỉnh đầu Zombie trong không gian 3D (dựa theo CapsuleCollider để không bị lệch khi xoay)
        Vector3 headWorldPos;
        if (col != null)
        {
            headWorldPos = new Vector3(col.bounds.center.x, col.bounds.max.y + 0.25f, col.bounds.center.z);
        }
        else
        {
            float height = (headOffset.y > 0.5f) ? headOffset.y : 2.2f;
            headWorldPos = transform.position + Vector3.up * height;
        }

        // 2. Kiểm tra xem Zombie có đang ở phía trước tầm nhìn của Camera không
        Vector3 toZombie = headWorldPos - mainCamera.transform.position;
        bool isBehindCamera = Vector3.Dot(mainCamera.transform.forward, toZombie) <= 0.1f;

        if (isBehindCamera)
        {
            if (instantiatedHealthUI.activeSelf) instantiatedHealthUI.SetActive(false);
            return;
        }

        // 3. Chuyển đổi vị trí 3D sang tọa độ màn hình (Screen Point)
        Vector3 screenPosition = mainCamera.WorldToScreenPoint(headWorldPos);

        if (screenPosition.z > 0)
        {
            RectTransform canvasRect = mainCanvas.GetComponent<RectTransform>();
            RectTransform uiRect = instantiatedHealthUI.GetComponent<RectTransform>();

            if (canvasRect != null && uiRect != null)
            {
                Vector2 localPoint;
                Camera camForRect = (mainCanvas.renderMode == RenderMode.ScreenSpaceOverlay) ? null : mainCamera;
                if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    canvasRect,
                    screenPosition,
                    camForRect,
                    out localPoint))
                {
                    uiRect.anchoredPosition = localPoint;

                    if (!instantiatedHealthUI.activeSelf)
                    {
                        instantiatedHealthUI.SetActive(true);
                    }
                }
            }
        }
        else
        {
            if (instantiatedHealthUI.activeSelf) instantiatedHealthUI.SetActive(false);
        }
    }

    void Update()
    {
        if (dead || target == null) return;

        // CƠ CHẾ ĐÔNG CỨNG KHI PLAYER ĐI NGỦ: đứng yên hoàn toàn, đến sáng lại bình thường
        if (BedInteraction.IsSleepingGlobal)
        {
            if (!isFrozenBySleep)
            {
                isFrozenBySleep = true;
                SetAgentStopped(true);
                if (agent != null && agent.enabled) agent.velocity = Vector3.zero;
                if (anim != null)
                {
                    preFreezeAnimSpeed = anim.speed;
                    anim.speed = 0f;
                }
            }
            return;
        }
        else if (isFrozenBySleep)
        {
            isFrozenBySleep = false;
            if (anim != null)
            {
                anim.speed = preFreezeAnimSpeed > 0.01f ? preFreezeAnimSpeed : 1f;
            }
            if (!DayAndNightCycle.IsNightGlobal && Vector3.Distance(transform.position, target.position) > detectionRange)
            {
                isNightChaseActive = false;
                isAggroed = false;
                hasCalledHorde = false;
                Runner = defaultTierRunner;
                SetAgentStopped(false);
            }
        }

        if (!TryPlaceOnNavMesh())
        {
            UpdateLocomotionAnimation(false, 0f);
            return;
        }

        // Không cho phép zombie đứng bên trong nhà (nếu bị đẩy lỡ bước vào thì đưa ra ngoài)
        if (EnvironmentCollisionSetup.IsPointInsideAnyHouse(transform.position, 0.25f) && IsAgentReady())
        {
            Vector3 outsidePos = ClampToTerrainBounds(EnvironmentCollisionSetup.ClampOutsideHouses(transform.position, initialPosition, 1.8f));
            agent.Warp(outsidePos);
        }

        Vector3 toTargetFlat = target.position - transform.position;
        float heightDiff = Mathf.Abs(toTargetFlat.y);
        toTargetFlat.y = 0f;
        float horizDistance = toTargetFlat.magnitude;
        bool isNight = DayAndNightCycle.IsNightGlobal;

        // BAN ĐÊM: Toàn bộ Zombie đồng loạt điên cuồng dí theo Player bất kể khoảng cách
        if (isNight)
        {
            isNightChaseActive = true;
            isAggroed = true;
            Runner = true;
        }
        else if (isNightChaseActive)
        {
            // SÁNG HÔM SAU: Quay lại trạng thái ban ngày bình thường, chỉ tấn công khi Player lại gần
            isNightChaseActive = false;
            Runner = defaultTierRunner;
            if (horizDistance > detectionRange)
            {
                isAggroed = false;
                hasCalledHorde = false;
                if (IsAgentReady()) agent.ResetPath();
                isWaitingAtPoint = true;
                wanderTimer = Random.Range(minWanderWaitTime, maxWanderWaitTime);
            }
        }

        if (hit)
        {
            SetAgentStopped(true);
            if (agent != null && agent.enabled) agent.velocity = Vector3.zero;
            UpdateLocomotionAnimation(false, 0f);
            AlignToGround();
            return;
        }

        // Vùng phát hiện player giới hạn trong khoảng nhỏ (detectionRange) vào ban ngày, hoặc toàn map vào ban đêm
        if (isNight || horizDistance <= detectionRange || isAggroed)
        {
            TriggerAggro();

            // Ban ngày: nếu player chạy thoát vượt quá loseTargetRange, zombie mất dấu và quay lại đi dạo khắp map
            if (!isNight && horizDistance > loseTargetRange)
            {
                isAggroed = false;
                hasCalledHorde = false;
                if (IsAgentReady()) agent.ResetPath();
                isWaitingAtPoint = true;
                wanderTimer = Random.Range(minWanderWaitTime, maxWanderWaitTime);
            }
            else
            {
                bool playerInsideHouse = EnvironmentCollisionSetup.IsPointInsideAnyHouse(target.position, 0.8f);
                if (TryAttackBlockingDestructible())
                {
                    SetAgentStopped(true);
                    agent.velocity = Vector3.zero;
                    UpdateLocomotionAnimation(false, 0f);
                }
                else if (!playerInsideHouse && horizDistance <= attackDistance && heightDiff <= 2.8f)
                {
                    SetAgentStopped(true);
                    agent.velocity = Vector3.zero;
                    UpdateLocomotionAnimation(false, 0f);
                    TryAttack();
                }
                else
                {
                    SetAgentStopped(false);
                    Vector3 chaseDest = EnvironmentCollisionSetup.ClampOutsideHouses(ClampToTerrainBounds(target.position), transform.position, 1.6f);
                    chaseDest = ClampToTerrainBounds(chaseDest);

                    float repathInterval = horizDistance > 25f ? 0.35f : 0.2f;
                    if (Time.time >= nextChaseRepathTime || (chaseDest - lastChaseDestination).sqrMagnitude > 2.25f || !agent.hasPath)
                    {
                        agent.SetDestination(chaseDest);
                        lastChaseDestination = chaseDest;
                        nextChaseRepathTime = Time.time + repathInterval;
                    }
                    agent.speed = Runner ? runSpeed : walkSpeed;
                    UpdateLocomotionAnimation(Runner, agent.velocity.magnitude);
                }
            }
        }
        else
        {
            // BAN NGÀY & PLAYER Ở NGOÀI VÙNG PHÁT HIỆN: ZOMBIE ĐI KHẮP MAP (TRỪ TRONG NHÀ)
            if (enableWander)
            {
                UpdateWanderState();
            }
            else
            {
                SetAgentStopped(true);
                if (IsAgentReady()) agent.ResetPath();
            }
            UpdateLocomotionAnimation(false, agent != null ? agent.velocity.magnitude : 0f);
        }

        // Bám sát mặt đất / địa hình và giữ zombie không trôi ra ngoài biên map
        AlignToGround();

        if (constrainToTerrainBounds && IsAgentReady())
        {
            Vector3 clampedPos = ClampToTerrainBounds(transform.position);
            if ((Mathf.Abs(transform.position.x - clampedPos.x) > 0.5f || Mathf.Abs(transform.position.z - clampedPos.z) > 0.5f))
            {
                agent.Warp(clampedPos);
            }
        }

        if (currentHealth <= 0 && !dead)
        {
            Die();
        }
    }

    // Logic di chuyển ngẫu nhiên (Wander / Roam) khi player chưa vào tầm
    void UpdateWanderState()
    {
        if (!TryPlaceOnNavMesh()) return;

        if (isWaitingAtPoint)
        {
            SetAgentStopped(true);
            wanderTimer -= Time.deltaTime;
            if (wanderTimer <= 0f)
            {
                StartNewWander();
            }
        }
        else
        {
            wanderMoveTimeout -= Time.deltaTime;

            // Kiểm tra xem đã đến điểm đích chưa hoặc bị kẹt quá thời gian
            if ((!agent.pathPending && agent.remainingDistance <= agent.stoppingDistance + 0.3f) || wanderMoveTimeout <= 0f)
            {
                isWaitingAtPoint = true;
                SetAgentStopped(true);
                wanderTimer = Random.Range(minWanderWaitTime, maxWanderWaitTime);
            }
            else
            {
                SetAgentStopped(false);
                agent.speed = wanderSpeed;
            }
        }
    }

    void StartNewWander()
    {
        Vector3 newPoint;
        if (GetRandomWanderPoint(out newPoint))
        {
            isWaitingAtPoint = false;
            wanderMoveTimeout = wanderMoveTimeoutDuration;
            SetAgentStopped(false);
            agent.speed = wanderSpeed;
            if (IsAgentReady()) agent.SetDestination(newPoint);
        }
        else
        {
            isWaitingAtPoint = true;
            wanderTimer = Random.Range(minWanderWaitTime, maxWanderWaitTime);
        }
    }

    bool GetRandomWanderPoint(out Vector3 result)
    {
        // Cho phép zombie đi xa, đi khắp bản đồ (bên trong tường ranh giới, KHÔNG bao gồm bên trong nhà)
        bool hasMapBounds = TryGetPlayableMapBounds(out float minX, out float maxX, out float minZ, out float maxZ);
        if (roamEntireMap && hasMapBounds)
        {
            for (int i = 0; i < 10; i++)
            {
                Vector3 candidate = new Vector3(
                    Random.Range(minX, maxX),
                    transform.position.y,
                    Random.Range(minZ, maxZ));

                if (EnvironmentCollisionSetup.IsPointInsideAnyHouse(candidate, 1.8f))
                    continue;

                if (NavMesh.SamplePosition(candidate, out NavMeshHit hit, 12f, NavMesh.AllAreas))
                {
                    Vector3 finalPos = ClampToTerrainBounds(hit.position);
                    if (!EnvironmentCollisionSetup.IsPointInsideAnyHouse(finalPos, 1.5f))
                    {
                        result = finalPos;
                        return true;
                    }
                }
            }
        }

        // Dự phòng: Tìm điểm ngẫu nhiên theo bán kính lớn quanh vị trí hiện tại/ban đầu (loại trừ nhà)
        Vector3 center = (initialPosition != Vector3.zero) ? initialPosition : transform.position;
        float radius = Mathf.Max(wanderRadius, 30f);

        for (int i = 0; i < 6; i++)
        {
            Vector2 randCircle = Random.insideUnitCircle * radius;
            Vector3 randomPos = center + new Vector3(randCircle.x, 0, randCircle.y);
            randomPos = ClampToTerrainBounds(randomPos);

            if (EnvironmentCollisionSetup.IsPointInsideAnyHouse(randomPos, 1.8f))
                continue;

            NavMeshHit hit;
            if (NavMesh.SamplePosition(randomPos, out hit, Mathf.Min(radius, 15f), NavMesh.AllAreas))
            {
                Vector3 finalPos = ClampToTerrainBounds(hit.position);
                if (!EnvironmentCollisionSetup.IsPointInsideAnyHouse(finalPos, 1.5f))
                {
                    result = finalPos;
                    return true;
                }
            }
        }

        result = ClampToTerrainBounds(transform.position);
        return false;
    }

    void Die()
    {
        if (dead) return;

        dead = true;
        currentHealth = 0;
        isHealthBarVisible = false;

        if (flashCoroutine != null)
        {
            StopCoroutine(flashCoroutine);
            flashCoroutine = null;
        }

        // Bổ sung code từ commit cũ: biểu thị màu đỏ khi chết
        ApplyColorToMaterials(hitColor);

        if (PlayerLevelSystem.Instance != null)
        {
            PlayerLevelSystem.Instance.AddExp(expReward);
        }
        else
        {
            Debug.LogError("Không tìm thấy PlayerLevelSystem để cộng EXP khi Zombie chết.", this);
        }

        OnAnyZombieDied?.Invoke(this);

        // KÍCH HOẠT HỆ THỐNG RƠI ĐỒ KHI ZOMBIE CHẾT
        DropLoot();

        if (agent != null)
        {
            if (agent.enabled && agent.isOnNavMesh)
            {
                agent.ResetPath();
            }
            agent.speed = 0;
        }
        if (anim != null) anim.speed = 1f;
        SafeSetAnimBool("Death", true);
        if (col != null) col.enabled = false;
        if (isZombieAnimal)
        {
            if (anim != null) anim.enabled = false;
            transform.Rotate(0f, 0f, 90f, Space.Self);
        }

        // Khi chết (máu về 0), xóa luôn thanh máu riêng của zombie này
        if (instantiatedHealthUI != null)
        {
            Destroy(instantiatedHealthUI);
        }

        Destroy(gameObject, isZombieAnimal ? 2.5f : 5f);
    }

    public void TakeDamage(int Damage)
    {
        if (dead || BedInteraction.IsSleepingGlobal) return;

        // Khi bị bắn trúng, zombie sẽ lập tức phát hiện và truy đuổi player
        TriggerAggro();

        currentHealth -= Damage;
        currentHealth = Mathf.Clamp(currentHealth, 0, maxHealth);

        // HIỆU ỨNG MÀU ĐỎ BIỂU THỊ ZOMBIE BỊ TRỪ MÁU (Theo yêu cầu khôi phục từ commit cũ)
        TriggerHitFlash();

        // KÍCH HOẠT TRẠNG THÁI CUỒNG NỘ KHI BOSS DƯỚI 50% MÁU
        if (zombieType == ZombieType.Boss && !isEnraged && currentHealth > 0 && currentHealth <= maxHealth * 0.5f)
        {
            isEnraged = true;
            runSpeed += 1.5f;       // Tăng tốc độ chạy lên mức khủng khiếp
            damageAmount += 10;     // Tăng thêm sát thương cắn
            attackCooldown = Mathf.Max(0.6f, attackCooldown - 0.25f); // Cắn nhanh dồn dập
            if (agent != null) agent.speed = runSpeed;
            customZombieName = customZombieName.Contains("CUỒNG NỘ")
                ? customZombieName
                : $"[CUỒNG NỘ] {GetZombieDisplayName()}";
            AlertNearbyZombies(callHordeRadius * 1.5f); // Gầm thét triệu tập toàn bộ zombie bán kính rộng
            Debug.Log($"<color=red><b>{customZombieName} đã rơi vào trạng thái CUỒNG NỘ!</b></color>");
        }

        // MỖI KHI BỊ GIẢM MÁU THÌ KÍCH HOẠT HIỂN THỊ THANH MÁU TRÊN ĐẦU
        isHealthBarVisible = true;
        healthBarHideTimer = healthBarDisplayDuration;
        nameHideTimer = nameDisplayDuration;

        if (instantiatedHealthUI != null && !instantiatedHealthUI.activeSelf)
        {
            instantiatedHealthUI.SetActive(true);
        }

        UpdateHealthUI();

        // Nếu máu về 0 thì gọi Die ngay
        if (currentHealth <= 0 && !dead)
        {
            Die();
            return;
        }

        SafeSetAnimTrigger("hit");
        if (hitCoroutine != null) StopCoroutine(hitCoroutine);
        hitCoroutine = StartCoroutine(HitDuration());
    }

    void TriggerHitFlash()
    {
        if (dead) return;

        if (flashCoroutine != null)
        {
            StopCoroutine(flashCoroutine);
            ResetMaterialColors();
        }
        flashCoroutine = StartCoroutine(FlashRedRoutine());
    }

    IEnumerator FlashRedRoutine()
    {
        ApplyColorToMaterials(hitColor);

        yield return new WaitForSeconds(flashDuration);

        if (!dead)
        {
            ResetMaterialColors();
        }
        flashCoroutine = null;
    }

    void ApplyColorToMaterials(Color color)
    {
        for (int i = 0; i < materialColorDataList.Count; i++)
        {
            var data = materialColorDataList[i];
            if (data.material != null)
            {
                data.material.SetColor(data.propName, color);
            }
        }
    }

    void ResetMaterialColors()
    {
        for (int i = 0; i < materialColorDataList.Count; i++)
        {
            var data = materialColorDataList[i];
            if (data.material != null)
            {
                data.material.SetColor(data.propName, data.originalColor);
            }
        }
    }

    void UpdateHealthUI()
    {
        if (healthSlider != null)
        {
            healthSlider.maxValue = maxHealth;
            healthSlider.value = currentHealth;
        }

        if (healthText != null)
        {
            string displayName = !string.IsNullOrEmpty(customZombieName) ? customZombieName :
                (zombieType == ZombieType.Boss ? "★ BOSS ZOMBIE ★" :
                 zombieType == ZombieType.Medium ? "[Trung Cấp] Zombie Nhanh" : "Zombie Thường");

            // Nếu còn trong thời gian hiển thị tên loại zombie: hiển thị tên nhỏ gọn phía trên (thu nhỏ size còn 60%)
            // Sau khi hết thời gian tên: chỉ hiển thị số máu để không dính hay che khuất panel khác
            if (nameHideTimer > 0f)
            {
                healthText.text = $"<size=60%><color=#FFE082>{displayName}</color></size>\n<b>{currentHealth}/{maxHealth}</b>";
            }
            else
            {
                healthText.text = $"<b>{currentHealth}/{maxHealth}</b>";
            }
        }
    }

    private bool TryAttackBlockingDestructible()
    {
        // Cơ chế phá hàng rào/nhà tạm ngưng hoạt động
        return false;
        if (hit || dead || target == null) return false;

        Vector3 origin = transform.position + Vector3.up * 0.9f;
        Vector3 toTarget = target.position - transform.position;
        toTarget.y = 0f;
        if (toTarget.sqrMagnitude < 0.001f) return false;

        Vector3 targetDir = toTarget.normalized;
        float horizPlayerDist = toTarget.magnitude;
        float horizPlayerDistSqr = horizPlayerDist * horizPlayerDist;
        float checkRange = attackDistance + 0.95f;
        DestructibleObject bestDestructible = null;
        Vector3 bestLookDir = targetDir;
        float bestDistSqr = float.MaxValue;

        // 1. Tia thẳng xuyên qua các zombie đồng đội đứng chen chúc để phát hiện hàng rào phía trước
        float rayLen = Mathf.Min(checkRange + 0.4f, horizPlayerDist + 0.35f);
        RaycastHit[] rayHits = Physics.RaycastAll(origin, targetDir, rayLen, ~0, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < rayHits.Length; i++)
        {
            Collider c = rayHits[i].collider;
            if (c == null || c.GetComponentInParent<ZombieAI>() != null) continue;
            DestructibleObject dest = c.GetComponentInParent<DestructibleObject>();
            if (dest != null && !dest.IsDead)
            {
                Vector3 toHitFlat = rayHits[i].point - transform.position;
                toHitFlat.y = 0f;
                float dSqr = toHitFlat.sqrMagnitude;
                if (dSqr < horizPlayerDistSqr && dSqr < bestDistSqr)
                {
                    bestDistSqr = dSqr;
                    bestDestructible = dest;
                    if (dSqr > 0.001f) bestLookDir = toHitFlat.normalized;
                }
            }
        }

        // 2. Quét vòng xung quanh mặt trước (giúp zombie tấn công hàng rào ngay cả khi chạm góc nghiêng / bị đẩy dừng bởi NavMeshObstacle)
        if (bestDestructible == null)
        {
            Collider[] nearby = Physics.OverlapSphere(origin, checkRange, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < nearby.Length; i++)
            {
                Collider c = nearby[i];
                if (c == null || c.GetComponentInParent<ZombieAI>() != null) continue;
                DestructibleObject dest = c.GetComponentInParent<DestructibleObject>();
                if (dest == null || dest.IsDead) continue;

                Vector3 closest = c.ClosestPoint(origin);
                Vector3 toFence = closest - transform.position;
                toFence.y = 0f;
                float distSqr = toFence.sqrMagnitude;
                if (distSqr > checkRange * checkRange || distSqr >= horizPlayerDistSqr) continue;

                float facingDot = distSqr > 0.001f ? Vector3.Dot(toFence.normalized, targetDir) : 1f;
                if (facingDot >= 0.1f && distSqr < bestDistSqr)
                {
                    bestDistSqr = distSqr;
                    bestDestructible = dest;
                    if (toFence.sqrMagnitude > 0.001f) bestLookDir = toFence.normalized;
                }
            }
        }

        if (bestDestructible != null)
        {
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(bestLookDir), Time.deltaTime * 15f);
            if (Time.time >= nextAttackTime)
            {
                SafeSetAnimTrigger("attack");
                SafeSetAnimTrigger("Attack");
                bestDestructible.TakeDamage(damageAmount);
                nextAttackTime = Time.time + Mathf.Max(0.5f, attackCooldown);
            }
            return true;
        }

        return false;
    }

    void TryAttack()
    {
        if (hit || dead) return;

        // Xoay mặt zombie nhìn thẳng về phía player khi ở cự ly tấn công
        if (target != null)
        {
            Vector3 lookDir = target.position - transform.position;
            lookDir.y = 0f;
            if (lookDir.sqrMagnitude > 0.001f)
            {
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(lookDir), Time.deltaTime * 15f);
            }
        }

        if (Time.time >= nextAttackTime)
        {
            // Kích hoạt animation cắn/chém (kiểm tra tham số an toàn cho mọi skin controller)
            SafeSetAnimTrigger("attack");
            SafeSetAnimTrigger("Attack");

            if (playerHealth != null)
            {
                playerHealth.TakeDamage(damageAmount);
            }
            nextAttackTime = Time.time + Mathf.Max(0.5f, attackCooldown);
        }
    }

    public void Damage()
    {
        Debug.Log("Damaged");
    }

    IEnumerator HitDuration()
    {
        hit = true;
        SetAgentStopped(true);
        yield return new WaitForSeconds(hitDuration);
        if (!dead && isAggroed)
        {
            SetAgentStopped(false);
        }
        hit = false;
        hitCoroutine = null;
    }

    #region Ground Alignment & Map Boundary (Bám đất & Giới hạn biên Map)

    void SnapToGroundImmediate()
    {
        Vector3 curPos = transform.position;
        float targetY = curPos.y;
        bool foundGround = false;

        // 1. Quét tia Raycast tìm mặt đất/terrain
        int mask = groundLayerMask;
        mask &= ~(1 << gameObject.layer);
        int playerLayer = LayerMask.NameToLayer("Player");
        if (playerLayer >= 0) mask &= ~(1 << playerLayer);

        RaycastHit hit;
        if (Physics.Raycast(curPos + Vector3.up * 1.2f, Vector3.down, out hit, 6f, mask, QueryTriggerInteraction.Ignore))
        {
            targetY = hit.point.y + groundOffsetY;
            foundGround = true;
        }
        else if (Terrain.activeTerrain != null)
        {
            targetY = Terrain.activeTerrain.SampleHeight(curPos) + Terrain.activeTerrain.transform.position.y + groundOffsetY;
            foundGround = true;
        }

        if (foundGround)
        {
            transform.position = new Vector3(curPos.x, targetY, curPos.z);
        }

        // 2. Snap vào NavMesh (chỉ warp nếu cùng cao độ sàn, tránh kéo Boss từ sàn nhà tụt xuống terrain)
        if (agent != null)
        {
            NavMeshHit navHit;
            if (NavMesh.SamplePosition(transform.position, out navHit, 5f, NavMesh.AllAreas))
            {
                if (!foundGround || Mathf.Abs(navHit.position.y - targetY) <= 1.2f)
                {
                    agent.Warp(navHit.position);
                }
            }
        }
    }

    void AlignToGround()
    {
        if (!enableGroundSnapping || dead || agent == null || !agent.enabled) return;

        // Nếu agent bị văng khỏi NavMesh, thử warp lại
        if (!agent.isOnNavMesh)
        {
            NavMeshHit navHit;
            if (NavMesh.SamplePosition(transform.position, out navHit, 5f, NavMesh.AllAreas))
            {
                agent.Warp(navHit.position);
            }
            return;
        }

        // Quét Raycast xuống dưới để bù trừ độ cao địa hình mấp mô
        int mask = groundLayerMask;
        mask &= ~(1 << gameObject.layer);
        int playerLayer = LayerMask.NameToLayer("Player");
        if (playerLayer >= 0) mask &= ~(1 << playerLayer);

        RaycastHit hit;
        Vector3 origin = transform.position + Vector3.up * 1.5f;
        float groundY = transform.position.y;
        bool hasHit = false;

        if (Physics.Raycast(origin, Vector3.down, out hit, 4f, mask, QueryTriggerInteraction.Ignore))
        {
            groundY = hit.point.y + groundOffsetY;
            hasHit = true;
        }
        else if (Terrain.activeTerrain != null)
        {
            groundY = Terrain.activeTerrain.SampleHeight(transform.position) + Terrain.activeTerrain.transform.position.y + groundOffsetY;
            hasHit = true;
        }

        if (hasHit && groundY >= transform.position.y - 0.35f)
        {
            float diff = groundY - transform.position.y;
            // Điều chỉnh mượt mà baseOffset của NavMeshAgent (giới hạn an toàn để không bao giờ lún xuống sàn)
            float nextOffset = Mathf.Lerp(agent.baseOffset, agent.baseOffset + diff, Time.deltaTime * 15f);
            agent.baseOffset = Mathf.Clamp(nextOffset, -0.25f, 0.45f);
        }
    }

    void EnsureTerrainBoundaries()
    {
        if (!constrainToTerrainBounds || Terrain.activeTerrain == null) return;
        if (GameObject.Find("Terrain_Map_Boundaries") != null) return;

        GameObject boundaryRoot = new GameObject("Terrain_Map_Boundaries");
        Vector3 tPos = Terrain.activeTerrain.transform.position;
        Vector3 tSize = Terrain.activeTerrain.terrainData.size;
        float wallHeight = 50f;
        float wallThickness = 4f;

        CreateBoundaryWall(boundaryRoot, "Wall_North", 
            new Vector3(tPos.x + tSize.x * 0.5f, tPos.y + wallHeight * 0.5f, tPos.z + tSize.z), 
            new Vector3(tSize.x, wallHeight, wallThickness));

        CreateBoundaryWall(boundaryRoot, "Wall_South", 
            new Vector3(tPos.x + tSize.x * 0.5f, tPos.y + wallHeight * 0.5f, tPos.z), 
            new Vector3(tSize.x, wallHeight, wallThickness));

        CreateBoundaryWall(boundaryRoot, "Wall_East", 
            new Vector3(tPos.x + tSize.x, tPos.y + wallHeight * 0.5f, tPos.z + tSize.z * 0.5f), 
            new Vector3(wallThickness, wallHeight, tSize.z));

        CreateBoundaryWall(boundaryRoot, "Wall_West", 
            new Vector3(tPos.x, tPos.y + wallHeight * 0.5f, tPos.z + tSize.z * 0.5f), 
            new Vector3(wallThickness, wallHeight, tSize.z));
    }

    void CreateBoundaryWall(GameObject parent, string name, Vector3 pos, Vector3 size)
    {
        GameObject wall = new GameObject(name);
        wall.transform.parent = parent.transform;
        wall.transform.position = pos;
        BoxCollider box = wall.AddComponent<BoxCollider>();
        box.size = size;
        box.isTrigger = false; // Va chạm cứng để chặn zombie và player không đi ra ngoài map
    }

    /// <summary>
    /// Lấy giới hạn hình chữ nhật chơi được của Map hiện tại (ưu tiên MapBoundaryWalls -> Border_N/S/E/W -> Terrain).
    /// </summary>
    public static bool TryGetPlayableMapBounds(out float minX, out float maxX, out float minZ, out float maxZ, float margin = 4f)
    {
        string activeSceneName = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
        if (hasCachedMapBounds && cachedBoundsSceneName == activeSceneName)
        {
            minX = cachedMinX + margin;
            maxX = cachedMaxX - margin;
            minZ = cachedMinZ + margin;
            maxZ = cachedMaxZ - margin;
            return true;
        }

        // 1. Ưu tiên MapBoundaryWalls (SampleScene / Ngôi nhà)
        GameObject boundaryWalls = GameObject.Find("MapBoundaryWalls");
        if (boundaryWalls != null && TryExtractWallsRect(boundaryWalls.transform, out cachedMinX, out cachedMaxX, out cachedMinZ, out cachedMaxZ))
        {
            cachedBoundsSceneName = activeSceneName;
            hasCachedMapBounds = true;
            minX = cachedMinX + margin;
            maxX = cachedMaxX - margin;
            minZ = cachedMinZ + margin;
            maxZ = cachedMaxZ - margin;
            return true;
        }

        // 2. Thử Border_N / Border_S / Border_E / Border_W (Map 1..10)
        GameObject bN = GameObject.Find("Border_N");
        GameObject bS = GameObject.Find("Border_S");
        GameObject bE = GameObject.Find("Border_E");
        GameObject bW = GameObject.Find("Border_W");
        if (bN != null && bS != null && bE != null && bW != null)
        {
            cachedMinX = Mathf.Min(bW.transform.position.x, bE.transform.position.x) + 1f;
            cachedMaxX = Mathf.Max(bW.transform.position.x, bE.transform.position.x) - 1f;
            cachedMinZ = Mathf.Min(bS.transform.position.z, bN.transform.position.z) + 1f;
            cachedMaxZ = Mathf.Max(bS.transform.position.z, bN.transform.position.z) - 1f;
            cachedBoundsSceneName = activeSceneName;
            hasCachedMapBounds = true;
            minX = cachedMinX + margin;
            maxX = cachedMaxX - margin;
            minZ = cachedMinZ + margin;
            maxZ = cachedMaxZ - margin;
            return true;
        }

        // 3. Dự phòng Terrain hiện tại
        if (Terrain.activeTerrain != null && Terrain.activeTerrain.terrainData != null)
        {
            Vector3 tPos = Terrain.activeTerrain.transform.position;
            Vector3 tSize = Terrain.activeTerrain.terrainData.size;
            cachedMinX = tPos.x;
            cachedMaxX = tPos.x + tSize.x;
            cachedMinZ = tPos.z;
            cachedMaxZ = tPos.z + tSize.z;
            cachedBoundsSceneName = activeSceneName;
            hasCachedMapBounds = true;
            minX = cachedMinX + margin;
            maxX = cachedMaxX - margin;
            minZ = cachedMinZ + margin;
            maxZ = cachedMaxZ - margin;
            return true;
        }

        minX = maxX = minZ = maxZ = 0f;
        return false;
    }

    private static bool TryExtractWallsRect(Transform wallParent, out float minX, out float maxX, out float minZ, out float maxZ)
    {
        Transform n = wallParent.Find("Wall_North");
        Transform s = wallParent.Find("Wall_South");
        Transform e = wallParent.Find("Wall_East");
        Transform w = wallParent.Find("Wall_West");
        if (n != null && s != null && e != null && w != null)
        {
            float halfW = 2f;
            BoxCollider wCol = w.GetComponent<BoxCollider>();
            if (wCol != null) halfW = wCol.size.x * 0.5f;
            float halfN = 2f;
            BoxCollider nCol = n.GetComponent<BoxCollider>();
            if (nCol != null) halfN = nCol.size.z * 0.5f;

            minX = Mathf.Min(w.position.x, e.position.x) + halfW;
            maxX = Mathf.Max(w.position.x, e.position.x) - halfW;
            minZ = Mathf.Min(s.position.z, n.position.z) + halfN;
            maxZ = Mathf.Max(s.position.z, n.position.z) - halfN;
            return maxX > minX && maxZ > minZ;
        }

        minX = maxX = minZ = maxZ = 0f;
        return false;
    }

    Vector3 ClampToTerrainBounds(Vector3 pos)
    {
        if (!constrainToTerrainBounds) return pos;

        if (TryGetPlayableMapBounds(out float minX, out float maxX, out float minZ, out float maxZ, terrainBoundaryMargin))
        {
            pos.x = Mathf.Clamp(pos.x, minX, maxX);
            pos.z = Mathf.Clamp(pos.z, minZ, maxZ);
        }
         return pos;
    }

    #endregion

    #region Zombie Item Drop System (Cơ chế rơi đồ khi Zombie chết)

    private void EnsureDropPoolLoaded()
    {
        bool hasPool = availableDropPool != null && availableDropPool.Length > 0;
        bool hasEquipment = false;
        if (hasPool)
        {
            for (int i = 0; i < availableDropPool.Length; i++)
            {
                if (IsEquipment(availableDropPool[i]))
                {
                    hasEquipment = true;
                    break;
                }
            }
        }

        if (hasPool && hasEquipment && defaultWorldItemPrefab != null)
        {
            return;
        }

#if UNITY_EDITOR
        if (!hasPool || !hasEquipment)
        {
            string[] guids = UnityEditor.AssetDatabase.FindAssets("t:ItemData", new[] { "Assets/Items" });
            List<ItemData> loadedList = new List<ItemData>();
            foreach (string guid in guids)
            {
                string path = UnityEditor.AssetDatabase.GUIDToAssetPath(guid);
                ItemData item = UnityEditor.AssetDatabase.LoadAssetAtPath<ItemData>(path);
                if (item != null && !item.isKeyItem && item.isTradeable && !loadedList.Contains(item))
                {
                    loadedList.Add(item);
                }
            }
            if (loadedList.Count > 0)
            {
                availableDropPool = loadedList.ToArray();
            }
        }

        if (defaultWorldItemPrefab == null)
        {
            defaultWorldItemPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefab/WorldItem_Prefab.prefab");
        }
#endif

        if (defaultWorldItemPrefab == null)
        {
            var invMgr = FindFirstObjectByType<InventoryManager>();
            if (invMgr != null)
            {
                defaultWorldItemPrefab = invMgr.worldItemPrefab;
            }
        }

        // Dự phòng lúc runtime nếu pool vẫn rỗng: tìm từ ShopManager nếu có
        if (availableDropPool == null || availableDropPool.Length == 0)
        {
            var shopMgr = FindFirstObjectByType<ShopManager>();
            if (shopMgr != null && shopMgr.shopItems != null)
            {
                List<ItemData> fallbackList = new List<ItemData>();
                foreach (var shopItem in shopMgr.shopItems)
                {
                    if (shopItem != null && shopItem.itemData != null && !fallbackList.Contains(shopItem.itemData))
                    {
                        fallbackList.Add(shopItem.itemData);
                    }
                }
                if (fallbackList.Count > 0)
                {
                    availableDropPool = fallbackList.ToArray();
                }
            }
        }
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        if (!Application.isPlaying && (availableDropPool == null || availableDropPool.Length == 0 || defaultWorldItemPrefab == null))
        {
            EnsureDropPoolLoaded();
        }
    }
#endif

    public void DropLoot()
    {
        if (hasDroppedLoot) return;
        hasDroppedLoot = true;

        if (isZombieAnimal)
        {
            DropMeatFromAnimal();
            return;
        }

        if (guaranteedBossDropItem != null)
        {
            string keyId = guaranteedBossDropItem.keyId;
            bool alreadyClaimed = !string.IsNullOrEmpty(keyId) &&
                                  GameProgressManager.Instance != null &&
                                  GameProgressManager.Instance.IsBossKeyDefeatedOrCollected(keyId);
            if (!alreadyClaimed)
            {
                SpawnDroppedWorldItem(guaranteedBossDropItem, 1, 0);
                if (!string.IsNullOrEmpty(keyId) && GameProgressManager.Instance != null)
                {
                    GameProgressManager.Instance.MarkBossDefeatedForKey(keyId);
                }
                Debug.Log($"<color=yellow><b>[Boss Drop] {GetZombieDisplayName()} đã rơi vật phẩm đặc biệt: {guaranteedBossDropItem.itemName}!</b></color>");
            }
        }

        if (secondaryBossDropItem != null)
        {
            InventoryManager inv = InventoryManager.Instance != null ? InventoryManager.Instance : FindFirstObjectByType<InventoryManager>();
            if (inv == null || inv.GetItemCount(secondaryBossDropItem) <= 0)
            {
                SpawnDroppedWorldItem(secondaryBossDropItem, 1, 0);
                Debug.Log($"<color=yellow><b>[Boss Drop] {GetZombieDisplayName()} đã rơi thẻ phụ: {secondaryBossDropItem.itemName}!</b></color>");
            }
        }

        if (!enableItemDrop) return;

        EnsureDropPoolLoaded();

        if (availableDropPool == null || availableDropPool.Length == 0)
        {
            Debug.LogWarning($"[Zombie Drop] Không có vật phẩm nào trong Drop Pool của {GetZombieDisplayName()}.", this);
            return;
        }

        int dropCount = CalculateDropCount(zombieType);
        dropCount = Mathf.Clamp(dropCount, 0, maxDropLimit);

        if (dropCount <= 0)
        {
            Debug.Log($"<color=grey>[Zombie Drop] {GetZombieDisplayName()} không rơi ra món đồ nào (Tỉ lệ 0 món).</color>");
            return;
        }

        List<string> droppedNames = new List<string>();
        int bossGunsDropped = 0;
        int bossMeleesDropped = 0;

        for (int i = 0; i < dropCount; i++)
        {
            ItemData selectedItem = SelectDropItem(zombieType, i, ref bossGunsDropped, ref bossMeleesDropped);
            if (selectedItem == null) continue;

            // Xác định số lượng của vật phẩm rơi
            int amount = 1;
            if (selectedItem.ammoType != AmmoType.None)
            {
                // Nếu là đạn, rơi số lượng lớn dựa theo cấp độ zombie
                switch (zombieType)
                {
                    case ZombieType.Boss:
                        amount = Random.Range(30, 60);
                        break;
                    case ZombieType.Medium:
                        amount = Random.Range(15, 30);
                        break;
                    default: // Normal
                        amount = Random.Range(8, 16);
                        break;
                }
                amount = Mathf.Min(amount, selectedItem.maxStack > 0 ? selectedItem.maxStack : 99);
            }

            // Tính vị trí spawn rơi đồ xung quanh zombie (có độ lệch ngẫu nhiên)
            if (SpawnDroppedWorldItem(selectedItem, amount, i))
            {
                droppedNames.Add($"{selectedItem.itemName} x{amount} (Giá: {selectedItem.Price})");
            }
        }

        if (droppedNames.Count > 0)
        {
            Debug.Log($"<color=green><b>[Zombie Drop] {GetZombieDisplayName()} rơi ra {droppedNames.Count} món đồ:</b> {string.Join(", ", droppedNames)}</color>");
        }
    }

    private void DropMeatFromAnimal()
    {
        EnsureDropPoolLoaded();

        List<ItemData> meatCandidates = new List<ItemData>();
        if (guaranteedMeatPool != null)
        {
            for (int i = 0; i < guaranteedMeatPool.Length; i++)
            {
                if (guaranteedMeatPool[i] != null && !meatCandidates.Contains(guaranteedMeatPool[i]))
                    meatCandidates.Add(guaranteedMeatPool[i]);
            }
        }

        if (meatCandidates.Count == 0 && availableDropPool != null)
        {
            for (int i = 0; i < availableDropPool.Length; i++)
            {
                ItemData item = availableDropPool[i];
                if (item == null) continue;
                string n = (item.name + " " + item.itemName).ToLowerInvariant();
                if (n.Contains("meat") || n.Contains("thịt") || n.Contains("thit"))
                {
                    meatCandidates.Add(item);
                }
            }
        }

        if (meatCandidates.Count == 0)
        {
            Debug.LogWarning($"[Zombie Animal Drop] Không tìm thấy Item thịt (Meat_01..03) cho {GetZombieDisplayName()}.", this);
            return;
        }

        int count = Random.Range(Mathf.Max(1, minMeatDrop), Mathf.Max(minMeatDrop, maxMeatDrop) + 1);
        for (int i = 0; i < count; i++)
        {
            ItemData chosenMeat = meatCandidates[Random.Range(0, meatCandidates.Count)];
            SpawnDroppedWorldItem(chosenMeat, 1, i);
        }
    }

    private bool SpawnDroppedWorldItem(ItemData item, int amount, int offsetIndex)
    {
        if (item == null) return false;

        Vector3 randomOffset = new Vector3(Random.Range(-0.6f, 0.6f), 0.5f + (offsetIndex * 0.15f), Random.Range(-0.6f, 0.6f));
        Vector3 spawnPos = transform.position + randomOffset;

        GameObject prefabToSpawn = item.worldItemPrefab != null ? item.worldItemPrefab : defaultWorldItemPrefab;
        if (prefabToSpawn == null)
        {
            var invMgr = FindFirstObjectByType<InventoryManager>();
            if (invMgr != null) prefabToSpawn = invMgr.worldItemPrefab;
        }

        if (prefabToSpawn == null)
        {
            Debug.LogWarning($"[Zombie Drop] Không tìm thấy Prefab WorldItem hợp lệ để rơi {item.itemName}.", this);
            return false;
        }

        GameObject droppedObj = Instantiate(prefabToSpawn, spawnPos, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
        WorldItem worldItemComp = droppedObj.GetComponent<WorldItem>();
        if (worldItemComp != null)
        {
            worldItemComp.Init(item, amount);
        }

        Rigidbody rb = droppedObj.GetComponent<Rigidbody>();
        if (rb != null)
        {
            Vector3 burstDir = new Vector3(Random.Range(-1.5f, 1.5f), Random.Range(2.5f, 4.5f), Random.Range(-1.5f, 1.5f));
            rb.AddForce(burstDir, ForceMode.Impulse);
        }

        return true;
    }

    int CalculateDropCount(ZombieType type)
    {
        float roll = Random.value;
        int count = 0;

        switch (type)
        {
            case ZombieType.Boss:
                // Boss Zombie: Rơi 2 đến 4 món (chắc chắn có đồ)
                // 2 món: 50%, 3 món: 35%, 4 món: 15%
                if (roll < 0.50f) count = 2;
                else if (roll < 0.85f) count = 3;
                else count = 4;
                break;

            case ZombieType.Medium:
                // Medium Zombie: 30% không rơi, 55% rơi 1 món, 15% rơi 2 món
                if (roll < 0.30f) count = 0;
                else if (roll < 0.85f) count = 1;
                else count = 2;
                break;

            default: // Normal
                // Normal Zombie: 60% không rơi đồ, 40% rơi 1 món
                count = roll < 0.60f ? 0 : 1;
                break;
        }

        return Mathf.Clamp(count, 0, maxDropLimit);
    }

    ItemData SelectDropItem(ZombieType type, int slotIndex, ref int bossGunsDropped, ref int bossMeleesDropped)
    {
        // 1. Phân loại toàn bộ item trong availableDropPool
        List<ItemData> equipmentList = new List<ItemData>();
        List<ItemData> meleeWeaponList = new List<ItemData>();
        List<ItemData> gunWeaponList = new List<ItemData>();
        List<ItemData> ammoList = new List<ItemData>();
        List<ItemData> foodList = new List<ItemData>();

        for (int i = 0; i < availableDropPool.Length; i++)
        {
            ItemData item = availableDropPool[i];
            if (item == null || item.isKeyItem || !item.isTradeable) continue;

            if (IsEquipment(item))
            {
                equipmentList.Add(item);
            }
            else if (IsWeapon(item))
            {
                if (item.ammoType != AmmoType.None)
                    gunWeaponList.Add(item);
                else
                    meleeWeaponList.Add(item);
            }
            else if (IsAmmo(item))
            {
                ammoList.Add(item);
            }
            else
            {
                foodList.Add(item);
            }
        }

        List<ItemData> targetList = null;

        if (type == ZombieType.Boss)
        {
            // Boss: Slot đầu tiên auto rớt 1 Súng (tối đa 1 súng); các slot sau tối đa 1 Cận chiến, còn lại Đạn / Trang bị / Đồ ăn
            if (slotIndex == 0 && bossGunsDropped < 1 && gunWeaponList.Count > 0)
            {
                targetList = gunWeaponList;
                bossGunsDropped++;
            }
            else
            {
                float r = Random.value;
                if (bossMeleesDropped < 1 && meleeWeaponList.Count > 0 && r < 0.30f)
                {
                    targetList = meleeWeaponList;
                    bossMeleesDropped++;
                }
                else if (equipmentList.Count > 0 && r < 0.60f)
                {
                    targetList = equipmentList;
                }
                else if (ammoList.Count > 0 && r < 0.88f)
                {
                    targetList = ammoList;
                }
                else if (foodList.Count > 0)
                {
                    targetList = foodList;
                }
            }
        }
        else if (type == ZombieType.Medium)
        {
            // Medium: 35% Đồ ăn, 35% Đạn, 18% Trang bị, 12% Vũ khí (70% cận chiến / 30% súng)
            float r = Random.value;
            if (r < 0.12f && (meleeWeaponList.Count > 0 || gunWeaponList.Count > 0))
            {
                bool pickMelee = meleeWeaponList.Count > 0 && (gunWeaponList.Count == 0 || Random.value < 0.70f);
                targetList = pickMelee ? meleeWeaponList : gunWeaponList;
            }
            else if (r < 0.30f && equipmentList.Count > 0)
            {
                targetList = equipmentList;
            }
            else if (r < 0.65f && ammoList.Count > 0)
            {
                targetList = ammoList;
            }
            else if (foodList.Count > 0)
            {
                targetList = foodList;
            }
        }
        else // Normal: Trong 40% có đồ -> 20% Đồ ăn (50%), 15% Đạn (37.5%), 3% Trang bị (7.5%), 2% Vũ khí (5%)
        {
            float r = Random.value;
            if (r < 0.05f && (meleeWeaponList.Count > 0 || gunWeaponList.Count > 0))
            {
                bool pickMelee = meleeWeaponList.Count > 0 && (gunWeaponList.Count == 0 || Random.value < 0.75f);
                targetList = pickMelee ? meleeWeaponList : gunWeaponList;
            }
            else if (r < 0.125f && equipmentList.Count > 0)
            {
                targetList = equipmentList;
            }
            else if (r < 0.50f && ammoList.Count > 0)
            {
                targetList = ammoList;
            }
            else if (foodList.Count > 0)
            {
                targetList = foodList;
            }
        }

        if (targetList == null || targetList.Count == 0)
        {
            if (foodList.Count > 0) targetList = foodList;
            else if (ammoList.Count > 0) targetList = ammoList;
            else if (equipmentList.Count > 0) targetList = equipmentList;
            else targetList = new List<ItemData>(availableDropPool);
        }

        if (targetList == null || targetList.Count == 0) return null;

        // Tính tỉ lệ trong mỗi loại dựa theo giá tiền
        return PickItemByPriceWeight(targetList, type);
    }

    ItemData PickItemByPriceWeight(List<ItemData> items, ZombieType type)
    {
        if (items.Count == 1) return items[0];

        float totalWeight = 0f;
        float[] weights = new float[items.Count];

        for (int i = 0; i < items.Count; i++)
        {
            weights[i] = GetPriceWeight(items[i], type);
            totalWeight += weights[i];
        }

        if (totalWeight <= 0f) return items[Random.Range(0, items.Count)];

        float roll = Random.Range(0f, totalWeight);
        float cumulative = 0f;

        for (int i = 0; i < items.Count; i++)
        {
            cumulative += weights[i];
            if (roll <= cumulative)
            {
                return items[i];
            }
        }

        return items[items.Count - 1];
    }

    float GetPriceWeight(ItemData item, ZombieType type)
    {
        if (item == null) return 1f;

        int price = Mathf.Max(10, item.Price);

        switch (type)
        {
            case ZombieType.Boss:
                // Boss ưu tiên rơi đồ xịn, đắt giá cao (Trọng số tăng mạnh theo giá tiền)
                return Mathf.Pow(price, 1.25f);

            case ZombieType.Medium:
                // Zombie Trung phân bố đều, cân bằng giá cả
                return Mathf.Sqrt(price) * 10f;

            default: // Normal
                // Zombie Thường ưu tiên rơi đồ rẻ tiền, phổ thông (Trọng số nghịch đảo với giá tiền)
                return 10000f / (float)price;
        }
    }

    bool IsEquipment(ItemData item)
    {
        if (item == null) return false;
        if (item.equipmentType == EquipmentType.Helmet ||
            item.equipmentType == EquipmentType.Armor ||
            item.equipmentType == EquipmentType.Pants ||
            item.equipmentType == EquipmentType.Boots ||
            item.equipmentType == EquipmentType.Accessories)
        {
            return true;
        }
        return item.itemType == ItemType.Equipment && item.equipmentType != EquipmentType.Weapon;
    }

    bool IsWeapon(ItemData item)
    {
        if (item == null) return false;
        if (item.equipmentType == EquipmentType.Weapon) return true;
        return item.itemType == ItemType.Permanent && !IsEquipment(item);
    }

    bool IsAmmo(ItemData item)
    {
        if (item == null) return false;
        return item.ammoType != AmmoType.None;
    }

    bool IsFood(ItemData item)
    {
        if (item == null) return false;
        return item.itemType == ItemType.Consumable && item.ammoType == AmmoType.None && item.equipmentType == EquipmentType.None;
    }

    public string GetZombieDisplayName()
    {
        if (!string.IsNullOrEmpty(customZombieName)) return customZombieName;
        switch (zombieType)
        {
            case ZombieType.Boss: return "★ BOSS ZOMBIE CHÚA ★";
            case ZombieType.Medium: return "[Trung Cấp] Zombie Nhanh";
            default: return "Zombie Thường";
        }
    }

    [ContextMenu("Test Drop Loot (Thử Nghiệm Rơi Đồ)")]
    public void ContextTestDropLoot()
    {
        hasDroppedLoot = false;
        DropLoot();
    }

    #endregion
}
