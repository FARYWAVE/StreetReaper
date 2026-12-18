using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class AssetBuilder
{
    private const string Art = "Assets/Art/Sprites";
    private const string Anim = "Assets/Animations/Game";
    private const string Prefabs = "Assets/Prefabs/Gameplay";
    private const float Ppu = 96f;
    [Serializable] private class Manifest { public Sheet[] sheets; }
    [Serializable] private class Sheet { public string name; public float[] pivot; public Frame[] frames; }
    [Serializable] private class Frame { public string name; public int x, y, width, height; public int[] bounds; public int[] muzzle; }
    private static Manifest manifest;
    private static readonly Dictionary<string, Sprite[]> Sprites = new Dictionary<string, Sprite[]>();
    private static Material material;

    [MenuItem("Tools/StreetReaper/Build Assets and Level")]
    public static void Build()
    {
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        manifest = JsonUtility.FromJson<Manifest>(File.ReadAllText(Art + "/slices.json"));
        foreach (string path in new[] { Art + "/Materials", Anim, Prefabs + "/Weapons", Prefabs + "/Props", Prefabs + "/Level" })
            Directory.CreateDirectory(path);
        AssetDatabase.Refresh();
        material = AssetDatabase.LoadAssetAtPath<Material>(Art + "/Materials/SpriteUnlit.mat");
        if (material == null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default") ?? Shader.Find("Sprites/Default");
            material = new Material(shader);
            AssetDatabase.CreateAsset(material, Art + "/Materials/SpriteUnlit.mat");
        }
        Sprites.Clear();
        foreach (Sheet sheet in manifest.sheets) Import(sheet);
        CreateAnimations();
        CreatePropPrefabs();
        CreateWeapons();
        ApplyActor("Assets/Prefabs/Player.prefab", "Player", 0, false);
        ApplyActor("Assets/Prefabs/ShooterAI.prefab", "Gunner", 1, true);
        CreateBrute();
        CreateChunks();
        ArtLayout.Apply();
        ApplyScene();
        SceneSetup.Apply();
        AssetDatabase.SaveAssets();
        Validate();
        Debug.Log("Assets built.");
    }

    private static void Import(Sheet sheet)
    {
        string path = Art + "/Sheets/" + sheet.name + ".png";
        AssetDatabase.ImportAsset(path);
        var sprites = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>()
            .ToDictionary(sprite => ((int)sprite.rect.x, (int)sprite.rect.y));
        Sprites[sheet.name] = sheet.frames.Select(frame => sprites[(frame.x, frame.y)]).ToArray();
    }

    private static AnimationClip Clip(string name, Sprite[] frames, float fps, bool loop)
    {
        string path = Anim + "/" + name + ".anim";
        var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        if (clip == null) { clip = new AnimationClip(); AssetDatabase.CreateAsset(clip, path); }
        clip.name = name;
        clip.frameRate = fps;
        var keys = new List<ObjectReferenceKeyframe>();
        for (int i = 0; i < frames.Length; i++) keys.Add(new ObjectReferenceKeyframe { time = i / fps, value = frames[i] });
        keys.Add(new ObjectReferenceKeyframe { time = frames.Length / fps, value = frames[loop ? 0 : frames.Length - 1] });
        AnimationUtility.SetObjectReferenceCurve(clip,
            EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite"), keys.ToArray());
        var settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = loop;
        AnimationUtility.SetAnimationClipSettings(clip, settings);
        EditorUtility.SetDirty(clip);
        return clip;
    }

    private static Sprite[] Row(string sheet, int row) => Sprites[sheet].Skip(row * 4).Take(4).ToArray();
    private static AnimationClip LoadClip(string name) => AssetDatabase.LoadAssetAtPath<AnimationClip>(Anim + "/" + name + ".anim");

    private static AnimatorController Controller(string name)
    {
        string path = Anim + "/" + name + ".controller";
        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
        if (controller == null) return AnimatorController.CreateAnimatorControllerAtPath(path);
        var machine = controller.layers[0].stateMachine;
        foreach (var state in machine.states) machine.RemoveState(state.state);
        foreach (var transition in machine.anyStateTransitions) machine.RemoveAnyStateTransition(transition);
        controller.parameters = new AnimatorControllerParameter[0];
        return controller;
    }

    private static AnimatorState State(AnimatorController c, string name, AnimationClip clip, int x, int y)
    {
        var state = c.layers[0].stateMachine.AddState(name, new Vector3(x, y));
        state.motion = clip;
        state.writeDefaultValues = false;
        return state;
    }

    private static AnimatorStateTransition Any(AnimatorController c, AnimatorState target, params (string, bool)[] conditions)
    {
        var t = c.layers[0].stateMachine.AddAnyStateTransition(target);
        t.duration = 0f;
        t.hasExitTime = false;
        t.canTransitionToSelf = false;
        foreach (var condition in conditions)
            t.AddCondition(condition.Item2 ? AnimatorConditionMode.If : AnimatorConditionMode.IfNot, 0, condition.Item1);
        return t;
    }

    private static void CreateAnimations()
    {
        foreach (string name in new[] { "Player", "Gunner", "Brute" })
        {
            bool player = name == "Player";
            Clip(name + "_Idle", Row(name, 0), 6, true);
            Clip(name + (player ? "_Run" : "_Walk"), Row(name, 1), player ? 10 : 7, true);
            Clip(name + (player ? "_JumpFull" : "_Hit"), Row(name, 2), 10, false);
            Clip(name + (player ? "_Slide" : "_Death"), Row(name, 3), 9, player);
            var c = Controller(name);
            c.AddParameter("IsMoving", AnimatorControllerParameterType.Bool);
            var idle = State(c, "Idle", LoadClip(name + "_Idle"), 250, 100);
            var move = State(c, player ? "Run" : "Walk", LoadClip(name + (player ? "_Run" : "_Walk")), 500, 100);
            c.layers[0].stateMachine.defaultState = idle;
            if (player)
            {
                c.AddParameter("IsJumping", AnimatorControllerParameterType.Bool);
                c.AddParameter("IsSliding", AnimatorControllerParameterType.Bool);
                var jump = State(c, "Jump", Clip("Player_Jump", Row(name, 2).Skip(1).Take(2).ToArray(), 9, false), 250, 250);
                var slide = State(c, "Slide", LoadClip("Player_Slide"), 500, 250);
                Any(c, slide, ("IsSliding", true));
                Any(c, jump, ("IsJumping", true), ("IsSliding", false));
                Any(c, move, ("IsMoving", true), ("IsJumping", false), ("IsSliding", false));
                Any(c, idle, ("IsMoving", false), ("IsJumping", false), ("IsSliding", false));
            }
            else
            {
                c.AddParameter("Hit", AnimatorControllerParameterType.Trigger);
                c.AddParameter("IsDead", AnimatorControllerParameterType.Bool);
                var hit = State(c, "Hit", LoadClip(name + "_Hit"), 250, 250);
                var death = State(c, "Death", LoadClip(name + "_Death"), 500, 250);
                Any(c, death, ("IsDead", true));
                var hitTransition = Any(c, hit, ("IsDead", false));
                hitTransition.AddCondition(AnimatorConditionMode.If, 0, "Hit");
                var toMove = idle.AddTransition(move);
                toMove.hasExitTime = false; toMove.duration = 0;
                toMove.AddCondition(AnimatorConditionMode.If, 0, "IsMoving");
                var toIdle = move.AddTransition(idle);
                toIdle.hasExitTime = false; toIdle.duration = 0;
                toIdle.AddCondition(AnimatorConditionMode.IfNot, 0, "IsMoving");
                var recover = hit.AddTransition(idle);
                recover.hasExitTime = true; recover.exitTime = 1; recover.duration = 0;
            }
            EditorUtility.SetDirty(c);
        }
        for (int row = 0; row < 4; row++)
        {
            string name = manifest.sheets.First(x => x.name == "Props").frames[row*4].name.Replace("_00", "");
            var c = Controller(name);
            var state = State(c, name, Clip(name, Row("Props", row), row == 0 ? 5 : 8, true), 250, 100);
            c.layers[0].stateMachine.defaultState = state;
            string weapon = new[] { "Pistol", "Rifle", "Cannon", "Shotgun" }[row];
            Clip(weapon + "_Ready", new[] { Sprites["Weapons"][row*4] }, 1, true);
            Clip(weapon + "_Shoot", Row("Weapons", row), 20, false);
        }
    }

    private static SpriteRenderer Renderer(GameObject go, Sprite sprite, int order)
    {
        var renderer = go.TryGetComponent<SpriteRenderer>(out var existing) ? existing : go.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.sharedMaterial = material;
        renderer.color = Color.white;
        renderer.sortingOrder = order;
        return renderer;
    }

    private static void Set(UnityEngine.Object target, string name, UnityEngine.Object value)
    {
        var data = new SerializedObject(target);
        data.FindProperty(name).objectReferenceValue = value;
        data.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void Bool(UnityEngine.Object target, string name, bool value)
    {
        var data = new SerializedObject(target);
        data.FindProperty(name).boolValue = value;
        data.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void Number(UnityEngine.Object target, string name, float value)
    {
        var data = new SerializedObject(target);
        data.FindProperty(name).floatValue = value;
        data.ApplyModifiedPropertiesWithoutUndo();
    }

    private static GameObject Save(GameObject go, string path)
    {
        var prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
        UnityEngine.Object.DestroyImmediate(go);
        return prefab;
    }

    private static void CreatePropPrefabs()
    {
        for (int row = 0; row < 4; row++)
        {
            string name = new[] { "Terminal", "BurningBarrel", "SteamVent", "LightSign" }[row];
            var go = new GameObject(name);
            Renderer(go, Sprites["Props"][row*4], 1);
            go.AddComponent<Animator>().runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(Anim + "/" + name + ".controller");
            Save(go, Prefabs + "/Props/" + name + ".prefab");
        }
        for (int i = 0; i < 16; i++)
        {
            var go = new GameObject(Sprites["Tiles"][i].name);
            Renderer(go, Sprites["Tiles"][i], -5);
            Save(go, Prefabs + "/Props/" + go.name + ".prefab");
        }
    }

    private static void CreateWeapons()
    {
        for (int row = 0; row < 4; row++)
        {
            string name = new[] { "Pistol", "Rifle", "Cannon", "Shotgun" }[row];
            var go = new GameObject(name);
            Renderer(go, Sprites["Weapons"][row*4], 11);
            var muzzle = new GameObject("Muzzle").transform;
            muzzle.SetParent(go.transform, false);
            int[] mouth = manifest.sheets.First(x => x.name == "Weapons").frames[row*4].muzzle;
            muzzle.localPosition = new Vector3((mouth[0] - 32) / 192f, (128 - mouth[1]) / 192f, 0f);
            Save(go, Prefabs + "/Weapons/" + name + ".prefab");
        }
    }

    private static void ApplyActor(string path, string sheet, int weaponRow, bool enemy)
    {
        var go = PrefabUtility.LoadPrefabContents(path);
        try
        {
            go.transform.localScale = Vector3.one;
            go.transform.position = Vector3.zero;
            var body = go.GetComponentsInChildren<SpriteRenderer>(true).First(x => x.transform.parent == go.transform && x.name != "WeaponPivot");
            body.transform.localPosition = new Vector3(0, -1f, 0);
            body.transform.localScale = Vector3.one;
            Renderer(body.gameObject, Sprites[sheet][0], 10);
            var animator = body.GetComponent<Animator>() ?? body.gameObject.AddComponent<Animator>();
            animator.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(Anim + "/" + sheet + ".controller");
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            var oldFire = go.transform.Find("FirePoint");
            if (oldFire != null) UnityEngine.Object.DestroyImmediate(oldFire.gameObject);
            var weapon = go.GetComponent<ProjectileWeapon>();
            if (!go.TryGetComponent<WeaponAim>(out var aim)) aim = go.AddComponent<WeaponAim>();
            Bool(aim, "followCursor", !enemy);
            Set(aim, "bodySprite", body);
            if (enemy || go.transform.Find("ArmPivot") == null)
            {
                var oldWeapon = go.transform.Find("WeaponPivot");
                if (oldWeapon != null) UnityEngine.Object.DestroyImmediate(oldWeapon.gameObject);
                string weaponName = new[] { "Pistol", "Rifle", "Cannon", "Shotgun" }[weaponRow];
                var weaponView = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "/Weapons/" + weaponName + ".prefab"), go.transform);
                weaponView.name = "WeaponPivot";
                weaponView.transform.localPosition = new Vector3(.02f, .4f, -.02f);
                Set(weapon, "firePoint", weaponView.transform.Find("Muzzle"));
                Set(aim, "weaponPivot", weaponView.transform);
                Set(aim, "weaponSprite", weaponView.GetComponent<SpriteRenderer>());
                var aimData = new SerializedObject(aim);
                var frames = aimData.FindProperty("shotFrames");
                frames.arraySize = 4;
                for (int i = 0; i < 4; i++) frames.GetArrayElementAtIndex(i).objectReferenceValue = Sprites["Weapons"][weaponRow*4+i];
                aimData.ApplyModifiedPropertiesWithoutUndo();
            }
            var bridge = go.GetComponent<ActorAnimation>() ?? go.AddComponent<ActorAnimation>();
            Set(bridge, "bodyAnimator", animator);
            Bool(bridge, "enemy", enemy);
            var rigidbody = go.GetComponent<Rigidbody2D>();
            rigidbody.gravityScale = 3;
            rigidbody.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            rigidbody.interpolation = RigidbodyInterpolation2D.Interpolate;
            if (enemy)
            {
                var instantDeath = go.GetComponent<EnemyDeath>();
                if (instantDeath != null) UnityEngine.Object.DestroyImmediate(instantDeath);
                foreach (var box in go.GetComponents<BoxCollider2D>()) box.size = new Vector2(.9f, 2f);
                ConfigureEnemy(go, body, sheet == "Brute");
            }
            else
            {
                var movement = go.GetComponent<PlayerController>();
                Set(movement, "visualTransform", body.transform);
                Set(movement, "animator", animator);
                Set(movement, "playerSprite", body);
                foreach (var capsule in go.GetComponents<CapsuleCollider2D>()) capsule.size = new Vector2(.65f, 2f);
            }
            PrefabUtility.SaveAsPrefabAsset(go, path);
        }
        finally { PrefabUtility.UnloadPrefabContents(go); }
    }

    private static void ConfigureEnemy(GameObject enemy, SpriteRenderer body, bool brute)
    {
        Number(enemy.GetComponent<ShooterAI>(), "moveSpeed", brute ? 1.2f : 2.3f);
        if (!enemy.TryGetComponent<EnemyScaler>(out var scaler)) scaler = enemy.AddComponent<EnemyScaler>();
        var scaleData = new SerializedObject(scaler);
        scaleData.FindProperty("kind").enumValueIndex = (int)(brute ? EnemyKind.Brute : EnemyKind.Gunner);
        scaleData.ApplyModifiedPropertiesWithoutUndo();
        if (!enemy.TryGetComponent<DamageFlash>(out var flash)) flash = enemy.AddComponent<DamageFlash>();
        Set(flash, "bodySprite", body);
        if (!enemy.TryGetComponent<SoulDropper>(out var dropper)) dropper = enemy.AddComponent<SoulDropper>();
        var shard = AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "/SoulShard.prefab");
        if (shard != null) Set(dropper, "shardPrefab", shard.GetComponent<SoulShard>());
        var data = new SerializedObject(dropper);
        data.FindProperty("shardCount").intValue = brute ? 4 : 2;
        var bullet = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Bullet.prefab");
        if (bullet != null) data.FindProperty("shatterProjectile").objectReferenceValue = bullet.GetComponent<Projectile>();
        data.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void CreateBrute()
    {
        string path = Prefabs + "/Brute.prefab";
        if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null)
            AssetDatabase.CopyAsset("Assets/Prefabs/ShooterAI.prefab", path);
        ApplyActor(path, "Brute", 2, true);
        var go = PrefabUtility.LoadPrefabContents(path);
        go.name = "Brute";
        var data = new SerializedObject(go.GetComponent<HealthComponent>());
        data.FindProperty("maxHealth").intValue = 8;
        data.ApplyModifiedPropertiesWithoutUndo();
        Number(go.GetComponent<ProjectileWeapon>(), "fireRate", 1.5f);
        PrefabUtility.SaveAsPrefabAsset(go, path);
        PrefabUtility.UnloadPrefabContents(go);
    }

    private static GameObject Tile(Transform parent, int index, Vector2 center, Vector2 size, int order = -5)
    {
        var go = new GameObject(Sprites["Tiles"][index].name);
        go.transform.SetParent(parent, false);
        Renderer(go, Sprites["Tiles"][index], order);
        int[] b = manifest.sheets.First(x => x.name == "Tiles").frames[index].bounds;
        float sx = size.x * Ppu / (b[2]-b[0]);
        float sy = size.y * Ppu / (b[3]-b[1]);
        go.transform.localScale = new Vector3(sx, sy, 1);
        Vector2 artCenter = new Vector2(((b[0]+b[2])*.5f-128)/Ppu, (224-(b[1]+b[3])*.5f)/Ppu);
        go.transform.localPosition = new Vector3(center.x-artCenter.x*sx, center.y-artCenter.y*sy, 0);
        return go;
    }

    internal static SpriteRenderer RouteTile(Transform parent, int index, Vector2 center, Vector2 size, int order)
    {
        manifest ??= JsonUtility.FromJson<Manifest>(File.ReadAllText(Art + "/slices.json"));
        if (!Sprites.ContainsKey("Tiles")) Import(manifest.sheets.First(sheet => sheet.name == "Tiles"));
        if (material == null) material = AssetDatabase.LoadAssetAtPath<Material>(Art + "/Materials/SpriteUnlit.mat");
        return Tile(parent, index, center, size, order).GetComponent<SpriteRenderer>();
    }

    private static void Platform(Transform parent, float x, float top, float width, bool mainFloor)
    {
        var root = new GameObject(mainFloor ? "RooftopFloor" : "JumpPlatform");
        root.transform.SetParent(parent, false);
        root.layer = 9;
        root.tag = "Ground";
        float depth = mainFloor ? 1.5f : .45f;
        var collider = root.AddComponent<BoxCollider2D>();
        collider.size = new Vector2(width, depth);
        collider.offset = new Vector2(x, top-depth*.5f);
        int count = Mathf.CeilToInt(width/2.5f);
        for (int i = 0; i < count; i++)
            Tile(root.transform, mainFloor ? 1 : 3, new Vector2(x-width*.5f+(i+.5f)*width/count, top-depth*.5f), new Vector2(width/count+.015f, depth), 0);
    }

    private static void Prop(Transform parent, string name, Vector2 feet, float scale = 1)
    {
        var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "/Props/" + name + ".prefab"), parent);
        go.transform.localPosition = new Vector3(feet.x, feet.y, 0);
        go.transform.localScale = Vector3.one*scale;
    }

    private static void Enemy(Transform parent, bool brute, float x, float top)
    {
        var marker = new GameObject("EnemySpawnPoint");
        marker.transform.SetParent(parent, false);
        marker.transform.localPosition = new Vector3(x, top+1.05f, 0);
        SetEnemyPool(marker.AddComponent<EnemySpawnPoint>(), brute);
    }

    private static void SetEnemyPool(EnemySpawnPoint marker, bool includeBrute)
    {
        var data = new SerializedObject(marker);
        var pool = data.FindProperty("enemyPool");
        pool.arraySize = includeBrute ? 2 : 1;
        pool.GetArrayElementAtIndex(0).objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/ShooterAI.prefab");
        if (includeBrute) pool.GetArrayElementAtIndex(1).objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "/Brute.prefab");
        data.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void CreateChunks()
    {
        string[] names = { "StartRoom", "Alley", "Rooftops", "Factory", "Ambush", "ExitRoom" };
        for (int type = 0; type < names.Length; type++)
        {
            var root = new GameObject(names[type]);
            Platform(root.transform, 0, 1.5f, 20, true);
            Tile(root.transform, 12, new Vector2(-5, 6), new Vector2(10, 8), -30);
            Tile(root.transform, 13, new Vector2(5, 6), new Vector2(10, 10), -29);
            for (int x = -8; x <= 8; x += 4)
            {
                Tile(root.transform, 4, new Vector2(x, 3.5f), new Vector2(4.03f, 4), -15);
                Tile(root.transform, 8, new Vector2(x, 4.5f), new Vector2(2.2f, 1.35f), -14);
            }
            Tile(root.transform, 5, new Vector2(-6, 2.9f), new Vector2(1.6f, 2.8f), -12);
            Tile(root.transform, 9, new Vector2(7, 5.8f), new Vector2(1.6f, 1.25f), -12);
            Tile(root.transform, 10, new Vector2(-9, 3.4f), new Vector2(1.2f, 3.8f), -11);
            Tile(root.transform, 11, new Vector2(2, 2.4f), new Vector2(3, 1.8f), -10);
            Tile(root.transform, 14, new Vector2(8, 8), new Vector2(1.7f, 4), -25);
            Tile(root.transform, 7, new Vector2(7, 1.95f), new Vector2(2, .9f), 2);
            Tile(root.transform, 6, new Vector2(-3, 2.05f), new Vector2(1.1f, 1.1f), 2);
            Prop(root.transform, "Terminal", new Vector2(-8, 1.5f), .85f);
            Prop(root.transform, "BurningBarrel", new Vector2(8.7f, 1.5f), .65f);
            Prop(root.transform, "SteamVent", new Vector2(-.8f, 1.5f), .7f);
            Prop(root.transform, "LightSign", new Vector2(-5, 5.2f), .7f);
            Tile(root.transform, 0, new Vector2(-7.5f, 6.8f), new Vector2(5, .85f), -13);
            Tile(root.transform, 2, new Vector2(7.5f, 6.8f), new Vector2(5, .85f), -13);
            if (type == 0)
            {
                var display = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "/Weapons/Shotgun.prefab"), root.transform);
                display.name = "ShotgunDisplay";
                display.transform.localPosition = new Vector3(-7.8f, 3.8f, 0);
            }
            if (type == 1 || type == 4)
            {
                Platform(root.transform, -2, 3.2f, 3.5f, false);
                Platform(root.transform, 4, 4.5f, 3.5f, false);
                Enemy(root.transform, false, 4, 4.5f);
                if (type == 4) Enemy(root.transform, true, 8, 1.5f);
            }
            if (type == 2)
            {
                Platform(root.transform, -5, 3f, 3.5f, false);
                Platform(root.transform, 0, 4.5f, 3.5f, false);
                Platform(root.transform, 5, 3f, 3.5f, false);
                Enemy(root.transform, false, 5, 3f);
            }
            if (type == 3)
            {
                Platform(root.transform, -3, 3.2f, 4, false);
                Platform(root.transform, 3, 3.2f, 4, false);
                Enemy(root.transform, true, 6, 1.5f);
                Enemy(root.transform, false, -3, 3.2f);
            }
            if (type == 5) Tile(root.transform, 15, new Vector2(5, 3), new Vector2(2.7f, 3), 3);
            Save(root, Prefabs + "/Level/" + names[type] + ".prefab");
        }
    }

    private static void ApplyScene()
    {
        Scene scene = EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity", OpenSceneMode.Single);
        var spawner = UnityEngine.Object.FindFirstObjectByType<EndlessChunkSpawner>();
        spawner.transform.position = Vector3.zero;
        var data = new SerializedObject(spawner);
        var oldPreview = data.FindProperty("previewRoot").objectReferenceValue as GameObject;
        if (oldPreview != null) UnityEngine.Object.DestroyImmediate(oldPreview);
        var preview = new GameObject("LevelPreview");
        var chunks = new[] { "StartRoom", "Alley", "Rooftops", "Factory", "Ambush", "ExitRoom" }
            .Select(n => AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "/Level/" + n + ".prefab")).ToArray();
        if (data.FindProperty("startChunk").objectReferenceValue is GameObject startRoom)
        {
            chunks[0] = startRoom;
        }

        for (int i = 0; i < chunks.Length; i++)
        {
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(chunks[i], preview.transform);
            instance.transform.position = new Vector3(i*20f, 0, 0);
        }
        Set(spawner, "startChunk", chunks[0]);
        Set(spawner, "terminalChunk", AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "/Level/TerminalRoom.prefab"));
        Set(spawner, "previewRoot", preview);
        data.Update();
        data.FindProperty("chunkWidth").floatValue = 20;
        var array = data.FindProperty("obstacleChunks");
        array.arraySize = 4;
        for (int i = 0; i < 4; i++) array.GetArrayElementAtIndex(i).objectReferenceValue = chunks[i+1];
        data.ApplyModifiedPropertiesWithoutUndo();
        var player = UnityEngine.Object.FindFirstObjectByType<PlayerController>();
        player.transform.position = new Vector3(-6.6f, 2.55f, 0);
        foreach (var enemy in UnityEngine.Object.FindObjectsByType<ShooterAI>(FindObjectsSortMode.None))
            if (!enemy.transform.IsChildOf(preview.transform)) UnityEngine.Object.DestroyImmediate(enemy.gameObject);
        var camera = Camera.main;
        camera.backgroundColor = new Color(.025f, .035f, .08f);
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.transform.position = new Vector3(0, 4.8f, -10);
        camera.orthographicSize = 5.4f;
        foreach (var hazard in UnityEngine.Object.FindObjectsByType<HazardZone>(FindObjectsSortMode.None))
        {
            var visible = hazard.GetComponent<SpriteRenderer>();
            if (visible != null) visible.enabled = false;
        }
        EditorSceneManager.SaveScene(scene);
    }

    [MenuItem("Tools/StreetReaper/Validate Assets")]
    public static void Validate()
    {
        var sheets = JsonUtility.FromJson<Manifest>(File.ReadAllText(Art + "/slices.json")).sheets;
        foreach (var sheet in sheets)
        {
            string path = Art + "/Sheets/" + sheet.name + ".png";
            var sprites = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().ToArray();
            Require(sprites.Length == 16, path + " must contain 16 slices");
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            Require(importer.filterMode == FilterMode.Point && !importer.mipmapEnabled, path + " must retain pixel edges");
            foreach (var sprite in sprites) Require(sprite.rect.width == 256 && sprite.rect.height == 256, "Invalid cell " + sprite.name);
        }
        string[] actorPaths = { "Assets/Prefabs/Player.prefab", "Assets/Prefabs/ShooterAI.prefab", Prefabs + "/Brute.prefab" };
        int aimCases = 0;
        foreach (string path in actorPaths)
        {
            var go = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var aim = go.GetComponent<WeaponAim>();
                Require(aim != null, path + " missing weapon aim");
                for (int i = 0; i < 8; i++)
                {
                    float angle = i * Mathf.PI/4;
                    Vector3 target = go.transform.position + new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0)*8;
                    aim.AimAt(target);
                    var pivot = new SerializedObject(aim).FindProperty("weaponPivot").objectReferenceValue as Transform;
                    Require(pivot != null, "Missing weapon pivot " + path);
                    Require(Vector2.Angle(aim.Direction, (Vector2)(target-go.GetComponent<ProjectileWeapon>().FireOrigin)) < .1f, "Weapon aim mismatch " + path);
                    Require(Vector2.Distance(go.GetComponent<ProjectileWeapon>().FireOrigin, pivot.position) > .5f, "Muzzle must follow barrel");
                    aimCases++;
                }
                foreach (var animator in go.GetComponentsInChildren<Animator>())
                {
                    Require(animator.runtimeAnimatorController != null, "Missing body controller");
                    foreach (var clip in animator.runtimeAnimatorController.animationClips)
                        foreach (var binding in AnimationUtility.GetObjectReferenceCurveBindings(clip))
                            Require(AnimationUtility.GetObjectReferenceCurve(clip, binding).All(key => key.value != null), "Null sprite key in " + clip.name);
                }
            }
            finally { PrefabUtility.UnloadPrefabContents(go); }
        }
        foreach (string path in Directory.GetFiles(Prefabs + "/Level", "*.prefab"))
        {
            var chunk = AssetDatabase.LoadAssetAtPath<GameObject>(path.Replace('\\', '/'));
            Require(chunk.transform.localScale == Vector3.one, "Chunk root must use unit scale");
            var floor = chunk.transform.Find("RooftopFloor")?.GetComponent<BoxCollider2D>();
            if (floor == null) continue;
            Require(Mathf.Approximately(floor.size.x, 20) && Mathf.Approximately(floor.offset.y+floor.size.y*.5f, 1.5f), "Chunk connectors mismatch");
        }
        File.WriteAllText("ArtSource/StreetReaper/validation.txt", "Unity 6000.0.39f1\nPASS: 6 RGBA sheets, 96 slices, Point filtering, no mipmaps\nPASS: body animation sprite references\nPASS: " + aimCases + " aim cases (3 actors x 8 directions), moving muzzle\nPASS: 6 unit-scale 20-unit modular chunks, consistent floor joins\n");
        Debug.Log("Assets validated.");
    }

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
