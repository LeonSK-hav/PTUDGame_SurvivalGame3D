using UnityEngine;
using UnityEngine.InputSystem;

public class RepairableStructure : MonoBehaviour
{
    public static bool IsAimingAtAnyRepairable { get; private set; }

    [Header("Structure Info")]
    [SerializeField] private string structureName = "Fence";
    [SerializeField] private string repairMaterialName = "Wood Log";
    [SerializeField, Range(0.01f, 1f)] private float repairPercentPerItem = 0.1f;

    [Header("Interaction")]
    [SerializeField, Min(1f)] private float interactDistance = 15f;
    [SerializeField] private LayerMask interactionLayers = ~0;

    private DestructibleObject destructible;
    private InteractableObject interactable;
    private string defaultInteractName;
    private Transform playerRoot;
    private bool isAimingAtThis;

    public string StructureName => structureName;
    public string RepairMaterialName => repairMaterialName;
    public float RepairPercentPerItem => repairPercentPerItem;
    public float CurrentHealth => destructible != null ? destructible.CurrentHealth : 0f;
    public float MaxHealth => destructible != null ? destructible.MaxHealth : 100f;
    public float HealthPercent => MaxHealth > 0f ? Mathf.Clamp01(CurrentHealth / MaxHealth) : 0f;
    public bool NeedsRepair => destructible != null && !destructible.IsDead && CurrentHealth < MaxHealth;

    private void Awake()
    {
        destructible = GetComponent<DestructibleObject>();
        interactable = GetComponent<InteractableObject>();
        if (interactable != null)
        {
            defaultInteractName = interactable.GetItemName();
        }

        var cc = FindFirstObjectByType<CharacterController>();
        if (cc != null)
        {
            playerRoot = cc.transform;
        }
    }

    private void OnDestroy()
    {
        if (isAimingAtThis)
        {
            IsAimingAtAnyRepairable = false;
        }
    }

    private void Update()
    {
        if (BedInteraction.IsSleepingGlobal || Time.timeScale <= 0f || IsGameplayInputBlocked())
        {
            ClearAimState();
            return;
        }

        if (!NeedsRepair)
        {
            RestoreDefaultPrompt();
            ClearAimState();
            return;
        }

        Camera cam = Camera.main;
        if (cam == null)
        {
            ClearAimState();
            return;
        }

        bool hitThis = CheckRaycastHit(cam);
        if (hitThis)
        {
            isAimingAtThis = true;
            IsAimingAtAnyRepairable = true;

            if (interactable != null)
            {
                interactable.ConfigureAsPromptOnly($"Cần sửa? Click chuột trái vào {structureName} để sửa chữa", 15f);
            }

            Mouse mouse = Mouse.current;
            if (mouse != null && mouse.leftButton.wasPressedThisFrame)
            {
                RequestedItemsToFixUI.Instance?.OpenForStructure(this);
            }
        }
        else
        {
            ClearAimState();
        }
    }

    public void ApplyRepair(int itemCount)
    {
        if (destructible == null || itemCount <= 0) return;

        float healAmount = MaxHealth * repairPercentPerItem * itemCount;
        destructible.Heal(healAmount);

        if (!NeedsRepair)
        {
            RestoreDefaultPrompt();
        }
    }

    private bool CheckRaycastHit(Camera cam)
    {
        Ray ray = cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
        RaycastHit[] hits = Physics.RaycastAll(ray, interactDistance, interactionLayers, QueryTriggerInteraction.Ignore);

        float closestDist = float.MaxValue;
        Transform closestTransform = null;

        for (int i = 0; i < hits.Length; i++)
        {
            Transform t = hits[i].collider.transform;
            if (playerRoot != null && (t == playerRoot || t.IsChildOf(playerRoot)))
            {
                continue;
            }

            if (hits[i].distance < closestDist)
            {
                closestDist = hits[i].distance;
                closestTransform = t;
            }
        }

        return closestTransform != null && (closestTransform == transform || closestTransform.IsChildOf(transform));
    }

    private void RestoreDefaultPrompt()
    {
        if (interactable != null && !string.IsNullOrEmpty(defaultInteractName))
        {
            interactable.ConfigureAsPromptOnly(defaultInteractName, 15f);
        }
    }

    private void ClearAimState()
    {
        if (isAimingAtThis)
        {
            isAimingAtThis = false;
            IsAimingAtAnyRepairable = false;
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
}
