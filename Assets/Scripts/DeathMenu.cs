using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class DeathMenu : MonoBehaviour
{
    private readonly Color accent = new Color(1f, 0.28f, 0.34f);
    private readonly Color buttonColor = new Color(0.08f, 0.035f, 0.055f, 1f);
    private readonly Color hoverColor = new Color(0.3f, 0.06f, 0.1f, 1f);

    private PlayerAnimation playerAnimation;
    private SeaportLevelGenerator levelGenerator;
    private PauseMenu pauseMenu;
    private Font uiFont;
    private MenuButtonTooltip menuButtonTooltip;
    private GameObject overlay;
    private RectTransform retryButtonRect;
    private Image retryButtonImage;
    private RectTransform newRunButtonRect;
    private Image newRunButtonImage;
    private RectTransform mainMenuButtonRect;
    private Image mainMenuButtonImage;
    private bool isShowing;
    private float previousTimeScale;
    private bool previousAudioPause;

    public void Configure(PlayerAnimation animation, SeaportLevelGenerator generator,
        PauseMenu configuredPauseMenu, Font menuFont)
    {
        playerAnimation = animation;
        levelGenerator = generator;
        pauseMenu = configuredPauseMenu;
        uiFont = menuFont;
        if (playerAnimation != null)
        {
            playerAnimation.DeathAnimationFinished += Show;
        }

        CreateMenu();
    }

    private void OnDestroy()
    {
        if (playerAnimation != null)
        {
            playerAnimation.DeathAnimationFinished -= Show;
        }

        RestoreGameState();
    }

    private void Update()
    {
        if (isShowing)
        {
            UpdateButtonPointer();
        }
    }

    private void CreateMenu()
    {
        overlay = new GameObject("Game Over Overlay", typeof(RectTransform), typeof(Image));
        overlay.transform.SetParent(transform, false);
        var overlayRect = overlay.GetComponent<RectTransform>();
        SetRect(overlayRect, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        overlay.GetComponent<Image>().color = new Color(0.005f, 0.008f, 0.018f, 0.82f);
        menuButtonTooltip = gameObject.AddComponent<MenuButtonTooltip>();
        menuButtonTooltip.Configure(overlay.transform, uiFont, accent);

        var panel = new GameObject("Game Over Panel", typeof(RectTransform), typeof(Image), typeof(Outline));
        panel.transform.SetParent(overlay.transform, false);
        var panelRect = panel.GetComponent<RectTransform>();
        SetRect(panelRect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            Vector2.zero, new Vector2(460f, 420f));
        panel.GetComponent<Image>().color = new Color(0.025f, 0.025f, 0.045f, 0.98f);
        var panelOutline = panel.GetComponent<Outline>();
        panelOutline.effectColor = new Color(accent.r, accent.g, accent.b, 0.9f);
        panelOutline.effectDistance = new Vector2(2f, -2f);

        var accentLine = new GameObject("Panel Accent", typeof(RectTransform), typeof(Image));
        accentLine.transform.SetParent(panel.transform, false);
        var accentRect = accentLine.GetComponent<RectTransform>();
        SetRect(accentRect, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
            Vector2.zero, new Vector2(0f, 4f));
        accentLine.GetComponent<Image>().color = accent;

        CreateText(panel.transform, "YOU LOST", 40, accent, new Vector2(0f, 135f), new Vector2(400f, 64f));
        CreateText(panel.transform, "YOUR RUN HAS ENDED", 18, new Color(0.78f, 0.78f, 0.84f),
            new Vector2(0f, 88f), new Vector2(400f, 34f));
        retryButtonRect = CreateButton(panel.transform, "Retry Button", "TRY AGAIN",
            new Vector2(0f, 15f), out retryButtonImage);
        newRunButtonRect = CreateButton(panel.transform, "New Run Button", "NEW RUN",
            new Vector2(0f, -55f), out newRunButtonImage);
        mainMenuButtonRect = CreateButton(panel.transform, "Main Menu Button", "MAIN MENU",
            new Vector2(0f, -125f), out mainMenuButtonImage);

        overlay.SetActive(false);
    }

    private void CreateText(Transform parent, string value, int fontSize, Color color, Vector2 position,
        Vector2 size)
    {
        var textObject = new GameObject(value, typeof(RectTransform), typeof(Text), typeof(Outline));
        textObject.transform.SetParent(parent, false);
        var textRect = textObject.GetComponent<RectTransform>();
        SetRect(textRect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            position, size);
        var text = textObject.GetComponent<Text>();
        text.font = uiFont;
        text.text = value;
        text.fontSize = fontSize;
        text.fontStyle = FontStyle.Bold;
        text.color = color;
        text.alignment = TextAnchor.MiddleCenter;
        text.raycastTarget = false;
        var outline = textObject.GetComponent<Outline>();
        outline.effectColor = new Color(0f, 0f, 0f, 0.9f);
        outline.effectDistance = new Vector2(2f, -2f);
    }

    private RectTransform CreateButton(Transform parent, string buttonName, string labelText, Vector2 position,
        out Image buttonImage)
    {
        var button = new GameObject(buttonName, typeof(RectTransform), typeof(Image), typeof(Outline));
        button.transform.SetParent(parent, false);
        var buttonRect = button.GetComponent<RectTransform>();
        SetRect(buttonRect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            position, new Vector2(300f, 54f));
        buttonImage = button.GetComponent<Image>();
        buttonImage.color = buttonColor;
        var buttonOutline = button.GetComponent<Outline>();
        buttonOutline.effectColor = new Color(accent.r, accent.g, accent.b, 0.9f);
        buttonOutline.effectDistance = new Vector2(1f, -1f);

        var labelObject = new GameObject(buttonName + " Label", typeof(RectTransform), typeof(Text));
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

    private void Show()
    {
        if (isShowing || overlay == null)
        {
            return;
        }

        pauseMenu?.DisableForDeath();
        previousTimeScale = Time.timeScale;
        previousAudioPause = AudioListener.pause;
        isShowing = true;
        Time.timeScale = 0f;
        AudioListener.pause = true;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        overlay.SetActive(true);
    }

    private void Retry()
    {
        RestoreGameState();
        if (levelGenerator != null)
        {
            levelGenerator.RetryCurrentRun();
        }
    }

    private void StartNewRun()
    {
        RestoreGameState();
        if (levelGenerator != null)
        {
            levelGenerator.StartNewRun();
        }
    }

    private void ReturnToMainMenu()
    {
        RestoreGameState();
        DailyRankingSession.Clear();
        SeaportLevelGenerator.ClearRetrySeed();
        SceneManager.LoadScene("MainMenu");
    }

    private void RestoreGameState()
    {
        if (!isShowing)
        {
            return;
        }

        isShowing = false;
        Time.timeScale = previousTimeScale;
        AudioListener.pause = previousAudioPause;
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
        var isRetryHovered = RectTransformUtility.RectangleContainsScreenPoint(retryButtonRect,
            mousePosition, null);
        var isNewRunHovered = RectTransformUtility.RectangleContainsScreenPoint(newRunButtonRect,
            mousePosition, null);
        var isMainMenuHovered = RectTransformUtility.RectangleContainsScreenPoint(mainMenuButtonRect,
            mousePosition, null);
        retryButtonImage.color = isRetryHovered ? hoverColor : buttonColor;
        newRunButtonImage.color = isNewRunHovered ? hoverColor : buttonColor;
        mainMenuButtonImage.color = isMainMenuHovered ? hoverColor : buttonColor;
        retryButtonRect.localScale = isRetryHovered ? Vector3.one * 1.05f : Vector3.one;
        newRunButtonRect.localScale = isNewRunHovered ? Vector3.one * 1.05f : Vector3.one;
        mainMenuButtonRect.localScale = isMainMenuHovered ? Vector3.one * 1.05f : Vector3.one;
        var tooltip = isRetryHovered
            ? "Restart the same map with the same seed."
            : isNewRunHovered
                ? "Start a new run on a different randomly generated map."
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
            if (isRetryHovered || isNewRunHovered || isMainMenuHovered)
            {
                SeaportMenuAudio.PlayButtonClick();
            }

            if (isRetryHovered)
            {
                Retry();
            }
            else if (isNewRunHovered)
            {
                StartNewRun();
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