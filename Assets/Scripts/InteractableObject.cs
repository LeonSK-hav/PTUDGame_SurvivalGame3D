using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class InteractableObject : MonoBehaviour
{
    [Header("Interaction Settings")]
    [SerializeField] private string itemName = "Interactable Object";

    public string ItemName => itemName;

    public string GetItemName()
    {
        return itemName;
    }
<<<<<<< HEAD

    public void ConfigureAsPickup(string newItemName, float triggerRadius = 2.0f)
    {
        itemName = newItemName;
        isPickupItem = true;
        requirePlayerInRange = true;
        proximityTriggerRadius = triggerRadius;
    }

    public void ConfigureAsPromptOnly(string promptText, float triggerRadius = 2.0f)
    {
        itemName = promptText;
        isPickupItem = false;
        requirePlayerInRange = true;
        proximityTriggerRadius = triggerRadius;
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

        MeshFilter mf = GetComponentInChildren<MeshFilter>();
        if (mf != null && mf.sharedMesh != null)
        {
            MeshCollider mc = mf.gameObject.AddComponent<MeshCollider>();
            mc.sharedMesh = mf.sharedMesh;
            mc.convex = true;
            return;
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

    private void EnsureProximityTrigger()
    {
        Collider[] colliders = GetComponents<Collider>();
        for (int i = 0; i < colliders.Length; i++)
        {
            if (colliders[i].isTrigger)
            {
                return;
            }
        }

        SphereCollider trigger = gameObject.AddComponent<SphereCollider>();
        trigger.isTrigger = true;
        trigger.radius = proximityTriggerRadius;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            playerInRange = true;
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            playerInRange = false;
        }
    }
=======
>>>>>>> origin/main
}
