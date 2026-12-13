using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class SeaportEnemySetup
{
    private const string ScenePath = "Assets/Scenes/SampleScene.unity";
    private const string NoFrictionMaterialPath = "Assets/Settings/PrototypeNoFriction.physicsMaterial2D";
    private const string ProjectilePrefabPath = "Assets/Prefabs/EnemyProjectile.prefab";
    private const string PatrolPrefabPath = "Assets/Prefabs/PatrolEnemy.prefab";
    private const string ShooterPrefabPath = "Assets/Prefabs/ShooterEnemy.prefab";
    private const string FlyerPrefabPath = "Assets/Prefabs/FlyingEnemy.prefab";
    private const float PixelsPerUnit = 36f;
    private const float ShotInterval = 2.5f;
    private const float ProjectileSpeed = 6f;
    private const float LineOfSightRetryInterval = 0.15f;

    private static readonly string[] SpriteSheetPaths =
    {
        "Assets/Art/Enemies/Seaport/2/Attack.png",
        "Assets/Art/Enemies/Seaport/2/Death.png",
        "Assets/Art/Enemies/Seaport/2/Hurt.png",
        "Assets/Art/Enemies/Seaport/2/Idle.png",
        "Assets/Art/Enemies/Seaport/2/Run.png",
        "Assets/Art/Enemies/Seaport/2/Projectile.png",
        "Assets/Art/Enemies/Seaport/4/Attack.png",
        "Assets/Art/Enemies/Seaport/4/Death.png",
        "Assets/Art/Enemies/Seaport/4/Hurt.png",
        "Assets/Art/Enemies/Seaport/4/Idle.png",
        "Assets/Art/Enemies/Seaport/4/Walk.png",
        "Assets/Art/Enemies/Seaport/6/Attack.png",
        "Assets/Art/Enemies/Seaport/6/Death.png",
        "Assets/Art/Enemies/Seaport/6/Hurt.png",
        "Assets/Art/Enemies/Seaport/6/Idle.png",
        "Assets/Art/Enemies/Seaport/6/Run.png"
    };

    static SeaportEnemySetup()
    {
        EditorApplication.delayCall += SetupPrototype;
    }

    private static void SetupPrototype()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            return;
        }

        if (ConfigureSpriteImport())
        {
            EditorApplication.delayCall += SetupPrototype;
            return;
        }

        var shooterFrames = LoadFrames(2);
        var flyerFrames = LoadFrames(4);
        var contactFrames = LoadFrames(6);
        var projectileFrames = LoadFrames("Assets/Art/Enemies/Seaport/2/Projectile.png");
        if (!HasRequiredFrames(shooterFrames) || !HasRequiredFrames(flyerFrames) ||
            !HasRequiredFrames(contactFrames) || projectileFrames.Length == 0)
        {
            Debug.LogError("Seaport enemy sprites could not be loaded. Check their slicing and import settings.");
            return;
        }

        flyerFrames["Attack"] = KeepFullBodyFrames(flyerFrames["Attack"]);
        if (flyerFrames["Attack"].Length == 0)
        {
            Debug.LogError("No full-body frames were found in the Seaport 4 attack sequence.");
            return;
        }

        var projectilePrefab = CreateOrUpdateProjectile(projectileFrames[0]);
        if (projectilePrefab == null)
        {
            Debug.LogError("The Seaport enemy projectile prefab could not be created.");
            return;
        }

        var contactPrefab = CreateOrUpdateEnemy<EnemyPatrol>(PatrolPrefabPath, "Seaport6ContactEnemy",
            contactFrames, EnemyKind.Patrol);
        var shooterPrefab = CreateOrUpdateEnemy<EnemyShooter>(ShooterPrefabPath, "Seaport2ShooterEnemy",
            shooterFrames, EnemyKind.Shooter);
        var flyerPrefab = CreateOrUpdateEnemy<EnemyFlyer>(FlyerPrefabPath, "Seaport4FlyerEnemy",
            flyerFrames, EnemyKind.Flyer);
        if (contactPrefab == null || shooterPrefab == null || flyerPrefab == null)
        {
            Debug.LogError("One or more Seaport enemy prefabs could not be created.");
            return;
        }

        ConfigureShooter(projectilePrefab);
        var sceneChanged = UpdateArena(contactPrefab, shooterPrefab, flyerPrefab);
        if (sceneChanged)
        {
            AssetDatabase.SaveAssets();
            Debug.Log("Seaport enemies 2, 4, and 6 are configured in SampleScene.");
        }
    }

    private static bool ConfigureSpriteImport()
    {
        var changed = false;
        foreach (var path in SpriteSheetPaths)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
            {
                continue;
            }

            if (importer.filterMode == FilterMode.Point && !importer.mipmapEnabled &&
                Mathf.Approximately(importer.spritePixelsPerUnit, PixelsPerUnit) &&
                importer.textureCompression == TextureImporterCompression.Uncompressed)
            {
                continue;
            }

            importer.filterMode = FilterMode.Point;
            importer.mipmapEnabled = false;
            importer.spritePixelsPerUnit = PixelsPerUnit;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.alphaIsTransparency = true;
            importer.SaveAndReimport();
            changed = true;
        }

        return changed;
    }

    private static bool HasRequiredFrames(Dictionary<string, Sprite[]> frames)
    {
        return frames.ContainsKey("Idle") && frames["Idle"].Length > 0 &&
               frames.ContainsKey("Attack") && frames["Attack"].Length > 0 &&
               frames.ContainsKey("Hurt") && frames["Hurt"].Length > 0 &&
               frames.ContainsKey("Death") && frames["Death"].Length > 0;
    }

    private static Dictionary<string, Sprite[]> LoadFrames(int enemyNumber)
    {
        var folder = "Assets/Art/Enemies/Seaport/" + enemyNumber + "/";
        var frames = new Dictionary<string, Sprite[]>();
        AddFrames(frames, folder + "Idle.png");
        AddFrames(frames, folder + "Run.png");
        AddFrames(frames, folder + "Walk.png");
        AddFrames(frames, folder + "Attack.png");
        AddFrames(frames, folder + "Hurt.png");
        AddFrames(frames, folder + "Death.png");
        return frames;
    }

    private static Sprite[] LoadFrames(string path)
    {
        var sprites = new List<Sprite>();
        foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(path))
        {
            if (asset is Sprite sprite)
            {
                sprites.Add(sprite);
            }
        }

        sprites.Sort(CompareFrames);
        return sprites.ToArray();
    }

    private static void AddFrames(Dictionary<string, Sprite[]> frames, string path)
    {
        if (AssetDatabase.LoadMainAssetAtPath(path) == null)
        {
            return;
        }

        var fileName = System.IO.Path.GetFileNameWithoutExtension(path);
        var sprites = LoadFrames(path);
        if (sprites.Length > 0)
        {
            frames[fileName] = sprites;
        }
    }

    private static Sprite[] KeepFullBodyFrames(Sprite[] frames)
    {
        var fullBodyFrames = new List<Sprite>();
        foreach (var sprite in frames)
        {
            if (sprite.bounds.size.x >= 0.6f && sprite.bounds.size.y >= 0.5f)
            {
                fullBodyFrames.Add(sprite);
            }
        }

        return fullBodyFrames.ToArray();
    }

    private static int CompareFrames(Sprite left, Sprite right)
    {
        var leftIndex = GetFrameIndex(left.name);
        var rightIndex = GetFrameIndex(right.name);
        if (leftIndex >= 0 && rightIndex >= 0)
        {
            return leftIndex.CompareTo(rightIndex);
        }

        return string.CompareOrdinal(left.name, right.name);
    }

    private static int GetFrameIndex(string spriteName)
    {
        var separator = spriteName.LastIndexOf('_');
        if (separator < 0 || separator == spriteName.Length - 1)
        {
            return -1;
        }

        return int.TryParse(spriteName.Substring(separator + 1), out var frameIndex) ? frameIndex : -1;
    }

    private static EnemyProjectile CreateOrUpdateProjectile(Sprite sprite)
    {
        var existing = AssetDatabase.LoadAssetAtPath<GameObject>(ProjectilePrefabPath);
        if (existing != null && existing.GetComponent<EnemyProjectile>() != null &&
            existing.GetComponentInChildren<SpriteRenderer>() != null &&
            existing.GetComponentInChildren<SpriteRenderer>().sprite == sprite)
        {
            return existing.GetComponent<EnemyProjectile>();
        }

        var projectileObject = new GameObject("EnemyProjectile");
        var body = projectileObject.AddComponent<Rigidbody2D>();
        body.gravityScale = 0f;
        body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        body.constraints = RigidbodyConstraints2D.FreezeRotation;

        var collider = projectileObject.AddComponent<BoxCollider2D>();
        collider.isTrigger = true;
        collider.size = sprite.bounds.size * 1.5f;

        var visual = new GameObject("Visual");
        visual.transform.SetParent(projectileObject.transform, false);
        var renderer = visual.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.sortingOrder = 3;
        CenterVisual(visual.transform, sprite);

        var projectile = projectileObject.AddComponent<EnemyProjectile>();
        var prefab = PrefabUtility.SaveAsPrefabAsset(projectileObject, ProjectilePrefabPath);
        Object.DestroyImmediate(projectileObject);
        return prefab != null ? prefab.GetComponent<EnemyProjectile>() : projectile;
    }

    private static GameObject CreateOrUpdateEnemy<T>(string prefabPath, string objectName,
        Dictionary<string, Sprite[]> frames, EnemyKind kind) where T : Component
    {
        var movingKey = kind == EnemyKind.Flyer ? "Walk" : "Run";
        frames.TryGetValue(movingKey, out var movingFrames);
        frames.TryGetValue("Attack", out var attackFrames);
        frames.TryGetValue("Hurt", out var hurtFrames);
        frames.TryGetValue("Death", out var deathFrames);
        var idleFrames = frames["Idle"];
        var alignVisualToColliderBottom = kind != EnemyKind.Flyer;
        var attackOnProximity = kind == EnemyKind.Patrol;
        var existing = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
        if (IsConfigured(existing, typeof(T), idleFrames, movingFrames, attackFrames, hurtFrames, deathFrames,
                alignVisualToColliderBottom, attackOnProximity, kind))
        {
            return existing;
        }

        var enemyObject = new GameObject(objectName);
        var body = enemyObject.AddComponent<Rigidbody2D>();
        body.constraints = RigidbodyConstraints2D.FreezeRotation;
        body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        if (kind == EnemyKind.Shooter)
        {
            body.bodyType = RigidbodyType2D.Static;
        }
        else if (kind == EnemyKind.Flyer)
        {
            body.gravityScale = 0f;
        }
        else
        {
            if (kind == EnemyKind.Patrol)
            {
                body.mass = EnemyPatrol.DefaultBodyMass;
            }

            body.gravityScale = 3f;
        }

        var collider = enemyObject.AddComponent<BoxCollider2D>();
        collider.size = kind == EnemyKind.Flyer ? new Vector2(0.98f, 0.82f) : new Vector2(0.82f, 0.82f);
        collider.sharedMaterial = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>(NoFrictionMaterialPath);

        var visual = new GameObject("Visual");
        visual.transform.SetParent(enemyObject.transform, false);
        var renderer = visual.AddComponent<SpriteRenderer>();
        renderer.sprite = idleFrames[0];
        renderer.sortingOrder = 1;
        CenterVisual(visual.transform, idleFrames[0], collider, alignVisualToColliderBottom);

        var health = enemyObject.AddComponent<Health>();
        ConfigureHealth(health);
        var contactDamage = enemyObject.AddComponent<EnemyContactDamage>();
        ConfigureContactDamage(contactDamage, attackOnProximity);

        var animator = enemyObject.AddComponent<EnemySpriteAnimator>();
        ConfigureAnimator(animator, renderer, visual.transform, idleFrames, movingFrames, attackFrames, hurtFrames,
            deathFrames, alignVisualToColliderBottom);

        var behaviour = enemyObject.AddComponent<T>();
        ConfigureBehaviour(behaviour, kind);
        var prefab = PrefabUtility.SaveAsPrefabAsset(enemyObject, prefabPath);
        Object.DestroyImmediate(enemyObject);
        return prefab;
    }

    private static bool IsConfigured(GameObject prefab, System.Type behaviourType, Sprite[] idleFrames,
        Sprite[] movingFrames, Sprite[] attackFrames, Sprite[] hurtFrames, Sprite[] deathFrames,
        bool alignVisualToColliderBottom, bool attackOnProximity, EnemyKind kind)
    {
        if (prefab == null || prefab.GetComponent(behaviourType) == null || prefab.GetComponent<Health>() == null ||
            prefab.GetComponent<EnemyContactDamage>() == null || prefab.GetComponent<EnemySpriteAnimator>() == null ||
            prefab.GetComponent<BoxCollider2D>() == null || prefab.GetComponent<Rigidbody2D>() == null)
        {
            return false;
        }

        var serializedAnimator = new SerializedObject(prefab.GetComponent<EnemySpriteAnimator>());
        var serializedContactDamage = new SerializedObject(prefab.GetComponent<EnemyContactDamage>());
        var alignmentProperty = serializedAnimator.FindProperty("alignVisualToColliderBottom");
        var proximityProperty = serializedContactDamage.FindProperty("attackOnProximity");
        var renderer = prefab.GetComponentInChildren<SpriteRenderer>();
        var collider = prefab.GetComponent<BoxCollider2D>();
        if (renderer == null || renderer.sprite == null || collider == null)
        {
            return false;
        }

        var expectedVisualPosition = GetVisualPosition(renderer.sprite, collider, alignVisualToColliderBottom);
        if ((renderer.transform.localPosition - expectedVisualPosition).sqrMagnitude > 0.000001f)
        {
            return false;
        }

        var spritesMatch = SpritesMatch(serializedAnimator.FindProperty("idleFrames"), idleFrames) &&
                           SpritesMatch(serializedAnimator.FindProperty("movingFrames"), movingFrames) &&
                           SpritesMatch(serializedAnimator.FindProperty("attackFrames"), attackFrames) &&
                           SpritesMatch(serializedAnimator.FindProperty("hurtFrames"), hurtFrames) &&
                           SpritesMatch(serializedAnimator.FindProperty("deathFrames"), deathFrames);
        if (alignmentProperty == null || alignmentProperty.boolValue != alignVisualToColliderBottom ||
            proximityProperty == null || proximityProperty.boolValue != attackOnProximity || !spritesMatch)
        {
            return false;
        }

        if (kind == EnemyKind.Patrol)
        {
            return Mathf.Approximately(prefab.GetComponent<Rigidbody2D>().mass, EnemyPatrol.DefaultBodyMass);
        }

        if (kind != EnemyKind.Flyer)
        {
            return true;
        }

        var serializedFlyer = new SerializedObject(prefab.GetComponent<EnemyFlyer>());
        var approachOffset = serializedFlyer.FindProperty("approachOffset").vector2Value;
        return Mathf.Approximately(serializedFlyer.FindProperty("followSpeed").floatValue, 2.2f) &&
               Vector2.Distance(approachOffset, new Vector2(0.65f, 2.4f)) <= 0.001f &&
               Mathf.Approximately(serializedFlyer.FindProperty("attackSpeed").floatValue, 5.5f) &&
               Mathf.Approximately(serializedFlyer.FindProperty("attackCooldown").floatValue, 1.8f);
    }

    private static bool SpritesMatch(SerializedProperty property, Sprite[] sprites)
    {
        if (property == null)
        {
            return false;
        }

        var expectedCount = sprites == null ? 0 : sprites.Length;
        if (property.arraySize != expectedCount)
        {
            return false;
        }

        for (var i = 0; i < expectedCount; i++)
        {
            if (property.GetArrayElementAtIndex(i).objectReferenceValue != sprites[i])
            {
                return false;
            }
        }

        return true;
    }

    private static void ConfigureHealth(Health health)
    {
        var serializedHealth = new SerializedObject(health);
        serializedHealth.FindProperty("maxHealth").intValue = 3;
        serializedHealth.FindProperty("destroyOnDeath").boolValue = false;
        serializedHealth.FindProperty("tintOnDeath").boolValue = false;
        serializedHealth.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void ConfigureAnimator(EnemySpriteAnimator animator, SpriteRenderer renderer, Transform visual,
        Sprite[] idleFrames, Sprite[] movingFrames, Sprite[] attackFrames, Sprite[] hurtFrames, Sprite[] deathFrames,
        bool alignVisualToColliderBottom)
    {
        var serializedAnimator = new SerializedObject(animator);
        serializedAnimator.FindProperty("spriteRenderer").objectReferenceValue = renderer;
        serializedAnimator.FindProperty("visualTransform").objectReferenceValue = visual;
        serializedAnimator.FindProperty("alignVisualToColliderBottom").boolValue = alignVisualToColliderBottom;
        SetSprites(serializedAnimator, "idleFrames", idleFrames);
        SetSprites(serializedAnimator, "movingFrames", movingFrames);
        SetSprites(serializedAnimator, "attackFrames", attackFrames);
        SetSprites(serializedAnimator, "hurtFrames", hurtFrames);
        SetSprites(serializedAnimator, "deathFrames", deathFrames);
        serializedAnimator.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void ConfigureContactDamage(EnemyContactDamage contactDamage, bool attackOnProximity)
    {
        var serializedContactDamage = new SerializedObject(contactDamage);
        serializedContactDamage.FindProperty("attackOnProximity").boolValue = attackOnProximity;
        serializedContactDamage.FindProperty("attackProximity").floatValue = 1.8f;
        serializedContactDamage.FindProperty("attackAnimationCooldown").floatValue = 1f;
        serializedContactDamage.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SetSprites(SerializedObject serializedObject, string propertyName, Sprite[] sprites)
    {
        var property = serializedObject.FindProperty(propertyName);
        var count = sprites == null ? 0 : sprites.Length;
        property.arraySize = count;
        for (var i = 0; i < count; i++)
        {
            property.GetArrayElementAtIndex(i).objectReferenceValue = sprites[i];
        }
    }

    private static void ConfigureBehaviour(Component behaviour, EnemyKind kind)
    {
        var serializedBehaviour = new SerializedObject(behaviour);
        switch (kind)
        {
            case EnemyKind.Patrol:
                serializedBehaviour.FindProperty("speed").floatValue = 2f;
                serializedBehaviour.FindProperty("initialDirection").intValue = 1;
                break;
            case EnemyKind.Shooter:
                serializedBehaviour.FindProperty("shotInterval").floatValue = ShotInterval;
                serializedBehaviour.FindProperty("projectileSpeed").floatValue = ProjectileSpeed;
                serializedBehaviour.FindProperty("muzzleOffset").vector2Value = new Vector2(0.48f, 0.05f);
                serializedBehaviour.FindProperty("lineOfSightRetryInterval").floatValue = LineOfSightRetryInterval;
                break;
            case EnemyKind.Flyer:
                serializedBehaviour.FindProperty("detectionRange").floatValue = 10f;
                serializedBehaviour.FindProperty("followSpeed").floatValue = 2.2f;
                serializedBehaviour.FindProperty("approachOffset").vector2Value = new Vector2(0.65f, 2.4f);
                serializedBehaviour.FindProperty("approachTolerance").floatValue = 0.3f;
                serializedBehaviour.FindProperty("attackSpeed").floatValue = 5.5f;
                serializedBehaviour.FindProperty("attackTargetBelowPlayer").floatValue = 1.5f;
                serializedBehaviour.FindProperty("attackCooldown").floatValue = 1.8f;
                serializedBehaviour.FindProperty("maxAttackDuration").floatValue = 4f;
                serializedBehaviour.FindProperty("hoverAmplitude").floatValue = 0.08f;
                serializedBehaviour.FindProperty("hoverFrequency").floatValue = 2f;
                break;
        }

        serializedBehaviour.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void ConfigureShooter(EnemyProjectile projectilePrefab)
    {
        var contents = PrefabUtility.LoadPrefabContents(ShooterPrefabPath);
        try
        {
            var shooter = contents.GetComponent<EnemyShooter>();
            var serializedShooter = new SerializedObject(shooter);
            var changed = false;
            changed |= SetObjectReference(serializedShooter, "projectilePrefab", projectilePrefab);
            changed |= SetFloat(serializedShooter, "shotInterval", ShotInterval);
            changed |= SetFloat(serializedShooter, "projectileSpeed", ProjectileSpeed);
            changed |= SetVector2(serializedShooter, "muzzleOffset", new Vector2(0.48f, 0.05f));
            changed |= SetFloat(serializedShooter, "lineOfSightRetryInterval", LineOfSightRetryInterval);
            if (changed)
            {
                serializedShooter.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(contents, ShooterPrefabPath);
            }
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(contents);
        }
    }

    private static bool SetObjectReference(SerializedObject serializedObject, string propertyName,
        UnityEngine.Object value)
    {
        var property = serializedObject.FindProperty(propertyName);
        if (property.objectReferenceValue == value)
        {
            return false;
        }

        property.objectReferenceValue = value;
        return true;
    }

    private static bool SetFloat(SerializedObject serializedObject, string propertyName, float value)
    {
        var property = serializedObject.FindProperty(propertyName);
        if (Mathf.Approximately(property.floatValue, value))
        {
            return false;
        }

        property.floatValue = value;
        return true;
    }

    private static bool SetVector2(SerializedObject serializedObject, string propertyName, Vector2 value)
    {
        var property = serializedObject.FindProperty(propertyName);
        if (property.vector2Value == value)
        {
            return false;
        }

        property.vector2Value = value;
        return true;
    }

    private static bool UpdateArena(GameObject contactPrefab, GameObject shooterPrefab, GameObject flyerPrefab)
    {
        var scene = SceneManager.GetSceneByPath(ScenePath);
        var openedForSetup = !scene.IsValid() || !scene.isLoaded;
        if (openedForSetup)
        {
            scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
        }

        try
        {
            var arena = FindArena(scene);
            if (arena == null)
            {
                Debug.LogError("Prototype Arena root was not found in SampleScene.");
                return false;
            }

            var changed = EnsureEnemyInstance(arena.transform, scene, contactPrefab, "Enemy Patrol",
                new Vector3(-6.5f, -6.08f, 0f));
            changed |= EnsureEnemyInstance(arena.transform, scene, shooterPrefab, "Enemy Shooter",
                new Vector3(8.5f, -1.58f, 0f));
            changed |= EnsureEnemyInstance(arena.transform, scene, flyerPrefab, "Enemy Flyer",
                new Vector3(-1f, 2.92f, 0f));

            if (changed)
            {
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene, ScenePath);
            }

            return changed;
        }
        finally
        {
            if (openedForSetup)
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }
    }

    private static GameObject FindArena(Scene scene)
    {
        foreach (var root in scene.GetRootGameObjects())
        {
            if (root.name == "Prototype Arena")
            {
                return root;
            }
        }

        return null;
    }

    private static bool EnsureEnemyInstance(Transform arena, Scene scene, GameObject prefab, string objectName,
        Vector3 position)
    {
        var enemy = arena.Find(objectName);
        var changed = false;
        if (enemy == null)
        {
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            instance.name = objectName;
            instance.transform.SetParent(arena, false);
            enemy = instance.transform;
            changed = true;
        }

        if (enemy.localPosition != position)
        {
            enemy.localPosition = position;
            changed = true;
        }

        return changed;
    }

    private static void CenterVisual(Transform visual, Sprite sprite)
    {
        var center = sprite.bounds.center;
        visual.localPosition = new Vector3(-center.x, -center.y, 0f);
    }

    private static void CenterVisual(Transform visual, Sprite sprite, BoxCollider2D collider,
        bool alignToColliderBottom)
    {
        visual.localPosition = GetVisualPosition(sprite, collider, alignToColliderBottom);
    }

    private static Vector3 GetVisualPosition(Sprite sprite, BoxCollider2D collider, bool alignToColliderBottom)
    {
        var center = sprite.bounds.center;
        var verticalPosition = alignToColliderBottom && collider != null
            ? collider.offset.y - collider.size.y * 0.5f - sprite.bounds.min.y
            : -center.y;
        return new Vector3(-center.x, verticalPosition, 0f);
    }

    private enum EnemyKind
    {
        Patrol,
        Shooter,
        Flyer
    }
}