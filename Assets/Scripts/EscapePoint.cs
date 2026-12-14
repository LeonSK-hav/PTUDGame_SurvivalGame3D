using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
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
    private bool isPlayerInRange = false;

    private static GameObject promptObj;
    private static TextMeshProUGUI promptText;

    private void Update()
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        if (TryStartEndingTest())
        {
            return;
        }
#endif

        if (Time.timeScale <= 0f || (UIManager.Instance != null && UIManager.Instance.IsGameplayInputBlocked))
        {
            SetPromptVisible(false);
            return;
        }

        if (playerTransform == null)
        {
            PlayerController pc = FindFirstObjectByType<PlayerController>();
            if (pc != null) playerTransform = pc.transform;
            if (playerTransform == null) return;
        }

        float dist = Vector3.Distance(transform.position, playerTransform.position);
        isPlayerInRange = dist <= interactRange;
        SetPromptVisible(isPlayerInRange);

        if (isPlayerInRange && Keyboard.current != null && Keyboard.current[interactKey].wasPressedThisFrame)
        {
            SetPromptVisible(false);
            TryEscape();
        }
    }

    private void OnDisable()
    {
        if (isPlayerInRange)
        {
            isPlayerInRange = false;
            SetPromptVisible(false);
        }
    }

    private void SetPromptVisible(bool visible)
    {
        if (!visible)
        {
            if (promptObj != null && promptObj.activeSelf) promptObj.SetActive(false);
            return;
        }

        if (promptObj == null)
        {
            GameObject canvasObj = new GameObject("EscapePromptCanvas");
            Canvas c = canvasObj.AddComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            c.sortingOrder = 110;
            CanvasScaler cs = canvasObj.AddComponent<CanvasScaler>();
            cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            cs.referenceResolution = new Vector2(1920f, 1080f);

            promptObj = new GameObject("EscapePromptPanel", typeof(RectTransform));
            promptObj.transform.SetParent(canvasObj.transform, false);
            RectTransform rt = promptObj.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(0f, -120f);
            rt.sizeDelta = new Vector2(500f, 48f);
            promptObj.AddComponent<Image>().color = new Color(0.06f, 0.08f, 0.12f, 0.85f);

            GameObject txtObj = new GameObject("Text", typeof(RectTransform));
            txtObj.transform.SetParent(promptObj.transform, false);
            RectTransform trt = txtObj.GetComponent<RectTransform>();
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.sizeDelta = Vector2.zero;
            promptText = txtObj.AddComponent<TextMeshProUGUI>();
            promptText.fontSize = 20f;
            promptText.fontStyle = FontStyles.Bold;
            promptText.alignment = TextAlignmentOptions.Center;
            promptText.color = new Color(1f, 0.88f, 0.35f);
        }

        if (promptText != null)
        {
            promptText.text = $"[{interactKey}] Lên Trực Thăng Thoát Hiểm";
        }
        promptObj.SetActive(true);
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
