using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Điểm rút lui (Extraction Zone) đặt ở cuối mỗi Map nhỏ để người chơi nhấn [E] quay về Ngôi Nhà Trú Ẩn.
/// </summary>
public class ExtractionPoint : MonoBehaviour
{
    public float interactRange = 3.5f;
    public Key interactKey = Key.E;

    private Transform playerTransform;
    private bool isPlayerInRange = false;

    private static GameObject promptObj;
    private static TextMeshProUGUI promptText;

    private void Update()
    {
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
            if (WorldMapManager.Instance != null)
            {
                WorldMapManager.Instance.ReturnHome();
            }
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
            GameObject canvasObj = new GameObject("ExtractionPromptCanvas");
            Canvas c = canvasObj.AddComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            c.sortingOrder = 110;
            CanvasScaler cs = canvasObj.AddComponent<CanvasScaler>();
            cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            cs.referenceResolution = new Vector2(1920f, 1080f);

            promptObj = new GameObject("ExtractionPromptPanel", typeof(RectTransform));
            promptObj.transform.SetParent(canvasObj.transform, false);
            RectTransform rt = promptObj.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(0f, -120f);
            rt.sizeDelta = new Vector2(460f, 48f);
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
            promptText.text = $"[{interactKey}] Quay về Ngôi Nhà Trú Ẩn";
        }
        promptObj.SetActive(true);
    }
}
