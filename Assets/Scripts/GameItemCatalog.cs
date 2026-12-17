using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "GameItemCatalog", menuName = "SurvivalGame/Game Item Catalog")]
public class GameItemCatalog : ScriptableObject
{
    public List<ItemData> items = new List<ItemData>();

    private static GameItemCatalog cached;
    private Dictionary<string, ItemData> lookup;

    public static GameItemCatalog Load()
    {
        if (cached == null)
        {
            cached = Resources.Load<GameItemCatalog>("GameItemCatalog");
        }
        return cached;
    }

    public ItemData FindByAssetName(string assetName)
    {
        if (string.IsNullOrEmpty(assetName)) return null;

        if (lookup == null)
        {
            lookup = new Dictionary<string, ItemData>();
            for (int i = 0; i < items.Count; i++)
            {
                if (items[i] != null && !lookup.ContainsKey(items[i].name))
                {
                    lookup[items[i].name] = items[i];
                }
            }
        }

        if (lookup.TryGetValue(assetName, out ItemData found))
        {
            return found;
        }

#if UNITY_EDITOR
        return UnityEditor.AssetDatabase.LoadAssetAtPath<ItemData>($"Assets/Items/{assetName}.asset");
#else
        return null;
#endif
    }
}
