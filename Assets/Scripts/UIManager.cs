using UnityEngine;
using UnityEngine.UI;
using TMPro; // Sử dụng TextMeshPro (nếu dùng Text thường thì đổi thành UnityEngine.UI.Text)
using System.Collections.Generic;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif

public class UIManager : MonoBehaviour
{
    public static UIManager Instance { get; private set; }

    private readonly HashSet<GameObject> openUIPanels = new HashSet<GameObject>();
    private bool cursorOverride;
    private bool hasGameplayPlayer;

    public bool IsUIOpen => openUIPanels.Count > 0;
    public bool IsGameplayInputBlocked =>
        IsUIOpen || cursorOverride || Cursor.visible || Cursor.lockState != CursorLockMode.Locked;
    private Coroutine notificationRoutine;
    public static GameObject FindSceneObject(Scene scene, params string[] objectPath)
    {
        if (!scene.IsValid() || objectPath == null || objectPath.Length == 0)
        {
            return null;
        }

        foreach (GameObject root in scene.GetRootGameObjects())
        {
            Transform[] transforms = root.GetComponentsInChildren<Transform>(true);
            foreach (Transform candidate in transforms)
            {
                if (candidate.name != objectPath[0])
                {
                    continue;
                }

                Transform current = candidate;
                bool pathMatches = true;
                for (int i = 1; i < objectPath.Length; i++)
                {
                    current = current.Find(objectPath[i]);
                    if (current == null)
                    {
                        pathMatches = false;
                        break;
                    }
                }

                if (pathMatches)
                {
                    return current.gameObject;
                }
            }
        }

        return null;
    }

    public static T FindSceneComponent<T>(Scene scene, params string[] objectPath) where T : Component
    {
        GameObject target = FindSceneObject(scene, objectPath);
        return target != null ? target.GetComponent<T>() : null;
    }

    public static GameObject FindSceneObjectByName(Scene scene, string objectName)
    {
        if (!scene.IsValid() || string.IsNullOrEmpty(objectName))
        {
            return null;
        }

        foreach (GameObject root in scene.GetRootGameObjects())
        {
            foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
            {
                if (child.name == objectName)
                {
                    return child.gameObject;
                }
            }
        }

        return null;
    }

    public static T FindSceneComponentByName<T>(Scene scene, string objectName) where T : Component
    {
        GameObject target = FindSceneObjectByName(scene, objectName);
        return target != null ? target.GetComponent<T>() : null;
    }

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            hasGameplayPlayer = FindFirstObjectByType<PlayerController>() != null;
            EnsureInputSystemUI();

            GameObject nameInputPanel = FindSceneObjectByName(gameObject.scene, "InputName panel");
            if (nameInputPanel != null && nameInputPanel.activeSelf)
            {
                SetUIOpen(nameInputPanel, true);
            }

            SetCursorState(true);
            BindInventoryButtons();
            BindTopBarButtons();
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void EnsureInputSystemUI()
    {
        EventSystem eventSystem = FindFirstObjectByType<EventSystem>();
        if (eventSystem == null)
        {
            GameObject eventSystemObject = new GameObject("EventSystem");
            eventSystem = eventSystemObject.AddComponent<EventSystem>();
        }

#if ENABLE_INPUT_SYSTEM
        StandaloneInputModule standaloneModule =
            eventSystem.GetComponent<StandaloneInputModule>();
        if (standaloneModule != null)
        {
            Destroy(standaloneModule);
        }

        if (eventSystem.GetComponent<InputSystemUIInputModule>() == null)
        {
            eventSystem.gameObject.AddComponent<InputSystemUIInputModule>();
        }
#endif
    }

    private void BindTopBarButtons()
    {
        GameObject profilePanel = FindSceneObjectByName(gameObject.scene, "ProfilePlayer");
        Button profileButton = FindSceneComponentByName<Button>(gameObject.scene, "btnProfileUI");
        BindButtonIfMissing(profileButton, nameof(ShowGameObject),
            () => ShowGameObject(profilePanel));

        if (profilePanel != null)
        {
            foreach (Button button in profilePanel.GetComponentsInChildren<Button>(true))
            {
                if (button.gameObject.name == "btnExit")
                {
                    BindButtonIfMissing(button, nameof(HideGameObject),
                        () => HideGameObject(profilePanel));
                    break;
                }
            }
        }

        GameObject pausePanel = FindSceneObjectByName(gameObject.scene, "Resume");
        if (pausePanel == null)
        {
            pausePanel = FindSceneObjectByName(gameObject.scene, "Pause");
        }

        Button pauseButton = FindSceneComponentByName<Button>(gameObject.scene, "btnPause");
        BindButtonIfMissing(pauseButton, nameof(ShowGameObject),
            () => OpenPauseMenu(pausePanel));

        Button resumeButton = FindSceneComponentByName<Button>(gameObject.scene, "btnResume");
        BindButtonIfMissing(resumeButton, nameof(HideGameObject),
            () => ClosePauseMenu(pausePanel));

        Button quitButton = FindSceneComponentByName<Button>(gameObject.scene, "btnQuit");
        Button quitButtonFallback = FindSceneComponentByName<Button>(gameObject.scene, "QuitBtn");
        BindButtonIfMissing(quitButton, nameof(ReturnToStartScene),
            () => ReturnToStartScene());
        BindButtonIfMissing(quitButtonFallback, nameof(ReturnToStartScene),
            () => ReturnToStartScene());

        VolumeSettings volumeSettings =
            FindFirstObjectByType<VolumeSettings>(FindObjectsInactive.Include);
        if (volumeSettings != null)
        {
            GameObject settingsPanel = volumeSettings.gameObject;
            StartMenuController.ConfigureSettingsPanel(settingsPanel);
            Button settingsButton = FindSceneComponentByName<Button>(gameObject.scene, "btnSettings");
            BindButtonIfMissing(settingsButton, nameof(ShowSettingsPanel),
                () => ShowSettingsPanel(settingsPanel));

            foreach (Button button in settingsPanel.GetComponentsInChildren<Button>(true))
            {
                if (button.gameObject.name == "btnExit")
                {
                    BindButtonIfMissing(button, nameof(HideGameObject),
                        () => HideGameObject(settingsPanel));
                }
            }
        }

        ConfigureTopBarForCurrentScene();
    }

    private void ConfigureTopBarForCurrentScene()
    {
        Scene scene = gameObject.scene;
        GameObject btnCamera = FindSceneObjectByName(scene, "btnCamera");
        GameObject btnChangeWeapon = FindSceneObjectByName(scene, "btnChangeWeapon");

        if (btnCamera != null) btnCamera.SetActive(false);
        if (btnChangeWeapon != null) btnChangeWeapon.SetActive(false);

        string homeScene = GameProgressManager.Instance != null
            ? GameProgressManager.Instance.homeSceneName
            : "Home";

        bool isExplorationMap = scene.name != homeScene && scene.name != "StartScene";
        if (!isExplorationMap) return;

        GameObject btnShop = FindSceneObjectByName(scene, "btnShop");
        GameObject imgCoin = FindSceneObjectByName(scene, "imgCoin");
        GameObject txtCoin = FindSceneObjectByName(scene, "txtCoin");
        GameObject btnInventory = FindSceneObjectByName(scene, "btnInventory");

        if (btnShop != null) btnShop.SetActive(false);
        if (imgCoin != null) imgCoin.SetActive(false);
        if (txtCoin != null) txtCoin.SetActive(false);

        if (btnInventory != null)
        {
            RectTransform invRt = btnInventory.GetComponent<RectTransform>();
            RectTransform weaponRt = btnChangeWeapon != null ? btnChangeWeapon.GetComponent<RectTransform>() : null;
            if (invRt != null)
            {
                if (weaponRt != null)
                {
                    invRt.anchorMin = weaponRt.anchorMin;
                    invRt.anchorMax = weaponRt.anchorMax;
                    invRt.pivot = weaponRt.pivot;
                    invRt.anchoredPosition = weaponRt.anchoredPosition;
                }
                else
                {
                    invRt.anchoredPosition = new Vector2(896f, 466f);
                }
            }
        }
    }

    public void OpenPauseMenu(GameObject pausePanel)
    {
        if (pausePanel == null)
        {
            return;
        }

        pausePanel.SetActive(true);
        SetUIOpen(pausePanel, true);
        Time.timeScale = 0f;
    }

    public void ClosePauseMenu(GameObject pausePanel)
    {
        if (pausePanel != null)
        {
            pausePanel.SetActive(false);
            SetUIOpen(pausePanel, false);
        }

        Time.timeScale = 1f;
        SetGameplayCursor();
    }

    public void ReturnToStartScene()
    {
        Time.timeScale = 1f;
        if (SceneController.Instance != null)
        {
            SceneController.Instance.LoadScene("StartScene");
        }
        else
        {
            UnityEngine.SceneManagement.SceneManager.LoadScene("StartScene");
        }
    }

    public void ShowSettingsPanel(GameObject settingsPanel)
    {
        ShowGameObject(settingsPanel);
        StartMenuController.ConfigureSettingsPanel(settingsPanel);
    }

    private void BindInventoryButtons()
    {
        InventoryManager inventory = FindFirstObjectByType<InventoryManager>(FindObjectsInactive.Include);
        if (inventory == null)
        {
            return;
        }

        Button openButton = FindSceneComponentByName<Button>(gameObject.scene, "btnInventory");
        BindButtonIfMissing(openButton, nameof(ShowGameObject), () => ShowGameObject(inventory.gameObject));

        foreach (Button button in inventory.GetComponentsInChildren<Button>(true))
        {
            if (button.gameObject.name == "btnExit")
            {
                BindButtonIfMissing(button, nameof(HideGameObject), () => HideGameObject(inventory.gameObject));
                break;
            }
        }
    }

    private static void BindButtonIfMissing(Button button, string methodName, UnityAction action)
    {
        if (button == null)
        {
            return;
        }

        for (int i = 0; i < button.onClick.GetPersistentEventCount(); i++)
        {
            if (button.onClick.GetPersistentTarget(i) != null &&
                button.onClick.GetPersistentMethodName(i) == methodName)
            {
                return;
            }
        }

        button.onClick.AddListener(action);
    }

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard != null &&
            (keyboard.leftAltKey.wasPressedThisFrame || keyboard.rightAltKey.wasPressedThisFrame))
        {
            ToggleCursor();
        }
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    public void SetUIOpen(GameObject uiPanel, bool isOpen)
    {
        if (uiPanel == null) return;

        if (isOpen)
        {
            openUIPanels.Add(uiPanel);
            cursorOverride = false;
        }
        else
        {
            openUIPanels.Remove(uiPanel);
            if (!IsUIOpen)
            {
                cursorOverride = false;
            }
        }

        SetCursorState(IsUIOpen || cursorOverride);
    }

    public void SetGameplayCursor()
    {
        if (IsUIOpen) return;

        cursorOverride = false;
        SetCursorState(false);
    }

    private void ToggleCursor()
    {
        if (IsUIOpen) return;

        cursorOverride = !cursorOverride;
        SetCursorState(cursorOverride);
    }

    private void SetCursorState(bool isFree)
    {
        isFree |= !hasGameplayPlayer;
        Cursor.lockState = isFree ? CursorLockMode.None : CursorLockMode.Locked;
        Cursor.visible = isFree;
    }


    #region Quản lý Panel / Canvas / GameObject
    /// <summary>
    /// Bật hoặc tắt một GameObject (Canvas, Panel, v.v.)
    /// </summary>
    public void ToggleGameObject(GameObject targetObj)
    {
        if (targetObj != null)
        {
            bool isOpening = !targetObj.activeSelf;
            targetObj.SetActive(isOpening);
            SetUIOpen(targetObj, isOpening);
        }
    }

    
    /// <summary>
    /// Kích hoạt (Bật) một GameObject
    /// </summary>
    public void ShowGameObject(GameObject targetObj)
    {
        if (targetObj != null) {
            targetObj.SetActive(true);
            SetUIOpen(targetObj, true);
        }

    }

    /// <summary>
    /// Ẩn (Tắt) một GameObject
    /// </summary>
    public void HideGameObject(GameObject targetObj)
    {
        if (targetObj != null)
        {
            targetObj.SetActive(false);
            SetUIOpen(targetObj, false);
        }
    }

    /// <summary>
    /// Ẩn hiện Canvas bằng cách chỉnh CanvasGroup (giữ lại trạng thái để làm hiệu ứng mờ dần nếu muốn)
    /// </summary>
    public void SetCanvasGroupState(CanvasGroup canvasGroup, bool isOpen, float alphaOpen = 1f, float alphaClose = 0f)
    {
        if (canvasGroup == null) return;

        canvasGroup.alpha = isOpen ? alphaOpen : alphaClose;
        canvasGroup.interactable = isOpen;
        canvasGroup.blocksRaycasts = isOpen;
        SetUIOpen(canvasGroup.gameObject, isOpen);
    }
    #endregion

    #region Quản lý Text
    /// <summary>
    /// Đổi nội dung TextMeshProUGUI
    /// </summary>
    public void SetText(TextMeshProUGUI textComponent, string newText)
    {
        if (textComponent != null) textComponent.text = newText;
    }

    /// <summary>
    /// Đổi nội dung Text thường (Legacy UI)
    /// </summary>
    public void SetLegacyText(Text textComponent, string newText)
    {
        if (textComponent != null) textComponent.text = newText;
    }
    #endregion

    #region Quản lý Button
    /// <summary>
    /// Bật/Tắt trạng thái tương tác của nút (Interactable)
    /// </summary>
    public void SetButtonInteractable(Button button, bool isInteractable)
    {
        if (button != null) button.interactable = isInteractable;
    }
    #endregion
    #region Quản lý Thông báo (Notification)
    /// <summary>
    /// Hiển thị một GameObject thông báo (chứa child Text/TMP_Text và child Image nền) trong số giây chỉ định.
    /// </summary>
    /// <param name="notificationRoot">GameObject cha của thông báo</param>
    /// <param name="message">Nội dung thông báo</param>
    /// <param name="duration">Thời gian hiển thị (giây)</param>
    /// <param name="backgroundSprite">Ảnh nền tùy chọn (nếu truyền null sẽ giữ nguyên sprite hiện tại)</param>
    /// <param name="useUnscaledTime">True nếu muốn đếm giờ ngay cả khi Time.timeScale = 0 (vd: đang Pause)</param>
    public void ShowNotification(
        GameObject notificationRoot,
        string message,
        float duration = 2.5f,
        Sprite backgroundSprite = null,
        bool useUnscaledTime = false)
    {
        if (notificationRoot == null)
        {
            return;
        }

        TMP_Text tmpText = notificationRoot.GetComponentInChildren<TMP_Text>(true);
        Text legacyText = tmpText == null ? notificationRoot.GetComponentInChildren<Text>(true) : null;
        Image bgImage = notificationRoot.GetComponentInChildren<Image>(true);

        if (tmpText != null)
        {
            tmpText.text = message;
        }
        else if (legacyText != null)
        {
            legacyText.text = message;
        }

        if (bgImage != null && backgroundSprite != null)
        {
            bgImage.sprite = backgroundSprite;
        }

        if (notificationRoutine != null)
        {
            StopCoroutine(notificationRoutine);
        }

        notificationRoot.SetActive(true);
        notificationRoutine = StartCoroutine(HideNotificationAfterDelay(notificationRoot, duration, useUnscaledTime));
    }

    /// <summary>
    /// Ẩn ngay GameObject thông báo nếu đang hiển thị.
    /// </summary>
    public void HideNotification(GameObject notificationRoot)
    {
        if (notificationRoutine != null)
        {
            StopCoroutine(notificationRoutine);
            notificationRoutine = null;
        }

        if (notificationRoot != null)
        {
            notificationRoot.SetActive(false);
        }
    }

    private System.Collections.IEnumerator HideNotificationAfterDelay(
        GameObject notificationRoot,
        float duration,
        bool useUnscaledTime)
    {
        float safeDuration = Mathf.Max(0f, duration);

        if (useUnscaledTime)
        {
            yield return new WaitForSecondsRealtime(safeDuration);
        }
        else
        {
            yield return new WaitForSeconds(safeDuration);
        }

        if (notificationRoot != null)
        {
            notificationRoot.SetActive(false);
        }

        notificationRoutine = null;
    }
    #endregion
    
}