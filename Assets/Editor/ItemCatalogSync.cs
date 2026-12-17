#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

[InitializeOnLoad]
public static class ItemCatalogSync
{
    private const string CatalogPath = "Assets/Resources/GameItemCatalog.asset";

    static ItemCatalogSync()
    {
        EditorApplication.delayCall += SyncCatalog;
    }

    [MenuItem("Tools/SurvivalGame/Sync Game Item Catalog")]
    public static void SyncCatalog()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;

        if (!Directory.Exists("Assets/Resources"))
        {
            Directory.CreateDirectory("Assets/Resources");
        }

        GameItemCatalog catalog = AssetDatabase.LoadAssetAtPath<GameItemCatalog>(CatalogPath);
        if (catalog == null)
        {
            catalog = ScriptableObject.CreateInstance<GameItemCatalog>();
            AssetDatabase.CreateAsset(catalog, CatalogPath);
        }

        string[] guids = AssetDatabase.FindAssets("t:ItemData", new[] { "Assets/Items" });
        List<ItemData> list = new List<ItemData>(guids.Length);
        for (int i = 0; i < guids.Length; i++)
        {
            string p = AssetDatabase.GUIDToAssetPath(guids[i]);
            ItemData item = AssetDatabase.LoadAssetAtPath<ItemData>(p);
            if (item != null) list.Add(item);
        }

        catalog.items = list;
        EditorUtility.SetDirty(catalog);
        AssetDatabase.SaveAssets();
    }
}
#endif
