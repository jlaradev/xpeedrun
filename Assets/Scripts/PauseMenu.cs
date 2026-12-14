using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class PauseMenu : MonoBehaviour
{
    private readonly Color accent = new Color(0.25f, 0.8f, 1f);
    private readonly Color buttonColor = new Color(0.035f, 0.09f, 0.14f, 1f);
    private readonly Color hoverColor = new Color(0.08f, 0.24f, 0.34f, 1f);

    private PlayerInputHandler playerInputHandler;
    private Health playerHealth;
    private SeaportHealthHud healthHud;
    private SeaportLevelGenerator levelGenerator;
    private Font uiFont;
    private Sprite controlsFrameSprite;
    private MenuButtonTooltip menuButtonTooltip;
    private ControlsScreen controlsScreen;
    private AudioOptionsScreen audioOptionsScreen;
    private GameObject overlay;
    private RectTransform resumeButtonRect;
    private Image resumeButtonImage;
    private RectTransform retryButtonRect;
    private Image retryButtonImage;
    private RectTransform newRunButtonRect;
    private Image newRunButtonImage;
    private RectTransform controlsButtonRect;
    private Image controlsButtonImage;
    private RectTransform audioOptionsButtonRect;
    private Image audioOptionsButtonImage;
    private RectTransform mainMenuButtonRect;
    private Image mainMenuButtonImage;
    private bool isPaused;
    private bool playerInputWasEnabled;
    private bool previousAudioPause;
    private float previousTimeScale;

    public void Configure(PlayerInputHandler inputHandler, Font menuFont, Health health,
        SeaportLevelGenerator generator, Sprite controlsFrameSprite)
    {
        playerInputHandler = inputHandler;
        playerHealth = health;
        healthHud = GetComponent<SeaportHealthHud>();
        levelGenerator = generator;
        if (playerHealth != null)
        {
            playerHealth.Died += DisableForDeath;
        }

        uiFont = menuFont;
        this.controlsFrameSprite = controlsFrameSprite;
        CreateMenu();
    }

    private void Update()
    {
        var keyboard = Keyboard.current;
        if (audioOptionsScreen != null && audioOptionsScreen.IsOpen)
        {
            if (keyboard != null && (keyboard.escapeKey.wasPressedThisFrame || keyboard.enterKey.wasPressedThisFrame))
            {
                audioOptionsScreen.Close();
            }

            return;
        }

        if (controlsScreen != null && controlsScreen.IsOpen)
        {
            if (keyboard != null && (keyboard.escapeKey.wasPressedThisFrame || keyboard.enterKey.wasPressedThisFrame))
            {
                controlsScreen.Close();
            }

            return;
        }

        if (keyboard != null &&
            (keyboard.escapeKey.wasPressedThisFrame || keyboard.enterKey.wasPressedThisFrame))
        {
            if (isPaused)
            {
                Resume();
            }
            else
            {
                Pause();
            }

            return;
        }

        if (!isPaused)
        {
            return;
        }

        UpdateButtonPointer();
    }

    private void OnDestroy()
    {
        RestoreGameplay();
        if (playerHealth != null)
        {
            playerHealth.Died -= DisableForDeath;
        }
    }

    public void DisableForDeath()
    {
        healthHud?.StopRunTimer();
        if (isPaused)
        {
            RestoreGameplay();
        }

        if (overlay != null)
        {
            overlay.SetActive(false);
        }

        enabled = false;
    }

    private void CreateMenu()
    {
        overlay = new GameObject("Pause Overlay", typeof(RectTransform), typeof(Image));
        overlay.transform.SetParent(transform, false);
        var overlayRect = overlay.GetComponent<RectTransform>();
        SetRect(overlayRect, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        overlay.GetComponent<Image>().color = new Color(0.005f, 0.015f, 0.03f, 0.72f);
        menuButtonTooltip = gameObject.AddComponent<MenuButtonTooltip>();
        menuButtonTooltip.Configure(overlay.transform, uiFont, accent);

        var panel = new GameObject("Pause Panel", typeof(RectTransform), typeof(Image), typeof(Outline));
        panel.transform.SetParent(overlay.transform, false);
        var panelRect = panel.GetComponent<RectTransform>();
        SetRect(panelRect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            Vector2.zero, new Vector2(420f, 620f));
        panel.GetComponent<Image>().color = new Color(0.025f, 0.045f, 0.075f, 0.98f);
        var outline = panel.GetComponent<Outline>();
        outline.effectColor = new Color(accent.r, accent.g, accent.b, 0.8f);
        outline.effectDistance = new Vector2(2f, -2f);

        var accentLine = new GameObject("Panel Accent", typeof(RectTransform), typeof(Image));
        accentLine.transform.SetParent(panel.transform, false);
        var accentRect = accentLine.GetComponent<RectTransform>();
        SetRect(accentRect, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
            Vector2.zero, new Vector2(0f, 4f));
        accentLine.GetComponent<Image>().color = accent;

        var titleObject = new GameObject("Pause Title", typeof(RectTransform), typeof(Text), typeof(Outline));
        titleObject.transform.SetParent(panel.transform, false);
        SetRect(titleObject.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 236f),
            new Vector2(350f, 44f));
        var title = titleObject.GetComponent<Text>();
        title.font = uiFont;
        title.text = "RUN PAUSED";
        title.fontSize = 24;
        title.fontStyle = FontStyle.Bold;
        title.color = accent;
        title.alignment = TextAnchor.MiddleCenter;
        title.raycastTarget = false;
        titleObject.GetComponent<Outline>().effectColor = new Color(0f, 0f, 0f, 0.9f);

        resumeButtonRect = CreateButton(panel.transform, "Resume Button", "RESUME",
            new Vector2(0f, 170f), out resumeButtonImage);
        retryButtonRect = CreateButton(panel.transform, "Retry Button", "RETRY RUN",
            new Vector2(0f, 100f), out retryButtonImage);
        newRunButtonRect = CreateButton(panel.transform, "New Run Button", "NEW RUN",
            new Vector2(0f, 30f), out newRunButtonImage);
        controlsButtonRect = CreateButton(panel.transform, "Controls Button", "CONTROLS",
            new Vector2(0f, -40f), out controlsButtonImage);
        audioOptionsButtonRect = CreateButton(panel.transform, "Audio Options Button", "AUDIO OPTIONS",
            new Vector2(0f, -110f), out audioOptionsButtonImage);
        mainMenuButtonRect = CreateButton(panel.transform, "Main Menu Button", "MAIN MENU",
            new Vector2(0f, -180f), out mainMenuButtonImage);

        overlay.SetActive(false);
        controlsScreen = gameObject.AddComponent<ControlsScreen>();
        controlsScreen.Configure(overlay.transform, uiFont, controlsFrameSprite, accent);
        audioOptionsScreen = gameObject.AddComponent<AudioOptionsScreen>();
        audioOptionsScreen.Configure(overlay.transform, uiFont, controlsFrameSprite, accent);
    }

    private RectTransform CreateButton(Transform parent, string buttonName, string labelText, Vector2 position,
        out Image buttonImage)
    {
        var button = new GameObject(buttonName, typeof(RectTransform), typeof(Image), typeof(Outline));
        button.transform.SetParent(parent, false);
        var buttonRect = button.GetComponent<RectTransform>();
        SetRect(buttonRect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            position, new Vector2(356f, 52f));
        buttonImage = button.GetComponent<Image>();
        buttonImage.color = buttonColor;
        var buttonOutline = button.GetComponent<Outline>();
        buttonOutline.effectColor = new Color(accent.r, accent.g, accent.b, 0.9f);
        buttonOutline.effectDistance = new Vector2(1f, -1f);

        var labelObject = new GameObject($"{buttonName} Label", typeof(RectTransform), typeof(Text));
        labelObject.transform.SetParent(button.transform, false);
        var labelRect = labelObject.GetComponent<RectTransform>();
        SetRect(labelRect, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        var label = labelObject.GetComponent<Text>();
        label.font = uiFont;
        label.text = labelText;
        label.fontSize = 22;
        label.fontStyle = FontStyle.Bold;
        label.color = Color.white;
        label.alignment = TextAnchor.MiddleCenter;
        label.raycastTarget = false;
        return buttonRect;
    }

    private void Pause()
    {
        if (isPaused)
        {
            return;
        }

        isPaused = true;
        previousTimeScale = Time.timeScale;
        previousAudioPause = AudioListener.pause;
        if (playerInputHandler != null)
        {
            playerInputWasEnabled = playerInputHandler.enabled;
            playerInputHandler.enabled = false;
        }

        Time.timeScale = 0f;
        AudioListener.pause = true;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        overlay.SetActive(true);
    }

    private void Resume()
    {
        if (!isPaused)
        {
            return;
        }

        controlsScreen?.Close();
        overlay.SetActive(false);
        RestoreGameplay();
    }

    private void RestoreGameplay()
    {
        if (!isPaused)
        {
            return;
        }

        isPaused = false;
        Time.timeScale = previousTimeScale;
        AudioListener.pause = previousAudioPause;
        if (playerInputHandler != null)
        {
            playerInputHandler.enabled = playerInputWasEnabled &&
                                         (playerHealth == null || playerHealth.IsAlive);
        }

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = false;
    }

    private void ReturnToMainMenu()
    {
        RestoreGameplay();
        DailyRankingSession.Clear();
        SeaportLevelGenerator.ClearRetrySeed();
        SceneManager.LoadScene("MainMenu");
    }

    private void RetryRun()
    {
        if (levelGenerator == null)
        {
            return;
        }

        RestoreGameplay();
        levelGenerator.RetryCurrentRun();
    }

    private void StartNewRun()
    {
        if (levelGenerator == null)
        {
            return;
        }

        RestoreGameplay();
        levelGenerator.StartNewRun();
    }

    private void UpdateButtonPointer()
    {
        var mouse = Mouse.current;
        if (mouse == null)
        {
            menuButtonTooltip?.Hide();
            return;
        }

        var mousePosition = mouse.position.ReadValue();
        var isResumeHovered = RectTransformUtility.RectangleContainsScreenPoint(resumeButtonRect,
            mousePosition, null);
        var isRetryHovered = RectTransformUtility.RectangleContainsScreenPoint(retryButtonRect,
            mousePosition, null);
        var isNewRunHovered = RectTransformUtility.RectangleContainsScreenPoint(newRunButtonRect,
            mousePosition, null);
        var isControlsHovered = RectTransformUtility.RectangleContainsScreenPoint(controlsButtonRect,
            mousePosition, null);
        var isAudioOptionsHovered = RectTransformUtility.RectangleContainsScreenPoint(audioOptionsButtonRect,
            mousePosition, null);
        var isMainMenuHovered = RectTransformUtility.RectangleContainsScreenPoint(mainMenuButtonRect,
            mousePosition, null);
        resumeButtonImage.color = isResumeHovered ? hoverColor : buttonColor;
        retryButtonImage.color = isRetryHovered ? hoverColor : buttonColor;
        newRunButtonImage.color = isNewRunHovered ? hoverColor : buttonColor;
        controlsButtonImage.color = isControlsHovered ? hoverColor : buttonColor;
        audioOptionsButtonImage.color = isAudioOptionsHovered ? hoverColor : buttonColor;
        mainMenuButtonImage.color = isMainMenuHovered ? hoverColor : buttonColor;
        resumeButtonRect.localScale = isResumeHovered ? Vector3.one * 1.05f : Vector3.one;
        retryButtonRect.localScale = isRetryHovered ? Vector3.one * 1.05f : Vector3.one;
        newRunButtonRect.localScale = isNewRunHovered ? Vector3.one * 1.05f : Vector3.one;
        controlsButtonRect.localScale = isControlsHovered ? Vector3.one * 1.05f : Vector3.one;
        audioOptionsButtonRect.localScale = isAudioOptionsHovered ? Vector3.one * 1.05f : Vector3.one;
        mainMenuButtonRect.localScale = isMainMenuHovered ? Vector3.one * 1.05f : Vector3.one;
        var tooltip = isResumeHovered
            ? "Continue your current run."
            : isRetryHovered
                ? "Restart this map using the same seed."
                : isNewRunHovered
                    ? "Start a new run on a different randomly generated map."
                    : isControlsHovered
                        ? "View the keyboard and mouse controls."
                        : isAudioOptionsHovered
                            ? "Adjust master, music and sound effect volumes."
                            : isMainMenuHovered
                                ? "Leave this run and return to the main menu."
                                : null;
        if (tooltip == null)
        {
            menuButtonTooltip.Hide();
        }
        else
        {
            menuButtonTooltip.Show(tooltip, mousePosition);
        }

        if (mouse.leftButton.wasPressedThisFrame)
        {
            if (isResumeHovered || isRetryHovered || isNewRunHovered || isControlsHovered ||
                isAudioOptionsHovered || isMainMenuHovered)
            {
                SeaportMenuAudio.PlayButtonClick();
            }

            if (isResumeHovered)
            {
                Resume();
            }
            else if (isRetryHovered)
            {
                RetryRun();
            }
            else if (isNewRunHovered)
            {
                StartNewRun();
            }
            else if (isControlsHovered)
            {
                controlsScreen.Open();
            }
            else if (isAudioOptionsHovered)
            {
                audioOptionsScreen.Open();
            }
            else if (isMainMenuHovered)
            {
                ReturnToMainMenu();
            }
        }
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