using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Điểm Thoát Hiểm cuối game (Trực thăng / Cổng Di Tản ở Map 10).
/// Yêu cầu Level 50+ và đủ 5 Chìa Khóa để kích hoạt VictoryUI.
/// </summary>
public class EscapePoint : MonoBehaviour
{
    public int requiredLevel = 50;
    public int requiredKeys = 5;
    public float interactRange = 4f;
    public Key interactKey = Key.E;

    private Transform playerTransform;

    private void Update()
    {
        if (Time.timeScale <= 0f) return;
        if (UIManager.Instance != null && UIManager.Instance.IsGameplayInputBlocked) return;

        if (playerTransform == null)
        {
            PlayerController pc = FindFirstObjectByType<PlayerController>();
            if (pc != null) playerTransform = pc.transform;
            if (playerTransform == null) return;
        }

        float dist = Vector3.Distance(transform.position, playerTransform.position);
        if (dist <= interactRange && Keyboard.current != null && Keyboard.current[interactKey].wasPressedThisFrame)
        {
            TryEscape();
        }
    }

    public void TryEscape()
    {
        int lvl = PlayerLevelSystem.Instance != null ? PlayerLevelSystem.Instance.CurrentLevel : 1;
        int keys = GameProgressManager.Instance != null ? GameProgressManager.Instance.CollectedKeyCount : 0;

        if (lvl < requiredLevel || keys < requiredKeys)
        {
            if (MapUI.Instance != null)
            {
                MapUI.Instance.ShowDiscoveryBanner(
                    "CHƯA ĐỦ ĐIỀU KIỆN THOÁT HIỂM!",
                    $"Cần Lv.{requiredLevel} (hiện tại Lv.{lvl}) và {requiredKeys} Chìa Khóa (hiện có {keys}/{requiredKeys}).");
            }
            return;
        }

        if (VictoryUI.Instance != null)
        {
            VictoryUI.Instance.ShowVictory();
        }
    }
}
