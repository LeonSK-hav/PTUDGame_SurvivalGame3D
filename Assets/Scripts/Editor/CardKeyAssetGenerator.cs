using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Tạo nhanh bộ 6 ItemData cho Card_Security (mở cổng Map 10) và 5 Chìa Khóa thoát hiểm
/// (3 thẻ Card_Gate + 2 USBKey) với isKeyItem = true, isTradeable = false.
/// </summary>
public static class CardKeyAssetGenerator
{
    [MenuItem("Tools/SurvivalGame/Create Card & Key ItemData Assets")]
    public static void CreateCardAndKeyAssets()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Items")) AssetDatabase.CreateFolder("Assets", "Items");
        if (!AssetDatabase.IsValidFolder("Assets/Prefab")) AssetDatabase.CreateFolder("Assets", "Prefab");

        CreateOne("Card_Security", "card_security",
            "Thẻ an ninh cấp cao dùng để mở cổng vào Bãi Đáp Trực Thăng (Map 10). Có thể tái sử dụng.",
            "Assets/Card/Icons/Icon_Card_Security.png",
            "Assets/Card/Prefabs/Card_Security.prefab");

        CreateOne("Key_1_Alpha", "key_alpha",
            "Chìa Khóa #1 (Thẻ Xanh). Rơi từ Boss Đồn Cảnh Sát (Map 3).",
            "Assets/Card/Icons/Icon_Card_GateSystemBlue.png",
            "Assets/Card/Prefabs/Card_GateBlue.prefab");

        CreateOne("Key_2_Beta", "key_beta",
            "Chìa Khóa #2 (Thẻ Đỏ). Rơi từ Boss Bệnh Viện (Map 5).",
            "Assets/Card/Icons/Icon_Card_GateSystemRed.png",
            "Assets/Card/Prefabs/Card_GateRed.prefab");

        CreateOne("Key_3_Gamma", "key_gamma",
            "Chìa Khóa #3 (Thẻ Vàng). Rơi từ Boss Nhà Máy Điện (Map 7).",
            "Assets/Card/Icons/Icon_Card_GateSystemYellow.png",
            "Assets/Card/Prefabs/Card_GateYellow.prefab");

        CreateOne("Key_4_Master", "key_master",
            "Chìa Khóa #4 (USB Xanh). Rơi từ Boss Trạm Biên Giới (Map 9).",
            "Assets/USBKey/Icons/Icon_USBKey_Blue.png",
            "Assets/USBKey/Prefabs/USBKey_Blue.prefab");

        CreateOne("Key_5_Ignition", "key_ignition",
            "Chìa Khóa #5 (USB Đỏ - Khởi động trực thăng). Rơi từ Boss Cuối (Map 10).",
            "Assets/USBKey/Icons/Icon_USBKey_Red.png",
            "Assets/USBKey/Prefabs/USBKey_Red.prefab");

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        EditorUtility.DisplayDialog("Hoàn tất!", "Đã tạo 6 ItemData (Card_Security + 5 Keys) trong Assets/Items/ và prefab nhặt đồ trong Assets/Prefab/!", "OK");
    }

    private static void CreateOne(string assetName, string keyId, string desc, string iconPath, string sourcePrefabPath)
    {
        string itemPath = $"Assets/Items/{assetName}.asset";
        ItemData item = AssetDatabase.LoadAssetAtPath<ItemData>(itemPath);
        if (item == null)
        {
            item = ScriptableObject.CreateInstance<ItemData>();
            AssetDatabase.CreateAsset(item, itemPath);
        }

        item.itemName = assetName;
        item.itemIcon = AssetDatabase.LoadAssetAtPath<Sprite>(iconPath);
        item.itemType = ItemType.Permanent;
        item.equipmentType = EquipmentType.None;
        item.Price = 0;
        item.isKeyItem = true;
        item.keyId = keyId;
        item.isTradeable = false;
        item.maxStack = 1;
        item.customDescription = desc;

        GameObject srcPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(sourcePrefabPath);
        if (srcPrefab != null)
        {
            string pickupPath = $"Assets/Prefab/Pickup_{assetName}.prefab";
            GameObject temp = (GameObject)PrefabUtility.InstantiatePrefab(srcPrefab);
            if (temp.GetComponentInChildren<Collider>() == null)
            {
                BoxCollider col = temp.AddComponent<BoxCollider>();
                col.size = new Vector3(0.4f, 0.4f, 0.4f);
            }
            WorldItem wi = temp.GetComponent<WorldItem>() ?? temp.AddComponent<WorldItem>();
            wi.itemData = item;
            wi.count = 1;

            GameObject savedPrefab = PrefabUtility.SaveAsPrefabAsset(temp, pickupPath);
            Object.DestroyImmediate(temp);
            item.worldItemPrefab = savedPrefab;
        }

        EditorUtility.SetDirty(item);
    }
}
