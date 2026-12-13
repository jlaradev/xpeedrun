using UnityEditor;
using UnityEngine;

[InitializeOnLoad]
public static class CombatPrototypeSetup
{
    private const string PlayerPrefabPath = "Assets/Prefabs/Player.prefab";
    private const string ProjectilePrefabPath = "Assets/Prefabs/PlayerProjectile.prefab";
    private const string SpritePath = "Assets/Art/PrototypePixel.png";
    private const float ProjectileSpawnOffset = 0.62f;

    static CombatPrototypeSetup()
    {
        EditorApplication.delayCall += SetupCombatPrototype;
    }

    private static void SetupCombatPrototype()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            return;
        }

        var playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath);
        var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(SpritePath);
        if (playerPrefab == null || sprite == null)
        {
            return;
        }

        var projectilePrefab = CreateProjectilePrefab(sprite);
        if (projectilePrefab == null)
        {
            Debug.LogError("Combat prototype prefabs could not be created.");
            return;
        }

        var playerChanged = UpdatePlayerPrefab(projectilePrefab);
        if (playerChanged)
        {
            AssetDatabase.SaveAssets();
            Debug.Log("Player weapon and projectile configured.");
        }
    }

    private static PlayerProjectile CreateProjectilePrefab(Sprite sprite)
    {
        var existingPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(ProjectilePrefabPath);
        if (existingPrefab != null)
        {
            return existingPrefab.GetComponent<PlayerProjectile>();
        }

        var projectileObject = new GameObject("PlayerProjectile");
        projectileObject.transform.localScale = new Vector3(0.28f, 0.14f, 1f);

        var renderer = projectileObject.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.color = new Color(1f, 0.78f, 0.2f);
        renderer.sortingOrder = 3;

        var body = projectileObject.AddComponent<Rigidbody2D>();
        body.gravityScale = 0f;
        body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        body.constraints = RigidbodyConstraints2D.FreezeRotation;

        var collider = projectileObject.AddComponent<BoxCollider2D>();
        collider.isTrigger = true;

        projectileObject.AddComponent<PlayerProjectile>();
        var prefab = PrefabUtility.SaveAsPrefabAsset(projectileObject, ProjectilePrefabPath);
        Object.DestroyImmediate(projectileObject);
        return prefab.GetComponent<PlayerProjectile>();
    }


    private static bool UpdatePlayerPrefab(PlayerProjectile projectilePrefab)
    {
        var prefabContents = PrefabUtility.LoadPrefabContents(PlayerPrefabPath);
        try
        {
            var changed = false;
            var weapon = prefabContents.GetComponent<PlayerWeapon>();
            if (weapon == null)
            {
                weapon = prefabContents.AddComponent<PlayerWeapon>();
                changed = true;
            }

            var serializedWeapon = new SerializedObject(weapon);
            var projectileProperty = serializedWeapon.FindProperty("projectilePrefab");
            if (projectileProperty.objectReferenceValue != projectilePrefab)
            {
                projectileProperty.objectReferenceValue = projectilePrefab;
                changed = true;
            }

            var spawnOffsetProperty = serializedWeapon.FindProperty("spawnOffset");
            if (!Mathf.Approximately(spawnOffsetProperty.floatValue, ProjectileSpawnOffset))
            {
                spawnOffsetProperty.floatValue = ProjectileSpawnOffset;
                changed = true;
            }

            if (changed)
            {
                serializedWeapon.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(prefabContents, PlayerPrefabPath);
            }

            return changed;
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(prefabContents);
        }
    }

}