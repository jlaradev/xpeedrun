using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class PlayerLocomotionSetup
{
    private const string PlayerPrefabPath = "Assets/Prefabs/Player.prefab";
    private const string ScenePath = "Assets/Scenes/Level.unity";
    private const string PhysicsMaterialPath = "Assets/Settings/PrototypeNoFriction.physicsMaterial2D";
    private const float PlayerScale = 0.8f;
    private const float PlayerColliderWidth = 0.62f;
    private const float DashJumpMomentumDuration = 0.25f;
    private const float JumpSpeed = 12.5f;
    private const float WallCheckDistance = 0.08f;
    private const float WallSlideSpeed = 2.5f;
    private const float WallJumpHorizontalSpeed = 12f;
    private const float WallJumpTowardWallHorizontalSpeed = 16f;
    private const float WallJumpVerticalSpeed = 12.5f;
    private const float WallJumpMomentumDuration = 0.18f;

    static PlayerLocomotionSetup()
    {
        EditorApplication.delayCall += UpdatePrototypePhysics;
    }

    private static void UpdatePrototypePhysics()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            return;
        }

        SeaportSceneSetup.EnsureSceneAssets();

        var prefabAsset = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath);
        if (prefabAsset == null)
        {
            return;
        }

        var noFrictionMaterial = LoadOrCreateNoFrictionMaterial();
        var prefabChanged = UpdatePlayerPrefab(noFrictionMaterial);
        var sceneChanged = UpdateArenaColliders(noFrictionMaterial);

        if (prefabChanged || sceneChanged)
        {
            AssetDatabase.SaveAssets();
            Debug.Log("Player locomotion settings, including wall slide and wall jump, updated.");
        }
    }

    private static PhysicsMaterial2D LoadOrCreateNoFrictionMaterial()
    {
        var material = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>(PhysicsMaterialPath);
        if (material == null)
        {
            material = new PhysicsMaterial2D("Prototype No Friction");
            AssetDatabase.CreateAsset(material, PhysicsMaterialPath);
        }

        material.friction = 0f;
        material.bounciness = 0f;
        EditorUtility.SetDirty(material);
        return material;
    }

    private static bool UpdatePlayerPrefab(PhysicsMaterial2D noFrictionMaterial)
    {
        var prefabContents = PrefabUtility.LoadPrefabContents(PlayerPrefabPath);
        try
        {
            var changed = false;
            var locomotion = prefabContents.GetComponent<PlayerLocomotion>();
            if (locomotion == null)
            {
                locomotion = prefabContents.AddComponent<PlayerLocomotion>();
                changed = true;
            }

            var targetScale = Vector3.one * PlayerScale;
            if (prefabContents.transform.localScale != targetScale)
            {
                prefabContents.transform.localScale = targetScale;
                changed = true;
            }

            var playerCollider = prefabContents.GetComponent<BoxCollider2D>();
            if (playerCollider != null)
            {
                var targetColliderSize = new Vector2(PlayerColliderWidth, playerCollider.size.y);
                if (playerCollider.size != targetColliderSize)
                {
                    playerCollider.size = targetColliderSize;
                    changed = true;
                }

                if (playerCollider.sharedMaterial != noFrictionMaterial)
                {
                    playerCollider.sharedMaterial = noFrictionMaterial;
                    changed = true;
                }
            }

            var serializedLocomotion = new SerializedObject(locomotion);
            var momentumDuration = serializedLocomotion.FindProperty("dashJumpMomentumDuration");
            if (momentumDuration != null &&
                !Mathf.Approximately(momentumDuration.floatValue, DashJumpMomentumDuration))
            {
                momentumDuration.floatValue = DashJumpMomentumDuration;
                serializedLocomotion.ApplyModifiedPropertiesWithoutUndo();
                changed = true;
            }

            var jumpSpeed = serializedLocomotion.FindProperty("jumpSpeed");
            if (jumpSpeed != null && !Mathf.Approximately(jumpSpeed.floatValue, JumpSpeed))
            {
                jumpSpeed.floatValue = JumpSpeed;
                serializedLocomotion.ApplyModifiedPropertiesWithoutUndo();
                changed = true;
            }

            var wallJumpChanged = SetFloat(serializedLocomotion, "wallCheckDistance", WallCheckDistance);
            wallJumpChanged |= SetFloat(serializedLocomotion, "wallSlideSpeed", WallSlideSpeed);
            wallJumpChanged |= SetFloat(serializedLocomotion,
                "wallJumpHorizontalSpeed", WallJumpHorizontalSpeed);
            wallJumpChanged |= SetFloat(serializedLocomotion,
                "wallJumpTowardWallHorizontalSpeed", WallJumpTowardWallHorizontalSpeed);
            wallJumpChanged |= SetFloat(serializedLocomotion,
                "wallJumpVerticalSpeed", WallJumpVerticalSpeed);
            wallJumpChanged |= SetFloat(serializedLocomotion,
                "wallJumpMomentumDuration", WallJumpMomentumDuration);
            if (wallJumpChanged)
            {
                serializedLocomotion.ApplyModifiedPropertiesWithoutUndo();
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

    private static bool SetFloat(SerializedObject serializedObject, string propertyName, float value)
    {
        var property = serializedObject.FindProperty(propertyName);
        if (property == null || Mathf.Approximately(property.floatValue, value))
        {
            return false;
        }

        property.floatValue = value;
        return true;
    }

    private static bool UpdateArenaColliders(PhysicsMaterial2D noFrictionMaterial)
    {
        var scene = SceneManager.GetSceneByPath(ScenePath);
        var openedForSetup = !scene.IsValid() || !scene.isLoaded;
        if (openedForSetup)
        {
            scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
        }

        try
        {
            GameObject arena = null;
            foreach (var root in scene.GetRootGameObjects())
            {
                if (root.name == "Prototype Arena")
                {
                    arena = root;
                    break;
                }
            }

            if (arena == null)
            {
                return false;
            }

            var changed = false;
            foreach (var collider in arena.GetComponentsInChildren<Collider2D>(true))
            {
                if (collider.sharedMaterial != noFrictionMaterial)
                {
                    collider.sharedMaterial = noFrictionMaterial;
                    changed = true;
                }
            }

            if (changed)
            {
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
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
}