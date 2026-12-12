using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Điều khiển cửa Sci-Fi (door_1, door_2, door_3...) dùng Animator bool "character_nearby",
/// hoặc tự động trượt cánh cửa nếu dùng model tĩnh không có Animator.
/// Yêu cầu có thẻ Card_Security trong InventoryManager để mở.
/// </summary>
public class CardDoorController : MonoBehaviour
{
    [Header("Card Requirement")]
    public ItemData requiredCardItem;
    public string requiredCardKeyId = "card_security";
    public string requiredCardName = "Card_Security";
    public bool consumeCardOnUse = false;

    [Header("Animation / Slide Fallback")]
    public Animator doorAnimator;
    public string animatorBoolParam = "character_nearby";
    [Tooltip("Nếu cửa không có Animator, cánh cửa sẽ tự trượt theo vector này khi mở")]
    public Transform doorLeafTransform;
    public Vector3 slideOffset = new Vector3(0f, 3.2f, 0f);
    public float slideDuration = 0.8f;

    [Header("Interaction")]
    public float interactRange = 4f;
    public Key interactKey = Key.E;
    public AudioClip openSound;
    public AudioClip lockedSound;

    private bool isUnlocked = false;
    private bool hasAnimatorParam = false;
    private bool isPlayerInRange = false;
    private Transform playerTransform;
    private Bounds doorBounds;
    private bool hasBounds;

    private static GameObject promptObj;
    private static TextMeshProUGUI promptText;

    private void Awake()
    {
        if (doorAnimator == null)
        {
            doorAnimator = GetComponent<Animator>() ?? GetComponentInChildren<Animator>();
        }

        if (doorAnimator != null && doorAnimator.runtimeAnimatorController != null)
        {
            foreach (var p in doorAnimator.parameters)
            {
                if (p.name == animatorBoolParam && p.type == AnimatorControllerParameterType.Bool)
                {
                    hasAnimatorParam = true;
                    break;
                }
            }
        }

        if (doorLeafTransform == null)
        {
            Transform childDoor = transform.Find("door") ?? transform.Find("Door");
            doorLeafTransform = childDoor != null ? childDoor : transform;
        }

        ComputeDoorBounds();
    }

    private void ComputeDoorBounds()
    {
        Renderer[] rends = GetComponentsInChildren<Renderer>();
        if (rends.Length > 0)
        {
            doorBounds = rends[0].bounds;
            for (int i = 1; i < rends.Length; i++)
            {
                doorBounds.Encapsulate(rends[i].bounds);
            }
            hasBounds = true;
        }
    }

    private void LateUpdate()
    {
        if (hasAnimatorParam && doorAnimator != null)
        {
            doorAnimator.SetBool(animatorBoolParam, isUnlocked);
        }
    }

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

        if (isUnlocked)
        {
            if (isPlayerInRange)
            {
                isPlayerInRange = false;
                SetPromptVisible(false);
            }
            return;
        }

        float dist = hasBounds
            ? Vector3.Distance(doorBounds.ClosestPoint(playerTransform.position), playerTransform.position)
            : Vector3.Distance(transform.position, playerTransform.position);

        isPlayerInRange = dist <= interactRange;
        SetPromptVisible(isPlayerInRange);

        if (isPlayerInRange && Keyboard.current != null && Keyboard.current[interactKey].wasPressedThisFrame)
        {
            TryUnlockDoor();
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
            GameObject canvasObj = new GameObject("DoorPromptCanvas");
            Canvas c = canvasObj.AddComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            c.sortingOrder = 110;
            CanvasScaler cs = canvasObj.AddComponent<CanvasScaler>();
            cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            cs.referenceResolution = new Vector2(1920f, 1080f);

            promptObj = new GameObject("DoorPromptPanel", typeof(RectTransform));
            promptObj.transform.SetParent(canvasObj.transform, false);
            RectTransform rt = promptObj.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(0f, -120f);
            rt.sizeDelta = new Vector2(520f, 48f);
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
            promptText.text = $"[{interactKey}] Quẹt thẻ {requiredCardName} để mở cổng";
        }
        promptObj.SetActive(true);
    }

    public void TryUnlockDoor()
    {
        InventoryManager inv = InventoryManager.Instance != null
            ? InventoryManager.Instance
            : FindFirstObjectByType<InventoryManager>();

        if (inv == null) return;

        ItemData foundCard = FindRequiredCardInInventory(inv);
        if (foundCard == null)
        {
            if (AudioManager.Instance != null && lockedSound != null)
            {
                AudioManager.Instance.PlayEffectSound(lockedSound);
            }
            if (MapUI.Instance != null)
            {
                MapUI.Instance.ShowDiscoveryBanner(
                    "CỔNG BỊ KHÓA!",
                    $"Cần có thẻ <b>{requiredCardName}</b> trong túi đồ để mở cánh cổng này.");
            }
            return;
        }

        if (consumeCardOnUse)
        {
            inv.RemoveItem(foundCard, 1);
        }

        OpenDoorNow(foundCard.itemName);
    }

    private void OpenDoorNow(string cardDisplayName)
    {
        isUnlocked = true;
        SetPromptVisible(false);

        // Tắt BoxCollider trên các cánh cửa con (door_2_left / door_2_right) để Player đi qua mượt mà, giữ nguyên khung cửa
        foreach (BoxCollider bc in GetComponentsInChildren<BoxCollider>())
        {
            bc.enabled = false;
        }

        if (hasAnimatorParam && doorAnimator != null)
        {
            doorAnimator.SetBool(animatorBoolParam, true);
            // Kích hoạt ngay state mở cửa nếu có (tránh bị trễ bởi HasExitTime)
            string[] openStates = { "door_2_open", "door_1_open", "door_3_open" };
            foreach (string state in openStates)
            {
                int hash = Animator.StringToHash(state);
                if (doorAnimator.HasState(0, hash))
                {
                    doorAnimator.CrossFade(hash, 0.05f, 0);
                    break;
                }
            }
        }
        else if (doorLeafTransform != null)
        {
            StartCoroutine(SlideDoorRoutine());
        }

        if (AudioManager.Instance != null && openSound != null)
        {
            AudioManager.Instance.PlayEffectSound(openSound);
        }

        if (MapUI.Instance != null)
        {
            MapUI.Instance.ShowDiscoveryBanner(
                "ĐÃ MỞ KHÓA CỔNG AN NINH!",
                $"Đã quẹt thẻ {cardDisplayName}. Lối vào bãi đáp trực thăng đã mở!");
        }
    }

    private IEnumerator SlideDoorRoutine()
    {
        foreach (Collider col in doorLeafTransform.GetComponentsInChildren<Collider>())
        {
            col.enabled = false;
        }

        Vector3 startPos = doorLeafTransform.localPosition;
        Vector3 endPos = startPos + slideOffset;
        float elapsed = 0f;
        float duration = Mathf.Max(0.1f, slideDuration);

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, elapsed / duration);
            doorLeafTransform.localPosition = Vector3.Lerp(startPos, endPos, t);
            yield return null;
        }

        doorLeafTransform.localPosition = endPos;
    }

    private ItemData FindRequiredCardInInventory(InventoryManager inv)
    {
        if (requiredCardItem != null && inv.GetItemCount(requiredCardItem) > 0)
        {
            return requiredCardItem;
        }

        if (inv.slots == null) return null;
        for (int i = 0; i < inv.slots.Count; i++)
        {
            var slot = inv.slots[i];
            if (slot == null || slot.itemData == null || slot.count <= 0) continue;

            if (!string.IsNullOrEmpty(requiredCardKeyId) &&
                !string.IsNullOrEmpty(slot.itemData.keyId) &&
                slot.itemData.keyId.Equals(requiredCardKeyId, System.StringComparison.OrdinalIgnoreCase))
            {
                return slot.itemData;
            }

            if (!string.IsNullOrEmpty(requiredCardName) &&
                !string.IsNullOrEmpty(slot.itemData.itemName) &&
                slot.itemData.itemName.Equals(requiredCardName, System.StringComparison.OrdinalIgnoreCase))
            {
                return slot.itemData;
            }
        }

        return null;
    }
}
