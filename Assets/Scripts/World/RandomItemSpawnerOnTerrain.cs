using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class TerrainSpawnItemEntry
{
    public string itemName = "Apple";
    public GameObject prefab;
    [Min(0)] public int spawnCount = 55;
    public Vector3 itemScale = new Vector3(4f, 4f, 4f);
}

public class RandomItemSpawnerOnTerrain : MonoBehaviour
{
    [Header("Terrain Settings")]
    [SerializeField] private Terrain targetTerrain;
    [SerializeField, Min(0f)] private float edgeMargin = 20f;
    [SerializeField, Range(0f, 89f)] private float maxSlopeAngle = 70f;

    [Header("Collision & Placement")]
    [SerializeField, Min(0.1f)] private float obstacleCheckRadius = 1.5f;
    [SerializeField] private LayerMask obstacleLayers = ~0;
    [SerializeField, Min(1)] private int maxAttemptsPerItem = 45;
    [SerializeField, Min(0.5f)] private float proximityTriggerRadius = 2.5f;
    [SerializeField] private bool spawnOnStart = true;

    [Header("Items to Spawn")]
    [SerializeField] private List<TerrainSpawnItemEntry> itemsToSpawn = new List<TerrainSpawnItemEntry>();

    private Transform spawnedContainer;

    private void Start()
    {
        if (spawnOnStart)
        {
            SpawnAllItems();
        }
    }

    public void SpawnAllItems()
    {
        if (targetTerrain == null)
        {
            targetTerrain = Terrain.activeTerrain;
        }

        if (targetTerrain == null || targetTerrain.terrainData == null)
        {
            Debug.LogWarning("[RandomItemSpawnerOnTerrain] Không tìm thấy Terrain hợp lệ để sinh vật phẩm!", this);
            return;
        }

        if (spawnedContainer == null)
        {
            GameObject containerObj = new GameObject("SpawnedItemsOnTerrain");
            containerObj.transform.SetParent(transform, false);
            spawnedContainer = containerObj.transform;
        }

        TerrainData terrainData = targetTerrain.terrainData;
        Vector3 terrainPos = targetTerrain.transform.position;
        Vector3 terrainSize = terrainData.size;

        float minX = terrainPos.x + edgeMargin;
        float maxX = terrainPos.x + terrainSize.x - edgeMargin;
        float minZ = terrainPos.z + edgeMargin;
        float maxZ = terrainPos.z + terrainSize.z - edgeMargin;

        if (minX >= maxX || minZ >= maxZ)
        {
            minX = terrainPos.x;
            maxX = terrainPos.x + terrainSize.x;
            minZ = terrainPos.z;
            maxZ = terrainPos.z + terrainSize.z;
        }

        for (int i = 0; i < itemsToSpawn.Count; i++)
        {
            TerrainSpawnItemEntry entry = itemsToSpawn[i];
            if (entry == null || entry.prefab == null || entry.spawnCount <= 0)
            {
                continue;
            }

            for (int count = 0; count < entry.spawnCount; count++)
            {
                TrySpawnSingleItem(entry, terrainData, terrainPos, terrainSize, minX, maxX, minZ, maxZ);
            }
        }
    }

    private void TrySpawnSingleItem(
        TerrainSpawnItemEntry entry,
        TerrainData terrainData,
        Vector3 terrainPos,
        Vector3 terrainSize,
        float minX,
        float maxX,
        float minZ,
        float maxZ)
    {
        for (int attempt = 0; attempt < maxAttemptsPerItem; attempt++)
        {
            float randX = UnityEngine.Random.Range(minX, maxX);
            float randZ = UnityEngine.Random.Range(minZ, maxZ);

            float normX = Mathf.Clamp01((randX - terrainPos.x) / terrainSize.x);
            float normZ = Mathf.Clamp01((randZ - terrainPos.z) / terrainSize.z);
            float steepness = terrainData.GetSteepness(normX, normZ);

            if (steepness > maxSlopeAngle)
            {
                continue;
            }

            float terrainY = targetTerrain.SampleHeight(new Vector3(randX, 0f, randZ)) + terrainPos.y;
            Vector3 candidatePos = new Vector3(randX, terrainY, randZ);

            if (HasBlockingObstacle(candidatePos))
            {
                continue;
            }

            Quaternion randRot = Quaternion.Euler(0f, UnityEngine.Random.Range(0f, 360f), 0f);
            GameObject spawned = Instantiate(entry.prefab, candidatePos, randRot, spawnedContainer);
            spawned.name = entry.itemName;
            spawned.transform.localScale = entry.itemScale;

            InteractableObject interactable = spawned.GetComponent<InteractableObject>();
            if (interactable == null)
            {
                interactable = spawned.AddComponent<InteractableObject>();
            }
            interactable.ConfigureAsPickup(entry.itemName, proximityTriggerRadius);

            SnapBottomToGround(spawned, terrainY);
            return;
        }
    }

    private bool HasBlockingObstacle(Vector3 position)
    {
        Collider[] hits = Physics.OverlapSphere(position + Vector3.up * obstacleCheckRadius, obstacleCheckRadius * 0.9f, obstacleLayers, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < hits.Length; i++)
        {
            if (hits[i] is TerrainCollider)
            {
                continue;
            }
            return true;
        }
        return false;
    }

    private void SnapBottomToGround(GameObject obj, float groundY)
    {
        Physics.SyncTransforms();

        Renderer rend = obj.GetComponentInChildren<Renderer>();
        if (rend != null)
        {
            float deltaY = groundY - rend.bounds.min.y;
            obj.transform.position += new Vector3(0f, deltaY, 0f);
            return;
        }

        Collider col = obj.GetComponentInChildren<Collider>();
        if (col != null && !col.isTrigger)
        {
            float deltaY = groundY - col.bounds.min.y;
            obj.transform.position += new Vector3(0f, deltaY, 0f);
        }
    }
}
