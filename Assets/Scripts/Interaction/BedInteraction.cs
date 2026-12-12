using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class BedInteraction : MonoBehaviour
{
    public static bool IsSleepingGlobal { get; private set; }
    public static bool IsAimingAtAnyBed { get; private set; }

    [Header("Interaction Settings")]
    [SerializeField, Min(0.5f)] private float interactionDistance = 2.5f;
    [SerializeField] private LayerMask interactionLayers = ~0;
    [SerializeField] private bool allowLeftClick = true;
    [SerializeField] private bool allowEKey = true;
    [SerializeField] private bool requireNightToSleep = true;

    [Header("Prompt UI")]
    [SerializeField] private GameObject promptPanel;
    [SerializeField] private TextMeshProUGUI promptText;
    [SerializeField] private string bedMessage = "Click chuột trái hoặc nhấn [E] để ngủ";
    [SerializeField] private string daytimeMessage = "You can only sleep at night!";
    [SerializeField, Min(0.5f)] private float daytimeMessageDuration = 2.5f;

    [Header("Sleep Fade UI")]
    [SerializeField] private GameObject sleepFadePanel;
    [SerializeField] private CanvasGroup sleepFadeCanvasGroup;
    [SerializeField] private TextMeshProUGUI sleepWellText;
    [SerializeField] private string sleepWellMessage = "Sleep well!";
    [SerializeField, Min(0.1f)] private float fadeOutDuration = 3f;
    [SerializeField, Min(0.1f)] private float sleepTextDuration = 1.5f;
    [SerializeField, Min(0.1f)] private float fadeInDuration = 3f;

    [Header("References")]
    [SerializeField] private Camera playerCamera;
    [SerializeField] private Transform playerRoot;

    private bool isSleeping;
    private bool isAimingAtBed;
    private Coroutine statusCoroutine;
    private bool showingStatusMessage;

    private void Awake()
    {
        if (playerCamera == null)
        {
            playerCamera = Camera.main;
        }

        if (playerRoot == null)
        {
            var cc = FindFirstObjectByType<CharacterController>();
            if (cc != null) playerRoot = cc.transform;
        }

        EnsureColliderExists();
        HidePromptImmediate();
        HideSleepOverlayImmediate();
    }

    private void OnDestroy()
    {
        if (isAimingAtBed)
        {
            IsAimingAtAnyBed = false;
        }
        if (isSleeping)
        {
            IsSleepingGlobal = false;
        }
    }

    private void Update()
    {
        if (isSleeping) return;

        if (playerCamera == null)
        {
            playerCamera = Camera.main;
            if (playerCamera == null) return;
        }

        if (Time.timeScale <= 0f || IsGameplayInputBlocked())
        {
            if (isAimingAtBed)
            {
                isAimingAtBed = false;
                IsAimingAtAnyBed = false;
            }
            if (!showingStatusMessage)
            {
                HidePromptImmediate();
            }
            return;
        }

        isAimingAtBed = CheckAimingAtBed();
        IsAimingAtAnyBed = isAimingAtBed;

        if (isAimingAtBed)
        {
            if (!showingStatusMessage)
            {
                ShowPrompt(bedMessage);
            }

            if (WasSleepInputPressed())
            {
                TrySleep();
            }
        }
        else if (!showingStatusMessage)
        {
            HidePromptImmediate();
        }
    }

    private bool CheckAimingAtBed()
    {
        Ray ray = playerCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
        RaycastHit[] hits = Physics.RaycastAll(ray, interactionDistance, interactionLayers, QueryTriggerInteraction.Ignore);

        float closestDist = float.MaxValue;
        Transform closestHitTransform = null;

        for (int i = 0; i < hits.Length; i++)
        {
            Transform hitTransform = hits[i].collider.transform;
            if (playerRoot != null && (hitTransform == playerRoot || hitTransform.IsChildOf(playerRoot)))
            {
                continue;
            }

            if (hits[i].distance < closestDist)
            {
                closestDist = hits[i].distance;
                closestHitTransform = hitTransform;
            }
        }

        if (closestHitTransform == null)
        {
            return false;
        }

        return closestHitTransform == transform || closestHitTransform.IsChildOf(transform);
    }

    private bool WasSleepInputPressed()
    {
        Mouse mouse = Mouse.current;
        if (allowLeftClick && mouse != null && mouse.leftButton.wasPressedThisFrame)
        {
            return true;
        }

        Keyboard keyboard = Keyboard.current;
        if (allowEKey && keyboard != null && keyboard.eKey.wasPressedThisFrame)
        {
            return true;
        }

        return false;
    }

    public void TrySleep()
    {
        if (isSleeping) return;

        if (requireNightToSleep && DayAndNightCycle.Instance != null && !DayAndNightCycle.Instance.IsNight())
        {
            ShowTemporaryStatus(daytimeMessage, daytimeMessageDuration);
            return;
        }

        if (FenceHealth.Instance != null && FenceHealth.Instance.ShouldShowSleepWarning())
        {
            HidePromptImmediate();
            FenceHealth.Instance.ShowSleepWarning(ConfirmAndStartSleep, CancelSleepWarning);
            return;
        }

        ConfirmAndStartSleep();
    }

    private void ConfirmAndStartSleep()
    {
        if (isSleeping) return;

        if (FenceHealth.Instance != null && FenceHealth.Instance.WillBreakDuringNight())
        {
            FenceHealth.Instance.ApplyNightSleepDamage();
            return;
        }

        StartCoroutine(SleepSequenceCoroutine());
    }

    private void CancelSleepWarning()
    {
        if (UIManager.Instance != null)
        {
            UIManager.Instance.SetGameplayCursor();
        }
    }

    private IEnumerator SleepSequenceCoroutine()
    {
        isSleeping = true;
        IsSleepingGlobal = true;
        showingStatusMessage = false;
        HidePromptImmediate();

        EnsureSleepOverlayExists();

        if (sleepFadePanel != null)
        {
            sleepFadePanel.SetActive(true);
        }

        if (UIManager.Instance != null && sleepFadePanel != null)
        {
            UIManager.Instance.SetUIOpen(sleepFadePanel, true);
        }
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        if (sleepWellText != null)
        {
            sleepWellText.text = sleepWellMessage;
            sleepWellText.gameObject.SetActive(false);
        }

        yield return FadeCanvasGroup(0f, 1f, fadeOutDuration);

        if (sleepWellText != null)
        {
            sleepWellText.gameObject.SetActive(true);
        }

        if (DayAndNightCycle.Instance != null)
        {
            DayAndNightCycle.Instance.SkipToNextMorning();
        }

        if (FenceHealth.Instance != null)
        {
            FenceHealth.Instance.ApplyNightSleepDamage();
        }

        // If fence collapsed and triggered GameOver, stop the sleep transition cleanly
        if (Time.timeScale <= 0f)
        {
            HideSleepOverlayImmediate();
            isSleeping = false;
            IsSleepingGlobal = false;
            yield break;
        }

        yield return new WaitForSecondsRealtime(sleepTextDuration);

        if (sleepWellText != null)
        {
            sleepWellText.gameObject.SetActive(false);
        }

        yield return FadeCanvasGroup(1f, 0f, fadeInDuration);

        HideSleepOverlayImmediate();

        if (UIManager.Instance != null && sleepFadePanel != null)
        {
            UIManager.Instance.SetUIOpen(sleepFadePanel, false);
            UIManager.Instance.SetGameplayCursor();
        }

        isSleeping = false;
        IsSleepingGlobal = false;
    }

    private IEnumerator FadeCanvasGroup(float startAlpha, float endAlpha, float duration)
    {
        if (sleepFadeCanvasGroup == null)
        {
            yield break;
        }

        float elapsed = 0f;
        sleepFadeCanvasGroup.alpha = startAlpha;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            sleepFadeCanvasGroup.alpha = Mathf.Lerp(startAlpha, endAlpha, t);
            yield return null;
        }

        sleepFadeCanvasGroup.alpha = endAlpha;
    }

    private void ShowTemporaryStatus(string message, float duration)
    {
        if (statusCoroutine != null)
        {
            StopCoroutine(statusCoroutine);
        }

        statusCoroutine = StartCoroutine(ShowTemporaryStatusCoroutine(message, duration));
    }

    private IEnumerator ShowTemporaryStatusCoroutine(string message, float duration)
    {
        showingStatusMessage = true;
        ShowPrompt(message);
        yield return new WaitForSecondsRealtime(duration);
        showingStatusMessage = false;
        if (!isAimingAtBed)
        {
            HidePromptImmediate();
        }
        statusCoroutine = null;
    }

    private void ShowPrompt(string message)
    {
        if (promptPanel != null && !promptPanel.activeSelf)
        {
            promptPanel.SetActive(true);
        }

        if (promptText != null)
        {
            promptText.text = message;
            if (!promptText.gameObject.activeSelf)
            {
                promptText.gameObject.SetActive(true);
            }
        }
    }

    private void HidePromptImmediate()
    {
        if (promptPanel != null && promptPanel.activeSelf)
        {
            promptPanel.SetActive(false);
        }
    }

    private void HideSleepOverlayImmediate()
    {
        if (sleepWellText != null)
        {
            sleepWellText.gameObject.SetActive(false);
        }

        if (sleepFadeCanvasGroup != null)
        {
            sleepFadeCanvasGroup.alpha = 0f;
        }

        if (sleepFadePanel != null)
        {
            sleepFadePanel.SetActive(false);
        }
    }

    private void EnsureColliderExists()
    {
        if (GetComponentInChildren<Collider>() == null)
        {
            BoxCollider col = gameObject.AddComponent<BoxCollider>();
            MeshFilter mf = GetComponentInChildren<MeshFilter>();
            if (mf != null && mf.sharedMesh != null)
            {
                Bounds b = mf.sharedMesh.bounds;
                col.center = b.center;
                col.size = b.size;
            }
        }
    }

    private void EnsureSleepOverlayExists()
    {
        if (sleepFadePanel != null && sleepFadeCanvasGroup != null)
        {
            return;
        }

        GameObject canvasObj = new GameObject("SleepFadeCanvas");
        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 500;
        canvasObj.AddComponent<CanvasScaler>();
        canvasObj.AddComponent<GraphicRaycaster>();

        GameObject panelObj = new GameObject("SleepFadePanel");
        panelObj.transform.SetParent(canvasObj.transform, false);
        RectTransform panelRect = panelObj.AddComponent<RectTransform>();
        panelRect.anchorMin = Vector2.zero;
        panelRect.anchorMax = Vector2.one;
        panelRect.offsetMin = Vector2.zero;
        panelRect.offsetMax = Vector2.zero;

        Image bgImage = panelObj.AddComponent<Image>();
        bgImage.color = Color.black;

        CanvasGroup cg = panelObj.AddComponent<CanvasGroup>();
        cg.alpha = 0f;

        GameObject textObj = new GameObject("SleepWellText");
        textObj.transform.SetParent(panelObj.transform, false);
        RectTransform textRect = textObj.AddComponent<RectTransform>();
        textRect.anchorMin = new Vector2(0.5f, 0.5f);
        textRect.anchorMax = new Vector2(0.5f, 0.5f);
        textRect.sizeDelta = new Vector2(800f, 150f);

        TextMeshProUGUI tmp = textObj.AddComponent<TextMeshProUGUI>();
        tmp.text = sleepWellMessage;
        tmp.color = Color.white;
        tmp.fontSize = 64f;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.fontStyle = FontStyles.Bold;

        sleepFadePanel = panelObj;
        sleepFadeCanvasGroup = cg;
        sleepWellText = tmp;
    }

    private bool IsGameplayInputBlocked()
    {
        if (UIManager.Instance != null)
        {
            return UIManager.Instance.IsGameplayInputBlocked;
        }

        return Cursor.visible || Cursor.lockState != CursorLockMode.Locked;
    }
}
