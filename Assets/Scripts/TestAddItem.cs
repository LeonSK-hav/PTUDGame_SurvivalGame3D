using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class TestAddItem : MonoBehaviour
{
    public InventoryManager inventoryManager;
    public ItemData pistolAmmoItem;
    public ItemData rifleAmmoItem;

    void Start()
    {
        if (inventoryManager == null)
        {
            inventoryManager = InventoryManager.Instance != null ? InventoryManager.Instance : FindFirstObjectByType<InventoryManager>();
        }
        ResolveDemoAmmoItems();
    }

    private void ResolveDemoAmmoItems()
    {
        GameItemCatalog catalog = GameItemCatalog.Load();
        if (pistolAmmoItem == null && catalog != null)
            pistolAmmoItem = catalog.FindByAssetName("SM_Chuck_Pistol_Box_9.19");
        if (rifleAmmoItem == null && catalog != null)
            rifleAmmoItem = catalog.FindByAssetName("SM_Cartridges_9.19 (3)");

        if (pistolAmmoItem == null)
        {
            pistolAmmoItem = Resources.Load<ItemData>("Items/SM_Chuck_Pistol_Box_9.19");
#if UNITY_EDITOR
            if (pistolAmmoItem == null)
                pistolAmmoItem = UnityEditor.AssetDatabase.LoadAssetAtPath<ItemData>("Assets/Items/SM_Chuck_Pistol_Box_9.19.asset");
#endif
        }

        if (rifleAmmoItem == null)
        {
            rifleAmmoItem = Resources.Load<ItemData>("Items/SM_Cartridges_9.19 (3)");
#if UNITY_EDITOR
            if (rifleAmmoItem == null)
                rifleAmmoItem = UnityEditor.AssetDatabase.LoadAssetAtPath<ItemData>("Assets/Items/SM_Cartridges_9.19 (3).asset");
#endif
        }
    }

    void Update()
    {
        if (inventoryManager == null)
        {
            inventoryManager = InventoryManager.Instance != null ? InventoryManager.Instance : FindFirstObjectByType<InventoryManager>();
        }

        // Phím 'L' (Demo): +5000 EXP, +150 Zombie đã diệt, +5 ngày sinh tồn
        if (Input.GetKeyDown(KeyCode.L))
        {
            PlayerLevelSystem pls = PlayerLevelSystem.Instance != null ? PlayerLevelSystem.Instance : FindFirstObjectByType<PlayerLevelSystem>();
            if (pls != null)
            {
                pls.AddExp(5000f);
            }

            if (GameProgressManager.Instance != null)
            {
                GameProgressManager.Instance.totalZombiesKilled += 150;
            }

            DayAndNightCycle.AdvanceDays(5);
            Debug.Log("<color=magenta>[Demo] +5000 EXP | +150 Zombie đã diệt | +5 Ngày sinh tồn!</color>");
        }

        // Phím 'O' (Demo): Sinh 64 đạn Pistol + 64 đạn Rifle vào túi đồ
        if (Input.GetKeyDown(KeyCode.O))
        {
            ResolveDemoAmmoItems();
            if (inventoryManager != null)
            {
                if (pistolAmmoItem != null) inventoryManager.AddItem(pistolAmmoItem, 64);
                if (rifleAmmoItem != null) inventoryManager.AddItem(rifleAmmoItem, 64);
                Debug.Log("<color=yellow>[Demo] Đã thêm 64 đạn Pistol + 64 đạn Rifle vào túi đồ!</color>");
            }
        }
    }
}
