using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class FenceHealth : MonoBehaviour
{
    public static FenceHealth Instance { get; private set; }

    [Header("Fence Health Settings")]
    [SerializeField, Min(1f)] private float maxFenceHealth = 100f;
    [SerializeField, Range(0f, 1f)] private float unprotectedNightDamagePercent = 0.5f;
    [SerializeField, Range(0f, 1f)] private float lowHealthWarningThreshold = 0.5f;

    [Header("Reinforcement / Barricade Check")]
    [SerializeField] private string barricadeTag = "Barricade";
    [SerializeField] private List<GameObject> reinforcementObjects = new List<GameObject>();

    [Header("Damage Warning UI (<= 50% HP)")]
    [SerializeField] private GameObject damageWarningPanel;
    [SerializeField] private TextMeshProUGUI damageWarningText;
    [SerializeField] private string damageWarningMessage = "Cảnh báo! Hàng rào đang bị hư hại, cần tu sửa!";
    [SerializeField, Min(0.5f)] private float warningBlinkSpeed = 3f;

    [Header("Sleep Warning Dialog UI")]
    [SerializeField] private GameObject warningDialogPanel;
    [SerializeField] private TextMeshProUGUI warningDialogText;
    [SerializeField] private Button confirmSleepButton;
    [SerializeField] private Button cancelSleepButton;
    [SerializeField] private string collapseGameOverMessage = "Hàng rào đã bị phá hủy trong đêm! You Died!";

    [Header("Repair Settings (Wood Log)")]
    [SerializeField] private string repairItemName = "Wood Log";
    [SerializeField, Range(0.01f, 1f)] private float repairPercentPerItem = 0.1f;
    [SerializeField] private Key repairKey = Key.R;

    private DestructibleObject destructible;
    private float fallbackCurrentHealth;
    private bool fallbackDead;
    private Action pendingConfirmCallback;
    private Action pendingCancelCallback;

    public float MaxHealth => destructible != null ? destructible.MaxHealth : maxFenceHealth;
    public float CurrentHealth => destructible != null ? destructible.CurrentHealth : fallbackCurrentHealth;
    public float HealthPercent => MaxHealth > 0f ? Mathf.Clamp01(CurrentHealth / MaxHealth) : 0f;
    public bool IsDestroyed => destructible != null ? destructible.IsDead : fallbackDead;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }
        Instance = this;

        destructible = GetComponent<DestructibleObject>();
        if (destructible != null)
        {
            destructible.SetMaxHealth(maxFenceHealth);
            destructible.OnHealthChanged += HandleHealthChanged;
            destructible.OnDied += HandleFenceDied;
        }
        else
        {
            fallbackCurrentHealth = maxFenceHealth;
            fallbackDead = false;
        }

        if (confirmSleepButton != null)
        {
            confirmSleepButton.onClick.AddListener(OnConfirmSleepClicked);
        }

        if (cancelSleepButton != null)
        {
            cancelSleepButton.onClick.AddListener(OnCancelSleepClicked);
        }

        if (warningDialogPanel != null)
        {
            warningDialogPanel.SetActive(false);
        }

        UpdateDamageWarningState();
    }

    private void OnDestroy()
    {
        if (destructible != null)
        {
            destructible.OnHealthChanged -= HandleHealthChanged;
            destructible.OnDied -= HandleFenceDied;
        }

        if (confirmSleepButton != null)
        {
            confirmSleepButton.onClick.RemoveListener(OnConfirmSleepClicked);
        }

        if (cancelSleepButton != null)
        {
            cancelSleepButton.onClick.RemoveListener(OnCancelSleepClicked);
        }

        if (Instance == this)
        {
            Instance = null;
        }
    }

    private void Update()
    {
        UpdateDamageWarningState();
        HandleFenceRepairInput();
    }

    private void HandleFenceRepairInput()
    {
        if (IsDestroyed || CurrentHealth >= MaxHealth) return;
        if (Time.timeScale <= 0f) return;
        if (UIManager.Instance != null && UIManager.Instance.IsGameplayInputBlocked) return;

        Keyboard keyboard = Keyboard.current;
        if (keyboard == null || repairKey == Key.None || !keyboard[repairKey].wasPressedThisFrame)
        {
            return;
        }

        bool isAimingAtFence = SelectionManager.Instance != null &&
                               SelectionManager.Instance.selectedObject != null &&
                               SelectionManager.Instance.selectedObject.transform.IsChildOf(transform);

        if (!isAimingAtFence && Camera.main != null)
        {
            Ray ray = Camera.main.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
            if (Physics.Raycast(ray, out RaycastHit hit, 15f, ~0, QueryTriggerInteraction.Ignore))
            {
                isAimingAtFence = hit.collider.transform == transform || hit.collider.transform.IsChildOf(transform);
            }
        }

        if (!isAimingAtFence) return;

        TryRepairWithWoodLog();
    }

    public bool TryRepairWithWoodLog()
    {
        if (IsDestroyed || CurrentHealth >= MaxHealth) return false;

        if (InventorySystem.Instance == null || !InventorySystem.Instance.ConsumeItem(repairItemName, 1))
        {
            InventorySystem.Instance?.ShowInventoryMessage($"Cần {repairItemName} để gia cố hàng rào!");
            return false;
        }

        float healAmount = MaxHealth * repairPercentPerItem;
        Repair(healAmount);
        InventorySystem.Instance?.ShowInventoryMessage($"Đã gia cố hàng rào (+{Mathf.RoundToInt(repairPercentPerItem * 100f)}% máu)");
        return true;
    }

    public void TakeDamage(float amount)
    {
        if (amount <= 0f || IsDestroyed) return;

        if (destructible != null)
        {
            destructible.TakeDamage(amount);
        }
        else
        {
            fallbackCurrentHealth = Mathf.Max(0f, fallbackCurrentHealth - amount);
            HandleHealthChanged(fallbackCurrentHealth, maxFenceHealth);
            if (fallbackCurrentHealth <= 0f)
            {
                fallbackDead = true;
                HandleFenceDied();
            }
        }
    }

    public void Repair(float amount)
    {
        if (amount <= 0f || IsDestroyed) return;

        if (destructible != null)
        {
            destructible.Heal(amount);
        }
        else
        {
            fallbackCurrentHealth = Mathf.Min(maxFenceHealth, fallbackCurrentHealth + amount);
            HandleHealthChanged(fallbackCurrentHealth, maxFenceHealth);
        }
    }

    public bool HasReinforcingBarricades()
    {
        for (int i = 0; i < reinforcementObjects.Count; i++)
        {
            if (reinforcementObjects[i] != null && reinforcementObjects[i].activeInHierarchy)
            {
                return true;
            }
        }

        if (!string.IsNullOrEmpty(barricadeTag))
        {
            try
            {
                GameObject[] tagged = GameObject.FindGameObjectsWithTag(barricadeTag);
                if (tagged != null && tagged.Length > 0)
                {
                    return true;
                }
            }
            catch (UnityException)
            {
                // Tag may not be defined in TagManager yet
            }
        }

        return false;
    }

    public bool ShouldShowSleepWarning()
    {
        return !IsDestroyed && HealthPercent <= lowHealthWarningThreshold;
    }

    public bool WillBreakDuringNight()
    {
        if (IsDestroyed) return true;
        if (HasReinforcingBarricades()) return false;

        float nightDamage = MaxHealth * unprotectedNightDamagePercent;
        return (CurrentHealth - nightDamage) <= 0f;
    }

    public void ApplyNightSleepDamage()
    {
        if (HasReinforcingBarricades())
        {
            return;
        }

        float nightDamage = MaxHealth * unprotectedNightDamagePercent;
        TakeDamage(nightDamage);

        if (CurrentHealth <= 0f || IsDestroyed)
        {
            TriggerFenceCollapseGameOver();
        }
    }

    public void ShowSleepWarning(Action onConfirm, Action onCancel)
    {
        pendingConfirmCallback = onConfirm;
        pendingCancelCallback = onCancel;

        if (warningDialogPanel == null)
        {
            pendingConfirmCallback?.Invoke();
            pendingConfirmCallback = null;
            pendingCancelCallback = null;
            return;
        }

        if (warningDialogText != null)
        {
            warningDialogText.text =
                $"Cảnh báo! Hàng rào đang bị hư hại khá nặng ({Mathf.CeilToInt(CurrentHealth)}/{Mathf.CeilToInt(MaxHealth)} HP), nếu nghỉ ngơi qua đêm thì sẽ rất nguy hiểm!\nBạn có chắc chắn muốn ngủ không?";
        }

        warningDialogPanel.SetActive(true);
        if (UIManager.Instance != null)
        {
            UIManager.Instance.SetUIOpen(warningDialogPanel, true);
        }
        else
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }

    private void OnConfirmSleepClicked()
    {
        CloseSleepWarningDialog();
        Action cb = pendingConfirmCallback;
        pendingConfirmCallback = null;
        pendingCancelCallback = null;
        cb?.Invoke();
    }

    private void OnCancelSleepClicked()
    {
        CloseSleepWarningDialog();
        Action cb = pendingCancelCallback;
        pendingConfirmCallback = null;
        pendingCancelCallback = null;
        cb?.Invoke();
    }

    private void CloseSleepWarningDialog()
    {
        if (warningDialogPanel != null)
        {
            warningDialogPanel.SetActive(false);
            if (UIManager.Instance != null)
            {
                UIManager.Instance.SetUIOpen(warningDialogPanel, false);
            }
        }
    }

    private void HandleHealthChanged(float current, float max)
    {
        UpdateDamageWarningState();
    }

    private void HandleFenceDied()
    {
        UpdateDamageWarningState();
    }

    private void TriggerFenceCollapseGameOver()
    {
        if (GameOverManager.Instance != null)
        {
            GameOverManager.Instance.ShowGameOver(collapseGameOverMessage);
        }
        else
        {
            Debug.LogError("[FenceHealth] Không tìm thấy GameOverManager để hiển thị Game Over!", this);
        }
    }

    private void UpdateDamageWarningState()
    {
        bool shouldWarn = !IsDestroyed && HealthPercent <= lowHealthWarningThreshold;

        if (damageWarningPanel != null)
        {
            if (damageWarningPanel.activeSelf != shouldWarn)
            {
                damageWarningPanel.SetActive(shouldWarn);
            }
        }

        if (damageWarningText != null)
        {
            if (damageWarningText.gameObject.activeSelf != shouldWarn)
            {
                damageWarningText.gameObject.SetActive(shouldWarn);
            }

            if (shouldWarn)
            {
                damageWarningText.text = damageWarningMessage;
                float alpha = 0.45f + 0.55f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * warningBlinkSpeed));
                Color c = Color.red;
                c.a = alpha;
                damageWarningText.color = c;
            }
        }
    }
}
