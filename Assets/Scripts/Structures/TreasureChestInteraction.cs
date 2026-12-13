using UnityEngine;
using UnityEngine.InputSystem;

public class TreasureChestInteraction : MonoBehaviour
{
    [Header("Chest UI")]
    [SerializeField] private GameObject treasureChestScreenUI;
    [SerializeField] private bool openInventoryWithChest = true;

    [Header("Interaction Settings")]
    [SerializeField] private string chestPromptText = "Treasure Chest\nClick 'T' to open Treasure Chest";
    [SerializeField, Min(0.5f)] private float proximityTriggerRadius = 2.0f;

    private InteractableObject interactable;
    private bool isOpen;
    private bool openedInventoryAutomatically;

    private void Awake()
    {
        EnsureSolidCollider();
        EnsureInteractable();
        FindTreasureChestScreenIfNeeded();

        if (treasureChestScreenUI != null)
        {
            treasureChestScreenUI.SetActive(false);
        }
        isOpen = false;
    }

    private void Update()
    {
        if (BedInteraction.IsSleepingGlobal || Time.timeScale <= 0f)
        {
            return;
        }

        Keyboard keyboard = Keyboard.current;
        if (keyboard == null) return;

        if (isOpen)
        {
            if (keyboard.tKey.wasPressedThisFrame || keyboard.escapeKey.wasPressedThisFrame)
            {
                CloseChest();
            }
            return;
        }

        if (IsGameplayInputBlocked())
        {
            return;
        }

        bool isAimingAtChest = SelectionManager.Instance != null &&
                               SelectionManager.Instance.onTarget &&
                               SelectionManager.Instance.selectedObject == gameObject;

        if (isAimingAtChest && keyboard.tKey.wasPressedThisFrame)
        {
            OpenChest();
        }
    }

    public void OpenChest()
    {
        FindTreasureChestScreenIfNeeded();
        if (treasureChestScreenUI == null)
        {
            Debug.LogWarning("[TreasureChestInteraction] Không tìm thấy TreasureChestScreen trong Scene!", this);
            return;
        }

        isOpen = true;
        treasureChestScreenUI.SetActive(true);

        if (UIManager.Instance != null)
        {
            UIManager.Instance.SetUIOpen(treasureChestScreenUI, true);
        }
        else
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        if (openInventoryWithChest && InventorySystem.Instance != null && !InventorySystem.Instance.isOpen)
        {
            InventorySystem.Instance.OpenInventory();
            openedInventoryAutomatically = true;
        }
        else
        {
            openedInventoryAutomatically = false;
        }
    }

    public void CloseChest()
    {
        if (!isOpen) return;

        isOpen = false;
        if (treasureChestScreenUI != null)
        {
            treasureChestScreenUI.SetActive(false);
            if (UIManager.Instance != null)
            {
                UIManager.Instance.SetUIOpen(treasureChestScreenUI, false);
            }
        }

        if (openedInventoryAutomatically && InventorySystem.Instance != null && InventorySystem.Instance.isOpen)
        {
            InventorySystem.Instance.CloseInventory();
        }
        openedInventoryAutomatically = false;

        if (UIManager.Instance == null)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }

    private void FindTreasureChestScreenIfNeeded()
    {
        if (treasureChestScreenUI != null) return;

        RectTransform[] allRects = FindObjectsByType<RectTransform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < allRects.Length; i++)
        {
            string n = allRects[i].gameObject.name.Trim();
            if (string.Equals(n, "TreasureChestScreen", System.StringComparison.OrdinalIgnoreCase))
            {
                treasureChestScreenUI = allRects[i].gameObject;
                return;
            }
        }
    }

    private void EnsureSolidCollider()
    {
        Collider[] colliders = GetComponentsInChildren<Collider>(true);
        for (int i = 0; i < colliders.Length; i++)
        {
            if (!colliders[i].isTrigger)
            {
                return;
            }
        }

        BoxCollider box = gameObject.AddComponent<BoxCollider>();
        Renderer rend = GetComponentInChildren<Renderer>();
        if (rend != null)
        {
            box.center = transform.InverseTransformPoint(rend.bounds.center);
            Vector3 lossy = transform.lossyScale;
            box.size = new Vector3(
                lossy.x != 0f ? rend.bounds.size.x / Mathf.Abs(lossy.x) : 1f,
                lossy.y != 0f ? rend.bounds.size.y / Mathf.Abs(lossy.y) : 1f,
                lossy.z != 0f ? rend.bounds.size.z / Mathf.Abs(lossy.z) : 1f);
        }
    }

    private void EnsureInteractable()
    {
        interactable = GetComponent<InteractableObject>();
        if (interactable == null)
        {
            interactable = gameObject.AddComponent<InteractableObject>();
        }

        interactable.ConfigureAsPromptOnly(chestPromptText, proximityTriggerRadius);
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
