using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Gắn lên vùng thang (Empty GameObject có BoxCollider đặt IsTrigger = true).
/// Nếu gắn nhầm lên tháp có MeshCollider (concave), script sẽ tự tạo BoxCollider trigger riêng để không báo lỗi.
/// Với tháp 3 tầng có 3 thang lệch nhau: tạo 3 Empty con (mỗi cái 1 BoxCollider IsTrigger + LadderClimb) đặt ôm sát từng đoạn thang.
/// </summary>
public class LadderClimb : MonoBehaviour
{
    private void Awake()
    {
        BoxCollider box = GetComponent<BoxCollider>();
        if (box == null)
        {
            // Kiểm tra xem có BoxCollider trigger ở các object con không
            BoxCollider[] childBoxes = GetComponentsInChildren<BoxCollider>();
            bool hasChildTrigger = false;
            foreach (var b in childBoxes)
            {
                if (b.isTrigger)
                {
                    hasChildTrigger = true;
                    break;
                }
            }

            if (!hasChildTrigger)
            {
                box = gameObject.AddComponent<BoxCollider>();
                box.isTrigger = true;
            }
        }
        else
        {
            box.isTrigger = true;
        }
    }

    private void OnTriggerStay(Collider other)
    {
        PlayerController player = other.GetComponent<PlayerController>() ?? other.GetComponentInParent<PlayerController>();
        if (player == null) return;

        if (!player.IsClimbing && Keyboard.current != null &&
            (Keyboard.current.wKey.isPressed || Keyboard.current.upArrowKey.isPressed))
        {
            player.IsClimbing = true;
        }
    }

    private void OnTriggerExit(Collider other)
    {
        PlayerController player = other.GetComponent<PlayerController>() ?? other.GetComponentInParent<PlayerController>();
        if (player != null)
        {
            player.IsClimbing = false;
        }
    }
}
