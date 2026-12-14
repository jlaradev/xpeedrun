using UnityEditor;
using UnityEditor.SceneManagement;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[NoAutoStaticsCleanup]
[InitializeOnLoad]
public static class SeaportSceneSetup
{
    private const string LegacyLevelScenePath = "Assets/Scenes/SampleScene.unity";
    private const string LevelScenePath = "Assets/Scenes/Level.unity";
    private const string MainMenuScenePath = "Assets/Scenes/MainMenu.unity";
    private const string WebBuildProfilePath = "Assets/Settings/Build Profiles/Web.asset";
    private const string DayBackgroundPath = "Assets/Art/Enviroment/Tileset/Seaport/3 Background/Day/Background.png";
    private const string LogoFramePath = "Assets/Art/UI/5 Logo/Logo2.png";
    private const string CursorPath = "Assets/Art/UI/8 Cursors/2.png";
    private const string ControlsFramePath = "Assets/Art/UI/1 Frames/Frame_02.png";
    private const string FontPath = "Assets/Art/UI/10 Font/CyberpunkCraftpixPixel.otf";

    private static bool isConfiguring;

    static SeaportSceneSetup()
    {
        EditorApplication.delayCall += EnsureSceneAssets;
    }

    public static void EnsureSceneAssets()
    {
        if (isConfiguring || EditorApplication.isPlayingOrWillChangePlaymode)
        {
            return;
        }

        isConfiguring = true;
        try
        {
            RenameLevelScene();
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(LevelScenePath) == null)
            {
                return;
            }

            CreateMainMenuScene();
            ConfigureBuildScenes();
        }
        finally
        {
            isConfiguring = false;
        }
    }

    private static void RenameLevelScene()
    {
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(LevelScenePath) != null ||
            AssetDatabase.LoadAssetAtPath<SceneAsset>(LegacyLevelScenePath) == null)
        {
            return;
        }

        var error = AssetDatabase.MoveAsset(LegacyLevelScenePath, LevelScenePath);
        if (!string.IsNullOrEmpty(error))
        {
            Debug.LogError($"Could not rename SampleScene to Level: {error}");
        }
    }

    private static void CreateMainMenuScene()
    {
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(MainMenuScenePath) != null)
        {
            ConfigureExistingMainMenuCursor();
            return;
        }

        var previousActiveScene = SceneManager.GetActiveScene();
        var menuScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
        SceneManager.SetActiveScene(menuScene);
        var cameraObject = new GameObject("Main Menu Camera", typeof(Camera), typeof(AudioListener));
        var camera = cameraObject.GetComponent<Camera>();
        camera.orthographic = true;
        camera.orthographicSize = 5f;
        camera.eventMask = 0;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(0.015f, 0.035f, 0.065f, 1f);
        camera.tag = "MainCamera";

        var menuObject = new GameObject("Main Menu");
        var menu = menuObject.AddComponent<GameMainMenu>();
        var musicSource = menuObject.AddComponent<AudioSource>();
        musicSource.clip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Stealthy_theme_loopable.wav");
        musicSource.playOnAwake = true;
        musicSource.loop = true;
        musicSource.spatialBlend = 0f;
        menu.Configure(LoadSprite(DayBackgroundPath), LoadSprite(LogoFramePath),
            AssetDatabase.LoadAssetAtPath<Font>(FontPath),
            AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Click_digital_2.wav"),
            LoadSprite(CursorPath), LoadSprite(ControlsFramePath));
        EditorUtility.SetDirty(menu);
        EditorSceneManager.MarkSceneDirty(menuScene);

        if (!EditorSceneManager.SaveScene(menuScene, MainMenuScenePath))
        {
            Debug.LogError("Could not save the MainMenu scene.");
        }

        if (previousActiveScene.IsValid() && previousActiveScene.isLoaded)
        {
            SceneManager.SetActiveScene(previousActiveScene);
        }

        EditorSceneManager.CloseScene(menuScene, true);
        AssetDatabase.Refresh();
    }

    private static void ConfigureExistingMainMenuCursor()
    {
        var menuScene = SceneManager.GetSceneByPath(MainMenuScenePath);
        var openedForSetup = !menuScene.IsValid() || !menuScene.isLoaded;
        if (openedForSetup)
        {
            menuScene = EditorSceneManager.OpenScene(MainMenuScenePath, OpenSceneMode.Additive);
        }

        try
        {
            var changed = false;
            foreach (var root in menuScene.GetRootGameObjects())
            {
                var menu = root.GetComponentInChildren<GameMainMenu>();
                if (menu == null)
                {
                    continue;
                }

                changed = menu.ConfigureCursor(LoadSprite(CursorPath));
                if (changed)
                {
                    EditorUtility.SetDirty(menu);
                }

                break;
            }

            if (changed)
            {
                EditorSceneManager.MarkSceneDirty(menuScene);
                EditorSceneManager.SaveScene(menuScene, MainMenuScenePath);
            }
        }
        finally
        {
            if (openedForSetup)
            {
                EditorSceneManager.CloseScene(menuScene, true);
            }
        }
    }

    private static void ConfigureBuildScenes()
    {
        var menuGuid = AssetDatabase.AssetPathToGUID(MainMenuScenePath);
        var levelGuid = AssetDatabase.AssetPathToGUID(LevelScenePath);
        if (string.IsNullOrEmpty(menuGuid) || string.IsNullOrEmpty(levelGuid))
        {
            return;
        }

        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene(MainMenuScenePath, true),
            new EditorBuildSettingsScene(LevelScenePath, true)
        };

        var mainMenuAsset = AssetDatabase.LoadAssetAtPath<SceneAsset>(MainMenuScenePath);
        if (EditorSceneManager.playModeStartScene != mainMenuAsset)
        {
            EditorSceneManager.playModeStartScene = mainMenuAsset;
        }

        var profile = AssetDatabase.LoadMainAssetAtPath(WebBuildProfilePath);
        if (profile == null)
        {
            return;
        }

        var serializedProfile = new SerializedObject(profile);
        var sceneList = serializedProfile.FindProperty("m_Scenes");
        var overrideSceneList = serializedProfile.FindProperty("m_OverrideGlobalSceneList");
        if (sceneList == null || !sceneList.isArray || overrideSceneList == null)
        {
            return;
        }

        overrideSceneList.boolValue = true;
        sceneList.arraySize = 2;
        SetBuildProfileScene(sceneList.GetArrayElementAtIndex(0), MainMenuScenePath, menuGuid);
        SetBuildProfileScene(sceneList.GetArrayElementAtIndex(1), LevelScenePath, levelGuid);
        serializedProfile.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(profile);
        AssetDatabase.SaveAssets();
    }

    private static void SetBuildProfileScene(SerializedProperty scene, string path, string guid)
    {
        var enabled = scene.FindPropertyRelative("m_enabled");
        var scenePath = scene.FindPropertyRelative("m_path");
        var sceneGuid = scene.FindPropertyRelative("m_guid");
        if (enabled == null || scenePath == null || sceneGuid == null)
        {
            return;
        }

        enabled.boolValue = true;
        scenePath.stringValue = path;
        if (sceneGuid.propertyType == SerializedPropertyType.Hash128)
        {
            sceneGuid.hash128Value = Hash128.Parse(guid);
        }
        else if (sceneGuid.propertyType == SerializedPropertyType.String)
        {
            sceneGuid.stringValue = guid;
        }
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
}