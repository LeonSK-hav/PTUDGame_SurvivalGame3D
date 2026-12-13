using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class SelectionManager : MonoBehaviour
{
    public static SelectionManager Instance { get; private set; }

    [Header("UI References")]
    [SerializeField] private GameObject interaction_Info_UI;
    private Text interaction_text;
    private TMP_Text interaction_tmp_text;

    [Header("Interaction Settings")]
    [SerializeField, Min(0f)] private float interactDistance = 25f;
    [SerializeField] private LayerMask interactionLayers = ~0;
    [SerializeField] private Transform playerRoot;

    public bool onTarget { get; private set; }
    public GameObject selectedObject { get; private set; }
    public bool IsAimingAtPickupItem => onTarget && currentInteractable != null && currentInteractable.IsPickupItem;

    private InteractableObject currentInteractable;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        if (playerRoot == null)
        {
            var cc = FindFirstObjectByType<CharacterController>();
            if (cc != null) playerRoot = cc.transform;
        }
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    private void Start()
    {
        if (interaction_Info_UI != null)
        {
            interaction_tmp_text = interaction_Info_UI.GetComponentInChildren<TMP_Text>(true);
            interaction_text = interaction_Info_UI.GetComponentInChildren<Text>(true);

            if (interaction_tmp_text == null && interaction_text == null)
            {
                Debug.LogError("SelectionManager: Không tìm thấy component Text hoặc TextMeshProUGUI trên interaction_Info_UI!", this);
            }

            interaction_Info_UI.SetActive(false);
        }
        else
        {
            Debug.LogError("SelectionManager: interaction_Info_UI chưa được gán trong Inspector!", this);
        }
    }

    private void Update()
    {
        if (interaction_Info_UI == null || (interaction_tmp_text == null && interaction_text == null))
            return;

        if (Time.timeScale <= 0f || IsGameplayInputBlocked())
        {
            ClearSelection();
            return;
        }

        Camera cam = Camera.main;
        if (cam == null)
        {
            ClearSelection();
            return;
        }

        Ray ray = cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
        RaycastHit[] hits = Physics.RaycastAll(ray, interactDistance, interactionLayers, QueryTriggerInteraction.Ignore);

        float closestDist = float.MaxValue;
        RaycastHit? bestHit = null;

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
                bestHit = hits[i];
            }
        }

        if (bestHit.HasValue)
        {
            var interactable = bestHit.Value.collider.GetComponentInParent<InteractableObject>();
            if (interactable != null && (!interactable.RequirePlayerInRange || interactable.playerInRange))
            {
                onTarget = true;
                selectedObject = interactable.gameObject;
                currentInteractable = interactable;

                SetInteractionText(interactable.GetItemName());
                if (!interaction_Info_UI.activeSelf)
                    interaction_Info_UI.SetActive(true);

                if (interactable.IsPickupItem &&
                    Mouse.current != null &&
                    Mouse.current.leftButton.wasPressedThisFrame)
                {
                    TryPickupSelected(interactable);
                }
                return;
            }
        }

        // Không trúng vật thể hoặc chĩa lên bầu trời -> tắt ngay UI để tránh đơ chữ
        ClearSelection();
    }

    private void TryPickupSelected(InteractableObject interactable)
    {
        if (interactable == null) return;

        if (InventorySystem.Instance == null)
        {
            Debug.LogWarning("SelectionManager: Không tìm thấy InventorySystem để nhặt vật phẩm!", this);
            return;
        }

        if (InventorySystem.Instance.AddItem(interactable.GetItemName(), 1))
        {
            Destroy(interactable.gameObject);
            ClearSelection();
        }
    }

    private void ClearSelection()
    {
        onTarget = false;
        selectedObject = null;
        currentInteractable = null;

        if (interaction_Info_UI != null && interaction_Info_UI.activeSelf)
        {
            interaction_Info_UI.SetActive(false);
        }
    }

    private bool IsGameplayInputBlocked()
    {
        if (UIManager.Instance != null)
        {
            return UIManager.Instance.IsGameplayInputBlocked;
        }

        return Cursor.visible || Cursor.lockState != CursorLockMode.Locked;
    }

    private void SetInteractionText(string text)
    {
        if (interaction_tmp_text != null)
            interaction_tmp_text.text = text;
        if (interaction_text != null)
            interaction_text.text = text;
    }
}
