using System.Collections;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class GameMainMenu : MonoBehaviour
{
    private readonly Color accent = new Color(0.25f, 0.85f, 1f, 1f);
    private readonly Color buttonColor = new Color(0.02f, 0.08f, 0.13f, 0.96f);
    private readonly Color buttonHoverColor = new Color(0.04f, 0.42f, 0.58f, 1f);

    [SerializeField] private Sprite backgroundSprite;
    [SerializeField] private Sprite logoFrameSprite;
    [SerializeField] private Sprite cursorSprite;
    [SerializeField] private Sprite controlsFrameSprite;
    [SerializeField] private Font uiFont;
    [SerializeField] private AudioClip buttonClickClip;

    private RectTransform practiceButtonRect;
    private Image practiceButtonImage;
    private RectTransform rankingButtonRect;
    private Image rankingButtonImage;
    private RectTransform controlsButtonRect;
    private Image controlsButtonImage;
    private RectTransform audioOptionsButtonRect;
    private Image audioOptionsButtonImage;
    private RectTransform loginButtonRect;
    private Image loginButtonImage;
    private Text loginButtonLabel;
    private Text loggedInUserLabel;
    private Transform menuCanvasTransform;
    private DailyRankingMenu dailyRankingMenu;
    private MenuButtonTooltip menuButtonTooltip;
    private ControlsScreen controlsScreen;
    private AudioOptionsScreen audioOptionsScreen;
    private int loginStatus;
#if UNITY_WEBGL && !UNITY_EDITOR
    private int displayedLoginStatus = int.MinValue;
    private float nextLoginStatusCheck;
#endif

#if UNITY_WEBGL && !UNITY_EDITOR
    [DllImport("__Internal")]
    private static extern void CognitoAuth_Initialize();

    [DllImport("__Internal")]
    private static extern void CognitoAuth_BeginLogin();

    [DllImport("__Internal")]
    private static extern int CognitoAuth_GetStatus();

    [DllImport("__Internal")]
    private static extern string CognitoAuth_GetIdToken();

    [DllImport("__Internal")]
    private static extern void CognitoAuth_SignOut();
#endif

    public void Configure(Sprite background, Sprite logoFrame, Font menuFont, AudioClip clickClip,
        Sprite menuCursor, Sprite controlsFrame)
    {
        backgroundSprite = background;
        logoFrameSprite = logoFrame;
        cursorSprite = menuCursor;
        controlsFrameSprite = controlsFrame;
        uiFont = menuFont;
        buttonClickClip = clickClip;
    }

    public bool ConfigureCursor(Sprite menuCursor)
    {
        if (cursorSprite == menuCursor)
        {
            return false;
        }

        cursorSprite = menuCursor;
        return true;
    }

    private void Start()
    {
        var menuCamera = Camera.main;
        if (menuCamera != null)
        {
            menuCamera.eventMask = 0;
        }

        SeaportMenuAudio.Configure(buttonClickClip);
        var musicSource = GetComponent<AudioSource>();
        if (musicSource != null)
        {
            var volumeController = musicSource.GetComponent<SeaportAudioSourceVolume>();
            if (volumeController == null)
            {
                volumeController = musicSource.gameObject.AddComponent<SeaportAudioSourceVolume>();
            }

            volumeController.Configure(SeaportAudioCategory.Music);
        }

        ApplyCursor();
        CreateMenu();
        dailyRankingMenu = gameObject.AddComponent<DailyRankingMenu>();
        dailyRankingMenu.Configure(uiFont, menuCanvasTransform, () => loginStatus == 2, GetIdTokenForApi,
            StartRankedMode, SetPlayerDisplayName);
        InitializeCognitoAuth();
    }

    private void Update()
    {
        if (audioOptionsScreen != null && audioOptionsScreen.IsOpen)
        {
            menuButtonTooltip?.Hide();
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                audioOptionsScreen.Close();
            }

            return;
        }

        if (controlsScreen != null && controlsScreen.IsOpen)
        {
            menuButtonTooltip?.Hide();
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                controlsScreen.Close();
            }

            return;
        }

        if (dailyRankingMenu != null && dailyRankingMenu.IsOpen)
        {
            menuButtonTooltip?.Hide();
            return;
        }

        UpdatePracticeButtonPointer();
        UpdateLoginStatus();
    }

    private void CreateMenu()
    {
        EnsureUIEventSystem();
        var canvasObject = new GameObject("Main Menu Canvas", typeof(RectTransform), typeof(Canvas),
            typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasObject.transform.SetParent(transform, false);
        menuCanvasTransform = canvasObject.transform;
        menuButtonTooltip = gameObject.AddComponent<MenuButtonTooltip>();
        menuButtonTooltip.Configure(menuCanvasTransform, uiFont, accent);

        var canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        var background = CreateImage("Menu Background", canvasObject.transform, backgroundSprite,
            Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, Vector2.zero, Color.white);
        background.preserveAspect = false;
        if (backgroundSprite != null)
        {
            var aspect = background.gameObject.AddComponent<AspectRatioFitter>();
            aspect.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            aspect.aspectRatio = backgroundSprite.rect.width / backgroundSprite.rect.height;
        }
        else
        {
            background.color = new Color(0.015f, 0.035f, 0.065f, 1f);
        }

        var shade = CreateImage("Background Shade", canvasObject.transform, null,
            Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, Vector2.zero,
            new Color(0.005f, 0.02f, 0.04f, 0.56f));
        shade.raycastTarget = false;

        var contentRootObject = new GameObject("Main Menu Content", typeof(RectTransform));
        contentRootObject.transform.SetParent(canvasObject.transform, false);
        SetRect(contentRootObject.GetComponent<RectTransform>(), new Vector2(0.12f, 0.1f),
            new Vector2(0.88f, 0.9f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        var contentRoot = contentRootObject.transform;

        CreateAccentLine(contentRoot, new Vector2(0.12f, 0.5f), new Vector2(0.12f, 0.5f),
            new Vector2(0f, 0f), new Vector2(3f, 390f));
        CreateAccentLine(contentRoot, new Vector2(0.88f, 0.5f), new Vector2(0.88f, 0.5f),
            new Vector2(0f, 0f), new Vector2(3f, 390f));
        CreateAccentLine(contentRoot, new Vector2(0.12f, 0.5f), new Vector2(0.24f, 0.5f),
            new Vector2(0f, -205f), new Vector2(0f, 2f));
        CreateAccentLine(contentRoot, new Vector2(0.76f, 0.5f), new Vector2(0.88f, 0.5f),
            new Vector2(0f, -205f), new Vector2(0f, 2f));

        if (logoFrameSprite != null)
        {
            var logo = CreateImage("Title Frame", contentRoot, logoFrameSprite,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 185f), new Vector2(650f, 215f), Color.white);
            logo.preserveAspect = true;
            logo.raycastTarget = false;
        }

        CreateText("Game Title", contentRoot, "XPEEDRUN", 76, accent,
            new Vector2(0.5f, 0.5f), new Vector2(0f, 213f), new Vector2(760f, 120f));
        CreateText("Menu Subtitle", contentRoot, "AWS HACKATHON GAME", 22,
            new Color(0.72f, 0.87f, 0.94f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, 102f),
            new Vector2(700f, 44f));

        CreateMenuButton(contentRoot, "Practice Mode Button", "PRACTICE MODE",
            new Vector2(0f, -55f), out practiceButtonRect, out practiceButtonImage, out _);
        CreateMenuButton(contentRoot, "Daily Ranking Button", "DAILY RANKING",
            new Vector2(0f, -155f), out rankingButtonRect, out rankingButtonImage, out _);
        rankingButtonRect.gameObject.SetActive(false);
        CreateMenuButton(contentRoot, "Controls Button", "CONTROLS",
            new Vector2(0f, -255f), out controlsButtonRect, out controlsButtonImage, out _);
        CreateMenuButton(contentRoot, "Audio Options Button", "AUDIO OPTIONS",
            new Vector2(0f, -355f), out audioOptionsButtonRect, out audioOptionsButtonImage, out _);
        CreateAuthButton(canvasObject.transform);
        controlsScreen = gameObject.AddComponent<ControlsScreen>();
        controlsScreen.Configure(menuCanvasTransform, uiFont, controlsFrameSprite, accent);
        audioOptionsScreen = gameObject.AddComponent<AudioOptionsScreen>();
        audioOptionsScreen.Configure(menuCanvasTransform, uiFont, controlsFrameSprite, accent);

    }

    private Text CreateMenuButton(Transform parent, string objectName, string label, Vector2 position,
        out RectTransform buttonRect, out Image buttonImage, out Text buttonLabel)
    {
        var buttonObject = new GameObject(objectName, typeof(RectTransform), typeof(Image), typeof(Outline));
        buttonObject.transform.SetParent(parent, false);
        buttonRect = buttonObject.GetComponent<RectTransform>();
        SetRect(buttonRect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f), position, new Vector2(430f, 82f));
        buttonImage = buttonObject.GetComponent<Image>();
        buttonImage.color = buttonColor;
        ConfigureButtonInteraction(buttonObject, buttonImage);
        var outline = buttonObject.GetComponent<Outline>();
        outline.effectColor = new Color(accent.r, accent.g, accent.b, 0.95f);
        outline.effectDistance = new Vector2(2f, -2f);

        var topAccent = CreateImage("Button Accent", buttonObject.transform, null,
            new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
            Vector2.zero, new Vector2(0f, 4f), accent);
        topAccent.raycastTarget = false;
        buttonLabel = CreateText(objectName + " Label", buttonObject.transform, label, 32, Color.white,
            new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(390f, 72f));
        return buttonLabel;
    }

    private void CreateAuthButton(Transform parent)
    {
        var buttonObject = new GameObject("Account Button", typeof(RectTransform), typeof(Image), typeof(Outline));
        buttonObject.transform.SetParent(parent, false);
        loginButtonRect = buttonObject.GetComponent<RectTransform>();
        SetRect(loginButtonRect, Vector2.one, Vector2.one, Vector2.one,
            new Vector2(-34f, -30f), new Vector2(190f, 54f));

        loginButtonImage = buttonObject.GetComponent<Image>();
        loginButtonImage.color = buttonColor;
        ConfigureButtonInteraction(buttonObject, loginButtonImage);
        var outline = buttonObject.GetComponent<Outline>();
        outline.effectColor = new Color(accent.r, accent.g, accent.b, 0.95f);
        outline.effectDistance = new Vector2(2f, -2f);

        var topAccent = CreateImage("Account Button Accent", buttonObject.transform, null,
            new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
            Vector2.zero, new Vector2(0f, 3f), accent);
        topAccent.raycastTarget = false;
        loginButtonLabel = CreateText("Account Button Label", buttonObject.transform, "SIGN IN", 19,
            Color.white, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(180f, 48f));

        loggedInUserLabel = CreateText("Logged In User", parent, string.Empty, 16,
            new Color(0.72f, 0.87f, 0.94f, 1f), Vector2.one,
            new Vector2(-34f, -104f), new Vector2(320f, 32f));
        loggedInUserLabel.rectTransform.pivot = new Vector2(1f, 0.5f);
        loggedInUserLabel.alignment = TextAnchor.MiddleRight;
        loggedInUserLabel.horizontalOverflow = HorizontalWrapMode.Wrap;
        loggedInUserLabel.verticalOverflow = VerticalWrapMode.Truncate;
        loggedInUserLabel.resizeTextForBestFit = true;
        loggedInUserLabel.resizeTextMinSize = 11;
        loggedInUserLabel.resizeTextMaxSize = 16;
        loggedInUserLabel.gameObject.SetActive(false);
    }

    private void InitializeCognitoAuth()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        CognitoAuth_Initialize();
        RefreshLoginStatus();
#else
        loginStatus = 0;
        loginButtonLabel.text = "WEBGL SIGN IN";
        rankingButtonRect.gameObject.SetActive(false);
#endif
    }

    private void UpdateLoginStatus()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        if (Time.unscaledTime < nextLoginStatusCheck || loginButtonLabel == null)
        {
            return;
        }

        nextLoginStatusCheck = Time.unscaledTime + 0.25f;
        RefreshLoginStatus();
#endif
    }

    private void RefreshLoginStatus()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        loginStatus = CognitoAuth_GetStatus();
        if (displayedLoginStatus == loginStatus)
        {
            return;
        }

        loginButtonLabel.text = loginStatus switch
        {
            1 => "CONNECTING...",
            2 => "SIGN OUT",
            3 => "SIGNING OUT...",
            -1 => "LOGIN FAILED - RETRY",
            _ => "SIGN IN"
        };

        if (loginStatus == 2)
        {
            loggedInUserLabel.text = "LOADING PLAYER PROFILE...";
            loggedInUserLabel.gameObject.SetActive(true);
            rankingButtonRect.gameObject.SetActive(true);
            StartCoroutine(LoadPlayerDisplayName());
        }
        else
        {
            loggedInUserLabel.text = string.Empty;
            loggedInUserLabel.gameObject.SetActive(false);
            rankingButtonRect.gameObject.SetActive(false);
            dailyRankingMenu?.Close();
        }

        displayedLoginStatus = loginStatus;
#endif
    }

    private IEnumerator LoadPlayerDisplayName()
    {
        DailyPlayerProfile profile = null;
        string error = null;
        yield return DailyRankingApi.GetPlayerProfile(GetIdTokenForApi(), (result, requestError) =>
        {
            profile = result;
            error = requestError;
        });

        if (loginStatus != 2 || loggedInUserLabel == null)
        {
            yield break;
        }

        if (error != null)
        {
            loggedInUserLabel.text = "PLAYER PROFILE UNAVAILABLE";
            loggedInUserLabel.gameObject.SetActive(true);
        }
        else if (profile != null && !string.IsNullOrWhiteSpace(profile.username))
        {
            loggedInUserLabel.text = profile.username;
            loggedInUserLabel.gameObject.SetActive(true);
        }
        else
        {
            loggedInUserLabel.text = string.Empty;
            loggedInUserLabel.gameObject.SetActive(false);
        }
    }

    private void SetPlayerDisplayName(string playerName)
    {
        if (loginStatus == 2 && loggedInUserLabel != null)
        {
            loggedInUserLabel.text = playerName;
            loggedInUserLabel.gameObject.SetActive(true);
        }
    }

    private void BeginLogin()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        if (loginStatus != 2)
        {
            CognitoAuth_BeginLogin();
            loginStatus = 1;
            loginButtonLabel.text = "CONNECTING...";
        }
#else
        loginButtonLabel.text = "WEBGL BUILD REQUIRED";
#endif
    }

    private void SignOut()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        if (loginStatus == 2)
        {
            CognitoAuth_SignOut();
            loginStatus = 3;
            loginButtonLabel.text = "SIGNING OUT...";
            loggedInUserLabel.text = string.Empty;
            loggedInUserLabel.gameObject.SetActive(false);
            rankingButtonRect.gameObject.SetActive(false);
            dailyRankingMenu?.Close();
        }
#endif
    }

    private void UpdatePracticeButtonPointer()
    {
        var mouse = Mouse.current;
        if (mouse == null || practiceButtonRect == null || rankingButtonRect == null || controlsButtonRect == null ||
            audioOptionsButtonRect == null || loginButtonRect == null)
        {
            menuButtonTooltip?.Hide();
            return;
        }

        var mousePosition = mouse.position.ReadValue();
        var practiceHovered = RectTransformUtility.RectangleContainsScreenPoint(practiceButtonRect,
            mousePosition, null);
        var rankingHovered = rankingButtonRect.gameObject.activeSelf &&
                             RectTransformUtility.RectangleContainsScreenPoint(rankingButtonRect, mousePosition, null);
        var controlsHovered = RectTransformUtility.RectangleContainsScreenPoint(controlsButtonRect,
            mousePosition, null);
        var audioOptionsHovered = RectTransformUtility.RectangleContainsScreenPoint(audioOptionsButtonRect,
            mousePosition, null);
        var loginHovered = RectTransformUtility.RectangleContainsScreenPoint(loginButtonRect,
            mousePosition, null);
        practiceButtonImage.color = practiceHovered ? buttonHoverColor : buttonColor;
        rankingButtonImage.color = rankingHovered ? buttonHoverColor : buttonColor;
        controlsButtonImage.color = controlsHovered ? buttonHoverColor : buttonColor;
        audioOptionsButtonImage.color = audioOptionsHovered ? buttonHoverColor : buttonColor;
        loginButtonImage.color = loginHovered ? buttonHoverColor : buttonColor;
        practiceButtonRect.localScale = practiceHovered ? Vector3.one * 1.05f : Vector3.one;
        rankingButtonRect.localScale = rankingHovered ? Vector3.one * 1.05f : Vector3.one;
        controlsButtonRect.localScale = controlsHovered ? Vector3.one * 1.05f : Vector3.one;
        audioOptionsButtonRect.localScale = audioOptionsHovered ? Vector3.one * 1.05f : Vector3.one;
        loginButtonRect.localScale = loginHovered ? Vector3.one * 1.05f : Vector3.one;
        var tooltip = practiceHovered
            ? "Play randomly generated maps. Practice runs are not saved to the leaderboard."
            : rankingHovered
                ? "Play today's daily map and compete for the fastest completion time."
                : controlsHovered
                    ? "View the keyboard and mouse controls."
                    : audioOptionsHovered
                        ? "Adjust master, music and sound effect volumes."
                        : loginHovered
                            ? GetAccountTooltip()
                            : null;
        if (tooltip == null)
        {
            menuButtonTooltip.Hide();
        }
        else
        {
            menuButtonTooltip.Show(tooltip, mousePosition);
        }

        if (!mouse.leftButton.wasPressedThisFrame)
        {
            return;
        }

        if (practiceHovered)
        {
            SeaportMenuAudio.PlayButtonClick();
            StartPracticeMode();
        }
        else if (rankingHovered)
        {
            SeaportMenuAudio.PlayButtonClick();
            dailyRankingMenu?.Open();
        }
        else if (controlsHovered)
        {
            SeaportMenuAudio.PlayButtonClick();
            controlsScreen.Open();
        }
        else if (audioOptionsHovered)
        {
            SeaportMenuAudio.PlayButtonClick();
            audioOptionsScreen.Open();
        }
        else if (loginHovered)
        {
            SeaportMenuAudio.PlayButtonClick();
#if UNITY_WEBGL && !UNITY_EDITOR
            if (loginStatus == 2)
            {
                SignOut();
            }
            else
            {
                BeginLogin();
            }
#else
            BeginLogin();
#endif
        }
    }

    private string GetAccountTooltip()
    {
        if (loginStatus == 2)
        {
            return "Sign out of your account.";
        }

        if (loginStatus == 1 || loginStatus == 3)
        {
            return "Your account connection is in progress.";
        }

        if (loginStatus == -1)
        {
            return "Sign in again to retry your account connection.";
        }

#if UNITY_WEBGL && !UNITY_EDITOR
        return "Sign in to unlock the daily ranking and submit your ranked times.";
#else
        return "Sign-in is available in the WebGL build to unlock daily rankings and submit ranked times.";
#endif
    }

    private void EnsureUIEventSystem()
    {
        if (EventSystem.current == null)
        {
            var eventSystemObject = new GameObject("Main Menu Event System", typeof(EventSystem),
                typeof(InputSystemUIInputModule));
            eventSystemObject.transform.SetParent(transform, false);
        }

        EventSystem.current.sendNavigationEvents = false;
    }

    private void ApplyCursor()
    {
        Cursor.lockState = CursorLockMode.None;
        if (cursorSprite == null)
        {
            Cursor.visible = true;
            return;
        }

        cursorSprite.texture.filterMode = FilterMode.Point;
        Cursor.SetCursor(cursorSprite.texture, Vector2.zero, CursorMode.Auto);
        Cursor.visible = true;
    }

    private void ConfigureButtonInteraction(GameObject buttonObject, Image buttonImage)
    {
        var button = buttonObject.AddComponent<Button>();
        button.targetGraphic = buttonImage;
        button.transition = Selectable.Transition.ColorTint;
        button.navigation = new Navigation { mode = Navigation.Mode.None };

        var colors = button.colors;
        colors.normalColor = buttonColor;
        colors.highlightedColor = buttonHoverColor;
        colors.pressedColor = new Color(0.1f, 0.3f, 0.4f, 1f);
        colors.selectedColor = buttonHoverColor;
        colors.disabledColor = buttonColor;
        colors.colorMultiplier = 1f;
        colors.fadeDuration = 0.08f;
        button.colors = colors;
    }

    private static void StartPracticeMode()
    {
        if (Application.CanStreamedLevelBeLoaded("Level"))
        {
            DailyRankingSession.Clear();
            SeaportLevelGenerator.ClearRetrySeed();
            SceneManager.LoadScene("Level");
            return;
        }

        Debug.LogError("The Level scene is not included in the active build scene list.");
    }

    private void StartRankedMode(DailyRankingChallenge challenge)
    {
        if (!Application.CanStreamedLevelBeLoaded("Level") || challenge == null || loginStatus != 2 ||
            challenge.generatorVersion != SeaportLevelGenerator.MapGeneratorVersion)
        {
            return;
        }

        SeaportLevelGenerator.ClearRetrySeed();
        DailyRankingSession.BeginChallenge(challenge);
        SceneManager.LoadScene("Level");
    }

    public static string GetIdTokenForApi()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        return CognitoAuth_GetStatus() == 2 ? CognitoAuth_GetIdToken() : string.Empty;
#else
        return string.Empty;
#endif
    }

    private Text CreateText(string objectName, Transform parent, string value, int fontSize, Color color,
        Vector2 anchor, Vector2 position, Vector2 size)
    {
        var textObject = new GameObject(objectName, typeof(RectTransform), typeof(Text), typeof(Outline));
        textObject.transform.SetParent(parent, false);
        var rect = textObject.GetComponent<RectTransform>();
        SetRect(rect, anchor, anchor, new Vector2(0.5f, 0.5f), position, size);

        var text = textObject.GetComponent<Text>();
        text.font = uiFont;
        text.text = value;
        text.fontSize = fontSize;
        text.fontStyle = FontStyle.Bold;
        text.color = color;
        text.alignment = TextAnchor.MiddleCenter;
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.raycastTarget = false;
        var outline = textObject.GetComponent<Outline>();
        outline.effectColor = new Color(0f, 0.02f, 0.05f, 0.9f);
        outline.effectDistance = new Vector2(2f, -2f);
        return text;
    }

    private static Image CreateImage(string objectName, Transform parent, Sprite sprite,
        Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 position, Vector2 size, Color color)
    {
        var imageObject = new GameObject(objectName, typeof(RectTransform), typeof(Image));
        imageObject.transform.SetParent(parent, false);
        var rect = imageObject.GetComponent<RectTransform>();
        SetRect(rect, anchorMin, anchorMax, pivot, position, size);
        var image = imageObject.GetComponent<Image>();
        image.sprite = sprite;
        image.color = color;
        return image;
    }

    private void CreateAccentLine(Transform parent, Vector2 anchorMin, Vector2 anchorMax,
        Vector2 position, Vector2 size)
    {
        var image = CreateImage("Menu Accent", parent, null, anchorMin, anchorMax,
            new Vector2(0.5f, 0.5f), position, size, new Color(accent.r, accent.g, accent.b, 0.65f));
        image.raycastTarget = false;
    }

    private static void SetRect(RectTransform rect, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot,
        Vector2 position, Vector2 size)
    {
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = pivot;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }
}