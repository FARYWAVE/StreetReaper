using System;
using System.IO;
using UnityEditor;
using UnityEngine;

public static class ArtLayout
{
    private const string Gameplay = "Assets/Prefabs/Gameplay/";
    private const string MarkPath = "Assets/Art/Sprites/PlatformMark.png";
    private const string LayoutName = "RouteLayout";
    private static readonly string[] Rooms = { "StartRoom", "Alley", "Rooftops", "Factory", "Ambush", "ExitRoom", "TerminalRoom" };
    private static readonly Color DarkTrim = new(.055f, .043f, .072f);
    private static readonly Color Rust = new(.98f, .51f, .24f);
    private static readonly Color Signal = new(.43f, .96f, .82f);

    private static Sprite _mark;
    private static Material _unlit;
    private static GameObject _gunner, _swarmer, _brute, _shard;

    [MenuItem("Tools/StreetReaper/Apply Room Layouts")]
    public static void Apply()
    {
        foreach (string name in new[] { "Background", "Midground", "Platforms", "Props", "Enemies", "Player", "Foreground", "Overlay" })
            if (SortingLayer.NameToID(name) == 0) throw new InvalidOperationException("Missing sorting layer: " + name);

        _gunner = RequirePrefab("Assets/Prefabs/ShooterAI.prefab");
        _swarmer = RequirePrefab(Gameplay + "Swarmer.prefab");
        _brute = RequirePrefab(Gameplay + "Brute.prefab");
        _shard = RequirePrefab(Gameplay + "SoulShard.prefab");
        _mark = LoadMark();
        _unlit = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Sprites/Materials/SpriteUnlit.mat");

        foreach (string path in Directory.GetFiles(Gameplay + "Props", "*.prefab"))
            EditPrefab(path.Replace('\\', '/'), root => SortOriginal(root.transform, null, false));

        foreach (string room in Rooms)
            EditPrefab(Gameplay + "Level/" + room + ".prefab", root => ConfigureRoom(root.transform, room));

        AssetDatabase.SaveAssets();
    }

    private static GameObject RequirePrefab(string path)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (prefab == null) throw new InvalidOperationException("Missing prefab: " + path);
        return prefab;
    }

    private static void EditPrefab(string path, Action<GameObject> edit)
    {
        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            edit(root);
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }

    private static void ConfigureRoom(Transform room, string roomName)
    {
        var layout = room.Find(LayoutName);
        if (layout == null && roomName != "TerminalRoom")
        {
            layout = CreateChild(room, LayoutName, Vector2.zero);
            var floor = room.Find("RooftopFloor").GetComponent<BoxCollider2D>();
            float floorTop = floor.transform.localPosition.y + floor.offset.y + floor.size.y * .5f;
            Edge(layout, 0f, floorTop, floor.size.x, Signal, 4);

            switch (roomName)
            {
                case "Alley":
                    RemoveLegacyEncounters(room);
                    Deck(layout, "Overlook", 4.65f, floorTop + 1.55f, 3.6f);
                    Spawn(layout, "AlleyAmbush", .95f, floorTop, .9f, _swarmer);
                    Spawn(layout, "AlleyOverwatch", 4.75f, floorTop + 1.55f, .75f, _gunner);
                    break;
                case "Rooftops":
                    RemoveLegacyEncounters(room);
                    Deck(layout, "WestStair", -6.5f, floorTop + 1.17f, 2.6f);
                    Deck(layout, "HangingBridge", -.1f, floorTop + 2.52f, 6.2f);
                    Deck(layout, "EastStair", 5.65f, floorTop + 1.17f, 2.7f);
                    Mark(layout, "WestSuspension", new Vector2(-2.85f, floorTop + 3.75f), new Vector2(.10f, 2.4f), DarkTrim, "Props", -2);
                    Mark(layout, "EastSuspension", new Vector2(2.65f, floorTop + 3.75f), new Vector2(.10f, 2.4f), DarkTrim, "Props", -2);
                    Reward(layout, new Vector2(-.65f, floorTop + 3.36f));
                    Spawn(layout, "BridgeGuard", 1.9f, floorTop + 2.52f, 1f, _gunner);
                    break;
                case "Factory":
                    RemoveLegacyEncounters(room);
                    Deck(layout, "MachineLedge", -.5f, floorTop + 1.6f, 5.1f);
                    Deck(layout, "LoadingStep", 5.9f, floorTop + 1.1f, 2.7f);
                    Spawn(layout, "FactoryOverwatch", -.35f, floorTop + 1.6f, 1f, _gunner);
                    Spawn(layout, "FactoryRunner", 3.55f, floorTop, 1f, _swarmer);
                    Spawn(layout, "FactoryHeavy", 8.2f, floorTop, .6f, _brute, _swarmer);
                    break;
                case "Ambush":
                    RemoveLegacyEncounters(room);
                    Deck(layout, "LeftFiringDeck", -3.15f, floorTop + 1.65f, 3.9f);
                    Deck(layout, "RightFiringDeck", 4.7f, floorTop + 1.88f, 4.15f);
                    Spawn(layout, "LeftOverwatch", -3.45f, floorTop + 1.65f, .9f, _gunner);
                    Spawn(layout, "CenterRunner", .2f, floorTop, 1f, _swarmer);
                    Spawn(layout, "RightOverwatch", 5.5f, floorTop + 1.88f, .8f, _gunner);
                    break;
            }
        }

        switch (roomName)
        {
            case "Alley": ConfigureSlideRoute(room, layout, -4.2f, 5.2f, "AlleyOverwatch", "LightSign"); break;
            case "Factory": ConfigureSlideRoute(room, layout, -5.9f, 5.2f, "FactoryOverwatch", "Terminal"); break;
            case "Ambush": ConfigureSlideRoute(room, layout, -7.3f, 3.8f, "LeftOverwatch", "BurningBarrel"); break;
        }
        SortOriginal(room, layout, roomName != "TerminalRoom");
    }

    private static void ConfigureSlideRoute(Transform room, Transform layout, float center, float width, string overwatchName, string propName)
    {
        for (int i = layout.childCount - 1; i >= 0; i--)
        {
            Transform child = layout.GetChild(i);
            if (child.name == "SlidePipe") UnityEngine.Object.DestroyImmediate(child.gameObject);
        }
        var floor = room.Find("RooftopFloor").GetComponent<BoxCollider2D>();
        float floorTop = floor.transform.localPosition.y + floor.offset.y + floor.size.y * .5f;
        if (layout.Find("SlideCover") == null) Pipe(layout, center, floorTop + .92f, width);
        if (layout.Find("CoverCable") == null)
        {
            Mark(layout, "CoverCable", new Vector2(center, floorTop + 3.3f), new Vector2(width, .06f), DarkTrim, "Props", -4);
            var prop = (GameObject)PrefabUtility.InstantiatePrefab(RequirePrefab(Gameplay + "Props/" + propName + ".prefab"), layout);
            prop.name = "CoverProp";
            prop.transform.localPosition = new Vector3(center - width * .4f, floorTop + 1.4f, 0f);
            prop.transform.localScale = Vector3.one * .48f;
            foreach (var renderer in prop.GetComponentsInChildren<SpriteRenderer>(true)) renderer.sortingLayerName = "Props";
        }
        var overwatch = layout.Find(overwatchName);
        if (overwatch != null)
        {
            var data = new SerializedObject(overwatch.GetComponent<EnemySpawnPoint>());
            data.FindProperty("spawnChance").floatValue = 1f;
            data.ApplyModifiedPropertiesWithoutUndo();
        }
    }

    private static void RemoveLegacyEncounters(Transform room)
    {
        for (int i = room.childCount - 1; i >= 0; i--)
        {
            Transform child = room.GetChild(i);
            if (child.name == "JumpPlatform" || child.GetComponent<EnemySpawnPoint>() != null)
                UnityEngine.Object.DestroyImmediate(child.gameObject);
        }
    }

    private static void SortOriginal(Transform root, Transform layout, bool tint)
    {
        foreach (var renderer in root.GetComponentsInChildren<SpriteRenderer>(true))
        {
            var target = renderer.transform;
            if (layout != null && target.IsChildOf(layout)) continue;
            if (target.GetComponentInParent<HealthComponent>(true) != null || target.GetComponentInParent<SoulShard>(true) != null) continue;

            switch (target.name)
            {
                case "Skyline": case "Tower": case "Antenna":
                    renderer.sortingLayerName = "Background";
                    if (tint) renderer.color = new Color(.48f, .50f, .62f, renderer.color.a);
                    if (tint && target.name != "Antenna") renderer.enabled = false;
                    break;
                case "Wall": case "Window": case "Door": case "Pipe": case "AirConditioner":
                    renderer.sortingLayerName = "Midground";
                    if (tint) renderer.color = new Color(.68f, .64f, .71f, renderer.color.a);
                    break;
                case "Ledge": case "PlatformLeft": case "PlatformMiddle": case "PlatformRight":
                    renderer.sortingLayerName = target.parent != null && target.parent.name == "RooftopFloor" || renderer.sortingOrder >= 0
                        ? "Platforms" : "Background";
                    if (tint && renderer.sortingLayerName == "Background") renderer.color = new Color(.63f, .57f, .61f, renderer.color.a);
                    break;
                default:
                    renderer.sortingLayerName = "Props";
                    break;
            }
        }
    }

    private static void Pipe(Transform layout, float x, float underside, float width)
    {
        const float depth = .48f;
        var pipe = CreateChild(layout, "SlideCover", new Vector2(x, underside));
        pipe.gameObject.layer = LayerMask.NameToLayer("Obstacle");
        pipe.gameObject.tag = "Ground";
        var collider = pipe.gameObject.AddComponent<BoxCollider2D>();
        collider.sharedMaterial = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>("Assets/Materials/NoFriction.physicsMaterial2D");
        collider.size = new Vector2(width, depth);
        collider.offset = new Vector2(0f, depth * .5f);
        var body = AssetBuilder.RouteTile(pipe, 3, collider.offset, collider.size, 1);
        body.sortingLayerName = "Platforms";
        body.color = new Color(.89f, .72f, .65f);
        Mark(pipe, "UnderPipeTrim", new Vector2(0f, .055f), new Vector2(width, .11f), DarkTrim, "Platforms", 3);
        for (int i = 0; i < 3; i++)
            Mark(pipe, "CrouchSignal", new Vector2(-width * .5f + .27f + i * .22f, .09f), new Vector2(.14f, .10f), Rust, "Platforms", 4);
    }

    private static void Deck(Transform layout, string name, float x, float top, float width)
    {
        const float depth = .38f;
        var deck = CreateChild(layout, name, new Vector2(x, top));
        deck.gameObject.layer = LayerMask.NameToLayer("Ground");
        deck.gameObject.tag = "Ground";
        var collider = deck.gameObject.AddComponent<BoxCollider2D>();
        collider.size = new Vector2(width, depth);
        collider.offset = new Vector2(0f, -depth * .5f);

        int pieces = Mathf.CeilToInt(width / 2.4f);
        float pieceWidth = width / pieces;
        for (int i = 0; i < pieces; i++)
        {
            var center = new Vector2(-width * .5f + pieceWidth * (i + .5f), -depth * .5f);
            AssetBuilder.RouteTile(deck, 3, center, new Vector2(pieceWidth + .01f, depth), 1).sortingLayerName = "Platforms";
        }
        Edge(deck, 0f, 0f, width, Rust, 2);
    }

    private static void Edge(Transform parent, float x, float y, float width, Color light, int count)
    {
        Mark(parent, "TopContour", new Vector2(x, y - .045f), new Vector2(width, .09f), DarkTrim, "Platforms", 3);
        for (int i = 0; i < count; i++)
        {
            float localX = x - width * .5f + width / count * (i + .5f);
            Mark(parent, "EdgeSignal", new Vector2(localX, y - .09f), new Vector2(.25f, .063f), light, "Platforms", 4);
        }
    }

    private static void Spawn(Transform layout, string name, float x, float top, float chance, params GameObject[] pool)
    {
        var marker = CreateChild(layout, name, new Vector2(x, top + 1.05f)).gameObject.AddComponent<EnemySpawnPoint>();
        var data = new SerializedObject(marker);
        var property = data.FindProperty("enemyPool");
        property.arraySize = pool.Length;
        for (int i = 0; i < pool.Length; i++) property.GetArrayElementAtIndex(i).objectReferenceValue = pool[i];
        data.FindProperty("spawnChance").floatValue = chance;
        data.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void Reward(Transform layout, Vector2 position)
    {
        var reward = CreateChild(layout, "HighRouteReward", position);
        var rewardLogic = reward.gameObject.AddComponent<RouteReward>();
        var collider = reward.GetComponent<BoxCollider2D>();
        collider.size = new Vector2(1.15f, .8f);
        collider.isTrigger = true;
        var data = new SerializedObject(rewardLogic);
        data.FindProperty("shardPrefab").objectReferenceValue = _shard.GetComponent<SoulShard>();
        data.ApplyModifiedPropertiesWithoutUndo();

        var gem = Mark(reward, "SoulBeacon", Vector2.zero, new Vector2(.58f, .58f), Color.white, "Props", 8);
        gem.sprite = _shard.GetComponentInChildren<SpriteRenderer>().sprite;
        gem.transform.localScale = Vector3.one * 1.16f;
        Mark(reward, "BeaconBase", new Vector2(0f, -.38f), new Vector2(.94f, .14f), DarkTrim, "Props", 7);
        Mark(reward, "BeaconSignal", new Vector2(0f, -.33f), new Vector2(.48f, .064f), Signal, "Props", 8);
    }

    private static Transform CreateChild(Transform parent, string name, Vector2 position)
    {
        Transform child = new GameObject(name).transform;
        child.SetParent(parent, false);
        child.localPosition = position;
        return child;
    }

    private static SpriteRenderer Mark(Transform parent, string name, Vector2 position, Vector2 size, Color color, string layer, int order)
    {
        Transform mark = CreateChild(parent, name, position);
        mark.localScale = new Vector3(size.x, size.y, 1f);
        var renderer = mark.gameObject.AddComponent<SpriteRenderer>();
        renderer.sprite = _mark;
        if (_unlit != null) renderer.sharedMaterial = _unlit;
        renderer.color = color;
        renderer.sortingLayerName = layer;
        renderer.sortingOrder = order;
        return renderer;
    }

    private static Sprite LoadMark()
    {
        var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(MarkPath);
        if (sprite != null) return sprite;

        var texture = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        texture.SetPixel(0, 0, Color.white);
        texture.Apply();
        File.WriteAllBytes(MarkPath, texture.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(texture);
        AssetDatabase.ImportAsset(MarkPath, ImportAssetOptions.ForceSynchronousImport);
        var importer = (TextureImporter)AssetImporter.GetAtPath(MarkPath);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = 1;
        var settings = new TextureImporterSettings();
        importer.ReadTextureSettings(settings);
        settings.spriteMeshType = SpriteMeshType.FullRect;
        importer.SetTextureSettings(settings);
        importer.mipmapEnabled = false;
        importer.filterMode = FilterMode.Point;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(MarkPath);
    }
}
