using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using TMPro;

/// <summary>
/// Giao diện Bản Đồ Thế Giới (M) + Icon Bản Đồ trên HUD Gameplay + Popup xác nhận di chuyển + Banner khám phá mới.
/// </summary>
public class MapUI : MonoBehaviour
{
    public static MapUI Instance { get; private set; }

    [Header("Controls")]
    public Key toggleKey = Key.M;

    private Canvas uiCanvas;
    private GameObject hudButtonObj;
    private TextMeshProUGUI hudBadgeText;

    private GameObject mapPanel;
    private Transform mapBoardTransform;
    private TextMeshProUGUI headerStatusText;
    private readonly List<MapNodeWidgets> nodeWidgets = new List<MapNodeWidgets>();

    private GameObject travelPopup;
    private TextMeshProUGUI popupTitleText;
    private TextMeshProUGUI popupInfoText;
    private TextMeshProUGUI popupTimeText;
    private Button popupTravelButton;
    private MapLocationData pendingMap;

    private GameObject discoveryBanner;
    private TextMeshProUGUI discoveryTitleText;
    private TextMeshProUGUI discoverySubText;
    private Coroutine bannerCoroutine;

    private bool isOpen;

    private class MapNodeWidgets
    {
        public MapLocationData data;
        public Image bg;
        public Image border;
        public TextMeshProUGUI titleText;
        public TextMeshProUGUI statusText;
        public GameObject alertBadge;
        public Button button;
    }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void AutoBootstrap()
    {
        UnityEngine.SceneManagement.SceneManager.sceneLoaded -= OnSceneLoadedBootstrap;
        UnityEngine.SceneManagement.SceneManager.sceneLoaded += OnSceneLoadedBootstrap;
        TrySpawnInActiveScene();
    }

    private static void OnSceneLoadedBootstrap(UnityEngine.SceneManagement.Scene scene, UnityEngine.SceneManagement.LoadSceneMode mode)
    {
        TrySpawnInActiveScene();
    }

    private static void TrySpawnInActiveScene()
    {
        if (Instance == null && FindFirstObjectByType<PlayerController>() != null)
        {
            GameObject go = new GameObject("MapUI");
            go.AddComponent<MapUI>();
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
        mapPanel.SetActive(false);
        travelPopup.SetActive(false);
        discoveryBanner.SetActive(false);
    }

    private void Start()
    {
        SubscribeEvents();
        RefreshMapUI();
    }

    private void OnDestroy()
    {
        if (WorldMapManager.Instance != null)
        {
            WorldMapManager.Instance.OnMapVisited -= HandleMapVisited;
            WorldMapManager.Instance.OnMapListUpdated -= RefreshMapUI;
        }
        if (Instance == this) Instance = null;
    }

    private void SubscribeEvents()
    {
        if (WorldMapManager.Instance != null)
        {
            WorldMapManager.Instance.OnMapVisited -= HandleMapVisited;
            WorldMapManager.Instance.OnMapVisited += HandleMapVisited;
            WorldMapManager.Instance.OnMapListUpdated -= RefreshMapUI;
            WorldMapManager.Instance.OnMapListUpdated += RefreshMapUI;
        }
    }

    private void Update()
    {
        SubscribeEvents();

        bool isCutsceneScene = IsCutsceneScene();
        bool hasPlayer = !isCutsceneScene && FindFirstObjectByType<PlayerController>() != null;
        if (hudButtonObj != null)
        {
            hudButtonObj.SetActive(hasPlayer);
        }
        if (!hasPlayer) return;

        Keyboard kb = Keyboard.current;
        if (kb != null && kb[toggleKey].wasPressedThisFrame)
        {
            ToggleMap();
        }
        else if (isOpen && kb != null && kb.escapeKey.wasPressedThisFrame)
        {
            if (travelPopup.activeSelf) travelPopup.SetActive(false);
            else CloseMap();
        }
    }

    private bool IsCutsceneScene()
    {
        string s = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
        if (string.IsNullOrEmpty(s)) return false;
        string lower = s.ToLower();
        return lower.Contains("ending") || lower.Contains("cutscene") || lower.Contains("record");
    }

    public void ToggleMap()
    {
        if (isOpen) CloseMap();
        else OpenMap();
    }

    public void OpenMap()
    {
        if (UIManager.Instance != null && UIManager.Instance.IsUIOpen && !isOpen) return;

        isOpen = true;
        travelPopup.SetActive(false);
        mapPanel.SetActive(true);
        RefreshMapUI();

        if (UIManager.Instance != null)
        {
            UIManager.Instance.SetUIOpen(mapPanel, true);
        }
    }

    public void CloseMap()
    {
        isOpen = false;
        travelPopup.SetActive(false);
        mapPanel.SetActive(false);

        if (UIManager.Instance != null)
        {
            UIManager.Instance.SetUIOpen(mapPanel, false);
        }
    }

    private void HandleMapVisited(MapLocationData map, bool isFirstVisit)
    {
        if (isOpen) CloseMap();
        RefreshMapUI();

        if (map != null && !map.isHome)
        {
            string title = isFirstVisit ? $"ĐÃ KHÁM PHÁ KHU VỰC MỚI: {map.mapName}" : $"ĐÃ ĐẾN: {map.mapName}";
            ShowDiscoveryBanner(title, map.description);
        }
        else if (map != null && map.isHome)
        {
            ShowDiscoveryBanner("ĐÃ QUAY VỀ NGÔI NHÀ TRÚ ẨN", "An toàn! Bạn có thể mua sắm, cất đồ hoặc chuẩn bị cho chuyến đi tiếp theo.");
        }
    }

    public void ShowDiscoveryBanner(string title, string subtitle)
    {
        if (discoveryBanner == null) return;
        if (bannerCoroutine != null) StopCoroutine(bannerCoroutine);
        discoveryTitleText.text = title;
        discoverySubText.text = subtitle;
        bannerCoroutine = StartCoroutine(ShowBannerRoutine());
    }

    private IEnumerator ShowBannerRoutine()
    {
        discoveryBanner.SetActive(true);
        yield return new WaitForSecondsRealtime(3.5f);
        discoveryBanner.SetActive(false);
        bannerCoroutine = null;
    }

    private void EnsureMapNodesBuilt()
    {
        if (WorldMapManager.Instance == null)
        {
            GameObject go = new GameObject("WorldMapManager");
            go.AddComponent<WorldMapManager>();
        }

        if (nodeWidgets.Count == 0 && mapBoardTransform != null && WorldMapManager.Instance != null)
        {
            foreach (MapLocationData loc in WorldMapManager.Instance.mapLocations)
            {
                CreateMapNode(mapBoardTransform, loc);
            }
        }
    }

    public void RefreshMapUI()
    {
        EnsureMapNodesBuilt();
        WorldMapManager mgr = WorldMapManager.Instance;
        if (mgr == null) return;

        int lvl = PlayerLevelSystem.Instance != null ? PlayerLevelSystem.Instance.CurrentLevel : 1;
        int keys = GameProgressManager.Instance != null ? GameProgressManager.Instance.CollectedKeyCount : 0;
        MapLocationData current = mgr.GetCurrentMap();
        string curName = current != null ? current.mapName : "Ngôi Nhà Trú Ẩn";

        if (headerStatusText != null)
        {
            headerStatusText.text = $"Vị trí: <b>{curName}</b>   •   Level: <b>{lvl}</b>   •   Chìa Khóa: <b>{keys}/5</b>";
        }

        int unvisitedUnlockedCount = 0;

        for (int i = 0; i < nodeWidgets.Count; i++)
        {
            MapNodeWidgets w = nodeWidgets[i];
            if (w == null || w.data == null) continue;

            bool unlocked = mgr.IsMapUnlocked(w.data, out string lockReason);
            bool visited = mgr.HasVisitedMap(w.data.mapId);
            bool isHere = current != null && current.mapId == w.data.mapId;

            if (w.titleText != null) w.titleText.text = w.data.mapName;

            if (isHere)
            {
                w.bg.color = new Color(0.14f, 0.36f, 0.24f, 0.96f);
                w.border.color = new Color(0.35f, 0.95f, 0.55f, 1f);
                w.statusText.text = "ĐANG Ở ĐÂY";
                w.statusText.color = new Color(0.55f, 1f, 0.7f);
                w.alertBadge.SetActive(false);
            }
            else if (!unlocked)
            {
                w.bg.color = new Color(0.11f, 0.12f, 0.14f, 0.78f);
                w.border.color = new Color(0.3f, 0.3f, 0.34f, 0.7f);
                w.statusText.text = $"KHÓA ({lockReason})";
                w.statusText.color = new Color(0.75f, 0.45f, 0.45f);
                w.alertBadge.SetActive(false);
            }
            else if (!visited)
            {
                unvisitedUnlockedCount++;
                w.bg.color = new Color(0.18f, 0.23f, 0.30f, 0.95f);
                w.border.color = new Color(1f, 0.82f, 0.22f, 1f);
                w.statusText.text = "CHƯA KHÁM PHÁ";
                w.statusText.color = new Color(1f, 0.88f, 0.35f);
                w.alertBadge.SetActive(true);
            }
            else
            {
                w.bg.color = new Color(0.13f, 0.22f, 0.28f, 0.94f);
                w.border.color = new Color(0.35f, 0.75f, 0.95f, 0.95f);
                bool hasKey = !string.IsNullOrEmpty(w.data.rewardKeyId) &&
                              GameProgressManager.Instance != null &&
                              GameProgressManager.Instance.HasKey(w.data.rewardKeyId);
                w.statusText.text = hasKey ? "ĐÃ KHÁM PHÁ • CÓ KEY ✓" : "ĐÃ KHÁM PHÁ ✓";
                w.statusText.color = new Color(0.6f, 0.9f, 1f);
                w.alertBadge.SetActive(false);
            }
        }

        if (hudBadgeText != null)
        {
            hudBadgeText.transform.parent.gameObject.SetActive(unvisitedUnlockedCount > 0);
            hudBadgeText.text = "!";
        }
    }

    private void OnMapNodeClicked(MapLocationData data)
    {
        WorldMapManager mgr = WorldMapManager.Instance;
        if (mgr == null || data == null) return;

        if (!mgr.IsMapUnlocked(data, out string reason))
        {
            ShowDiscoveryBanner($"CHƯA MỞ KHÓA: {data.mapName}", $"Điều kiện: {reason}");
            return;
        }

        MapLocationData current = mgr.GetCurrentMap();
        if (current != null && current.mapId == data.mapId)
        {
            CloseMap();
            return;
        }

        if (!mgr.CanTravelToMap(data, allowReturnHomeFromExtraction: false, out string blockReason))
        {
            ShowDiscoveryBanner($"KHÔNG THỂ DI CHUYỂN: {data.mapName}", blockReason);
            return;
        }

        pendingMap = data;
        popupTitleText.text = data.mapName;
        string lootLabel = data.lootTier == 3 ? "Rất nhiều (Cao)" : data.lootTier == 2 ? "Trung bình" : "Cơ bản";
        string keyInfo = string.IsNullOrEmpty(data.rewardKeyId) ? "Không có" : $"Có Chìa Khóa ({data.rewardKeyId})";
        popupInfoText.text = $"{data.description}\n\n• Cấp khuyến nghị: <b>Lv.{data.requiredLevel}+</b>\n• Tài nguyên (Loot): <b>{lootLabel}</b>\n• Vật phẩm đặc biệt: <b>{keyInfo}</b>";
        popupTimeText.text = data.isHome
            ? "Quay về căn cứ an toàn"
            : $"Thời gian di chuyển & khám phá: -{Mathf.RoundToInt(mgr.explorationTimeCostHours)} giờ (in-game, trước 14:00)";
        travelPopup.SetActive(true);
    }

    private void OnConfirmTravel()
    {
        if (pendingMap == null || WorldMapManager.Instance == null) return;
        MapLocationData target = pendingMap;
        pendingMap = null;
        travelPopup.SetActive(false);
        WorldMapManager.Instance.TravelToMap(target);
    }

    private void BuildUI()
    {
        GameObject canvasObj = new GameObject("MapUICanvas");
        canvasObj.transform.SetParent(transform, false);
        uiCanvas = canvasObj.AddComponent<Canvas>();
        uiCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        uiCanvas.sortingOrder = 120;

        CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        canvasObj.AddComponent<GraphicRaycaster>();

        // 1. Icon Bản Đồ trên HUD Gameplay (góc trên giữa)
        hudButtonObj = CreateRect("BtnMapHUD", canvasObj.transform, new Vector2(-82f, 492f), new Vector2(140f, 42f), false);
        Image hudBg = hudButtonObj.AddComponent<Image>();
        hudBg.color = new Color(0.1f, 0.14f, 0.2f, 0.88f);
        Button hudBtn = hudButtonObj.AddComponent<Button>();
        hudBtn.targetGraphic = hudBg;
        hudBtn.onClick.AddListener(ToggleMap);

        TextMeshProUGUI hudLabel = CreateRect("Label", hudButtonObj.transform, Vector2.zero, Vector2.zero, true).AddComponent<TextMeshProUGUI>();
        hudLabel.text = "BẢN ĐỒ [M]";
        hudLabel.fontSize = 16f;
        hudLabel.fontStyle = FontStyles.Bold;
        hudLabel.alignment = TextAlignmentOptions.Center;
        hudLabel.color = Color.white;

        GameObject badge = CreateRect("Badge", hudButtonObj.transform, new Vector2(58f, 18f), new Vector2(22f, 22f), false);
        badge.AddComponent<Image>().color = new Color(0.95f, 0.72f, 0.1f, 1f);
        hudBadgeText = CreateRect("Txt", badge.transform, Vector2.zero, Vector2.zero, true).AddComponent<TextMeshProUGUI>();
        hudBadgeText.text = "!";
        hudBadgeText.fontSize = 14f;
        hudBadgeText.fontStyle = FontStyles.Bold;
        hudBadgeText.alignment = TextAlignmentOptions.Center;
        hudBadgeText.color = Color.black;

        // 2. Panel Bản Đồ Chính
        mapPanel = CreateRect("WorldMapPanel", canvasObj.transform, Vector2.zero, Vector2.zero, true);
        mapPanel.AddComponent<Image>().color = new Color(0.06f, 0.08f, 0.11f, 0.94f);

        GameObject titleObj = CreateRect("Header", mapPanel.transform, new Vector2(0f, 465f), new Vector2(1200f, 48f), false);
        TextMeshProUGUI titleTmp = titleObj.AddComponent<TextMeshProUGUI>();
        titleTmp.text = "BẢN ĐỒ KHU VỰC SINH TỒN (Mỗi 5 Level mở 1 Map)";
        titleTmp.fontSize = 28f;
        titleTmp.fontStyle = FontStyles.Bold;
        titleTmp.alignment = TextAlignmentOptions.Center;
        titleTmp.color = new Color(1f, 0.88f, 0.45f);

        GameObject subObj = CreateRect("Status", mapPanel.transform, new Vector2(0f, 420f), new Vector2(1200f, 34f), false);
        headerStatusText = subObj.AddComponent<TextMeshProUGUI>();
        headerStatusText.fontSize = 20f;
        headerStatusText.alignment = TextAlignmentOptions.Center;
        headerStatusText.color = Color.white;

        GameObject closeBtnObj = CreateRect("BtnClose", mapPanel.transform, new Vector2(880f, 470f), new Vector2(48f, 48f), false);
        closeBtnObj.AddComponent<Image>().color = new Color(0.75f, 0.22f, 0.22f, 1f);
        Button closeBtn = closeBtnObj.AddComponent<Button>();
        closeBtn.onClick.AddListener(CloseMap);
        TextMeshProUGUI xTmp = CreateRect("X", closeBtnObj.transform, Vector2.zero, Vector2.zero, true).AddComponent<TextMeshProUGUI>();
        xTmp.text = "X";
        xTmp.fontSize = 24f;
        xTmp.fontStyle = FontStyles.Bold;
        xTmp.alignment = TextAlignmentOptions.Center;
        xTmp.color = Color.white;

        GameObject mapBoard = CreateRect("MapBoard", mapPanel.transform, new Vector2(0f, -20f), new Vector2(1300f, 760f), false);
        mapBoardTransform = mapBoard.transform;
        EnsureMapNodesBuilt();

        BuildTravelPopup(mapPanel.transform);
        BuildDiscoveryBanner(canvasObj.transform);
    }

    private void CreateMapNode(Transform parent, MapLocationData data)
    {
        if (data == null) return;
        Vector2 size = data.isHome ? new Vector2(210f, 92f) : new Vector2(195f, 84f);
        GameObject nodeObj = CreateRect($"Node_{data.mapId}", parent, data.mapPosition, size, false);
        Image borderImg = nodeObj.AddComponent<Image>();
        borderImg.color = Color.gray;

        GameObject inner = CreateRect("Inner", nodeObj.transform, Vector2.zero, new Vector2(-6f, -6f), true);
        Image bgImg = inner.AddComponent<Image>();
        bgImg.color = new Color(0.12f, 0.14f, 0.18f, 0.95f);

        Button btn = nodeObj.AddComponent<Button>();
        btn.targetGraphic = bgImg;
        btn.onClick.AddListener(() => OnMapNodeClicked(data));

        TextMeshProUGUI titleTmp = CreateRect("Title", inner.transform, new Vector2(0f, 16f), new Vector2(175f, 36f), false).AddComponent<TextMeshProUGUI>();
        titleTmp.text = data.mapName;
        titleTmp.fontSize = 15f;
        titleTmp.fontStyle = FontStyles.Bold;
        titleTmp.alignment = TextAlignmentOptions.Center;
        titleTmp.color = Color.white;

        TextMeshProUGUI statusTmp = CreateRect("Status", inner.transform, new Vector2(0f, -18f), new Vector2(175f, 26f), false).AddComponent<TextMeshProUGUI>();
        statusTmp.fontSize = 12f;
        statusTmp.alignment = TextAlignmentOptions.Center;

        GameObject alert = CreateRect("Alert", nodeObj.transform, new Vector2(size.x * 0.44f, size.y * 0.4f), new Vector2(28f, 28f), false);
        alert.AddComponent<Image>().color = new Color(1f, 0.8f, 0.15f, 1f);
        TextMeshProUGUI alertTmp = CreateRect("Txt", alert.transform, Vector2.zero, Vector2.zero, true).AddComponent<TextMeshProUGUI>();
        alertTmp.text = "!";
        alertTmp.fontSize = 18f;
        alertTmp.fontStyle = FontStyles.Bold;
        alertTmp.alignment = TextAlignmentOptions.Center;
        alertTmp.color = Color.black;

        nodeWidgets.Add(new MapNodeWidgets
        {
            data = data,
            bg = bgImg,
            border = borderImg,
            titleText = titleTmp,
            statusText = statusTmp,
            alertBadge = alert,
            button = btn
        });
    }

    private void BuildTravelPopup(Transform parent)
    {
        travelPopup = CreateRect("TravelPopup", parent, Vector2.zero, Vector2.zero, true);
        travelPopup.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.6f);

        GameObject box = CreateRect("Box", travelPopup.transform, Vector2.zero, new Vector2(520f, 320f), false);
        box.AddComponent<Image>().color = new Color(0.35f, 0.72f, 0.95f, 1f);
        GameObject inner = CreateRect("Inner", box.transform, Vector2.zero, new Vector2(-6f, -6f), true);
        inner.AddComponent<Image>().color = new Color(0.09f, 0.14f, 0.21f, 0.98f);

        popupTitleText = CreateRect("Title", inner.transform, new Vector2(0f, 118f), new Vector2(460f, 40f), false).AddComponent<TextMeshProUGUI>();
        popupTitleText.fontSize = 24f;
        popupTitleText.fontStyle = FontStyles.Bold;
        popupTitleText.alignment = TextAlignmentOptions.Center;
        popupTitleText.color = new Color(1f, 0.88f, 0.35f);

        popupInfoText = CreateRect("Info", inner.transform, new Vector2(0f, 20f), new Vector2(460f, 130f), false).AddComponent<TextMeshProUGUI>();
        popupInfoText.fontSize = 17f;
        popupInfoText.alignment = TextAlignmentOptions.TopLeft;
        popupInfoText.color = Color.white;

        popupTimeText = CreateRect("Time", inner.transform, new Vector2(0f, -65f), new Vector2(460f, 28f), false).AddComponent<TextMeshProUGUI>();
        popupTimeText.fontSize = 15f;
        popupTimeText.alignment = TextAlignmentOptions.Center;
        popupTimeText.color = new Color(0.65f, 0.9f, 1f);

        GameObject goBtnObj = CreateRect("BtnGo", inner.transform, new Vector2(-95f, -112f), new Vector2(165f, 44f), false);
        goBtnObj.AddComponent<Image>().color = new Color(0.22f, 0.68f, 0.32f, 1f);
        popupTravelButton = goBtnObj.AddComponent<Button>();
        popupTravelButton.onClick.AddListener(OnConfirmTravel);
        TextMeshProUGUI goTmp = CreateRect("Txt", goBtnObj.transform, Vector2.zero, Vector2.zero, true).AddComponent<TextMeshProUGUI>();
        goTmp.text = "ĐI ĐẾN ĐÂY";
        goTmp.fontSize = 18f;
        goTmp.fontStyle = FontStyles.Bold;
        goTmp.alignment = TextAlignmentOptions.Center;
        goTmp.color = Color.white;

        GameObject cancelBtnObj = CreateRect("BtnCancel", inner.transform, new Vector2(95f, -112f), new Vector2(165f, 44f), false);
        cancelBtnObj.AddComponent<Image>().color = new Color(0.55f, 0.24f, 0.24f, 1f);
        Button cancelBtn = cancelBtnObj.AddComponent<Button>();
        cancelBtn.onClick.AddListener(() => travelPopup.SetActive(false));
        TextMeshProUGUI cancelTmp = CreateRect("Txt", cancelBtnObj.transform, Vector2.zero, Vector2.zero, true).AddComponent<TextMeshProUGUI>();
        cancelTmp.text = "ĐÓNG";
        cancelTmp.fontSize = 18f;
        cancelTmp.fontStyle = FontStyles.Bold;
        cancelTmp.alignment = TextAlignmentOptions.Center;
        cancelTmp.color = Color.white;
    }

    private void BuildDiscoveryBanner(Transform parent)
    {
        discoveryBanner = CreateRect("DiscoveryBanner", parent, new Vector2(0f, 380f), new Vector2(720f, 100f), false);
        discoveryBanner.AddComponent<Image>().color = new Color(0.08f, 0.12f, 0.18f, 0.92f);

        discoveryTitleText = CreateRect("Title", discoveryBanner.transform, new Vector2(0f, 20f), new Vector2(680f, 36f), false).AddComponent<TextMeshProUGUI>();
        discoveryTitleText.fontSize = 22f;
        discoveryTitleText.fontStyle = FontStyles.Bold;
        discoveryTitleText.alignment = TextAlignmentOptions.Center;
        discoveryTitleText.color = new Color(1f, 0.85f, 0.25f);

        discoverySubText = CreateRect("Sub", discoveryBanner.transform, new Vector2(0f, -18f), new Vector2(680f, 34f), false).AddComponent<TextMeshProUGUI>();
        discoverySubText.fontSize = 15f;
        discoverySubText.alignment = TextAlignmentOptions.Center;
        discoverySubText.color = Color.white;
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
