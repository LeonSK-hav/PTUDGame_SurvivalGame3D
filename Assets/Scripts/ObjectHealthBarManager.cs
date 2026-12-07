using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Quản lý thanh máu lơ lửng của các DestructibleObject trong cảnh.
/// Gắn vào một GameObject trong scene (ví dụ: "GameManager" hoặc object riêng "HealthBarManager").
/// Chỉ hiển thị thanh máu của vật thể gần nhất trong tầm nhìn/khoảng cách của người chơi.
/// </summary>
public class ObjectHealthBarManager : MonoBehaviour
{
    public static ObjectHealthBarManager Instance { get; private set; }

    [Header("Tham chiếu")]
    [SerializeField] private Camera playerCamera;
    [SerializeField] private Transform playerRoot;
    [SerializeField] private Canvas uiCanvas;             // Canvas Screen Space - Overlay chứa thanh máu
    [SerializeField] private ObjectHealthBar healthBarPrefab; // Prefab thanh máu

    [Header("Cài đặt hiển thị")]
    [SerializeField, Min(0f)] private float showRange = 12f;              // Khoảng cách bắt đầu hiện thanh máu
    [SerializeField] private bool showOnlyWhenLooking = true;             // Chỉ hiện khi đang nhìn vào
    [SerializeField, Range(0f, 1f)] private float lookDotThreshold = 0.5f;// Ngưỡng góc nhìn (~60°)
    [SerializeField] private LayerMask blockerMask = ~0;                  // Layer chắn tầm nhìn (tùy chọn)

    private ObjectHealthBar activeBar;
    private readonly List<DestructibleObject> registeredObjects = new List<DestructibleObject>();
    private readonly RaycastHit[] raycastHits = new RaycastHit[16];

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        if (playerCamera == null) playerCamera = Camera.main;
        if (playerRoot == null)
        {
            var cc = FindFirstObjectByType<CharacterController>();
            playerRoot = cc != null ? cc.transform : transform.root;
        }
        if (uiCanvas == null) uiCanvas = FindFirstObjectByType<Canvas>();

        // Đăng ký sẵn các DestructibleObject đã bật trước khi Awake() chạy
        var existingObjects = FindObjectsByType<DestructibleObject>(FindObjectsSortMode.None);
        for (int i = 0; i < existingObjects.Length; i++)
        {
            Register(existingObjects[i]);
        }
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    /// <summary> DestructibleObject tự đăng ký khi OnEnable (được gọi từ DestructibleObject) </summary>
    public void Register(DestructibleObject obj)
    {
        if (obj != null && !registeredObjects.Contains(obj))
            registeredObjects.Add(obj);
    }

    /// <summary> Hủy đăng ký </summary>
    public void Unregister(DestructibleObject obj)
    {
        registeredObjects.Remove(obj);
    }

    private void Update()
    {
        if (playerCamera == null)
        {
            playerCamera = Camera.main;
            if (playerCamera == null) return;
        }

        if (showOnlyWhenLooking)
        {
            UpdateByCrosshairRaycast();
        }
        else
        {
            UpdateByProximity();
        }
    }

    private void UpdateByCrosshairRaycast()
    {
        Ray ray = playerCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
        int hitCount = Physics.RaycastNonAlloc(ray, raycastHits, showRange, blockerMask, QueryTriggerInteraction.Ignore);

        DestructibleObject bestTarget = null;
        float closestDist = float.MaxValue;
        Vector3 closestHitPoint = Vector3.zero;

        for (int i = 0; i < hitCount; i++)
        {
            var hit = raycastHits[i];
            if (hit.collider == null) continue;

            // Bỏ qua collider của chính người chơi / vũ khí đang cầm
            if (playerRoot != null && hit.transform.IsChildOf(playerRoot))
                continue;

            if (hit.distance < closestDist)
            {
                closestDist = hit.distance;
                closestHitPoint = hit.point;
                bestTarget = hit.collider.GetComponentInParent<DestructibleObject>();
            }
        }

        if (bestTarget != null && !bestTarget.IsDead)
        {
            ShowBar(bestTarget);
            if (activeBar != null)
            {
                // Với vật thể lớn nhiều mảnh ghép (như TheFences), đặt thanh máu ngay phía trên điểm đang chỉa
                if (Vector3.Distance(closestHitPoint, bestTarget.transform.position) > 3f)
                    activeBar.SetCustomWorldPosition(closestHitPoint + new Vector3(0f, 0.8f, 0f));
                else
                    activeBar.ClearCustomWorldPosition();
            }
        }
        else
        {
            HideBar();
        }
    }

    private void UpdateByProximity()
    {
        DestructibleObject bestTarget = null;
        float bestDist = float.MaxValue;

        Vector3 camPos = playerCamera.transform.position;
        Vector3 camForward = playerCamera.transform.forward;

        for (int i = 0; i < registeredObjects.Count; i++)
        {
            var obj = registeredObjects[i];
            if (obj == null || obj.IsDead) continue;

            float dist = Vector3.Distance(camPos, obj.transform.position);
            if (dist > showRange) continue;

            Vector3 toObj = (obj.HealthBarWorldPosition - camPos).normalized;
            if (Vector3.Dot(camForward, toObj) < lookDotThreshold) continue;

            if (blockerMask != 0)
            {
                if (Physics.Raycast(camPos, toObj, out RaycastHit hit, dist, blockerMask, QueryTriggerInteraction.Ignore))
                {
                    bool isPlayer = playerRoot != null && hit.transform.IsChildOf(playerRoot);
                    bool isTarget = hit.collider.GetComponentInParent<DestructibleObject>() == obj;
                    if (!isPlayer && !isTarget)
                        continue;
                }
            }

            if (dist < bestDist)
            {
                bestDist = dist;
                bestTarget = obj;
            }
        }

        if (bestTarget != null)
        {
            ShowBar(bestTarget);
            if (activeBar != null)
                activeBar.ClearCustomWorldPosition();
        }
        else
        {
            HideBar();
        }
    }

    private void ShowBar(DestructibleObject target)
    {
        // Nếu bar hiện tại đang hiển thị đúng mục tiêu này, chỉ cập nhật giá trị máu
        if (activeBar != null && activeBar.Target == target)
        {
            activeBar.RefreshUI();
            activeBar.gameObject.SetActive(true);
            return;
        }

        if (activeBar != null)
            activeBar.gameObject.SetActive(false);

        if (healthBarPrefab == null || uiCanvas == null)
        {
            Debug.LogError("[ObjectHealthBarManager] Chưa gán healthBarPrefab hoặc uiCanvas!", this);
            return;
        }

        ObjectHealthBar bar = GetOrCreateBar();
        bar.Setup(target, uiCanvas);
        bar.gameObject.SetActive(true);
        activeBar = bar;
    }

    private void HideBar()
    {
        if (activeBar != null)
        {
            activeBar.gameObject.SetActive(false);
            activeBar = null;
        }
    }

    /// <summary> Lấy một bar chưa dùng trong canvas, hoặc instantiate mới (pool đơn giản) </summary>
    private ObjectHealthBar GetOrCreateBar()
    {
        foreach (Transform child in uiCanvas.transform)
        {
            var bar = child.GetComponent<ObjectHealthBar>();
            if (bar != null && !bar.IsActive)
                return bar;
        }

        var instance = Instantiate(healthBarPrefab, uiCanvas.transform, false);
        return instance.GetComponent<ObjectHealthBar>();
    }
}
