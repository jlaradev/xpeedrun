using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.U2D.Sprites;
using UnityEngine;

[InitializeOnLoad]
public static class CyborgPlayerSetup
{
    private const string PlayerPrefabPath = "Assets/Prefabs/Player.prefab";
    private const string ProjectilePrefabPath = "Assets/Prefabs/PlayerProjectile.prefab";
    private const string AnimationFolderPath = "Assets/Animations";
    private const string PlayerAnimationFolderPath = "Assets/Animations/Player";
    private const string CyborgAnimationFolderPath = "Assets/Animations/Player/Cyborg";
    private const string PlayerControllerPath = "Assets/Animations/Player/Cyborg/Player.controller";
    private const string MuzzleControllerPath = "Assets/Animations/Player/Cyborg/MuzzleFlash.controller";
    private const string IdlePath = "Assets/Art/Player/Characters/Cyborg/Idle1.png";
    private const string WalkPath = "Assets/Art/Player/Characters/Cyborg/Walk1.png";
    private const string RunPath = "Assets/Art/Player/Characters/Cyborg/Run1.png";
    private const string JumpPath = "Assets/Art/Player/Characters/Cyborg/Jump1.png";
    private const string HurtPath = "Assets/Art/Player/Characters/Cyborg/Cyborg_hurt.png";
    private const string DeathPath = "Assets/Art/Player/Characters/Cyborg/Cyborg_death.png";
    private const string HandPath = "Assets/Art/Player/Equipment/Hands/Cyborg/8.png";
    private const string GunPath = "Assets/Art/Player/Equipment/Weapons/8_1.png";
    private const string BulletPath = "Assets/Art/Player/Equipment/Projectiles/8.png";
    private const string MuzzleFlashPath = "Assets/Art/Player/Equipment/Effects/8_1.png";
    private const int BodyPixelsPerUnit = 36;
    private const float BodyFrameRate = 12f;
    private const float MuzzleFlashFrameRate = 24f;
    private const float DeathFrameRate = 8f;

    static CyborgPlayerSetup()
    {
        EditorApplication.delayCall += SetupCyborgPlayer;
    }

    private static void SetupCyborgPlayer()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            return;
        }

        if (!MigrateLegacyAssetLayout())
        {
            return;
        }

        if (!EnsureAnimationFolders())
        {
            return;
        }
        ConfigureSpriteImport(IdlePath, BodyPixelsPerUnit, new Vector2(0.5f, 0f));
        ConfigureSpriteImport(WalkPath, BodyPixelsPerUnit, new Vector2(0.5f, 0f));
        ConfigureSpriteImport(RunPath, BodyPixelsPerUnit, new Vector2(0.5f, 0f));
        ConfigureSpriteImport(JumpPath, BodyPixelsPerUnit, new Vector2(0.5f, 0f));
        ConfigureSpriteImport(HurtPath, BodyPixelsPerUnit, new Vector2(0.5f, 0f));
        ConfigureSpriteImport(DeathPath, BodyPixelsPerUnit, new Vector2(0.5f, 0f));
        ConfigureSpriteImport(HandPath, BodyPixelsPerUnit, new Vector2(0.5f, 0.5f));
        ConfigureSpriteImport(GunPath, BodyPixelsPerUnit, new Vector2(0.5f, 0.5f));
        ConfigureSpriteImport(BulletPath, BodyPixelsPerUnit, new Vector2(0.5f, 0.5f));
        ConfigureSpriteImport(MuzzleFlashPath, BodyPixelsPerUnit, new Vector2(0.5f, 0.5f));

        var idleFrames = LoadSprites(IdlePath);
        var walkFrames = LoadSprites(WalkPath);
        var runFrames = LoadSprites(RunPath);
        var jumpFrames = LoadSprites(JumpPath);
        var hurtFrames = LoadSprites(HurtPath);
        var deathFrames = LoadSprites(DeathPath);
        var handFrames = LoadSprites(HandPath);
        var gunFrames = LoadSprites(GunPath);
        var bulletFrames = LoadSprites(BulletPath);
        var muzzleFlashFrames = LoadSprites(MuzzleFlashPath);

        if (idleFrames.Length == 0 || walkFrames.Length == 0 || runFrames.Length == 0 ||
            jumpFrames.Length == 0 || hurtFrames.Length == 0 || deathFrames.Length == 0 ||
            handFrames.Length < 2 || gunFrames.Length == 0 ||
            bulletFrames.Length == 0 || muzzleFlashFrames.Length == 0)
        {
            Debug.LogError("Cyborg player setup could not load all selected sprites.");
            return;
        }

        var idleClip = CreateSpriteClip("Assets/Animations/Player/Cyborg/Idle.anim", "Idle",
            idleFrames, BodyFrameRate / 3f, true, "Visuals/Body");
        var walkClip = CreateSpriteClip("Assets/Animations/Player/Cyborg/Walk.anim", "Walk",
            walkFrames, BodyFrameRate * 2f / 3f, true, "Visuals/Body");
        var runClip = CreateSpriteClip("Assets/Animations/Player/Cyborg/Run.anim", "Run",
            runFrames, BodyFrameRate, true, "Visuals/Body");
        var jumpClip = CreateSpriteClip("Assets/Animations/Player/Cyborg/Jump.anim", "Jump",
            jumpFrames, BodyFrameRate * 2f / 3f, false, "Visuals/Body");
        var hurtClip = CreateSpriteClip("Assets/Animations/Player/Cyborg/Hurt.anim", "Hurt",
            hurtFrames, BodyFrameRate, false, "Visuals/Body");
        var deathClip = CreateSpriteClip("Assets/Animations/Player/Cyborg/Death.anim", "Death",
            deathFrames, DeathFrameRate, false, "Visuals/Body");
        var muzzleFlashClip = CreateSpriteClip(
            "Assets/Animations/Player/Cyborg/MuzzleFlash.anim", "MuzzleFlash",
            muzzleFlashFrames, MuzzleFlashFrameRate, false, "");

        var playerController = CreateAnimatorController(PlayerControllerPath,
            new[] { "Idle", "Walk", "Run", "Jump", "Hit", "Death" },
            new[] { idleClip, walkClip, runClip, jumpClip, hurtClip, deathClip }, "Idle");
        var muzzleController = CreateAnimatorController(MuzzleControllerPath,
            new[] { "MuzzleFlash" }, new[] { muzzleFlashClip }, "MuzzleFlash");
        var bulletSprite = bulletFrames[0];

        var playerChanged = UpdatePlayerPrefab(idleFrames[0], handFrames, gunFrames[0],
            muzzleFlashFrames[0], playerController, muzzleController,
            muzzleFlashFrames.Length / MuzzleFlashFrameRate);
        var projectileChanged = UpdateProjectilePrefab(bulletSprite);

        AssetDatabase.SaveAssets();
        if (playerChanged || projectileChanged)
        {
            Debug.Log("Cyborg player art, animations, weapon 8, and projectile 8 configured.");
        }
    }

    private static bool MigrateLegacyAssetLayout()
    {
        var destinationFolders = new[]
        {
            "Assets/Art/Player/Characters",
            "Assets/Art/Player/Equipment/Hands",
            CyborgAnimationFolderPath
        };
        foreach (var folderPath in destinationFolders)
        {
            if (!EnsureFolder(folderPath))
            {
                return false;
            }
        }

        var moves = new[]
        {
            new[] { "Assets/Art/Player/1 Characters/3 Cyborg", "Assets/Art/Player/Characters/Cyborg" },
            new[] { "Assets/Art/Player/3 Hands/3 Cyborg", "Assets/Art/Player/Equipment/Hands/Cyborg" },
            new[] { "Assets/Art/Player/2 Guns", "Assets/Art/Player/Equipment/Weapons" },
            new[] { "Assets/Art/Player/5 Bullets", "Assets/Art/Player/Equipment/Projectiles" },
            new[] { "Assets/Art/Player/4 Shoot_effects", "Assets/Art/Player/Equipment/Effects" },
            new[] { "Assets/Animations/Player/Cyborg.controller", PlayerControllerPath },
            new[] { "Assets/Animations/Player/CyborgMuzzleFlash.controller", MuzzleControllerPath },
            new[] { "Assets/Animations/Player/CyborgIdle.anim", "Assets/Animations/Player/Cyborg/Idle.anim" },
            new[] { "Assets/Animations/Player/CyborgWalk.anim", "Assets/Animations/Player/Cyborg/Walk.anim" },
            new[] { "Assets/Animations/Player/CyborgRun.anim", "Assets/Animations/Player/Cyborg/Run.anim" },
            new[] { "Assets/Animations/Player/CyborgJump.anim", "Assets/Animations/Player/Cyborg/Jump.anim" },
            new[] { "Assets/Animations/Player/CyborgHurt.anim", "Assets/Animations/Player/Cyborg/Hurt.anim" },
            new[] { "Assets/Animations/Player/CyborgDeath.anim", "Assets/Animations/Player/Cyborg/Death.anim" },
            new[]
            {
                "Assets/Animations/Player/CyborgMuzzleFlash.anim",
                "Assets/Animations/Player/Cyborg/MuzzleFlash.anim"
            }
        };

        var changed = false;
        foreach (var move in moves)
        {
            if (!MoveAssetIfNeeded(move[0], move[1], ref changed))
            {
                return false;
            }
        }

        var obsoleteCharacterFolders = new[]
        {
            "Assets/Art/Player/1 Characters/1 Biker",
            "Assets/Art/Player/1 Characters/2 Punk",
            "Assets/Art/Player/3 Hands/1 Biker",
            "Assets/Art/Player/3 Hands/2 Punk"
        };
        foreach (var folderPath in obsoleteCharacterFolders)
        {
            if (!DeleteLegacyFolder(folderPath, ref changed))
            {
                return false;
            }
        }

        DeleteLegacyFolderIfEmpty("Assets/Art/Player/1 Characters", ref changed);
        DeleteLegacyFolderIfEmpty("Assets/Art/Player/3 Hands", ref changed);
        if (changed)
        {
            AssetDatabase.SaveAssets();
            Debug.Log("Player art and Cyborg animations reorganized; Biker and Punk assets removed.");
        }

        return true;
    }

    private static bool EnsureAnimationFolders()
    {
        return EnsureFolder(AnimationFolderPath) && EnsureFolder(PlayerAnimationFolderPath) &&
               EnsureFolder(CyborgAnimationFolderPath);
    }

    private static bool EnsureFolder(string folderPath)
    {
        var pathParts = folderPath.Split('/');
        var currentPath = pathParts[0];
        for (var i = 1; i < pathParts.Length; i++)
        {
            if (!AssetDatabase.IsValidFolder(currentPath))
            {
                Debug.LogError($"Could not create asset folder because its parent is missing: {currentPath}");
                return false;
            }

            var nextPath = $"{currentPath}/{pathParts[i]}";
            if (!AssetDatabase.IsValidFolder(nextPath) &&
                string.IsNullOrEmpty(AssetDatabase.CreateFolder(currentPath, pathParts[i])))
            {
                Debug.LogError($"Could not create asset folder: {nextPath}");
                return false;
            }

            currentPath = nextPath;
        }

        return AssetDatabase.IsValidFolder(currentPath);
    }

    private static bool MoveAssetIfNeeded(string oldPath, string newPath, ref bool changed)
    {
        var sourceExists = AssetExistsAtPath(oldPath);
        var destinationExists = AssetExistsAtPath(newPath);
        if (!sourceExists && destinationExists)
        {
            return true;
        }

        if (!sourceExists || destinationExists)
        {
            Debug.LogError($"Cannot safely reorganize asset '{oldPath}' to '{newPath}'. " +
                           "The source or destination is missing or already exists.");
            return false;
        }

        var error = AssetDatabase.MoveAsset(oldPath, newPath);
        if (!string.IsNullOrEmpty(error))
        {
            Debug.LogError($"Could not move asset '{oldPath}' to '{newPath}': {error}");
            return false;
        }

        changed = true;
        return true;
    }

    private static bool AssetExistsAtPath(string assetPath)
    {
        return AssetDatabase.IsValidFolder(assetPath) || AssetDatabase.LoadMainAssetAtPath(assetPath) != null;
    }

    private static bool DeleteLegacyFolder(string folderPath, ref bool changed)
    {
        if (!AssetDatabase.IsValidFolder(folderPath))
        {
            return true;
        }

        if (!AssetDatabase.DeleteAsset(folderPath))
        {
            Debug.LogError($"Could not remove obsolete character assets from '{folderPath}'.");
            return false;
        }

        changed = true;
        return true;
    }

    private static void DeleteLegacyFolderIfEmpty(string folderPath, ref bool changed)
    {
        if (!AssetDatabase.IsValidFolder(folderPath))
        {
            return;
        }

        var containsAssets = AssetDatabase.GetAllAssetPaths()
            .Any(assetPath => assetPath.StartsWith(folderPath + "/"));
        if (containsAssets)
        {
            Debug.LogWarning($"Leaving non-empty legacy folder in place: {folderPath}");
            return;
        }

        if (AssetDatabase.DeleteAsset(folderPath))
        {
            changed = true;
        }
        else
        {
            Debug.LogWarning($"Could not remove empty legacy folder: {folderPath}");
        }
    }

    private static bool ConfigureSpriteImport(string assetPath, float pixelsPerUnit, Vector2 pivot)
    {
        var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (importer == null)
        {
            Debug.LogError($"Cyborg player sprite importer not found: {assetPath}");
            return false;
        }

        var factories = new SpriteDataProviderFactories();
        factories.Init();
        var dataProvider = factories.GetSpriteEditorDataProviderFromObject(importer);
        if (dataProvider == null)
        {
            Debug.LogError($"Sprite data provider not found: {assetPath}");
            return false;
        }

        dataProvider.InitSpriteEditorDataProvider();
        var spriteRects = dataProvider.GetSpriteRects();
        var changed = importer.filterMode != FilterMode.Point || importer.mipmapEnabled ||
                      importer.textureCompression != TextureImporterCompression.Uncompressed ||
                      !Mathf.Approximately(importer.spritePixelsPerUnit, pixelsPerUnit);

        foreach (var spriteRect in spriteRects)
        {
            if (spriteRect.alignment != SpriteAlignment.Custom || spriteRect.pivot != pivot)
            {
                spriteRect.alignment = SpriteAlignment.Custom;
                spriteRect.pivot = pivot;
                changed = true;
            }
        }

        if (!changed)
        {
            return false;
        }

        importer.filterMode = FilterMode.Point;
        importer.mipmapEnabled = false;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.spritePixelsPerUnit = pixelsPerUnit;
        dataProvider.SetSpriteRects(spriteRects);
        dataProvider.Apply();
        importer.SaveAndReimport();
        return true;
    }

    private static Sprite[] LoadSprites(string assetPath)
    {
        return AssetDatabase.LoadAllAssetsAtPath(assetPath)
            .OfType<Sprite>()
            .OrderBy(sprite => sprite.rect.x)
            .ToArray();
    }

    private static AnimationClip CreateSpriteClip(string assetPath, string clipName,
        Sprite[] sprites, float frameRate, bool loop, string bindingPath)
    {
        var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(assetPath);
        if (clip == null)
        {
            clip = new AnimationClip();
            AssetDatabase.CreateAsset(clip, assetPath);
        }

        clip.name = clipName;
        clip.frameRate = frameRate;
        var keyframes = new ObjectReferenceKeyframe[sprites.Length];
        for (var i = 0; i < sprites.Length; i++)
        {
            keyframes[i] = new ObjectReferenceKeyframe
            {
                time = i / frameRate,
                value = sprites[i]
            };
        }

        var binding = EditorCurveBinding.PPtrCurve(bindingPath, typeof(SpriteRenderer), "m_Sprite");
        AnimationUtility.SetObjectReferenceCurve(clip, binding, keyframes);
        var clipSettings = AnimationUtility.GetAnimationClipSettings(clip);
        clipSettings.loopTime = loop;
        AnimationUtility.SetAnimationClipSettings(clip, clipSettings);
        EditorUtility.SetDirty(clip);
        return clip;
    }

    private static AnimatorController CreateAnimatorController(string assetPath,
        string[] stateNames, AnimationClip[] clips, string defaultStateName)
    {
        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(assetPath);
        if (controller == null)
        {
            controller = AnimatorController.CreateAnimatorControllerAtPath(assetPath);
        }

        var stateMachine = controller.layers[0].stateMachine;
        for (var i = 0; i < clips.Length; i++)
        {
            var stateName = stateNames[i];
            var clip = clips[i];
            var state = stateMachine.states
                .Select(stateInfo => stateInfo.state)
                .FirstOrDefault(existingState => existingState.name == stateName);
            if (state == null)
            {
                state = stateMachine.AddState(stateName);
            }

            state.motion = clip;
            EditorUtility.SetDirty(state);
        }

        stateMachine.defaultState = stateMachine.states
            .Select(stateInfo => stateInfo.state)
            .FirstOrDefault(state => state.name == defaultStateName);
        EditorUtility.SetDirty(stateMachine);
        EditorUtility.SetDirty(controller);
        return controller;
    }

    private static bool UpdatePlayerPrefab(Sprite idleSprite, Sprite[] handSprites, Sprite gunSprite,
        Sprite muzzleFlashSprite, AnimatorController playerController,
        AnimatorController muzzleController, float muzzleFlashDuration)
    {
        var prefabContents = PrefabUtility.LoadPrefabContents(PlayerPrefabPath);
        try
        {
            var changed = false;
            var placeholderRenderer = prefabContents.GetComponent<SpriteRenderer>();
            if (placeholderRenderer != null)
            {
                Object.DestroyImmediate(placeholderRenderer, true);
                changed = true;
            }

            var visualsObject = GetOrCreateChild(prefabContents.transform, "Visuals", out var created);
            changed |= created;
            changed |= SetLocalTransform(visualsObject.transform, Vector3.zero, Quaternion.identity,
                Vector3.one);

            var bodyObject = GetOrCreateChild(visualsObject.transform, "Body", out created);
            changed |= created;
            changed |= SetLocalTransform(bodyObject.transform, new Vector3(0f, -0.5f, 0f),
                Quaternion.identity, Vector3.one);
            var bodyRenderer = GetOrAddComponent<SpriteRenderer>(bodyObject, out created);
            changed |= created;
            changed |= ConfigureRenderer(bodyRenderer, idleSprite, 2);

            var armObject = GetOrCreateChild(visualsObject.transform, "Arm", out created);
            changed |= created;
            changed |= SetLocalTransform(armObject.transform, new Vector3(0.3f, 0.12f, 0f),
                Quaternion.identity, Vector3.one);
            var armRenderer = GetOrAddComponent<SpriteRenderer>(armObject, out created);
            changed |= created;
            changed |= ConfigureRenderer(armRenderer, handSprites[0], 3);

            var handObject = GetOrCreateChild(visualsObject.transform, "Hand", out created);
            changed |= created;
            changed |= SetLocalTransform(handObject.transform, new Vector3(0.52f, 0.12f, 0f),
                Quaternion.identity, Vector3.one);
            var handRenderer = GetOrAddComponent<SpriteRenderer>(handObject, out created);
            changed |= created;
            changed |= ConfigureRenderer(handRenderer, handSprites[1], 4);

            var gunObject = GetOrCreateChild(visualsObject.transform, "Gun", out created);
            changed |= created;
            changed |= SetLocalTransform(gunObject.transform, new Vector3(0.72f, 0.12f, 0f),
                Quaternion.identity, new Vector3(0.9f, 0.9f, 1f));
            var gunRenderer = GetOrAddComponent<SpriteRenderer>(gunObject, out created);
            changed |= created;
            changed |= ConfigureRenderer(gunRenderer, gunSprite, 5);

            var muzzleObject = GetOrCreateChild(visualsObject.transform, "Muzzle", out created);
            changed |= created;
            changed |= SetLocalTransform(muzzleObject.transform, new Vector3(1.04f, 0.12f, 0f),
                Quaternion.identity, Vector3.one);

            var flashObject = GetOrCreateChild(muzzleObject.transform, "MuzzleFlash", out created);
            changed |= created;
            changed |= SetLocalTransform(flashObject.transform, Vector3.zero, Quaternion.identity,
                Vector3.one * 0.35f);
            var flashRenderer = GetOrAddComponent<SpriteRenderer>(flashObject, out created);
            changed |= created;
            changed |= ConfigureRenderer(flashRenderer, muzzleFlashSprite, 6);
            var flashAnimator = GetOrAddComponent<Animator>(flashObject, out created);
            changed |= created;
            changed |= SetAnimatorController(flashAnimator, muzzleController);
            if (flashObject.activeSelf)
            {
                flashObject.SetActive(false);
                changed = true;
            }

            var animator = GetOrAddComponent<Animator>(prefabContents, out created);
            changed |= created;
            changed |= SetAnimatorController(animator, playerController);

            var locomotion = prefabContents.GetComponent<PlayerLocomotion>();
            if (locomotion == null)
            {
                locomotion = prefabContents.AddComponent<PlayerLocomotion>();
                changed = true;
            }

            GetOrAddComponent<PlayerAnimation>(prefabContents, out created);
            changed |= created;

            var serializedLocomotion = new SerializedObject(locomotion);
            var locomotionChanged = SetObjectReference(serializedLocomotion, "visualRoot", visualsObject.transform);
            if (locomotionChanged)
            {
                serializedLocomotion.ApplyModifiedPropertiesWithoutUndo();
                changed = true;
            }

            var health = prefabContents.GetComponent<Health>();
            if (health != null)
            {
                var serializedHealth = new SerializedObject(health);
                if (SetBoolean(serializedHealth, "tintOnDeath", false))
                {
                    serializedHealth.ApplyModifiedPropertiesWithoutUndo();
                    changed = true;
                }
            }

            var audioPlayer = GetOrAddComponent<SeaportAudio>(prefabContents, out created);
            changed |= created;
            var serializedAudio = new SerializedObject(audioPlayer);
            var audioChanged = SetObjectReference(serializedAudio, "playerShotClip",
                AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Blaster laser.wav"));
            audioChanged |= SetObjectReference(serializedAudio, "playerDeathClip",
                AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Dead1.wav"));
            audioChanged |= SetObjectReference(serializedAudio, "playerDamageClip",
                AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Dead2.wav"));
            if (audioChanged)
            {
                serializedAudio.ApplyModifiedPropertiesWithoutUndo();
                changed = true;
            }

            var damageReceiver = prefabContents.GetComponent<PlayerDamageReceiver>();
            if (damageReceiver != null)
            {
                var serializedDamageReceiver = new SerializedObject(damageReceiver);
                var damageReceiverChanged = SetFloat(serializedDamageReceiver,
                    "horizontalKnockbackSpeed", 4.5f);
                damageReceiverChanged |= SetFloat(serializedDamageReceiver,
                    "verticalKnockbackSpeed", 3.2f);
                damageReceiverChanged |= SetFloat(serializedDamageReceiver, "hitStunDuration", 0.28f);
                if (damageReceiverChanged)
                {
                    serializedDamageReceiver.ApplyModifiedPropertiesWithoutUndo();
                    changed = true;
                }
            }

            var weapon = prefabContents.GetComponent<PlayerWeapon>();
            var serializedWeapon = new SerializedObject(weapon);
            var weaponChanged = SetObjectReference(serializedWeapon, "muzzle", muzzleObject.transform);
            weaponChanged |= SetObjectReference(serializedWeapon, "muzzleFlashAnimator", flashAnimator);
            weaponChanged |= SetFloat(serializedWeapon, "muzzleFlashDuration", muzzleFlashDuration);
            if (weaponChanged)
            {
                serializedWeapon.ApplyModifiedPropertiesWithoutUndo();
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

    private static bool UpdateProjectilePrefab(Sprite bulletSprite)
    {
        var prefabContents = PrefabUtility.LoadPrefabContents(ProjectilePrefabPath);
        try
        {
            var changed = false;
            var renderer = prefabContents.GetComponent<SpriteRenderer>();
            if (renderer != null)
            {
                changed |= ConfigureRenderer(renderer, bulletSprite, 3);
            }

            var targetScale = Vector3.one;
            if (prefabContents.transform.localScale != targetScale)
            {
                prefabContents.transform.localScale = targetScale;
                changed = true;
            }

            var collider = prefabContents.GetComponent<BoxCollider2D>();
            if (collider != null)
            {
                var targetSize = new Vector2(Mathf.Max(0.08f, bulletSprite.bounds.size.x),
                    Mathf.Max(0.08f, bulletSprite.bounds.size.y));
                if (collider.size != targetSize)
                {
                    collider.size = targetSize;
                    changed = true;
                }
            }

            if (changed)
            {
                PrefabUtility.SaveAsPrefabAsset(prefabContents, ProjectilePrefabPath);
            }

            return changed;
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(prefabContents);
        }
    }

    private static bool ConfigureRenderer(SpriteRenderer renderer, Sprite sprite, int sortingOrder)
    {
        var changed = false;
        if (renderer.sprite != sprite)
        {
            renderer.sprite = sprite;
            changed = true;
        }

        if (renderer.color != Color.white)
        {
            renderer.color = Color.white;
            changed = true;
        }

        if (renderer.sortingOrder != sortingOrder)
        {
            renderer.sortingOrder = sortingOrder;
            changed = true;
        }

        if (renderer.flipX || renderer.flipY)
        {
            renderer.flipX = false;
            renderer.flipY = false;
            changed = true;
        }

        return changed;
    }

    private static bool SetAnimatorController(Animator animator, RuntimeAnimatorController controller)
    {
        var changed = false;
        if (animator.runtimeAnimatorController != controller)
        {
            animator.runtimeAnimatorController = controller;
            changed = true;
        }

        if (animator.applyRootMotion)
        {
            animator.applyRootMotion = false;
            changed = true;
        }

        return changed;
    }

    private static GameObject GetOrCreateChild(Transform parent, string childName, out bool created)
    {
        var child = parent.Find(childName);
        created = child == null;
        if (created)
        {
            var childObject = new GameObject(childName);
            child = childObject.transform;
            child.SetParent(parent, false);
        }

        return child.gameObject;
    }

    private static T GetOrAddComponent<T>(GameObject target, out bool created) where T : Component
    {
        var component = target.GetComponent<T>();
        created = component == null;
        return created ? target.AddComponent<T>() : component;
    }

    private static bool SetLocalTransform(Transform target, Vector3 position,
        Quaternion rotation, Vector3 scale)
    {
        var changed = target.localPosition != position || target.localRotation != rotation ||
                      target.localScale != scale;
        target.localPosition = position;
        target.localRotation = rotation;
        target.localScale = scale;
        return changed;
    }

    private static bool SetObjectReference(SerializedObject serializedObject, string propertyName,
        Object value)
    {
        var property = serializedObject.FindProperty(propertyName);
        if (property == null || property.objectReferenceValue == value)
        {
            return false;
        }

        property.objectReferenceValue = value;
        return true;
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

    private static bool SetBoolean(SerializedObject serializedObject, string propertyName, bool value)
    {
        var property = serializedObject.FindProperty(propertyName);
        if (property == null || property.boolValue == value)
        {
            return false;
        }

        property.boolValue = value;
        return true;
    }
}