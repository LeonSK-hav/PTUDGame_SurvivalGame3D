using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using UnityEngine.Video;
using TMPro;

/// <summary>
/// Màn hình Chiến Thắng (Endgame Victory) khi người chơi đạt Lv.50+ và thu thập đủ 5 Chìa Khóa tại Map 10.
/// Hỗ trợ phát Video kết thúc toàn màn hình trước khi hiện bảng tổng kết.
/// </summary>
public class VictoryUI : MonoBehaviour
{
    public static VictoryUI Instance { get; private set; }

    private GameObject victoryPanel;
    private TextMeshProUGUI statsSummaryText;

    private GameObject videoPanel;
    private RawImage videoRawImage;
    private VideoPlayer videoPlayer;
    private AudioSource videoAudioSource;
    private RenderTexture videoRenderTex;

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
            GameObject go = new GameObject("VictoryUI");
            go.AddComponent<VictoryUI>();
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

        BuildUI();
        victoryPanel.SetActive(false);
        videoPanel.SetActive(false);
    }

    public void ShowVictoryWithVideo(VideoClip clip)
    {
        if (clip == null)
        {
            ShowVictory();
            return;
        }

        Time.timeScale = 0f;
        if (UIManager.Instance != null)
        {
            UIManager.Instance.SetUIOpen(videoPanel, true);
        }

        if (videoRenderTex == null)
        {
            videoRenderTex = new RenderTexture(1920, 1080, 0);
        }

        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PauseMusic();
            AudioManager.Instance.StopEffectSound();
        }

        videoRawImage.texture = videoRenderTex;
        videoPlayer.targetTexture = videoRenderTex;
        videoPlayer.clip = clip;
        if (videoAudioSource != null)
        {
            videoAudioSource.volume = 1f;
            videoPlayer.audioOutputMode = VideoAudioOutputMode.AudioSource;
            videoPlayer.EnableAudioTrack(0, true);
            videoPlayer.SetTargetAudioSource(0, videoAudioSource);
            videoPlayer.SetDirectAudioVolume(0, 1f);
        }
        videoPlayer.loopPointReached -= OnVideoFinished;
        videoPlayer.loopPointReached += OnVideoFinished;

        videoPanel.SetActive(true);
        videoPlayer.Play();
    }

    private void OnVideoFinished(VideoPlayer source)
    {
        StopVideoAndShowVictory();
    }

    private void StopVideoAndShowVictory()
    {
        if (videoPlayer != null)
        {
            videoPlayer.loopPointReached -= OnVideoFinished;
            videoPlayer.Stop();
        }
        if (videoAudioSource != null)
        {
            videoAudioSource.Stop();
        }
        if (videoPanel != null)
        {
            videoPanel.SetActive(false);
            if (UIManager.Instance != null) UIManager.Instance.SetUIOpen(videoPanel, false);
        }
        ShowVictory();
    }

    public void ShowVictory()
    {
        int lvl = PlayerLevelSystem.Instance != null ? PlayerLevelSystem.Instance.CurrentLevel : 1;
        int kills = GameProgressManager.Instance != null ? GameProgressManager.Instance.totalZombiesKilled : 0;
        int days = Mathf.Max(1, DayAndNightCycle.SharedCurrentDay);
        int visited = GameProgressManager.Instance != null ? GameProgressManager.Instance.visitedMapIds.Count : 1;

        statsSummaryText.text =
            $"• Cấp độ đạt được: <b>Lv.{lvl}</b>\n" +
            $"• Zombie đã tiêu diệt: <b>{kills}</b>\n" +
            $"• Khu vực đã khám phá: <b>{visited}/11</b>\n" +
            $"• Số ngày sống sót: <b>{days} ngày</b>";

        victoryPanel.SetActive(true);
        Time.timeScale = 0f;

        if (UIManager.Instance != null)
        {
            UIManager.Instance.SetUIOpen(victoryPanel, true);
        }
    }

    private void OnPlayAgainClicked()
    {
        Time.timeScale = 1f;
        victoryPanel.SetActive(false);
        if (UIManager.Instance != null) UIManager.Instance.SetUIOpen(victoryPanel, false);

        GameProgressManager.DeleteLocalSave();
        if (GameProgressManager.Instance != null)
        {
            GameProgressManager.Instance.ResetAllProgress();
        }
        DayAndNightCycle.RestoreDayCount(1);

        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.ResumeMusic();
        }
        SceneManager.LoadScene("Home");
    }

    private void OnMainMenuClicked()
    {
        Time.timeScale = 1f;
        victoryPanel.SetActive(false);
        if (UIManager.Instance != null) UIManager.Instance.SetUIOpen(victoryPanel, false);

        if (GameProgressManager.Instance != null)
        {
            GameProgressManager.Instance.ResetAllProgress();
        }
        DayAndNightCycle.RestoreDayCount(1);

        if (MapUI.Instance != null) Destroy(MapUI.Instance.gameObject);
        if (QuestUI.Instance != null) Destroy(QuestUI.Instance.gameObject);
        if (WorldMapManager.Instance != null) Destroy(WorldMapManager.Instance.gameObject);
        if (QuestManager.Instance != null) Destroy(QuestManager.Instance.gameObject);

        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.ResumeMusic();
        }

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        SceneManager.LoadScene("StartScene");
    }

    private void BuildUI()
    {
        GameObject canvasObj = new GameObject("VictoryCanvas");
        canvasObj.transform.SetParent(transform, false);
        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 200;

        CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        canvasObj.AddComponent<GraphicRaycaster>();

        victoryPanel = CreateRect("VictoryPanel", canvasObj.transform, Vector2.zero, Vector2.zero, true);
        victoryPanel.AddComponent<Image>().color = new Color(0.03f, 0.05f, 0.08f, 0.92f);

        GameObject box = CreateRect("Box", victoryPanel.transform, Vector2.zero, new Vector2(640f, 440f), false);
        box.AddComponent<Image>().color = new Color(1f, 0.84f, 0.3f, 1f);
        GameObject inner = CreateRect("Inner", box.transform, Vector2.zero, new Vector2(-8f, -8f), true);
        inner.AddComponent<Image>().color = new Color(0.08f, 0.12f, 0.17f, 0.98f);

        TextMeshProUGUI title = CreateRect("Title", inner.transform, new Vector2(0f, 155f), new Vector2(580f, 60f), false).AddComponent<TextMeshProUGUI>();
        title.text = "THOÁT HIỂM THÀNH CÔNG!";
        title.fontSize = 36f;
        title.fontStyle = FontStyles.Bold;
        title.alignment = TextAlignmentOptions.Center;
        title.color = new Color(1f, 0.86f, 0.32f);

        TextMeshProUGUI sub = CreateRect("Sub", inner.transform, new Vector2(0f, 102f), new Vector2(580f, 36f), false).AddComponent<TextMeshProUGUI>();
        sub.text = "Bạn đã sống sót qua đại dịch và rời khỏi vùng phong tỏa!";
        sub.fontSize = 18f;
        sub.alignment = TextAlignmentOptions.Center;
        sub.color = new Color(0.75f, 0.95f, 0.82f);

        statsSummaryText = CreateRect("Stats", inner.transform, new Vector2(0f, 0f), new Vector2(500f, 140f), false).AddComponent<TextMeshProUGUI>();
        statsSummaryText.fontSize = 20f;
        statsSummaryText.alignment = TextAlignmentOptions.Left;
        statsSummaryText.color = Color.white;

        CreateBtn("BtnAgain", inner.transform, new Vector2(-120f, -145f), "CHƠI LẠI", new Color(0.22f, 0.68f, 0.35f, 1f), OnPlayAgainClicked);
        CreateBtn("BtnMenu", inner.transform, new Vector2(120f, -145f), "MENU CHÍNH", new Color(0.25f, 0.45f, 0.72f, 1f), OnMainMenuClicked);

        // Panel phát Video Ending
        videoPanel = CreateRect("EndingVideoPanel", canvasObj.transform, Vector2.zero, Vector2.zero, true);
        videoPanel.AddComponent<Image>().color = Color.black;
        GameObject rawObj = CreateRect("VideoRawImage", videoPanel.transform, Vector2.zero, Vector2.zero, true);
        videoRawImage = rawObj.AddComponent<RawImage>();
        videoPlayer = videoPanel.AddComponent<VideoPlayer>();
        videoPlayer.playOnAwake = false;
        videoPlayer.renderMode = VideoRenderMode.RenderTexture;

        videoAudioSource = videoPanel.AddComponent<AudioSource>();
        videoAudioSource.playOnAwake = false;
        videoAudioSource.spatialBlend = 0f;
        videoAudioSource.volume = 1f;
        videoAudioSource.ignoreListenerPause = true;

        CreateBtn("BtnSkipVideo", videoPanel.transform, new Vector2(800f, -470f), "BỎ QUA >>", new Color(0.2f, 0.2f, 0.25f, 0.85f), StopVideoAndShowVictory);
    }

    private void CreateBtn(string name, Transform parent, Vector2 pos, string label, Color col, UnityEngine.Events.UnityAction onClick)
    {
        GameObject obj = CreateRect(name, parent, pos, new Vector2(200f, 48f), false);
        Image img = obj.AddComponent<Image>();
        img.color = col;
        Button btn = obj.AddComponent<Button>();
        btn.targetGraphic = img;
        btn.onClick.AddListener(onClick);

        TextMeshProUGUI txt = CreateRect("Txt", obj.transform, Vector2.zero, Vector2.zero, true).AddComponent<TextMeshProUGUI>();
        txt.text = label;
        txt.fontSize = 19f;
        txt.fontStyle = FontStyles.Bold;
        txt.alignment = TextAlignmentOptions.Center;
        txt.color = Color.white;
    }

    private GameObject CreateRect(string name, Transform parent, Vector2 pos, Vector2 size, bool stretch)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform));
        obj.transform.SetParent(parent, false);
        RectTransform rt = obj.GetComponent<RectTransform>();
        if (stretch)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
        }
        else
        {
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
        }
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        return obj;
    }
}
