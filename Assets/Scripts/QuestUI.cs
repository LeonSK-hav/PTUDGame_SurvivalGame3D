using System.Text;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using TMPro;

/// <summary>
/// Giao diện Nhiệm Vụ (Nhật Ký Sinh Tồn - phím [J]) + Icon Nhiệm Vụ trên HUD có chấm đỏ thông báo.
/// </summary>
public class QuestUI : MonoBehaviour
{
    public static QuestUI Instance { get; private set; }

    [Header("Controls")]
    public Key toggleKey = Key.J;

    private GameObject hudButtonObj;
    private GameObject hudRedDot;

    private GameObject questPanel;
    private TextMeshProUGUI episodeHeaderText;
    private TextMeshProUGUI questTitleText;
    private TextMeshProUGUI storyBubbleText;
    private TextMeshProUGUI rewardText;
    private TextMeshProUGUI tasksListText;
    private Button completeButton;
    private TextMeshProUGUI completeButtonText;

    private TextMeshProUGUI bountyText;
    private Button bountyClaimButton;

    private bool isOpen;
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
            GameObject go = new GameObject("QuestUI");
            go.AddComponent<QuestUI>();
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
        questPanel.SetActive(false);
    }

    private void Start()
    {
        SubscribeEvents();
        RefreshQuestUI();
    }

    private void OnDestroy()
    {
        if (QuestManager.Instance != null)
        {
            QuestManager.Instance.OnQuestUpdated -= RefreshQuestUI;
        }
        if (Instance == this) Instance = null;
    }

    private void SubscribeEvents()
    {
        if (QuestManager.Instance != null)
        {
            QuestManager.Instance.OnQuestUpdated -= RefreshQuestUI;
            QuestManager.Instance.OnQuestUpdated += RefreshQuestUI;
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
            ToggleQuestPanel();
        }
        else if (isOpen && kb != null && kb.escapeKey.wasPressedThisFrame)
        {
            CloseQuestPanel();
        }
    }

    private bool IsCutsceneScene()
    {
        string s = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
        if (string.IsNullOrEmpty(s)) return false;
        string lower = s.ToLower();
        return lower.Contains("ending") || lower.Contains("cutscene") || lower.Contains("record");
    }

    public void ToggleQuestPanel()
    {
        if (isOpen) CloseQuestPanel();
        else OpenQuestPanel();
    }

    public void OpenQuestPanel()
    {
        if (UIManager.Instance != null && UIManager.Instance.IsUIOpen && !isOpen) return;

        if (QuestManager.Instance != null)
        {
            QuestManager.Instance.SyncRetroactiveProgress();
        }

        isOpen = true;
        questPanel.SetActive(true);
        RefreshQuestUI();

        if (UIManager.Instance != null)
        {
            UIManager.Instance.SetUIOpen(questPanel, true);
        }
    }

    public void CloseQuestPanel()
    {
        isOpen = false;
        questPanel.SetActive(false);

        if (UIManager.Instance != null)
        {
            UIManager.Instance.SetUIOpen(questPanel, false);
        }
    }

    public void RefreshQuestUI()
    {
        QuestManager qm = QuestManager.Instance;
        if (qm == null) return;

        QuestData current = qm.GetCurrentQuest();
        if (current == null)
        {
            episodeHeaderText.text = "HOÀN THÀNH TẤT CẢ";
            questTitleText.text = "SẴN SÀNG THOÁT HIỂM";
            storyBubbleText.text = "Bạn đã hoàn thành toàn bộ chuỗi nhiệm vụ chính! Hãy kích hoạt Điểm Thoát Hiểm tại Bãi Đáp Di Tản (Map 10) để kết thúc hành trình.";
            rewardText.text = "PHẦN THƯỞNG: TỰ DO";
            tasksListText.text = "<s>- Thu thập đủ 5 Chìa Khóa & đạt Lv.50</s>";
            completeButton.interactable = false;
            completeButtonText.text = "ĐÃ XONG";
        }
        else
        {
            episodeHeaderText.text = $"EPISODE {current.episodeNumber}";
            questTitleText.text = current.title;
            storyBubbleText.text = current.storyText;
            rewardText.text = $"THƯỞNG:  +{current.expReward} EXP   |   +{current.coinReward} COINS";

            StringBuilder sb = new StringBuilder();
            foreach (QuestObjective obj in current.objectives)
            {
                int prog = qm.GetObjectiveProgress(obj);
                bool done = prog >= obj.targetCount;
                string line = $"- {obj.description} ({prog}/{obj.targetCount})";
                if (done)
                {
                    sb.AppendLine($"<s><color=#B8F2C2>{line}</color></s>");
                }
                else
                {
                    sb.AppendLine(line);
                }
            }
            tasksListText.text = sb.ToString().TrimEnd();

            bool canComplete = qm.CanCompleteCurrentQuest();
            completeButton.interactable = canComplete;
            completeButtonText.text = canComplete ? "HOÀN THÀNH" : "CHƯA XONG";
        }

        bountyText.text = $"Nhiệm vụ phụ: Săn Zombie ({qm.BountyKillProgress}/{qm.bountyTargetKills})  →  +{qm.bountyExpReward} EXP, +{qm.bountyCoinReward} Coins";
        bountyClaimButton.interactable = qm.CanClaimBounty;

        if (hudRedDot != null)
        {
            hudRedDot.SetActive(qm.CanCompleteCurrentQuest() || qm.CanClaimBounty);
        }
    }

    private void OnCompleteClicked()
    {
        if (QuestManager.Instance != null && QuestManager.Instance.CompleteCurrentQuest())
        {
            RefreshQuestUI();
        }
    }

    private void OnClaimBountyClicked()
    {
        if (QuestManager.Instance != null && QuestManager.Instance.ClaimBountyReward())
        {
            RefreshQuestUI();
        }
    }

    private void BuildUI()
    {
        GameObject canvasObj = new GameObject("QuestUICanvas");
        canvasObj.transform.SetParent(transform, false);
        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 125;

        CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        canvasObj.AddComponent<GraphicRaycaster>();

        // Icon Nhiệm Vụ trên HUD (góc trên giữa, cạnh nút Bản đồ)
        hudButtonObj = CreateRect("BtnQuestHUD", canvasObj.transform, new Vector2(82f, 492f), new Vector2(148f, 42f), false);
        Image hudBg = hudButtonObj.AddComponent<Image>();
        hudBg.color = new Color(0.14f, 0.19f, 0.28f, 0.88f);
        Button hudBtn = hudButtonObj.AddComponent<Button>();
        hudBtn.targetGraphic = hudBg;
        hudBtn.onClick.AddListener(ToggleQuestPanel);

        TextMeshProUGUI hudLabel = CreateRect("Label", hudButtonObj.transform, Vector2.zero, Vector2.zero, true).AddComponent<TextMeshProUGUI>();
        hudLabel.text = "NHIỆM VỤ [J]";
        hudLabel.fontSize = 16f;
        hudLabel.fontStyle = FontStyles.Bold;
        hudLabel.alignment = TextAlignmentOptions.Center;
        hudLabel.color = Color.white;

        hudRedDot = CreateRect("RedDot", hudButtonObj.transform, new Vector2(62f, 18f), new Vector2(20f, 20f), false);
        hudRedDot.AddComponent<Image>().color = new Color(0.95f, 0.22f, 0.22f, 1f);
        TextMeshProUGUI dotTxt = CreateRect("Txt", hudRedDot.transform, Vector2.zero, Vector2.zero, true).AddComponent<TextMeshProUGUI>();
        dotTxt.text = "!";
        dotTxt.fontSize = 14f;
        dotTxt.fontStyle = FontStyles.Bold;
        dotTxt.alignment = TextAlignmentOptions.Center;
        dotTxt.color = Color.white;

        // Popup Nhiệm Vụ phong cách Episode
        questPanel = CreateRect("QuestPopupPanel", canvasObj.transform, Vector2.zero, Vector2.zero, true);
        questPanel.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.58f);

        GameObject window = CreateRect("Window", questPanel.transform, Vector2.zero, new Vector2(760f, 560f), false);
        window.AddComponent<Image>().color = new Color(0.18f, 0.24f, 0.32f, 1f);
        GameObject body = CreateRect("Body", window.transform, Vector2.zero, new Vector2(-8f, -8f), true);
        body.AddComponent<Image>().color = new Color(0.32f, 0.68f, 0.86f, 0.98f);

        GameObject headerBar = CreateRect("HeaderBar", body.transform, new Vector2(0f, 240f), new Vector2(752f, 56f), false);
        headerBar.AddComponent<Image>().color = new Color(0.22f, 0.52f, 0.68f, 1f);
        episodeHeaderText = CreateRect("Ep", headerBar.transform, Vector2.zero, Vector2.zero, true).AddComponent<TextMeshProUGUI>();
        episodeHeaderText.fontSize = 26f;
        episodeHeaderText.fontStyle = FontStyles.Bold;
        episodeHeaderText.alignment = TextAlignmentOptions.Center;
        episodeHeaderText.color = Color.white;

        GameObject closeObj = CreateRect("BtnClose", headerBar.transform, new Vector2(342f, 0f), new Vector2(42f, 42f), false);
        closeObj.AddComponent<Image>().color = new Color(0.82f, 0.22f, 0.22f, 1f);
        closeObj.AddComponent<Button>().onClick.AddListener(CloseQuestPanel);
        TextMeshProUGUI closeTxt = CreateRect("X", closeObj.transform, Vector2.zero, Vector2.zero, true).AddComponent<TextMeshProUGUI>();
        closeTxt.text = "X";
        closeTxt.fontSize = 22f;
        closeTxt.fontStyle = FontStyles.Bold;
        closeTxt.alignment = TextAlignmentOptions.Center;
        closeTxt.color = Color.white;

        questTitleText = CreateRect("Title", body.transform, new Vector2(0f, 188f), new Vector2(680f, 36f), false).AddComponent<TextMeshProUGUI>();
        questTitleText.fontSize = 22f;
        questTitleText.fontStyle = FontStyles.Bold;
        questTitleText.alignment = TextAlignmentOptions.Center;
        questTitleText.color = new Color(0.08f, 0.1f, 0.14f);

        GameObject bubble = CreateRect("StoryBubble", body.transform, new Vector2(0f, 102f), new Vector2(680f, 118f), false);
        bubble.AddComponent<Image>().color = new Color(0.45f, 0.84f, 0.72f, 1f);
        storyBubbleText = CreateRect("Story", bubble.transform, Vector2.zero, new Vector2(-28f, -18f), true).AddComponent<TextMeshProUGUI>();
        storyBubbleText.fontSize = 18f;
        storyBubbleText.alignment = TextAlignmentOptions.Center;
        storyBubbleText.color = new Color(0.08f, 0.12f, 0.14f);

        GameObject taskBox = CreateRect("TaskBox", body.transform, new Vector2(0f, -45f), new Vector2(680f, 155f), false);
        taskBox.AddComponent<Image>().color = new Color(0.06f, 0.56f, 0.90f, 1f);

        rewardText = CreateRect("Reward", taskBox.transform, new Vector2(0f, 52f), new Vector2(640f, 30f), false).AddComponent<TextMeshProUGUI>();
        rewardText.fontSize = 17f;
        rewardText.fontStyle = FontStyles.Bold;
        rewardText.alignment = TextAlignmentOptions.Center;
        rewardText.color = new Color(1f, 0.94f, 0.65f);

        tasksListText = CreateRect("Tasks", taskBox.transform, new Vector2(0f, -18f), new Vector2(630f, 95f), false).AddComponent<TextMeshProUGUI>();
        tasksListText.fontSize = 19f;
        tasksListText.alignment = TextAlignmentOptions.TopLeft;
        tasksListText.color = Color.white;

        GameObject completeObj = CreateRect("BtnComplete", body.transform, new Vector2(0f, -155f), new Vector2(210f, 46f), false);
        Image compImg = completeObj.AddComponent<Image>();
        compImg.color = new Color(0.45f, 0.78f, 0.35f, 1f);
        completeButton = completeObj.AddComponent<Button>();
        completeButton.targetGraphic = compImg;
        completeButton.onClick.AddListener(OnCompleteClicked);
        completeButtonText = CreateRect("Txt", completeObj.transform, Vector2.zero, Vector2.zero, true).AddComponent<TextMeshProUGUI>();
        completeButtonText.fontSize = 20f;
        completeButtonText.fontStyle = FontStyles.Bold;
        completeButtonText.alignment = TextAlignmentOptions.Center;
        completeButtonText.color = Color.white;

        // Thanh nhiệm vụ phụ (Bounty)
        GameObject bountyBar = CreateRect("BountyBar", body.transform, new Vector2(0f, -225f), new Vector2(680f, 52f), false);
        bountyBar.AddComponent<Image>().color = new Color(0.14f, 0.22f, 0.3f, 0.92f);
        bountyText = CreateRect("BountyTxt", bountyBar.transform, new Vector2(-75f, 0f), new Vector2(500f, 40f), false).AddComponent<TextMeshProUGUI>();
        bountyText.fontSize = 15f;
        bountyText.alignment = TextAlignmentOptions.Left;
        bountyText.color = Color.white;

        GameObject claimObj = CreateRect("BtnClaimBounty", bountyBar.transform, new Vector2(255f, 0f), new Vector2(130f, 36f), false);
        Image claimImg = claimObj.AddComponent<Image>();
        claimImg.color = new Color(0.9f, 0.65f, 0.15f, 1f);
        bountyClaimButton = claimObj.AddComponent<Button>();
        bountyClaimButton.targetGraphic = claimImg;
        bountyClaimButton.onClick.AddListener(OnClaimBountyClicked);
        TextMeshProUGUI claimTxt = CreateRect("Txt", claimObj.transform, Vector2.zero, Vector2.zero, true).AddComponent<TextMeshProUGUI>();
        claimTxt.text = "NHẬN THƯỞNG";
        claimTxt.fontSize = 14f;
        claimTxt.fontStyle = FontStyles.Bold;
        claimTxt.alignment = TextAlignmentOptions.Center;
        claimTxt.color = Color.black;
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
