using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class EnemyPrototypeSetup
{
    private const string PlayerPrefabPath = "Assets/Prefabs/Player.prefab";
    private const string EnemyProjectilePrefabPath = "Assets/Prefabs/EnemyProjectile.prefab";
    private const string PatrolEnemyPrefabPath = "Assets/Prefabs/PatrolEnemy.prefab";
    private const string ShooterEnemyPrefabPath = "Assets/Prefabs/ShooterEnemy.prefab";
    private const string SpritePath = "Assets/Art/PrototypePixel.png";
    private const string ScenePath = "Assets/Scenes/Level.unity";

    static EnemyPrototypeSetup()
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

        var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(SpritePath);
        var playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath);
        if (sprite == null || playerPrefab == null)
        {
            return;
        }

        var enemyProjectile = CreateEnemyProjectile(sprite);
        var patrolEnemy = CreateEnemyPrefab<EnemyPatrol>(PatrolEnemyPrefabPath, "PatrolEnemy", sprite,
            new Color(1f, 0.32f, 0.2f), true);
        var shooterEnemy = CreateEnemyPrefab<EnemyShooter>(ShooterEnemyPrefabPath, "ShooterEnemy", sprite,
            new Color(0.92f, 0.55f, 0.2f), false);
        if (enemyProjectile == null || patrolEnemy == null || shooterEnemy == null)
        {
            Debug.LogError("Enemy prototype prefabs could not be created.");
            return;
        }

        ConfigureShooter(enemyProjectile);
        var playerChanged = UpdatePlayerPrefab();
        var sceneChanged = UpdateArena(patrolEnemy.gameObject, shooterEnemy.gameObject);
        if (playerChanged || sceneChanged)
        {
            AssetDatabase.SaveAssets();
            Debug.Log("Player health and enemy prefabs configured for the Seaport arena.");
        }
    }

    private static EnemyProjectile CreateEnemyProjectile(Sprite sprite)
    {
        var existingPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(EnemyProjectilePrefabPath);
        if (existingPrefab != null)
        {
            return existingPrefab.GetComponent<EnemyProjectile>();
        }

        var projectileObject = new GameObject("EnemyProjectile");
        projectileObject.transform.localScale = new Vector3(0.22f, 0.22f, 1f);

        var renderer = projectileObject.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.color = Color.red;
        renderer.sortingOrder = 3;

        var body = projectileObject.AddComponent<Rigidbody2D>();
        body.gravityScale = 0f;
        body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        body.constraints = RigidbodyConstraints2D.FreezeRotation;

        var collider = projectileObject.AddComponent<BoxCollider2D>();
        collider.isTrigger = true;
        projectileObject.AddComponent<EnemyProjectile>();

        var prefab = PrefabUtility.SaveAsPrefabAsset(projectileObject, EnemyProjectilePrefabPath);
        Object.DestroyImmediate(projectileObject);
        return prefab.GetComponent<EnemyProjectile>();
    }

    private static T CreateEnemyPrefab<T>(string prefabPath, string objectName, Sprite sprite, Color color,
        bool patrol) where T : Component
    {
        var existingPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
        if (existingPrefab != null)
        {
            return existingPrefab.GetComponent<T>();
        }

        var enemyObject = new GameObject(objectName);
        enemyObject.transform.localScale = Vector3.one * 0.85f;

        var renderer = enemyObject.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.color = color;
        renderer.sortingOrder = 1;

        var collider = enemyObject.AddComponent<BoxCollider2D>();
        collider.isTrigger = false;

        var body = enemyObject.AddComponent<Rigidbody2D>();
        if (patrol)
        {
            body.mass = EnemyPatrol.DefaultBodyMass;
            body.gravityScale = 3f;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            body.constraints = RigidbodyConstraints2D.FreezeRotation;
        }
        else
        {
            body.bodyType = RigidbodyType2D.Static;
        }

        var health = enemyObject.AddComponent<Health>();
        ConfigureHealth(health, 3, true);
        enemyObject.AddComponent<EnemyContactDamage>();
        enemyObject.AddComponent<T>();

        var prefab = PrefabUtility.SaveAsPrefabAsset(enemyObject, prefabPath);
        Object.DestroyImmediate(enemyObject);
        return prefab.GetComponent<T>();
    }

    private static void ConfigureShooter(EnemyProjectile projectilePrefab)
    {
        var contents = PrefabUtility.LoadPrefabContents(ShooterEnemyPrefabPath);
        try
        {
            var prefabShooter = contents.GetComponent<EnemyShooter>();
            var serializedPrefabShooter = new SerializedObject(prefabShooter);
            serializedPrefabShooter.FindProperty("projectilePrefab").objectReferenceValue = projectilePrefab;
            serializedPrefabShooter.FindProperty("shotInterval").floatValue = 2.5f;
            serializedPrefabShooter.FindProperty("projectileSpeed").floatValue = 6f;
            serializedPrefabShooter.FindProperty("lineOfSightRetryInterval").floatValue = 0.15f;
            serializedPrefabShooter.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(contents, ShooterEnemyPrefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(contents);
        }
    }

    private static void ConfigureHealth(Health health, int maxHealth, bool destroyOnDeath)
    {
        var serializedHealth = new SerializedObject(health);
        serializedHealth.FindProperty("maxHealth").intValue = maxHealth;
        serializedHealth.FindProperty("destroyOnDeath").boolValue = destroyOnDeath;
        serializedHealth.ApplyModifiedPropertiesWithoutUndo();
    }

    private static bool UpdatePlayerPrefab()
    {
        var prefabContents = PrefabUtility.LoadPrefabContents(PlayerPrefabPath);
        try
        {
            var changed = false;
            var health = prefabContents.GetComponent<Health>();
            if (health == null)
            {
                health = prefabContents.AddComponent<Health>();
                changed = true;
            }

            ConfigureHealth(health, 5, false);
            var damageReceiver = prefabContents.GetComponent<PlayerDamageReceiver>();
            if (damageReceiver == null)
            {
                prefabContents.AddComponent<PlayerDamageReceiver>();
                changed = true;
            }

            if (changed)
            {
                PrefabUtility.SaveAsPrefabAsset(prefabContents, PlayerPrefabPath);
            }

            return changed;
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(prefabContents);
        }
    }

    private static bool UpdateArena(GameObject patrolPrefab, GameObject shooterPrefab)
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

            var changed = RemoveTargetDummies(arena);
            changed |= RemoveExperimentalGeometry(arena.transform);

            changed |= EnsureEnemyInstance(arena.transform, scene, patrolPrefab, "Enemy Patrol",
                new Vector3(0f, -0.55f, 0f));
            changed |= EnsureEnemyInstance(arena.transform, scene, shooterPrefab, "Enemy Shooter",
                new Vector3(4f, 1.41f, 0f));
            changed |= UpdateCamera(scene);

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

    private static bool RemoveTargetDummies(GameObject arena)
    {
        var dummies = arena.GetComponentsInChildren<TargetDummy>(true);
        foreach (var dummy in dummies)
        {
            Undo.DestroyObjectImmediate(dummy.gameObject);
        }

        return dummies.Length > 0;
    }

    private static bool RemoveExperimentalGeometry(Transform arena)
    {
        var changed = false;
        var objectNames = new[]
        {
            "Ground", "Ground Left", "Ground Right", "Wall Jump Test Column", "Pit Floor", "Pit Wall Left",
            "Pit Wall Right", "Left Platform", "Right Platform", "Center Platform", "Obstacle"
        };

        foreach (var objectName in objectNames)
        {
            var existing = arena.Find(objectName);
            if (existing == null)
            {
                continue;
            }

            Undo.DestroyObjectImmediate(existing.gameObject);
            changed = true;
        }

        return changed;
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


    private static bool UpdateCamera(Scene scene)
    {
        foreach (var root in scene.GetRootGameObjects())
        {
            var camera = root.GetComponent<Camera>();
            if (camera == null || !camera.orthographic || !Mathf.Approximately(camera.orthographicSize, 6.75f))
            {
                continue;
            }

            return false;
        }

        foreach (var root in scene.GetRootGameObjects())
        {
            var camera = root.GetComponent<Camera>();
            if (camera != null && camera.orthographic)
            {
                camera.orthographicSize = 6.75f;
                return true;
            }
        }

        return false;
    }
}