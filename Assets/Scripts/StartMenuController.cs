using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Tự động gắn logic cho màn hình StartScene:
/// - New Game (xóa save cũ, vào map Home)
/// - Load Game (đọc save local từ máy, khôi phục tiến trình vào Home)
/// - Tách riêng 2 panel Options (SETTINGS AND GAME RULES) và About (THÀNH VIÊN NHÓM), chữ to rõ + hỗ trợ cuộn ScrollRect.
/// </summary>
public class StartMenuController : MonoBehaviour
{
    private GameObject optionsPanel;
    private GameObject aboutPanel;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void RegisterStartSceneHook()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        TryAttachOnStartScene(SceneManager.GetActiveScene());
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        TryAttachOnStartScene(scene);
    }

    private static void TryAttachOnStartScene(Scene scene)
    {
        if (!scene.IsValid() || !scene.isLoaded || scene.name != "StartScene")
            return;

        if (FindFirstObjectByType<StartMenuController>() == null)
        {
            GameObject go = new GameObject("StartMenuController");
            go.AddComponent<StartMenuController>();
        }
    }

    private void Start()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        Time.timeScale = 1f;

        SetupOptionsAndAboutPanels();
        WireStartMenuButtons();
    }

    private void SetupOptionsAndAboutPanels()
    {
        optionsPanel = FindSceneObjectByName("Options");
        aboutPanel = FindSceneObjectByName("About");

        if (optionsPanel != null && aboutPanel == null)
        {
            GameObject clone = Instantiate(optionsPanel, optionsPanel.transform.parent);
            clone.name = "About";

            RectTransform sourceRect = optionsPanel.GetComponent<RectTransform>();
            RectTransform cloneRect = clone.GetComponent<RectTransform>();
            if (sourceRect != null && cloneRect != null)
            {
                cloneRect.anchorMin = sourceRect.anchorMin;
                cloneRect.anchorMax = sourceRect.anchorMax;
                cloneRect.pivot = sourceRect.pivot;
                cloneRect.anchoredPosition = sourceRect.anchoredPosition;
                cloneRect.sizeDelta = sourceRect.sizeDelta;
                cloneRect.localScale = sourceRect.localScale;
                cloneRect.localRotation = sourceRect.localRotation;
            }

            aboutPanel = clone;
        }

        if (optionsPanel != null)
        {
            ConfigureOptionsPanel(optionsPanel);
            optionsPanel.SetActive(false);
        }

        if (aboutPanel != null)
        {
            ConfigureAboutPanel(aboutPanel);
            aboutPanel.SetActive(false);
        }
    }

    private void ConfigureOptionsPanel(GameObject panel)
    {
        ConfigureSettingsPanel(panel);
        BindExitButton(panel);
    }

    public static void ConfigureSettingsPanel(GameObject panel)
    {
        if (panel == null) return;

        TextMeshProUGUI[] texts = panel.GetComponentsInChildren<TextMeshProUGUI>(true);
        for (int i = 0; i < texts.Length; i++)
        {
            TextMeshProUGUI text = texts[i];
            if (text == null) continue;

            string lower = (text.text ?? "").Trim().ToLowerInvariant();
            if (lower.Contains("settings") || lower.Contains("about"))
            {
                text.text = "SETTINGS AND GAME RULES";
            }
            else if (lower == "game rules" || lower == "game rules:")
            {
                text.gameObject.SetActive(true);
            }
            else if (lower == "sound" || lower == "effect")
            {
                text.gameObject.SetActive(true);
            }
        }

        Slider[] sliders = panel.GetComponentsInChildren<Slider>(true);
        for (int i = 0; i < sliders.Length; i++)
        {
            if (sliders[i] != null) sliders[i].gameObject.SetActive(true);
        }

        ScrollRect scroll = panel.GetComponentInChildren<ScrollRect>(true);
        if (scroll != null)
        {
            RectTransform srt = scroll.GetComponent<RectTransform>();
            if (srt != null)
            {
                srt.anchorMin = new Vector2(0.28f, 0.10f);
                srt.anchorMax = new Vector2(0.90f, 0.44f);
                srt.offsetMin = Vector2.zero;
                srt.offsetMax = Vector2.zero;
            }
        }

        TextMeshProUGUI bodyText = FindScrollableOrRulesBodyText(panel);
        if (bodyText != null)
        {
            ApplyReadableScrollableText(bodyText, GetGuideContent(), 20f);
        }
    }

    private void ConfigureAboutPanel(GameObject panel)
    {
        // Gỡ VolumeSettings khỏi bản sao About để không đụng độ với Options
        VolumeSettings dupVs = panel.GetComponent<VolumeSettings>();
        if (dupVs != null)
        {
            Destroy(dupVs);
        }

        // Ẩn toàn bộ Slider (Sound, Effect) trong About
        Slider[] sliders = panel.GetComponentsInChildren<Slider>(true);
        for (int i = 0; i < sliders.Length; i++)
        {
            if (sliders[i] != null) sliders[i].gameObject.SetActive(false);
        }

        // Đổi tiêu đề & ẩn nhãn Sound / Effect / Game Rules
        TextMeshProUGUI[] texts = panel.GetComponentsInChildren<TextMeshProUGUI>(true);
        for (int i = 0; i < texts.Length; i++)
        {
            TextMeshProUGUI t = texts[i];
            if (t == null) continue;
            string lower = (t.text ?? "").Trim().ToLowerInvariant();
            if (lower.Contains("settings"))
            {
                t.text = "ABOUT - THÀNH VIÊN NHÓM";
                RectTransform titleRect = t.rectTransform;
                titleRect.anchoredPosition += new Vector2(0f, 45f);
            }
            else if (lower == "sound" || lower == "effect" || lower == "game rules" || lower == "game rules:")
            {
                t.gameObject.SetActive(false);
            }
        }

        // Mở rộng ScrollRect của About lên phía trên (vì đã ẩn Sound/Effect)
        ScrollRect scroll = panel.GetComponentInChildren<ScrollRect>(true);
        if (scroll != null)
        {
            RectTransform srt = scroll.GetComponent<RectTransform>();
            if (srt != null)
            {
                srt.anchorMin = new Vector2(0.10f, 0.10f);
                srt.anchorMax = new Vector2(0.90f, 0.78f);
                srt.offsetMin = Vector2.zero;
                srt.offsetMax = Vector2.zero;
            }
        }

        TextMeshProUGUI bodyText = FindScrollableOrRulesBodyText(panel);
        if (bodyText != null)
        {
            ApplyReadableScrollableText(bodyText, GetAboutContent(), 22f);
        }

        BindExitButton(panel);
    }

    private static TextMeshProUGUI FindScrollableOrRulesBodyText(GameObject panel)
    {
        ScrollRect scroll = panel.GetComponentInChildren<ScrollRect>(true);
        if (scroll != null && scroll.content != null)
        {
            TextMeshProUGUI inContent = scroll.content.GetComponentInChildren<TextMeshProUGUI>(true);
            if (inContent != null) return inContent;
        }

        TextMeshProUGUI[] texts = panel.GetComponentsInChildren<TextMeshProUGUI>(true);
        for (int i = 0; i < texts.Length; i++)
        {
            TextMeshProUGUI t = texts[i];
            if (t == null) continue;
            string lower = (t.text ?? "").Trim().ToLowerInvariant();
            if (lower.Contains("abchf") || lower.Contains("fauru") || lower.Contains("awsd") ||
                t.gameObject.name.ToLowerInvariant().Contains("rule"))
            {
                if (lower != "game rules" && lower != "game rules:")
                {
                    return t;
                }
            }
        }

        return null;
    }

    private static void ApplyReadableScrollableText(TextMeshProUGUI tmp, string content, float fontSize)
    {
        tmp.text = content;
        tmp.margin = Vector4.zero;
        tmp.fontSize = fontSize;
        tmp.lineSpacing = 10f;
        tmp.enableWordWrapping = true;
        tmp.overflowMode = TextOverflowModes.Overflow;
        tmp.alignment = TextAlignmentOptions.TopLeft;

        // Tắt ngay ContentSizeFitter (nếu có) để không ghi đè sizeDelta của ScrollRect.content
        ContentSizeFitter oldCsf = tmp.GetComponent<ContentSizeFitter>();
        if (oldCsf != null) oldCsf.enabled = false;

        ScrollRect scroll = tmp.GetComponentInParent<ScrollRect>();
        if (scroll != null && scroll.viewport != null)
        {
            scroll.vertical = true;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Elastic;
            scroll.inertia = true;

            RectTransform viewport = scroll.viewport;
            viewport.anchorMin = Vector2.zero;
            viewport.anchorMax = Vector2.one;
            viewport.pivot = new Vector2(0.5f, 0.5f);
            viewport.offsetMin = Vector2.zero;
            viewport.offsetMax = Vector2.zero;

            RectTransform contentRt = tmp.rectTransform;
            if (contentRt.parent != viewport)
            {
                contentRt.SetParent(viewport, false);
            }
            scroll.content = contentRt;
            contentRt.anchorMin = new Vector2(0f, 1f);
            contentRt.anchorMax = new Vector2(1f, 1f);
            contentRt.pivot = new Vector2(0.5f, 1f);
            contentRt.anchoredPosition = new Vector2(0f, -10f);

            Canvas.ForceUpdateCanvases();
            float viewportWidth = viewport.rect.width;
            if (viewportWidth <= 50f)
            {
                viewportWidth = scroll.GetComponent<RectTransform>().rect.width;
            }
            if (viewportWidth <= 50f) viewportWidth = 1000f;

            float textWidth = Mathf.Max(1f, viewportWidth - 30f);
            float preferredH = tmp.GetPreferredValues(content, textWidth, 0f).y + 20f;
            contentRt.sizeDelta = new Vector2(-30f, preferredH);
            scroll.StopMovement();
            scroll.verticalNormalizedPosition = 1f;
        }
    }

    private static void BindExitButton(GameObject panel)
    {
        Button[] btns = panel.GetComponentsInChildren<Button>(true);
        for (int i = 0; i < btns.Length; i++)
        {
            Button b = btns[i];
            if (b == null) continue;
            string n = b.gameObject.name.ToLowerInvariant();
            if (n.Contains("exit") || n.Contains("close"))
            {
                b.onClick.RemoveAllListeners();
                b.onClick.AddListener(() => panel.SetActive(false));
            }
        }
    }

    private void WireStartMenuButtons()
    {
        Button newGameBtn = FindButtonByName("btnNewGame");
        if (newGameBtn != null)
        {
            newGameBtn.onClick.RemoveAllListeners();
            newGameBtn.onClick.AddListener(OnNewGameClicked);
        }

        Button loadGameBtn = FindButtonByName("btnLoadGame") ?? FindButtonByName("btnResume");
        if (loadGameBtn != null)
        {
            loadGameBtn.onClick.RemoveAllListeners();
            loadGameBtn.onClick.AddListener(OnLoadGameClicked);
            bool hasSave = GameProgressManager.HasLocalSave();
            loadGameBtn.interactable = hasSave;

            TextMeshProUGUI label = loadGameBtn.GetComponentInChildren<TextMeshProUGUI>(true);
            if (label != null)
            {
                label.text = hasSave ? "LOAD GAME" : "LOAD GAME (Trống)";
            }
        }

        Button optionsBtn = FindButtonByName("btnOptions");
        if (optionsBtn != null && optionsPanel != null)
        {
            optionsBtn.onClick.RemoveAllListeners();
            optionsBtn.onClick.AddListener(() =>
            {
                if (aboutPanel != null) aboutPanel.SetActive(false);
                OpenPanelAtTop(optionsPanel);
            });
        }

        Button aboutBtn = FindButtonByName("btnAbout");
        if (aboutBtn != null)
        {
            GameObject target = aboutPanel != null ? aboutPanel : optionsPanel;
            if (target != null)
            {
                aboutBtn.onClick.RemoveAllListeners();
                aboutBtn.onClick.AddListener(() =>
                {
                    if (optionsPanel != null && target != optionsPanel) optionsPanel.SetActive(false);
                    OpenPanelAtTop(target);
                });
            }
        }

        Button quitBtn = FindButtonByName("btnQuit");
        if (quitBtn != null)
        {
            quitBtn.onClick.RemoveAllListeners();
            quitBtn.onClick.AddListener(OnQuitClicked);
        }
    }

    private static void OnQuitClicked()
    {
        Application.Quit();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }

    private static void OpenPanelAtTop(GameObject panel)
    {
        if (panel == null) return;
        panel.SetActive(true);
        Canvas.ForceUpdateCanvases();

        TextMeshProUGUI bodyText = FindScrollableOrRulesBodyText(panel);
        if (bodyText != null)
        {
            ApplyReadableScrollableText(bodyText, bodyText.text, bodyText.fontSize);
        }

        ScrollRect scroll = panel.GetComponentInChildren<ScrollRect>(true);
        if (scroll != null)
        {
            scroll.verticalNormalizedPosition = 1f;
        }
    }

    private void OnNewGameClicked()
    {
        GameProgressManager.DeleteLocalSave();
        if (GameProgressManager.Instance != null)
        {
            GameProgressManager.Instance.ResetAllProgress();
        }

        LoadTargetScene("Home");
    }

    private void OnLoadGameClicked()
    {
        if (!GameProgressManager.HasLocalSave())
            return;

        if (GameProgressManager.Instance == null)
        {
            GameObject gp = new GameObject("GameProgressManager");
            gp.AddComponent<GameProgressManager>();
        }

        if (GameProgressManager.Instance.LoadFromLocal())
        {
            LoadTargetScene("Home");
        }
    }

    private void LoadTargetScene(string sceneName)
    {
        if (SceneController.Instance != null)
        {
            SceneController.Instance.LoadScene(sceneName);
        }
        else
        {
            SceneManager.LoadScene(sceneName);
        }
    }

    private GameObject FindSceneObjectByName(string objName)
    {
        Scene s = SceneManager.GetActiveScene();
        GameObject[] roots = s.GetRootGameObjects();
        for (int i = 0; i < roots.Length; i++)
        {
            Transform found = FindChildRecursive(roots[i].transform, objName);
            if (found != null) return found.gameObject;
        }
        return null;
    }

    private static Transform FindChildRecursive(Transform parent, string name)
    {
        if (parent.name == name) return parent;
        for (int i = 0; i < parent.childCount; i++)
        {
            Transform res = FindChildRecursive(parent.GetChild(i), name);
            if (res != null) return res;
        }
        return null;
    }

    private Button FindButtonByName(string objName)
    {
        Button[] all = FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < all.Length; i++)
        {
            if (all[i] != null && all[i].gameObject.name == objName)
            {
                return all[i];
            }
        }
        return null;
    }

    private static string GetGuideContent()
    {
        return
            "• <b>AWSD</b> : Di chuyển trái / phải / trước / sau\n" +
            "• <b>AWSD + SHIFT</b> : Chạy nhanh\n" +
            "• <b>SPACE</b> : Nhảy\n" +
            "• <b>Q</b> : Đóng / Mở UI Slot súng\n" +
            "• <b>E</b> : Nhặt vật phẩm / Mở cửa / Ngủ / Cổng thoát\n" +
            "• <b>ALT</b> : Thả con trỏ chuột\n" +
            "• <b>R</b> : Nạp đạn\n" +
            "• <b>CHUỘT PHẢI</b> : Tấn công\n" +
            "• <b>CHUỘT TRÁI</b> : Nhắm (với vũ khí là súng)\n" +
            "• <b>CHUỘT TRÁI + CHUỘT PHẢI</b> : Vừa nhắm vừa bắn\n" +
            "• <b>M</b> : Mở Bản đồ Map\n" +
            "• <b>J</b> : Mở UI Nhiệm vụ\n\n" +
            "<b>Lưu ý sinh tồn:</b>\n" +
            "• Chỉ đi khám phá Map trước <b>14:00</b> (-3 giờ in-game).\n" +
            "• Khi ở Map phụ, hãy tìm <b>Cổng Thoát [E]</b> để về Nhà.";
    }

    private static string GetAboutContent()
    {
        return
            "<b>1. LÝ NGỌC THẢO NGUYÊN - 2312700</b>\n" +
            "• Quản lý, điều phối, giám sát tiến trình game\n" +
            "• Player (va chạm, di chuyển, máu, năng lượng, level, tấn công, animation, slot đồ)\n" +
            "• Hệ thống nhiệm vụ, di chuyển/farm map, kịch bản Ending & thu thập Keys\n" +
            "• Xây dựng Map: <b>Home, Map 1, Map 10</b>\n\n" +
            "<b>2. DƯƠNG VĂN MINH - 2312688</b>\n" +
            "• Túi đồ (Inventory), kéo thả vật phẩm ra thế giới, bộ Item đa dạng\n" +
            "• Cửa hàng (Shop), quản lý khóa đồ theo ngày, giao diện Option âm thanh\n" +
            "• Xây dựng Map: <b>Map 3, Map 5, Map 6</b>\n\n" +
            "<b>3. LÊ THỊ ÁNH NHUNG - 2312709</b>\n" +
            "• Zombies (tấn công, rơi đồ, wave, 3 cấp độ, skin, độ khát máu ngày-đêm)\n" +
            "• 4 điểm sinh Zombie tại Home & tỉ lệ sinh/rơi vật phẩm\n" +
            "• Xây dựng Map: <b>Map 7, Map 8, Map 9</b>\n\n" +
            "<b>4. PHAN THÀNH HUY - 2312634</b>\n" +
            "• Trú ẩn - Chu kì Ngày Đêm, Giường ngủ (Timeskip qua ngày mới), đồng hồ thời gian\n" +
            "• Xây dựng Map: <b>Map 2, Map 4</b>";
    }
}
