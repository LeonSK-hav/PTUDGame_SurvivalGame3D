using UnityEditor;
using UnityEngine;

/// <summary>
/// Tự động kiểm tra, chuyển toàn bộ vật liệu của TowerPack sang URP Lit (hết màu hồng)
/// và ép Unity cập nhật lại ảnh xem trước (Thumbnail) của các Prefab tòa nhà.
/// </summary>
[InitializeOnLoad]
public static class TowerPackSetupFixer
{
    private const string TowerPackFolder = "Assets/ForEnviroment/TowerPack";
    private const string AppliedVersionKey = "TowerPackSetupFixer_Applied_v3";

    static TowerPackSetupFixer()
    {
        if (!EditorPrefs.GetBool(AppliedVersionKey, false))
        {
            EditorApplication.delayCall += RunFixOnce;
        }
    }

    private static void RunFixOnce()
    {
        EditorPrefs.SetBool(AppliedVersionKey, true);
        FixTowerPackMaterialsAndPreviews();
    }

    [MenuItem("Tools/Environment/Fix Pink Towers & Refresh Previews")]
    public static void FixTowerPackMaterialsAndPreviews()
    {
        Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
        if (urpLit != null)
        {
            string[] matGuids = AssetDatabase.FindAssets("t:Material", new[] { TowerPackFolder });
            foreach (string guid in matGuids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (mat == null) continue;

                bool needsFix = mat.shader == null ||
                                mat.shader.name == "Standard" ||
                                mat.shader.name == "Hidden/InternalErrorShader" ||
                                !mat.shader.name.Contains("Universal Render Pipeline");

                if (needsFix)
                {
                    Texture mainTex = mat.HasProperty("_BaseMap") ? mat.GetTexture("_BaseMap") : null;
                    if (mainTex == null && mat.HasProperty("_MainTex"))
                    {
                        mainTex = mat.GetTexture("_MainTex");
                    }

                    Color baseCol = mat.HasProperty("_BaseColor") ? mat.GetColor("_BaseColor") : Color.white;
                    if (baseCol == Color.white && mat.HasProperty("_Color"))
                    {
                        baseCol = mat.GetColor("_Color");
                    }

                    mat.shader = urpLit;
                    if (mainTex != null && mat.HasProperty("_BaseMap"))
                    {
                        mat.SetTexture("_BaseMap", mainTex);
                    }
                    if (mat.HasProperty("_BaseColor"))
                    {
                        mat.SetColor("_BaseColor", baseCol);
                    }
                    EditorUtility.SetDirty(mat);
                }
            }
        }

        AssetDatabase.SaveAssets();

        // Ép Unity render lại Thumbnail xem trước cho toàn bộ Prefab Tower để mất hẳn màu hồng trong Project Window
        string[] prefabGuids = AssetDatabase.FindAssets("t:Prefab", new[] { TowerPackFolder });
        foreach (string guid in prefabGuids)
        {
            string prefabPath = AssetDatabase.GUIDToAssetPath(guid);
            AssetDatabase.ImportAsset(prefabPath, ImportAssetOptions.ForceUpdate);
        }

        AssetDatabase.Refresh();
    }
}
