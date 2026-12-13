using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;

public static class Map10HelicopterAudioSetup
{
    private const string EndingSceneName = "Map10_Helipad_Ending";
    private const string HelicopterObjectName = "Helicopter_001";
    private const string CutsceneCameraObjectName = "CutsceneCamera";
    private const string AudioClipPath = "Assets/Audio/dragon-studio-helicopter-sound-2-372458.mp3";
    private const string AudioMixerPath = "Assets/Audio/MainAudioMixer.mixer";

    [MenuItem("Tools/SurvivalGame/Setup Map10 Helicopter Audio")]
    private static void SetupHelicopterAudio()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (scene.name != EndingSceneName)
        {
            EditorUtility.DisplayDialog(
                "Map10 helicopter audio",
                $"Open {EndingSceneName} before setting up the helicopter audio.",
                "OK");
            return;
        }

        AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(AudioClipPath);
        AudioMixer mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>(AudioMixerPath);
        AudioMixerGroup effectGroup = FindEffectGroup(mixer);
        Transform helicopter = FindHelicopter(scene);
        Camera cutsceneCamera = FindCutsceneCamera(scene);

        if (clip == null || effectGroup == null || helicopter == null || cutsceneCamera == null)
        {
            List<string> missingItems = new List<string>();
            if (clip == null) missingItems.Add(AudioClipPath);
            if (effectGroup == null) missingItems.Add("Effect group in MainAudioMixer");
            if (helicopter == null) missingItems.Add($"{HelicopterObjectName} in the active scene");
            if (cutsceneCamera == null) missingItems.Add($"{CutsceneCameraObjectName} camera in the active scene");
            EditorUtility.DisplayDialog(
                "Map10 helicopter audio",
                $"Setup stopped. Could not find: {string.Join(", ", missingItems)}.",
                "OK");
            return;
        }

        for (Transform parent = cutsceneCamera.transform.parent; parent != null; parent = parent.parent)
        {
            if (!parent.gameObject.activeInHierarchy)
            {
                EditorUtility.DisplayDialog(
                    "Map10 helicopter audio",
                    "CutsceneCamera is under an inactive parent. Activate its parent, then retry.",
                    "OK");
                return;
            }
        }

        Undo.RecordObject(cutsceneCamera.gameObject, "Setup Map10 Cutscene Audio Listener");
        Undo.RecordObject(cutsceneCamera, "Setup Map10 Cutscene Audio Listener");
        cutsceneCamera.gameObject.SetActive(true);
        cutsceneCamera.gameObject.tag = "MainCamera";
        cutsceneCamera.enabled = true;

        foreach (Camera camera in UnityEngine.Object.FindObjectsByType<Camera>(
                     FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (camera.gameObject.scene == scene &&
                camera != cutsceneCamera &&
                camera.gameObject.CompareTag("MainCamera"))
            {
                Undo.RecordObject(camera.gameObject, "Use CutsceneCamera as MainCamera");
                camera.gameObject.tag = "Untagged";
            }
        }

        AudioListener listener = cutsceneCamera.GetComponent<AudioListener>();
        foreach (AudioListener otherListener in UnityEngine.Object.FindObjectsByType<AudioListener>(
                     FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (otherListener.gameObject.scene != scene ||
                otherListener == listener ||
                !otherListener.enabled)
            {
                continue;
            }

            Undo.RecordObject(otherListener, "Use CutsceneCamera as the Audio Listener");
            otherListener.enabled = false;
        }

        if (listener == null)
        {
            listener = Undo.AddComponent<AudioListener>(cutsceneCamera.gameObject);
        }
        else
        {
            Undo.RecordObject(listener, "Setup Map10 Cutscene Audio Listener");
        }

        listener.enabled = true;

        AudioSource source = helicopter.GetComponent<AudioSource>();
        if (source == null)
        {
            source = Undo.AddComponent<AudioSource>(helicopter.gameObject);
        }
        else
        {
            Undo.RecordObject(source, "Setup Map10 Helicopter Audio");
        }

        source.clip = clip;
        source.enabled = true;
        source.outputAudioMixerGroup = effectGroup;
        source.playOnAwake = true;
        source.loop = true;
        source.spatialBlend = 1f;
        source.rolloffMode = AudioRolloffMode.Linear;
        source.minDistance = 5f;
        source.maxDistance = 60f;

        EditorUtility.SetDirty(source);
        EditorUtility.SetDirty(listener);
        EditorUtility.SetDirty(cutsceneCamera);
        EditorSceneManager.MarkSceneDirty(scene);
        Selection.activeGameObject = helicopter.gameObject;
        Debug.Log("Map10 helicopter audio configured. The 5m/60m distance range is measured from CutsceneCamera's AudioListener.");
    }

    private static AudioMixerGroup FindEffectGroup(AudioMixer mixer)
    {
        if (mixer == null)
        {
            return null;
        }

        foreach (AudioMixerGroup group in mixer.FindMatchingGroups("Effect"))
        {
            if (string.Equals(group.name, "Effect", StringComparison.Ordinal))
            {
                return group;
            }
        }

        return null;
    }

    private static Transform FindHelicopter(Scene scene)
    {
        Transform match = null;
        foreach (Transform candidate in UnityEngine.Object.FindObjectsByType<Transform>(
                     FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (candidate.gameObject.scene != scene ||
                !string.Equals(candidate.name, HelicopterObjectName, StringComparison.Ordinal))
            {
                continue;
            }

            if (match != null)
            {
                Debug.LogError($"More than one {HelicopterObjectName} object was found in {EndingSceneName}.");
                return null;
            }

            match = candidate;
        }

        return match;
    }

    private static Camera FindCutsceneCamera(Scene scene)
    {
        Camera match = null;
        foreach (Camera candidate in UnityEngine.Object.FindObjectsByType<Camera>(
                     FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (candidate.gameObject.scene != scene ||
                !string.Equals(candidate.gameObject.name, CutsceneCameraObjectName, StringComparison.Ordinal))
            {
                continue;
            }

            if (match != null)
            {
                Debug.LogError($"More than one {CutsceneCameraObjectName} camera was found in {EndingSceneName}.");
                return null;
            }

            match = candidate;
        }

        return match;
    }
}
