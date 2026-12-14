using System;
using UnityEngine;

/// <summary>
/// Thành phần máu cho các vật thể phá hủy trong thế giới (hàng rào, nhà cửa, thùng..., v.v.)
/// Gắn vào Prefab vật thể (ví dụ: Fence_1, TheFences).
/// Khi người chơi approaches gần và nhìn vào, hệ thống sẽ hiển thị tên + thanh máu trên đầu vật thể.
/// </summary>
[RequireComponent(typeof(Collider))]
public class DestructibleObject : MonoBehaviour
{
    [Header("Thông tin hiển thị")]
    [Tooltip("Tên hiển thị trên thanh máu (ví dụ: Hàng rào, Nhà gỗ, Cửa sổ...)")]
    [SerializeField] private string objectName = "Vật thể";
    [Tooltip("Kéo căn lề thanh máu lên trên trên mô hình (mét)")]
    [SerializeField] private Vector3 healthBarOffset = new Vector3(0f, 2.2f, 0f);

    [Header("Thông số máu")]
    [SerializeField] private float maxHealth = 500f;
    [SerializeField] private float currentHealth;
    [Tooltip("Nếu máu = 0 thì vật thể bị phá hủy (hủy GameObject)")]
    [SerializeField] private bool destroyOnDeath = true;
    [Tooltip("Hiệu ứng particules khi bị phá hủy (tùy chọn)")]
    [SerializeField] private GameObject destroyEffectPrefab;

    [Header("Cách hiển thị thanh máu")]
    [Tooltip("Khoảng cách tối đa người chơi mới thấy thanh máu (mét)")]
    [SerializeField] private float showRange = 12f;
    [Tooltip("Chỉ hiển thị khi đang nhìn trực tiếp vào vật thể (tương tự tương tác)")]
    [SerializeField] private bool showOnlyWhenLooking = true;
    [Tooltip("Hiện thanh máu ngay cả khi máu đầy")]
    [SerializeField] private bool showWhenFull = true;

    /// <summary> Tên hiển thị </summary>
    public string ObjectName => objectName;
    /// <summary> Máu tối đa </summary>
    public float MaxHealth => maxHealth;
    /// <summary> Máu hiện tại </summary>
    public float CurrentHealth => currentHealth;
    /// <summary> Tỷ lệ máu 0..1 </summary>
    public float HealthPercent => maxHealth > 0f ? Mathf.Clamp01(currentHealth / maxHealth) : 0f;
    /// <summary> Đã chết/hủy chưa </summary>
    public bool IsDead { get; private set; }
    /// <summary> Vị trí thế giới để đặt thanh máu (vị trí vật thể + offset) </summary>
    public Vector3 HealthBarWorldPosition => transform.position + healthBarOffset;

    /// <summary> Sự kiện khi máu thay đổi: (current, max) </summary>
    public event Action<float, float> OnHealthChanged;
    /// <summary> Sự kiện khi vật thể bị phá hủy </summary>
    public event Action OnDied;

    private void Awake()
    {
        currentHealth = maxHealth;
        IsDead = false;
    }

    private void OnEnable()
    {
        if (ObjectHealthBarManager.Instance != null)
            ObjectHealthBarManager.Instance.Register(this);
    }

    private void OnDisable()
    {
        if (ObjectHealthBarManager.Instance != null)
            ObjectHealthBarManager.Instance.Unregister(this);
    }

    /// <summary> Gây sát thương cho vật thể </summary>
    public void TakeDamage(float damage)
    {
        if (IsDead || damage <= 0f) return;

        currentHealth = Mathf.Max(0f, currentHealth - damage);
        OnHealthChanged?.Invoke(currentHealth, maxHealth);

        if (currentHealth <= 0f)
        {
            Die();
        }
    }

    /// <summary> Hồi máu cho vật thể </summary>
    public void Heal(float amount)
    {
        if (IsDead || amount <= 0f) return;
        currentHealth = Mathf.Min(currentHealth + amount, maxHealth);
        OnHealthChanged?.Invoke(currentHealth, maxHealth);
    }

    /// <summary> Thay đổi máu tối đa (giữ nguyên tỉ lệ % máu hiện tại) </summary>
    public void SetMaxHealth(float newMax)
    {
        maxHealth = Mathf.Max(newMax, 0.01f);
        currentHealth = Mathf.Clamp(currentHealth, 0f, maxHealth);
        OnHealthChanged?.Invoke(currentHealth, maxHealth);
    }

    private void Die()
    {
        if (IsDead) return;
        IsDead = true;
        OnDied?.Invoke();

        if (destroyEffectPrefab != null)
        {
            var fx = Instantiate(destroyEffectPrefab, transform.position, Quaternion.identity);
            Destroy(fx, 3f);
        }

        if (destroyOnDeath)
        {
            Destroy(gameObject);
        }
        else
        {
            // Vô hiệu hóa va chạm và hiển thị (giữ lại đối tượng để có thể spawn lại sau)
            var col = GetComponent<Collider>();
            if (col != null) col.enabled = false;
            var rb = GetComponent<Rigidbody>();
            if (rb != null) rb.isKinematic = true;
            gameObject.SetActive(false);
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.5f, 0f, 0.35f);
        Gizmos.DrawWireSphere(transform.position + healthBarOffset, 0.15f);
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, showRange);
    }
}
