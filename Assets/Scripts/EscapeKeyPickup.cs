using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Vật phẩm Chìa Khóa Thoát Hiểm đặt trong các Map trọng yếu (Lv 15, 25, 35, 45, 50).
/// Người chơi lại gần nhấn [E] hoặc chạm vào để thu thập vào GameProgressManager.
/// </summary>
public class EscapeKeyPickup : MonoBehaviour
{
    [Header("Key Config")]
    public string keyId = "key_alpha";
    public string keyDisplayName = "Chìa Khóa #1 (Alpha)";
    public float interactRange = 2.8f;
    public bool autoCollectOnTouch = false;

    private Transform playerTransform;

    private void Start()
    {
        if (GameProgressManager.Instance != null && GameProgressManager.Instance.HasKey(keyId))
        {
            gameObject.SetActive(false);
        }
    }

    private void Update()
    {
        if (Time.timeScale <= 0f) return;

        if (playerTransform == null)
        {
            PlayerController pc = FindFirstObjectByType<PlayerController>();
            if (pc != null) playerTransform = pc.transform;
            if (playerTransform == null) return;
        }

        float dist = Vector3.Distance(transform.position, playerTransform.position);
        if (dist <= interactRange)
        {
            if (autoCollectOnTouch || (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame))
            {
                Collect();
            }
        }
    }

    public void Collect()
    {
        if (GameProgressManager.Instance != null && GameProgressManager.Instance.CollectKey(keyId))
        {
            if (MapUI.Instance != null)
            {
                MapUI.Instance.ShowDiscoveryBanner($"ĐÃ NHẶT: {keyDisplayName}", $"Tiến độ Chìa Khóa: {GameProgressManager.Instance.CollectedKeyCount}/5");
            }
            gameObject.SetActive(false);
        }
    }
}
