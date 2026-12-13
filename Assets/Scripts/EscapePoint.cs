using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.Video;

/// <summary>
/// Điểm Thoát Hiểm cuối game (Trực thăng / Cổng Di Tản ở Map 10).
/// Yêu cầu Level 50+ và đủ 5 Chìa Khóa trong túi đồ để phát Video kết thúc (nếu có) và kích hoạt VictoryUI.
/// </summary>
public class EscapePoint : MonoBehaviour
{
    public int requiredLevel = 50;
    public int requiredKeys = 5;
    public float interactRange = 4f;
    public Key interactKey = Key.E;

    [Header("Ending Cutscene (Tùy chọn)")]
    [Tooltip("Kéo file Video .mp4 cảnh trực thăng cất cánh / cái kết vào đây")]
    public VideoClip endingVideo;

    private Transform playerTransform;

    private void Update()
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        if (TryStartEndingTest())
        {
            return;
        }
#endif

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

#if UNITY_EDITOR || DEVELOPMENT_BUILD
    private bool TryStartEndingTest()
    {
        if (SceneManager.GetActiveScene().name != "Map10_Helipad_Ending" ||
            Keyboard.current == null ||
            !Keyboard.current.semicolonKey.wasPressedThisFrame)
        {
            return false;
        }

        if (VictoryUI.Instance == null)
        {
            Debug.LogError("Cannot test the Map 10 ending because VictoryUI is not available.", this);
            return true;
        }

        VictoryUI.Instance.ShowVictoryWithVideo(endingVideo);
        Debug.Log("Map 10 ending test triggered with ;.", this);
        return true;
    }
#endif

    public void TryEscape()
    {
        int lvl = PlayerLevelSystem.Instance != null ? PlayerLevelSystem.Instance.CurrentLevel : 1;

        InventoryManager inv = InventoryManager.Instance != null
            ? InventoryManager.Instance
            : FindFirstObjectByType<InventoryManager>();
        int keysInBag = inv != null ? inv.CountEscapeKeysInInventory() : 0;
        int keysTracked = GameProgressManager.Instance != null ? GameProgressManager.Instance.CollectedKeyCount : 0;
        int keys = Mathf.Max(keysInBag, keysTracked);

        if (lvl < requiredLevel || keys < requiredKeys)
        {
            if (MapUI.Instance != null)
            {
                MapUI.Instance.ShowDiscoveryBanner(
                    "CHƯA ĐỦ ĐIỀU KIỆN THOÁT HIỂM!",
                    $"Cần Lv.{requiredLevel} (hiện tại Lv.{lvl}) và {requiredKeys} Chìa Khóa trong túi (hiện có {keysInBag}/{requiredKeys}).");
            }
            return;
        }

        if (VictoryUI.Instance != null)
        {
            VictoryUI.Instance.ShowVictoryWithVideo(endingVideo);
        }
    }
}
