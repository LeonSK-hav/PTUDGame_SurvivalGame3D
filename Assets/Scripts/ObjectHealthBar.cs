using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Một thanh máu lơ lửng hiển thị tên + máu của một DestructibleObject.
/// Được quản lý bởi ObjectHealthBarManager (không tự tạo/hủy).
/// Đặt thành con của Canvas (Screen Space - Overlay) và anchor/pivot = trung tâm.
/// </summary>
public class ObjectHealthBar : MonoBehaviour
{
    [Header("Tham chiếu UI")]
    [SerializeField] private TextMeshProUGUI nameText;
    [SerializeField] private Slider healthSlider;
    [SerializeField] private Image fillImage;      // phần tô màu trong Slider (nếu có)
    [SerializeField] private TextMeshProUGUI valueText; // "350 / 500" (tùy chọn)

    [Header("Màu sắc theo % máu")]
    [SerializeField] private bool tintFillByHealth = false;
    [SerializeField] private Color colorFull = new Color(0.2f, 0.8f, 0.3f);   // xanh lá (máu đầy)
    [SerializeField] private Color colorHalf = new Color(0.9f, 0.8f, 0.2f);   // vàng (máu trung bình)
    [SerializeField] private Color colorLow = new Color(0.9f, 0.3f, 0.3f);    // đỏ (máu ít)

    [Header("Cách theo dõi mục tiêu")]
    [Tooltip("Dịch chuyển thanh trên màn hình (pixel) để tránh che trực diện vật thể")]
    [SerializeField] private Vector2 screenOffset = new Vector2(0f, 45f);

    private DestructibleObject target;
    private RectTransform rectTransform;
    private Camera uiCamera;
    private Canvas ownerCanvas;
    private bool hasCustomWorldPos;
    private Vector3 customWorldPos;

    public bool IsActive => gameObject.activeSelf;
    public DestructibleObject Target => target;

    public void Setup(DestructibleObject targetObj, Canvas canvas)
    {
        if (target != null && target != targetObj)
        {
            target.OnHealthChanged -= OnHealthChanged;
            target.OnDied -= OnTargetDied;
        }

        target = targetObj;
        ownerCanvas = canvas;
        rectTransform = GetComponent<RectTransform>();
        hasCustomWorldPos = false;

        uiCamera = canvas != null ? canvas.worldCamera : null;
        if (uiCamera == null) uiCamera = Camera.main;

        RefreshUI();

        // Lắng nghe sự kiện máu thay đổi / chết để tự cập nhật hoặc ẩn
        if (target != null)
        {
            target.OnHealthChanged -= OnHealthChanged;
            target.OnDied -= OnTargetDied;
            target.OnHealthChanged += OnHealthChanged;
            target.OnDied += OnTargetDied;
        }
    }

    public void SetCustomWorldPosition(Vector3 worldPos)
    {
        hasCustomWorldPos = true;
        customWorldPos = worldPos;
    }

    public void ClearCustomWorldPosition()
    {
        hasCustomWorldPos = false;
    }

    private void OnHealthChanged(float current, float max)
    {
        RefreshUI();
    }

    private void OnTargetDied()
    {
        if (target != null)
        {
            target.OnHealthChanged -= OnHealthChanged;
            target.OnDied -= OnTargetDied;
        }
        target = null;
        gameObject.SetActive(false);
    }

    public void RefreshUI()
    {
        if (target == null) return;

        if (nameText != null)
            nameText.text = target.ObjectName;

        if (healthSlider != null)
        {
            healthSlider.maxValue = target.MaxHealth;
            healthSlider.value = target.CurrentHealth;
        }

        if (fillImage != null && tintFillByHealth)
            fillImage.color = GetHealthColor(target.HealthPercent);

        if (valueText != null)
            valueText.text = $"{Mathf.CeilToInt(target.CurrentHealth)}/{Mathf.CeilToInt(target.MaxHealth)}";
    }

    private Color GetHealthColor(float pct)
    {
        if (pct > 0.5f)
            return Color.Lerp(colorHalf, colorFull, (pct - 0.5f) / 0.5f);
        return Color.Lerp(colorLow, colorHalf, pct / 0.5f);
    }

    private void LateUpdate()
    {
        if (target == null || !gameObject.activeSelf) return;

        if (uiCamera == null)
        {
            uiCamera = ownerCanvas != null && ownerCanvas.worldCamera != null ? ownerCanvas.worldCamera : Camera.main;
            if (uiCamera == null) return;
        }

        Vector3 worldPos = hasCustomWorldPos ? customWorldPos : target.HealthBarWorldPosition;
        Vector3 screenPos = uiCamera.WorldToScreenPoint(worldPos);

        // Nếu mục tiêu nằm phía sau camera thì không cập nhật vị trí lên màn hình
        if (screenPos.z <= 0f) return;

        Vector2 screenPoint = new Vector2(screenPos.x + screenOffset.x, screenPos.y + screenOffset.y);

        RectTransform canvasRect = ownerCanvas != null ? ownerCanvas.GetComponent<RectTransform>() : null;
        Camera eventCam = (ownerCanvas != null && ownerCanvas.renderMode == RenderMode.ScreenSpaceOverlay) ? null : uiCamera;

        if (canvasRect != null && RectTransformUtility.ScreenPointToWorldPointInRectangle(canvasRect, screenPoint, eventCam, out Vector3 uiWorldPos))
        {
            rectTransform.position = uiWorldPos;
        }
        else
        {
            rectTransform.position = new Vector3(screenPoint.x, screenPoint.y, 0f);
        }
    }

    private void OnDestroy()
    {
        if (target != null)
        {
            target.OnHealthChanged -= OnHealthChanged;
            target.OnDied -= OnTargetDied;
        }
    }
}
