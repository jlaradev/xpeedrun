using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

[InitializeOnLoad]
public static class SeaportEnemySetup
{
    private const string ScenePath = "Assets/Scenes/Level.unity";
    private const string NoFrictionMaterialPath = "Assets/Settings/PrototypeNoFriction.physicsMaterial2D";
    private const string ProjectilePrefabPath = "Assets/Prefabs/EnemyProjectile.prefab";
    private const string PatrolPrefabPath = "Assets/Prefabs/PatrolEnemy.prefab";
    private const string FastPatrolPrefabPath = "Assets/Prefabs/FastPatrolEnemy.prefab";
    private const string ShooterPrefabPath = "Assets/Prefabs/ShooterEnemy.prefab";
    private const string FlyerPrefabPath = "Assets/Prefabs/FlyingEnemy.prefab";
    private const string BossPrefabPath = "Assets/Prefabs/SeaportBoss.prefab";
    private const string BossProjectilePrefabPath = "Assets/Prefabs/BossProjectile.prefab";
    private const string PlayerPrefabPath = "Assets/Prefabs/Player.prefab";
    private const string AudioFolderPath = "Assets/Audio/";
    private const float NormalEnemyMedkitDropChance = 0.15f;
    private const string MedkitIconPath = "Assets/Art/UI/9 Other/3 Skill icons/Skillicon7_11.png";
    private const string BossMedkitIconPath = "Assets/Art/UI/9 Other/3 Skill icons/Skillicon7_16.png";
    private const string TilesFolder = "Assets/Art/Enviroment/Tileset/Seaport/Tiles";
    private const float PixelsPerUnit = 36f;
    private const float ShotInterval = 2.5f;
    private const float ProjectileSpeed = 6f;
    private const float LineOfSightRetryInterval = 0.15f;
    private const int BossAndGuardHealth = 30;
    private const float BossScale = 1.35f;
    private const float FastPatrolScale = 1.35f;
    private const float FastPatrolSpeed = 4.8f;
    private const float FastPatrolRageProjectileSpeed = 6f;
    private const float FastPatrolRageVolleyInterval = 1.5f;
    private const float FastPatrolRageMovementSpeedMultiplier = 1.5f;
    private const float FastPatrolHitFlashDuration = 0.18f;
    private const float FastPatrolDeathPitch = 0.45f;
    private const float BossGuardDeathAttackSpeedMultiplier = 2f;
    private const float BossGuardDeathProjectileSpeedMultiplier = 1.5f;
    private static readonly Color FastPatrolColor = new Color(1f, 0.28f, 0.28f, 1f);
    private static readonly Color FastPatrolHitColor = new Color(1f, 0f, 0f, 1f);
    private static readonly Color FastPatrolRageTint = new Color(1f, 0.65f, 0.4f, 1f);

    private static readonly string[] SpriteSheetPaths =
    {
        "Assets/Art/Enemies/Seaport/1/Attack1.png",
        "Assets/Art/Enemies/Seaport/1/Attack2.png",
        "Assets/Art/Enemies/Seaport/1/Attack3.png",
        "Assets/Art/Enemies/Seaport/1/Attack4.png",
        "Assets/Art/Enemies/Seaport/1/Death.png",
        "Assets/Art/Enemies/Seaport/1/Hurt.png",
        "Assets/Art/Enemies/Seaport/1/Idle.png",
        "Assets/Art/Enemies/Seaport/1/Projectile.png",
        "Assets/Art/Enemies/Seaport/1/Special.png",
        "Assets/Art/Enemies/Seaport/1/Walk.png",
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

        SeaportSceneSetup.EnsureSceneAssets();

        if (ConfigureSpriteImport())
        {
            EditorApplication.delayCall += SetupPrototype;
            return;
        }

        var shooterFrames = LoadFrames(2);
        var flyerFrames = LoadFrames(4);
        var contactFrames = LoadFrames(6);
        var projectileFrames = LoadFrames("Assets/Art/Enemies/Seaport/2/Projectile.png");
        var bossFrames = LoadBossFrames();
        var bossProjectileFrames = LoadFrames("Assets/Art/Enemies/Seaport/1/Projectile.png");
        if (!HasRequiredFrames(shooterFrames) || !HasRequiredFrames(flyerFrames) ||
            !HasRequiredFrames(contactFrames) || projectileFrames.Length == 0 ||
            !HasRequiredBossFrames(bossFrames) || bossProjectileFrames.Length == 0)
        {
            Debug.LogError("Seaport enemy or boss sprites could not be loaded. Check their slicing and import settings.");
            return;
        }

        flyerFrames["Attack"] = KeepFullBodyFrames(flyerFrames["Attack"]);
        if (flyerFrames["Attack"].Length == 0)
        {
            Debug.LogError("No full-body frames were found in the Seaport 4 attack sequence.");
            return;
        }

        var projectilePrefab = CreateOrUpdateProjectile(projectileFrames[0]);
        var bossProjectilePrefab = CreateOrUpdateBossProjectile(bossProjectileFrames[0]);
        if (projectilePrefab == null || bossProjectilePrefab == null)
        {
            Debug.LogError("A Seaport projectile prefab could not be created.");
            return;
        }

        var bossPrefab = CreateOrUpdateBossPrefab(bossFrames, bossProjectilePrefab);
        if (bossPrefab == null)
        {
            Debug.LogError("The Seaport boss prefab could not be created.");
            return;
        }

        var contactPrefab = CreateOrUpdateEnemy<EnemyPatrol>(PatrolPrefabPath, "Seaport6ContactEnemy",
            contactFrames, EnemyKind.Patrol);
        var fastPatrolPrefab = CreateOrUpdateFastPatrolPrefab(contactPrefab, projectilePrefab);
        var shooterPrefab = CreateOrUpdateEnemy<EnemyShooter>(ShooterPrefabPath, "Seaport2ShooterEnemy",
            shooterFrames, EnemyKind.Shooter);
        var flyerPrefab = CreateOrUpdateEnemy<EnemyFlyer>(FlyerPrefabPath, "Seaport4FlyerEnemy",
            flyerFrames, EnemyKind.Flyer);
        if (contactPrefab == null || fastPatrolPrefab == null || shooterPrefab == null || flyerPrefab == null)
        {
            Debug.LogError("One or more Seaport enemy prefabs could not be created.");
            return;
        }

        var medkitIcon = LoadSprite(MedkitIconPath);
        var bossMedkitIcon = LoadSprite(BossMedkitIconPath);
        var medkitPickupSound = LoadAudioClip("Door_with_password.wav");
        if (medkitIcon == null || bossMedkitIcon == null || medkitPickupSound == null)
        {
            Debug.LogError("The medkit icon or pickup sound could not be loaded.");
            return;
        }

        var medkitDropsChanged = ConfigureMedkitDrop(contactPrefab, medkitIcon, medkitPickupSound,
            NormalEnemyMedkitDropChance);
        medkitDropsChanged |= ConfigureMedkitDrop(fastPatrolPrefab, medkitIcon, medkitPickupSound,
            NormalEnemyMedkitDropChance, bossMedkitIcon);
        medkitDropsChanged |= ConfigureMedkitDrop(shooterPrefab, medkitIcon, medkitPickupSound,
            NormalEnemyMedkitDropChance);
        medkitDropsChanged |= ConfigureMedkitDrop(flyerPrefab, medkitIcon, medkitPickupSound,
            NormalEnemyMedkitDropChance);
        medkitDropsChanged |= ConfigureMedkitDrop(bossPrefab, medkitIcon, medkitPickupSound, 0f,
            bossMedkitIcon);
        ConfigureShooter(projectilePrefab);
        var sceneChanged = UpdateArena(contactPrefab, fastPatrolPrefab, shooterPrefab, flyerPrefab, bossPrefab);
        if (sceneChanged || medkitDropsChanged)
        {
            AssetDatabase.SaveAssets();
        }

        if (sceneChanged)
        {
            Debug.Log("Seaport procedural rooms and enemy prefabs are configured in Level.");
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

    private static Dictionary<string, Sprite[]> LoadBossFrames()
    {
        const string folder = "Assets/Art/Enemies/Seaport/1/";
        var frames = new Dictionary<string, Sprite[]>();
        AddFrames(frames, folder + "Idle.png");
        AddFrames(frames, folder + "Walk.png");
        AddFrames(frames, folder + "Attack1.png");
        AddFrames(frames, folder + "Attack2.png");
        AddFrames(frames, folder + "Attack3.png");
        AddFrames(frames, folder + "Attack4.png");
        AddFrames(frames, folder + "Special.png");
        AddFrames(frames, folder + "Hurt.png");
        AddFrames(frames, folder + "Death.png");
        frames["Attack"] = frames.TryGetValue("Attack1", out var firstAttack)
            ? firstAttack
            : System.Array.Empty<Sprite>();
        return frames;
    }

    private static bool HasRequiredBossFrames(Dictionary<string, Sprite[]> frames)
    {
        return HasRequiredFrames(frames) &&
               frames.ContainsKey("Walk") && frames["Walk"].Length > 0 &&
               frames.ContainsKey("Attack2") && frames["Attack2"].Length > 0 &&
               frames.ContainsKey("Attack3") && frames["Attack3"].Length > 0 &&
               frames.ContainsKey("Attack4") && frames["Attack4"].Length > 0 &&
               frames.ContainsKey("Special") && frames["Special"].Length > 0;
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
        renderer.color = Color.red;
        renderer.sortingOrder = 3;
        CenterVisual(visual.transform, sprite);

        var projectile = projectileObject.AddComponent<EnemyProjectile>();
        var prefab = PrefabUtility.SaveAsPrefabAsset(projectileObject, ProjectilePrefabPath);
        Object.DestroyImmediate(projectileObject);
        return prefab != null ? prefab.GetComponent<EnemyProjectile>() : projectile;
    }

    private static BossProjectile CreateOrUpdateBossProjectile(Sprite sprite)
    {
        var existing = AssetDatabase.LoadAssetAtPath<GameObject>(BossProjectilePrefabPath);
        if (existing != null && existing.GetComponent<BossProjectile>() != null &&
            existing.GetComponentInChildren<SpriteRenderer>() != null &&
            existing.GetComponentInChildren<SpriteRenderer>().sprite == sprite)
        {
            return existing.GetComponent<BossProjectile>();
        }

        var projectileObject = new GameObject("BossProjectile");
        var body = projectileObject.AddComponent<Rigidbody2D>();
        body.gravityScale = 0f;
        body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        body.constraints = RigidbodyConstraints2D.FreezeRotation;

        var collider = projectileObject.AddComponent<CircleCollider2D>();
        collider.isTrigger = true;
        collider.radius = Mathf.Max(sprite.bounds.extents.x, sprite.bounds.extents.y);

        var visual = new GameObject("Visual");
        visual.transform.SetParent(projectileObject.transform, false);
        var renderer = visual.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.color = Color.red;
        renderer.sortingOrder = 3;
        CenterVisual(visual.transform, sprite);

        var projectile = projectileObject.AddComponent<BossProjectile>();
        var serializedProjectile = new SerializedObject(projectile);
        serializedProjectile.FindProperty("damage").intValue = 2;
        serializedProjectile.FindProperty("lifetime").floatValue = 10f;
        serializedProjectile.ApplyModifiedPropertiesWithoutUndo();
        var prefab = PrefabUtility.SaveAsPrefabAsset(projectileObject, BossProjectilePrefabPath);
        Object.DestroyImmediate(projectileObject);
        return prefab != null ? prefab.GetComponent<BossProjectile>() : projectile;
    }

    private static GameObject CreateOrUpdateBossPrefab(Dictionary<string, Sprite[]> frames,
        BossProjectile projectilePrefab)
    {
        var existing = AssetDatabase.LoadAssetAtPath<GameObject>(BossPrefabPath);
        if (IsBossPrefabConfigured(existing, frames, projectilePrefab))
        {
            return existing;
        }

        var bossObject = new GameObject("SeaportBoss");
        bossObject.transform.localScale = Vector3.one * BossScale;
        var body = bossObject.AddComponent<Rigidbody2D>();
        body.mass = 50f;
        body.gravityScale = 3f;
        body.constraints = RigidbodyConstraints2D.FreezeRotation;
        body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

        var collider = bossObject.AddComponent<BoxCollider2D>();
        collider.size = new Vector2(0.9f, 1.05f);
        collider.sharedMaterial = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>(NoFrictionMaterialPath);

        var visual = new GameObject("Visual");
        visual.transform.SetParent(bossObject.transform, false);
        var renderer = visual.AddComponent<SpriteRenderer>();
        renderer.sprite = frames["Idle"][0];
        renderer.sortingOrder = 1;
        CenterVisual(visual.transform, frames["Idle"][0], collider, true);

        var health = bossObject.AddComponent<Health>();
        var serializedHealth = new SerializedObject(health);
        serializedHealth.FindProperty("maxHealth").intValue = BossAndGuardHealth;
        serializedHealth.FindProperty("destroyOnDeath").boolValue = false;
        serializedHealth.FindProperty("tintOnDeath").boolValue = false;
        serializedHealth.ApplyModifiedPropertiesWithoutUndo();

        var animator = bossObject.AddComponent<EnemySpriteAnimator>();
        ConfigureAnimator(animator, renderer, visual.transform, frames["Idle"], frames["Walk"],
            frames["Attack3"], null, frames["Death"], true);
        var serializedAnimator = new SerializedObject(animator);
        serializedAnimator.FindProperty("attackFramesPerSecond").floatValue = 8f;
        serializedAnimator.FindProperty("movingFramesPerSecond").floatValue = 7f;
        serializedAnimator.ApplyModifiedPropertiesWithoutUndo();

        var boss = bossObject.AddComponent<SeaportBoss>();
        ConfigureBossBehaviour(boss, animator, projectilePrefab, frames);
        ConfigureAudio(bossObject.AddComponent<SeaportAudio>(), null, null, null, null,
            LoadAudioClip("Explosion2.wav"), LoadAudioClip("Press.wav"), LoadAudioClip("Blaster laser.wav"));
        var prefab = PrefabUtility.SaveAsPrefabAsset(bossObject, BossPrefabPath);
        Object.DestroyImmediate(bossObject);
        return prefab;
    }

    private static bool IsBossPrefabConfigured(GameObject prefab, Dictionary<string, Sprite[]> frames,
        BossProjectile projectilePrefab)
    {
        if (prefab == null || prefab.GetComponent<SeaportBoss>() == null || prefab.GetComponent<Health>() == null ||
            prefab.GetComponent<EnemySpriteAnimator>() == null || prefab.GetComponent<BoxCollider2D>() == null ||
            prefab.GetComponent<Rigidbody2D>() == null)
        {
            return false;
        }

        var animator = prefab.GetComponent<EnemySpriteAnimator>();
        var serializedAnimator = new SerializedObject(animator);
        var serializedBoss = new SerializedObject(prefab.GetComponent<SeaportBoss>());
        var serializedHealth = new SerializedObject(prefab.GetComponent<Health>());
        var audioConfigured = IsAudioConfigured(prefab.GetComponent<SeaportAudio>(), EnemyKind.Boss);
        var renderer = prefab.GetComponentInChildren<SpriteRenderer>();
        var collider = prefab.GetComponent<BoxCollider2D>();
        return renderer != null && renderer.sprite != null && collider != null && audioConfigured &&
               Mathf.Approximately(prefab.transform.localScale.x, BossScale) &&
               Mathf.Approximately(prefab.transform.localScale.y, BossScale) &&
               SpritesMatch(serializedAnimator.FindProperty("idleFrames"), frames["Idle"]) &&
               SpritesMatch(serializedAnimator.FindProperty("movingFrames"), frames["Walk"]) &&
               SpritesMatch(serializedAnimator.FindProperty("attackFrames"), frames["Attack3"]) &&
               SpritesMatch(serializedAnimator.FindProperty("hurtFrames"), null) &&
               SpritesMatch(serializedAnimator.FindProperty("deathFrames"), frames["Death"]) &&
               serializedAnimator.FindProperty("playHurtAnimation").boolValue &&
               SpritesMatch(serializedBoss.FindProperty("attack3Frames"), frames["Attack3"]) &&
               SpritesMatch(serializedBoss.FindProperty("attack4Frames"), frames["Attack4"]) &&
               SpritesMatch(serializedBoss.FindProperty("specialFrames"), frames["Special"]) &&
               serializedBoss.FindProperty("projectilePrefab").objectReferenceValue == projectilePrefab &&
               Mathf.Approximately(serializedBoss.FindProperty("moveSpeed").floatValue, 2f) &&
               Mathf.Approximately(serializedBoss.FindProperty("detectionRange").floatValue, 24f) &&
               Mathf.Approximately(serializedBoss.FindProperty("buffAttackSpeedMultiplier").floatValue, 1.6f) &&
               Mathf.Approximately(serializedBoss.FindProperty("buffMovementSpeedMultiplier").floatValue, 1.6f) &&
               Mathf.Approximately(serializedBoss.FindProperty("guardDeathAttackSpeedMultiplier").floatValue,
                   BossGuardDeathAttackSpeedMultiplier) &&
               Mathf.Approximately(serializedBoss.FindProperty("guardDeathProjectileSpeedMultiplier").floatValue,
                   BossGuardDeathProjectileSpeedMultiplier) &&
               serializedBoss.FindProperty("shieldTint").colorValue == new Color(0.25f, 0.65f, 1f, 1f) &&
               serializedHealth.FindProperty("maxHealth").intValue == 30 &&
               Mathf.Approximately(serializedAnimator.FindProperty("attackFramesPerSecond").floatValue, 8f) &&
               (renderer.transform.localPosition - GetVisualPosition(renderer.sprite, collider, true)).sqrMagnitude <=
               0.000001f;
    }

    private static void ConfigureBossBehaviour(SeaportBoss boss, EnemySpriteAnimator animator,
        BossProjectile projectilePrefab, Dictionary<string, Sprite[]> frames)
    {
        var serializedBoss = new SerializedObject(boss);
        serializedBoss.FindProperty("spriteAnimator").objectReferenceValue = animator;
        serializedBoss.FindProperty("projectilePrefab").objectReferenceValue = projectilePrefab;
        serializedBoss.FindProperty("moveSpeed").floatValue = 2f;
        serializedBoss.FindProperty("detectionRange").floatValue = 24f;
        serializedBoss.FindProperty("buffAttackSpeedMultiplier").floatValue = 1.6f;
        serializedBoss.FindProperty("buffMovementSpeedMultiplier").floatValue = 1.6f;
        serializedBoss.FindProperty("guardDeathAttackSpeedMultiplier").floatValue =
            BossGuardDeathAttackSpeedMultiplier;
        serializedBoss.FindProperty("guardDeathProjectileSpeedMultiplier").floatValue =
            BossGuardDeathProjectileSpeedMultiplier;
        serializedBoss.FindProperty("shieldTint").colorValue = new Color(0.25f, 0.65f, 1f, 1f);
        SetSprites(serializedBoss, "attack3Frames", frames["Attack3"]);
        SetSprites(serializedBoss, "attack4Frames", frames["Attack4"]);
        SetSprites(serializedBoss, "specialFrames", frames["Special"]);
        serializedBoss.ApplyModifiedPropertiesWithoutUndo();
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
        ConfigureEnemyAudio(enemyObject.AddComponent<SeaportAudio>(), kind);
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

    private static GameObject CreateOrUpdateFastPatrolPrefab(GameObject contactPrefab,
        EnemyProjectile rageProjectilePrefab)
    {
        if (contactPrefab == null || rageProjectilePrefab == null)
        {
            return null;
        }

        var existing = AssetDatabase.LoadAssetAtPath<GameObject>(FastPatrolPrefabPath);
        if (IsConfiguredFastPatrolPrefab(existing, contactPrefab, rageProjectilePrefab))
        {
            return existing;
        }

        var contents = PrefabUtility.LoadPrefabContents(PatrolPrefabPath);
        try
        {
            contents.name = "SeaportRedFastContactEnemy";
            contents.transform.localScale = Vector3.one * FastPatrolScale;
            var patrol = contents.GetComponent<EnemyPatrol>();
            var serializedPatrol = new SerializedObject(patrol);
            serializedPatrol.FindProperty("speed").floatValue = FastPatrolSpeed;
            serializedPatrol.FindProperty("initialDirection").intValue = -1;
            serializedPatrol.ApplyModifiedPropertiesWithoutUndo();

            var health = contents.GetComponent<Health>();
            if (health == null)
            {
                return null;
            }

            var serializedHealth = new SerializedObject(health);
            serializedHealth.FindProperty("maxHealth").intValue = BossAndGuardHealth;
            serializedHealth.FindProperty("hitColor").colorValue = FastPatrolHitColor;
            serializedHealth.FindProperty("hitFlashDuration").floatValue = FastPatrolHitFlashDuration;
            serializedHealth.ApplyModifiedPropertiesWithoutUndo();

            var serializedAudio = new SerializedObject(contents.GetComponent<SeaportAudio>());
            serializedAudio.FindProperty("enemyDeathPitch").floatValue = FastPatrolDeathPitch;
            serializedAudio.ApplyModifiedPropertiesWithoutUndo();

            var serializedAnimator = new SerializedObject(contents.GetComponent<EnemySpriteAnimator>());
            serializedAnimator.FindProperty("playHurtAnimation").boolValue = false;
            serializedAnimator.ApplyModifiedPropertiesWithoutUndo();

            serializedPatrol = new SerializedObject(patrol);
            serializedPatrol.FindProperty("rageProjectilePrefab").objectReferenceValue = rageProjectilePrefab;
            serializedPatrol.FindProperty("rageProjectileSpeed").floatValue = FastPatrolRageProjectileSpeed;
            serializedPatrol.FindProperty("rageVolleyInterval").floatValue = FastPatrolRageVolleyInterval;
            serializedPatrol.FindProperty("rageMovementSpeedMultiplier").floatValue =
                FastPatrolRageMovementSpeedMultiplier;
            serializedPatrol.FindProperty("rageTint").colorValue = FastPatrolRageTint;
            serializedPatrol.ApplyModifiedPropertiesWithoutUndo();

            var renderer = contents.GetComponentInChildren<SpriteRenderer>();
            if (renderer == null)
            {
                return null;
            }

            renderer.color = FastPatrolColor;
            return PrefabUtility.SaveAsPrefabAsset(contents, FastPatrolPrefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(contents);
        }
    }

    private static bool IsConfiguredFastPatrolPrefab(GameObject prefab, GameObject contactPrefab,
        EnemyProjectile rageProjectilePrefab)
    {
        if (prefab == null || contactPrefab == null || prefab.GetComponent<EnemyPatrol>() == null ||
            prefab.GetComponent<Health>() == null || prefab.GetComponent<EnemyContactDamage>() == null ||
            prefab.GetComponent<EnemySpriteAnimator>() == null || prefab.GetComponent<BoxCollider2D>() == null ||
            prefab.GetComponent<Rigidbody2D>() == null ||
            !IsAudioConfigured(prefab.GetComponent<SeaportAudio>(), EnemyKind.Patrol, FastPatrolDeathPitch))
        {
            return false;
        }

        var serializedPatrol = new SerializedObject(prefab.GetComponent<EnemyPatrol>());
        var serializedHealth = new SerializedObject(prefab.GetComponent<Health>());
        var serializedAnimator = new SerializedObject(prefab.GetComponent<EnemySpriteAnimator>());
        var renderer = prefab.GetComponentInChildren<SpriteRenderer>();
        var sourceAnimator = new SerializedObject(contactPrefab.GetComponent<EnemySpriteAnimator>());
        var fastAnimator = new SerializedObject(prefab.GetComponent<EnemySpriteAnimator>());
        var animationMatches = SerializedSpritesMatch(fastAnimator.FindProperty("idleFrames"),
                                   sourceAnimator.FindProperty("idleFrames")) &&
                               SerializedSpritesMatch(fastAnimator.FindProperty("movingFrames"),
                                   sourceAnimator.FindProperty("movingFrames")) &&
                               SerializedSpritesMatch(fastAnimator.FindProperty("attackFrames"),
                                   sourceAnimator.FindProperty("attackFrames")) &&
                               SerializedSpritesMatch(fastAnimator.FindProperty("hurtFrames"),
                                   sourceAnimator.FindProperty("hurtFrames")) &&
                               SerializedSpritesMatch(fastAnimator.FindProperty("deathFrames"),
                                   sourceAnimator.FindProperty("deathFrames"));
        return renderer != null && renderer.color == FastPatrolColor && animationMatches &&
               Mathf.Approximately(prefab.transform.localScale.x, FastPatrolScale) &&
               Mathf.Approximately(prefab.transform.localScale.y, FastPatrolScale) &&
               !serializedAnimator.FindProperty("playHurtAnimation").boolValue &&
               Mathf.Approximately(serializedPatrol.FindProperty("speed").floatValue, FastPatrolSpeed) &&
               serializedHealth.FindProperty("maxHealth").intValue == BossAndGuardHealth &&
               serializedHealth.FindProperty("hitColor").colorValue == FastPatrolHitColor &&
               Mathf.Approximately(serializedHealth.FindProperty("hitFlashDuration").floatValue,
                   FastPatrolHitFlashDuration) &&
               serializedPatrol.FindProperty("rageProjectilePrefab").objectReferenceValue == rageProjectilePrefab &&
               Mathf.Approximately(serializedPatrol.FindProperty("rageProjectileSpeed").floatValue,
                   FastPatrolRageProjectileSpeed) &&
               Mathf.Approximately(serializedPatrol.FindProperty("rageVolleyInterval").floatValue,
                   FastPatrolRageVolleyInterval) &&
               Mathf.Approximately(serializedPatrol.FindProperty("rageMovementSpeedMultiplier").floatValue,
                   FastPatrolRageMovementSpeedMultiplier) &&
               serializedPatrol.FindProperty("rageTint").colorValue == FastPatrolRageTint &&
               serializedPatrol.FindProperty("initialDirection").intValue == -1;
    }

    private static bool SerializedSpritesMatch(SerializedProperty first, SerializedProperty second)
    {
        if (first == null || second == null || first.arraySize != second.arraySize)
        {
            return false;
        }

        for (var i = 0; i < first.arraySize; i++)
        {
            if (first.GetArrayElementAtIndex(i).objectReferenceValue !=
                second.GetArrayElementAtIndex(i).objectReferenceValue)
            {
                return false;
            }
        }

        return true;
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
        var audioConfigured = IsAudioConfigured(prefab.GetComponent<SeaportAudio>(), kind);
        var alignmentProperty = serializedAnimator.FindProperty("alignVisualToColliderBottom");
        var hurtAnimationProperty = serializedAnimator.FindProperty("playHurtAnimation");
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
        if (!audioConfigured || alignmentProperty == null || alignmentProperty.boolValue != alignVisualToColliderBottom ||
            hurtAnimationProperty == null || !hurtAnimationProperty.boolValue ||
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

    private static bool ConfigureMedkitDrop(GameObject prefab, Sprite icon, AudioClip pickupSound, float chance,
        Sprite bossIcon = null)
    {
        var prefabPath = AssetDatabase.GetAssetPath(prefab);
        if (string.IsNullOrEmpty(prefabPath))
        {
            return false;
        }

        var contents = PrefabUtility.LoadPrefabContents(prefabPath);
        try
        {
            var drop = contents.GetComponent<MedkitDrop>();
            var changed = drop == null;
            if (drop == null)
            {
                drop = contents.AddComponent<MedkitDrop>();
            }

            var serializedDrop = new SerializedObject(drop);
            changed |= SetObjectReference(serializedDrop, "medkitSprite", icon);
            changed |= SetObjectReference(serializedDrop, "bossMedkitSprite", bossIcon);
            changed |= SetObjectReference(serializedDrop, "pickupSound", pickupSound);
            changed |= SetFloat(serializedDrop, "dropChance", chance);
            if (changed)
            {
                serializedDrop.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(contents, prefabPath);
            }

            return changed;
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(contents);
        }
    }

    private static void ConfigureEnemyAudio(SeaportAudio audioPlayer, EnemyKind kind)
    {
        var dogAttackClip = kind == EnemyKind.Patrol ? LoadAudioClip("Bark5.wav") : null;
        var flyerAttackClip = kind == EnemyKind.Flyer ? LoadAudioClip("Engine_loopable.wav") : null;
        var projectileShotClip = kind == EnemyKind.Patrol || kind == EnemyKind.Shooter
            ? LoadAudioClip("Blaster laser.wav")
            : null;
        var enemyDeathClip = kind switch
        {
            EnemyKind.Patrol => LoadAudioClip("Hovering_robot_sting.wav"),
            EnemyKind.Shooter => LoadAudioClip("Punch.wav"),
            EnemyKind.Flyer => LoadAudioClip("Explosion.wav"),
            _ => null
        };

        ConfigureAudio(audioPlayer, null, null, dogAttackClip, flyerAttackClip, enemyDeathClip, null,
            projectileShotClip);
    }

    private static void ConfigureAudio(SeaportAudio audioPlayer, AudioClip playerShotClip,
        AudioClip playerDeathClip, AudioClip dogAttackClip, AudioClip flyerAttackClip, AudioClip enemyDeathClip,
        AudioClip bossMeleeClip, AudioClip projectileShotClip = null, float enemyDeathPitch = 1f)
    {
        var serializedAudio = new SerializedObject(audioPlayer);
        SetObjectReference(serializedAudio, "playerShotClip", playerShotClip);
        SetObjectReference(serializedAudio, "playerDeathClip", playerDeathClip);
        SetObjectReference(serializedAudio, "dogAttackClip", dogAttackClip);
        SetObjectReference(serializedAudio, "flyerAttackClip", flyerAttackClip);
        SetObjectReference(serializedAudio, "enemyDeathClip", enemyDeathClip);
        SetObjectReference(serializedAudio, "bossMeleeClip", bossMeleeClip);
        SetObjectReference(serializedAudio, "doorCloseClip", null);
        SetObjectReference(serializedAudio, "projectileShotClip", projectileShotClip);
        SetFloat(serializedAudio, "enemyDeathPitch", enemyDeathPitch);
        SetFloat(serializedAudio, "flyerAttackTailDuration", 0.65f);
        serializedAudio.ApplyModifiedPropertiesWithoutUndo();
    }

    private static bool IsAudioConfigured(SeaportAudio audioPlayer, EnemyKind kind, float enemyDeathPitch = 1f)
    {
        if (audioPlayer == null)
        {
            return false;
        }

        AudioClip dogAttackClip = null;
        AudioClip flyerAttackClip = null;
        AudioClip enemyDeathClip = null;
        AudioClip bossMeleeClip = null;
        AudioClip projectileShotClip = null;
        switch (kind)
        {
            case EnemyKind.Patrol:
                dogAttackClip = LoadAudioClip("Bark5.wav");
                enemyDeathClip = LoadAudioClip("Hovering_robot_sting.wav");
                projectileShotClip = LoadAudioClip("Blaster laser.wav");
                break;
            case EnemyKind.Shooter:
                enemyDeathClip = LoadAudioClip("Punch.wav");
                projectileShotClip = LoadAudioClip("Blaster laser.wav");
                break;
            case EnemyKind.Flyer:
                flyerAttackClip = LoadAudioClip("Engine_loopable.wav");
                enemyDeathClip = LoadAudioClip("Explosion.wav");
                break;
            case EnemyKind.Boss:
                enemyDeathClip = LoadAudioClip("Explosion2.wav");
                bossMeleeClip = LoadAudioClip("Press.wav");
                projectileShotClip = LoadAudioClip("Blaster laser.wav");
                break;
        }

        var serializedAudio = new SerializedObject(audioPlayer);
        return serializedAudio.FindProperty("playerShotClip").objectReferenceValue == null &&
               serializedAudio.FindProperty("playerDeathClip").objectReferenceValue == null &&
               serializedAudio.FindProperty("dogAttackClip").objectReferenceValue == dogAttackClip &&
               serializedAudio.FindProperty("flyerAttackClip").objectReferenceValue == flyerAttackClip &&
               serializedAudio.FindProperty("enemyDeathClip").objectReferenceValue == enemyDeathClip &&
               serializedAudio.FindProperty("bossMeleeClip").objectReferenceValue == bossMeleeClip &&
               serializedAudio.FindProperty("doorCloseClip").objectReferenceValue == null &&
               serializedAudio.FindProperty("projectileShotClip").objectReferenceValue == projectileShotClip &&
               Mathf.Approximately(serializedAudio.FindProperty("enemyDeathPitch").floatValue, enemyDeathPitch) &&
               Mathf.Approximately(serializedAudio.FindProperty("flyerAttackTailDuration").floatValue, 0.65f);
    }

    private static AudioClip LoadAudioClip(string fileName)
    {
        return AssetDatabase.LoadAssetAtPath<AudioClip>(AudioFolderPath + fileName);
    }

    private static void ConfigureAnimator(EnemySpriteAnimator animator, SpriteRenderer renderer, Transform visual,
        Sprite[] idleFrames, Sprite[] movingFrames, Sprite[] attackFrames, Sprite[] hurtFrames, Sprite[] deathFrames,
        bool alignVisualToColliderBottom)
    {
        var serializedAnimator = new SerializedObject(animator);
        serializedAnimator.FindProperty("spriteRenderer").objectReferenceValue = renderer;
        serializedAnimator.FindProperty("visualTransform").objectReferenceValue = visual;
        serializedAnimator.FindProperty("alignVisualToColliderBottom").boolValue = alignVisualToColliderBottom;
        serializedAnimator.FindProperty("playHurtAnimation").boolValue = true;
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

    private static bool UpdateArena(GameObject contactPrefab, GameObject fastPatrolPrefab,
        GameObject shooterPrefab, GameObject flyerPrefab, GameObject bossPrefab)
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
                Debug.LogError("Prototype Arena root was not found in Level.");
                return false;
            }

            var changed = RemoveOldEnemyInstance(arena.transform, "Enemy Patrol");
            changed |= RemoveOldEnemyInstance(arena.transform, "Enemy Shooter");
            changed |= RemoveOldEnemyInstance(arena.transform, "Enemy Flyer");
            changed |= RemoveOldEnemyInstance(arena.transform, "Seaport Boss");

            var generator = arena.GetComponent<SeaportLevelGenerator>();
            if (generator == null)
            {
                generator = arena.AddComponent<SeaportLevelGenerator>();
                changed = true;
            }

            var gridTransform = arena.transform.Find("Seaport Tilemap Grid");
            var tilemapTransform = gridTransform != null ? gridTransform.Find("Seaport Terrain") : null;
            var terrainGrid = gridTransform != null ? gridTransform.GetComponent<Grid>() : null;
            var terrain = tilemapTransform != null ? tilemapTransform.GetComponent<Tilemap>() : null;
            var playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath);
            changed |= generator.Configure(terrainGrid, terrain, LoadTerrainTiles(), playerPrefab, contactPrefab,
                fastPatrolPrefab, shooterPrefab, flyerPrefab, bossPrefab,
                AssetDatabase.LoadAssetAtPath<AudioClip>(AudioFolderPath + "Push_slide_door.wav"),
                LoadAudioClip("Track Lab.wav"), LoadAudioClip("Track Industrial.wav"),
                LoadSprite("Assets/Art/UI/2 Bars/HealthBar1.png"),
                LoadSprite("Assets/Art/UI/2 Bars/HealthBar4.png"),
                LoadSprite("Assets/Art/UI/2 Bars/HealthBar5.png"),
                AssetDatabase.LoadAssetAtPath<Font>("Assets/Art/UI/10 Font/CyberpunkCraftpixPixel.otf"),
                LoadAudioClip("Click_digital_2.wav"), LoadAudioClip("Melody_of_attraction_loopable.wav"),
                LoadRunTimerDigits(), LoadSprite("Assets/Art/UI/8 Cursors/2.png"),
                LoadSprite("Assets/Art/UI/1 Frames/Frame_02.png"));
            if (changed)
            {
                EditorUtility.SetDirty(generator);
            }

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


    private static bool RemoveOldEnemyInstance(Transform arena, string objectName)
    {
        var existing = arena.Find(objectName);
        if (existing == null)
        {
            return false;
        }

        Undo.DestroyObjectImmediate(existing.gameObject);
        return true;
    }

    private static Tile[] LoadTerrainTiles()
    {
        var tiles = new Tile[13];
        for (var tileNumber = 1; tileNumber <= tiles.Length; tileNumber++)
        {
            var index = tileNumber - 1;
            var column = index % 5;
            var row = 3 - index / 5;
            var path = $"{TilesFolder}/Tileset_r{row:00}_c{column:00}.asset";
            tiles[index] = AssetDatabase.LoadAssetAtPath<Tile>(path);
        }

        return tiles;
    }

    private static Sprite LoadSprite(string path)
    {
        foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(path))
        {
            if (asset is Sprite sprite)
            {
                return sprite;
            }
        }

        return null;
    }

    private static Sprite[] LoadRunTimerDigits()
    {
        var digits = new Sprite[10];
        for (var i = 0; i < digits.Length; i++)
        {
            digits[i] = LoadSprite($"Assets/Art/UI/7 Numbers/{i}.png");
        }

        return digits;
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
        Flyer,
        Boss
    }
}