using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Điểm rút lui (Extraction Zone) đặt ở cuối mỗi Map nhỏ để người chơi nhấn [E] quay về Ngôi Nhà Trú Ẩn.
/// </summary>
public class ExtractionPoint : MonoBehaviour
{
    public float interactRange = 3.5f;
    public Key interactKey = Key.E;

    private Transform playerTransform;

    private void Update()
    {
        if (Time.timeScale <= 0f) return;
        if (UIManager.Instance != null && UIManager.Instance.IsGameplayInputBlocked) return;

        if (playerTransform == null)
        {
            PlayerController pc = FindFirstObjectByType<PlayerController>();
            if (pc != null) playerTransform = pc.transform;
            if (playerTransform == null) return;
        }

        float dist = Vector3.Distance(transform.position, playerTransform.position);
        if (dist <= interactRange && Keyboard.current != null && Keyboard.current[interactKey].wasPressedThisFrame)
        {
            if (WorldMapManager.Instance != null)
            {
                WorldMapManager.Instance.ReturnHome();
            }
        }
    }
}
