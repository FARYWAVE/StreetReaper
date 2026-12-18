using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

public static class SceneSetup
{
    public static void Apply()
    {
        if (EditorApplication.isPlaying) throw new Exception("Exit Play Mode before authoring assets.");
        ApplyProps();
        ApplyAudio();
        ApplyHUD();
        AssetDatabase.SaveAssets();
    }

    public static void ApplyProps()
    {
        var shader = AssetDatabase.LoadAssetAtPath<Shader>("Assets/Art/Sprites/Materials/RegisteredProp.shader");
        if (shader == null || !shader.isSupported) throw new Exception("Registered prop shader did not import.");
        const string materialPath = "Assets/Art/Sprites/Materials/RegisteredProp.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
        if (material == null)
        {
            material = new Material(shader);
            AssetDatabase.CreateAsset(material, materialPath);
        }
        else material.shader = shader;
        string[] propNames = { "Terminal", "BurningBarrel", "SteamVent", "LightSign" };
        Vector4[] regions =
        {
            new Vector4(-0.125f, 0.875f, 0.667f, 1.75f),
            new Vector4(-2f, 1.292f, 2f, 3f),
            new Vector4(-2f, 0.458f, 2f, 3f),
            new Vector4(-2f, 0f, 2f, 3f)
        };
        var sprites = AssetDatabase.LoadAllAssetsAtPath("Assets/Art/Sprites/Sheets/Props.png")
            .OfType<Sprite>()
            .OrderByDescending(sprite => sprite.rect.y)
            .ThenBy(sprite => sprite.rect.x)
            .ToArray();
        if (sprites.Length != 16) throw new InvalidOperationException("Props sheet must have 16 sprites.");
        for (int row = 0; row < propNames.Length; row++)
        {
            string name = propNames[row];
            string path = "Assets/Prefabs/Gameplay/Props/" + name + ".prefab";
            var go = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var oldAnimator = go.GetComponent<Animator>();
                if (oldAnimator != null) UnityEngine.Object.DestroyImmediate(oldAnimator);
                go.GetComponent<SpriteRenderer>().sprite = sprites[row * 4];
                var visual = go.GetComponent<PropAnimation>() ?? go.AddComponent<PropAnimation>();
                var data = new SerializedObject(visual);
                var frames = data.FindProperty("frames");
                var registration = data.FindProperty("registration");
                frames.arraySize = 4;
                registration.arraySize = 4;
                for (int frame = 0; frame < 4; frame++)
                {
                    frames.GetArrayElementAtIndex(frame).objectReferenceValue = sprites[row * 4 + frame];
                    registration.GetArrayElementAtIndex(frame).vector2Value = Vector2.zero;
                }
                data.FindProperty("registeredMaterial").objectReferenceValue = material;
                data.FindProperty("effectRect").vector4Value = regions[row];
                data.FindProperty("fps").floatValue = row == 0 ? 5 : 8;
                data.FindProperty("lightSign").boolValue = row == 3;
                data.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(go, path);
            }
            finally { PrefabUtility.UnloadPrefabContents(go); }
        }
    }

    private static void ApplyAudio()
    {
        string[] actors = { "Assets/Prefabs/Player.prefab", "Assets/Prefabs/ShooterAI.prefab", "Assets/Prefabs/Gameplay/Brute.prefab" };
        string[] sounds = { "pistol", "rifle", "cannon" };
        for (int i = 0; i < actors.Length; i++)
        {
            var go = PrefabUtility.LoadPrefabContents(actors[i]);
            try
            {
                var audio = go.GetComponent<ActorAudio>() ?? go.AddComponent<ActorAudio>();
                var data = new SerializedObject(audio);
                data.FindProperty("shotSound").stringValue = sounds[i];
                data.FindProperty("enemy").boolValue = i != 0;
                data.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(go, actors[i]);
            }
            finally { PrefabUtility.UnloadPrefabContents(go); }
        }
        foreach (string path in Directory.GetFiles("Assets/Resources/Audio/Game", "*.wav"))
        {
            var importer = AssetImporter.GetAtPath(path.Replace('\\', '/')) as AudioImporter;
            if (importer == null) throw new Exception("Audio failed to import: " + path);
            var settings = importer.defaultSampleSettings;
            bool ambience = path.Contains("city_rain") || path.Contains("light_hum");
            settings.loadType = ambience ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad;
            settings.compressionFormat = ambience ? AudioCompressionFormat.Vorbis : AudioCompressionFormat.PCM;
            settings.quality = 0.7f;
            importer.forceToMono = true;
            importer.defaultSampleSettings = settings;
            importer.SaveAndReimport();
        }
    }

    private static void ApplyHUD()
    {
        var hud = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/HUD.uxml");
        if (hud == null) throw new Exception("HUD did not import.");
        int documents = 0;
        Sprite portraitSource = null;
        foreach (var item in AssetDatabase.LoadAllAssetsAtPath("Assets/Art/Sprites/Sheets/Player.png"))
            if (item is Sprite portrait && portrait.name == "Idle_00") portraitSource = portrait;
        foreach (var document in UnityEngine.Object.FindObjectsByType<UIDocument>(FindObjectsSortMode.None))
        {
            document.visualTreeAsset = hud;
            var controller = document.GetComponent<UIController>();
            if (controller != null)
            {
                var controllerData = new SerializedObject(controller);
                controllerData.FindProperty("portraitSource").objectReferenceValue = portraitSource;
                controllerData.ApplyModifiedPropertiesWithoutUndo();
            }
            if (document.panelSettings != null)
            {
                document.panelSettings.scaleMode = PanelScaleMode.ScaleWithScreenSize;
                document.panelSettings.referenceResolution = new Vector2Int(1280, 720);
                document.panelSettings.match = 0.5f;
                EditorUtility.SetDirty(document.panelSettings);
            }
            EditorUtility.SetDirty(document);
            documents++;
        }
        if (documents == 0) throw new Exception("Active scene has no HUD document.");
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
        AssetDatabase.SaveAssets();
    }
}
