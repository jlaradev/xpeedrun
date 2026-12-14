using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class VictoryMenu : MonoBehaviour
{
    private readonly Color accent = new Color(0.35f, 0.9f, 0.78f);
    private readonly Color buttonColor = new Color(0.035f, 0.08f, 0.075f, 1f);
    private readonly Color hoverColor = new Color(0.06f, 0.28f, 0.22f, 1f);

    private Health playerHealth;
    private PlayerInputHandler playerInputHandler;
    private PauseMenu pauseMenu;
    private Font uiFont;
    private MenuButtonTooltip menuButtonTooltip;
    private GameObject overlay;
    private Text rankedResultLabel;
    private RectTransform mainMenuButtonRect;
    private Image mainMenuButtonImage;
    private bool isShowing;
    private bool playerInputWasEnabled;
    private float previousTimeScale;
    private bool previousAudioPause;

    public void Configure(Health configuredPlayerHealth, PlayerInputHandler configuredPlayerInputHandler,
        PauseMenu configuredPauseMenu, Font menuFont)
    {
        playerHealth = configuredPlayerHealth;
        playerInputHandler = configuredPlayerInputHandler;
        pauseMenu = configuredPauseMenu;
        uiFont = menuFont;
        CreateMenu();
    }

    private void OnDestroy()
    {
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
        overlay = new GameObject("Victory Overlay", typeof(RectTransform), typeof(Image));
        overlay.transform.SetParent(transform, false);
        var overlayRect = overlay.GetComponent<RectTransform>();
        SetRect(overlayRect, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        overlay.GetComponent<Image>().color = new Color(0.005f, 0.012f, 0.018f, 0.82f);
        menuButtonTooltip = gameObject.AddComponent<MenuButtonTooltip>();
        menuButtonTooltip.Configure(overlay.transform, uiFont, accent);

        var panel = new GameObject("Victory Panel", typeof(RectTransform), typeof(Image), typeof(Outline));
        panel.transform.SetParent(overlay.transform, false);
        var panelRect = panel.GetComponent<RectTransform>();
        SetRect(panelRect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            Vector2.zero, new Vector2(460f, 340f));
        panel.GetComponent<Image>().color = new Color(0.025f, 0.035f, 0.045f, 0.98f);
        var panelOutline = panel.GetComponent<Outline>();
        panelOutline.effectColor = new Color(accent.r, accent.g, accent.b, 0.9f);
        panelOutline.effectDistance = new Vector2(2f, -2f);

        var accentLine = new GameObject("Panel Accent", typeof(RectTransform), typeof(Image));
        accentLine.transform.SetParent(panel.transform, false);
        var accentRect = accentLine.GetComponent<RectTransform>();
        SetRect(accentRect, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
            Vector2.zero, new Vector2(0f, 4f));
        accentLine.GetComponent<Image>().color = accent;

        CreateText(panel.transform, "YOU WON", 42, accent, new Vector2(0f, 90f), new Vector2(400f, 68f));
        rankedResultLabel = CreateText(panel.transform, "Ranked Result", 16, Color.white,
            new Vector2(0f, 35f), new Vector2(410f, 38f));
        rankedResultLabel.gameObject.SetActive(false);
        mainMenuButtonRect = CreateButton(panel.transform, "Main Menu Button", "MAIN MENU",
            new Vector2(0f, -75f), out mainMenuButtonImage);

        overlay.SetActive(false);
    }

    private Text CreateText(Transform parent, string value, int fontSize, Color color, Vector2 position,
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
        return text;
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

    public bool Show()
    {
        if (isShowing || overlay == null || (playerHealth != null && !playerHealth.IsAlive))
        {
            return false;
        }

        pauseMenu?.DisableForDeath();
        if (playerInputHandler != null)
        {
            playerInputWasEnabled = playerInputHandler.enabled;
            playerInputHandler.enabled = false;
        }

        previousTimeScale = Time.timeScale;
        previousAudioPause = AudioListener.pause;
        isShowing = true;
        Time.timeScale = 0f;
        AudioListener.pause = true;
        overlay.SetActive(true);
        if (DailyRankingSession.IsRankedRun)
        {
            rankedResultLabel.gameObject.SetActive(true);
            rankedResultLabel.text = "SUBMITTING YOUR TIME...";
            StartCoroutine(SubmitRankedRun());
        }

        return true;
    }

    private void ReturnToMainMenu()
    {
        RestoreGameState();
        DailyRankingSession.Clear();
        SeaportLevelGenerator.ClearRetrySeed();
        SceneManager.LoadScene("MainMenu");
    }

    private IEnumerator SubmitRankedRun()
    {
        if (!DailyRankingSession.TryGetElapsedMilliseconds(out var elapsedMilliseconds))
        {
            rankedResultLabel.text = "COULD NOT MEASURE THIS RUN.";
            yield break;
        }

        var idToken = GameMainMenu.GetIdTokenForApi();
        DailyRankingSubmission submission = null;
        string error = null;
        yield return DailyRankingApi.SubmitRun(idToken, DailyRankingSession.ChallengeDate,
            DailyRankingSession.Seed, DailyRankingSession.GeneratorVersion, elapsedMilliseconds,
            (result, requestError) =>
            {
                submission = result;
                error = requestError;
            });

        if (error != null || submission == null)
        {
            rankedResultLabel.text = error ?? "COULD NOT SUBMIT THIS RUN.";
            yield break;
        }

        rankedResultLabel.text = submission.improved
            ? "NEW PERSONAL BEST: " + FormatTime(submission.bestTimeMs)
            : "PERSONAL BEST: " + FormatTime(submission.bestTimeMs);
    }

    private static string FormatTime(long milliseconds)
    {
        var totalSeconds = milliseconds / 1000L;
        return $"{totalSeconds / 60L:00}:{totalSeconds % 60L:00}.{milliseconds % 1000L / 10L:00}";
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
        if (playerInputHandler != null)
        {
            playerInputHandler.enabled = playerInputWasEnabled &&
                                         (playerHealth == null || playerHealth.IsAlive);
        }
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
        var isHovered = RectTransformUtility.RectangleContainsScreenPoint(mainMenuButtonRect, mousePosition, null);
        var isRankedResultHovered = rankedResultLabel.gameObject.activeSelf &&
                                    RectTransformUtility.RectangleContainsScreenPoint(rankedResultLabel.rectTransform,
                                        mousePosition, null);
        mainMenuButtonImage.color = isHovered ? hoverColor : buttonColor;
        mainMenuButtonRect.localScale = isHovered ? Vector3.one * 1.05f : Vector3.one;
        var tooltip = isRankedResultHovered
            ? "Your daily run time is submitted automatically when you win; a personal best is saved to the leaderboard."
            : isHovered
                ? "Return to the main menu after viewing your result."
                : null;
        if (tooltip == null)
        {
            menuButtonTooltip.Hide();
        }
        else
        {
            menuButtonTooltip.Show(tooltip, mousePosition);
        }

        if (isHovered && mouse.leftButton.wasPressedThisFrame)
        {
            SeaportMenuAudio.PlayButtonClick();
            ReturnToMainMenu();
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