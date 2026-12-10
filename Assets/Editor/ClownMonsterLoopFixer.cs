using UnityEditor;
using UnityEngine;

/// <summary>
/// Tự động bật Loop Time cho các clip Idle / Walk / Run của Clown monster
/// để hoạt ảnh đi bộ, chạy và đứng chờ lặp mượt mà như 2 zombie cuối.
/// </summary>
[InitializeOnLoad]
public static class ClownMonsterLoopFixer
{
    private static readonly string[] LoopClipPaths = new[]
    {
        "Assets/ForZombies/Clown monster/animation/@Walk.fbx",
        "Assets/ForZombies/Clown monster/animation/@Walk_2.fbx",
        "Assets/ForZombies/Clown monster/animation/@run_1.fbx",
        "Assets/ForZombies/Clown monster/animation/@run_2.fbx",
        "Assets/ForZombies/Clown monster/animation/@idle_1.fbx",
        "Assets/ForZombies/Clown monster/animation/@idle_2.fbx",
        "Assets/ForZombies/Clown monster/animation/@idle_3.fbx"
    };

    static ClownMonsterLoopFixer()
    {
        EditorApplication.delayCall += EnsureLoopingAnimations;
    }

    [MenuItem("Tools/Zombie/Fix Clown Monster Walk & Run Loop")]
    public static void EnsureLoopingAnimations()
    {
        foreach (string path in LoopClipPaths)
        {
            ModelImporter importer = AssetImporter.GetAtPath(path) as ModelImporter;
            if (importer == null) continue;

            ModelImporterClipAnimation[] clips = importer.clipAnimations;
            bool needsUpdate = false;

            if (clips == null || clips.Length == 0)
            {
                clips = importer.defaultClipAnimations;
                if (clips != null && clips.Length > 0)
                {
                    needsUpdate = true;
                }
            }

            if (clips == null || clips.Length == 0) continue;

            for (int i = 0; i < clips.Length; i++)
            {
                if (!clips[i].loopTime)
                {
                    clips[i].loopTime = true;
                    needsUpdate = true;
                }
            }

            if (needsUpdate)
            {
                importer.clipAnimations = clips;
                importer.SaveAndReimport();
            }
        }
    }
}
