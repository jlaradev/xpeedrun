using System.Collections;
using System.Text;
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
    private SeaportHealthHud healthHud;
    private PauseMenu pauseMenu;
    private Font uiFont;
    private MenuButtonTooltip menuButtonTooltip;
    private GameObject overlay;
    private RectTransform victoryPanelRect;
    private GameObject leaderboardPanel;
    private Text runTimeLabel;
    private Text rankedResultLabel;
    private Text viewLeaderboardButtonLabel;
    private Text leaderboardDateLabel;
    private Text leaderboardStatusLabel;
    private Text leaderboardEntriesLabel;
    private RectTransform mainMenuButtonRect;
    private Image mainMenuButtonImage;
    private RectTransform viewLeaderboardButtonRect;
    private Image viewLeaderboardButtonImage;
    private bool isShowing;
    private bool isLeaderboardOpen;
    private bool isLoadingLeaderboard;
    private bool playerInputWasEnabled;
    private float previousTimeScale;
    private bool previousAudioPause;

    public void Configure(Health configuredPlayerHealth, PlayerInputHandler configuredPlayerInputHandler,
        PauseMenu configuredPauseMenu, SeaportHealthHud configuredHealthHud, Font menuFont)
    {
        playerHealth = configuredPlayerHealth;
        playerInputHandler = configuredPlayerInputHandler;
        pauseMenu = configuredPauseMenu;
        healthHud = configuredHealthHud;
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
        victoryPanelRect = panel.GetComponent<RectTransform>();
        SetRect(victoryPanelRect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(440f, 420f));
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

        CreateText(panel.transform, "YOU WON", 42, accent, new Vector2(0f, 140f), new Vector2(400f, 68f));
        runTimeLabel = CreateText(panel.transform, "Run Time", 21, Color.white,
            new Vector2(0f, 78f), new Vector2(410f, 38f));
        rankedResultLabel = CreateText(panel.transform, "Ranked Result", 16, Color.white,
            new Vector2(0f, 25f), new Vector2(410f, 48f));
        rankedResultLabel.gameObject.SetActive(false);
        viewLeaderboardButtonRect = CreateButton(panel.transform, "View Leaderboard Button", "VIEW LEADERBOARD",
            new Vector2(0f, -55f), out viewLeaderboardButtonImage, out viewLeaderboardButtonLabel);
        viewLeaderboardButtonRect.gameObject.SetActive(false);
        mainMenuButtonRect = CreateButton(panel.transform, "Main Menu Button", "MAIN MENU",
            new Vector2(0f, -130f), out mainMenuButtonImage, out _);

        CreateLeaderboardPanel();

        overlay.SetActive(false);
    }

    private void CreateLeaderboardPanel()
    {
        leaderboardPanel = new GameObject("Victory Leaderboard Panel", typeof(RectTransform), typeof(Image),
            typeof(Outline));
        leaderboardPanel.transform.SetParent(overlay.transform, false);
        var panelRect = leaderboardPanel.GetComponent<RectTransform>();
        SetRect(panelRect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(230f, 0f), new Vector2(420f, 460f));
        leaderboardPanel.GetComponent<Image>().color = new Color(0.025f, 0.035f, 0.045f, 0.98f);
        var panelOutline = leaderboardPanel.GetComponent<Outline>();
        panelOutline.effectColor = new Color(accent.r, accent.g, accent.b, 0.9f);
        panelOutline.effectDistance = new Vector2(2f, -2f);

        var accentLine = new GameObject("Leaderboard Panel Accent", typeof(RectTransform), typeof(Image));
        accentLine.transform.SetParent(leaderboardPanel.transform, false);
        SetRect(accentLine.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(1f, 1f),
            new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 4f));
        accentLine.GetComponent<Image>().color = accent;

        CreateText(leaderboardPanel.transform, "Leaderboard Title", 26, accent,
            new Vector2(0f, 190f), new Vector2(390f, 44f)).text = "DAILY LEADERBOARD";
        leaderboardDateLabel = CreateText(leaderboardPanel.transform, "Leaderboard Date", 14, Color.white,
            new Vector2(0f, 154f), new Vector2(390f, 28f));
        leaderboardStatusLabel = CreateText(leaderboardPanel.transform, "Leaderboard Status", 15,
            new Color(0.72f, 0.87f, 0.94f, 1f), new Vector2(0f, 120f), new Vector2(390f, 28f));
        leaderboardEntriesLabel = CreateText(leaderboardPanel.transform, "Leaderboard Entries", 15, Color.white,
            new Vector2(0f, -10f), new Vector2(380f, 250f));
        leaderboardEntriesLabel.alignment = TextAnchor.UpperLeft;
        leaderboardPanel.SetActive(false);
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
        out Image buttonImage, out Text buttonLabel)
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
        buttonLabel = label;
        return buttonRect;
    }

    public bool Show()
    {
        if (isShowing || overlay == null || (playerHealth != null && !playerHealth.IsAlive))
        {
            return false;
        }

        pauseMenu?.DisableForDeath();
        healthHud?.StopRunTimer();
        var elapsedMilliseconds = healthHud != null ? healthHud.GetRunElapsedMilliseconds() : 0;
        healthHud?.HideRunTimerPanel();
        if (playerInputHandler != null)
        {
            playerInputWasEnabled = playerInputHandler.enabled;
            playerInputHandler.enabled = false;
        }

        previousTimeScale = Time.timeScale;
        previousAudioPause = AudioListener.pause;
        isShowing = true;
        runTimeLabel.text = elapsedMilliseconds > 0
            ? "YOUR TIME: " + FormatTime(elapsedMilliseconds)
            : "YOUR TIME: UNAVAILABLE";
        Time.timeScale = 0f;
        AudioListener.pause = true;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        overlay.SetActive(true);
        if (DailyRankingSession.IsRankedRun)
        {
            rankedResultLabel.gameObject.SetActive(true);
            rankedResultLabel.text = "SUBMITTING YOUR TIME...";
            viewLeaderboardButtonRect.gameObject.SetActive(false);
            StartCoroutine(SubmitRankedRun(elapsedMilliseconds));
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

    private IEnumerator SubmitRankedRun(long elapsedMilliseconds)
    {
        if (elapsedMilliseconds <= 0)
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
            ? "NEW RECORD! DAILY BEST: " + FormatTime(submission.bestTimeMs)
            : "DAILY BEST: " + FormatTime(submission.bestTimeMs);
        viewLeaderboardButtonRect.gameObject.SetActive(true);
    }

    private void ToggleLeaderboard()
    {
        if (isLeaderboardOpen)
        {
            isLeaderboardOpen = false;
            leaderboardPanel.SetActive(false);
            victoryPanelRect.anchoredPosition = Vector2.zero;
            viewLeaderboardButtonLabel.text = "VIEW LEADERBOARD";
            return;
        }

        if (isLoadingLeaderboard)
        {
            return;
        }

        isLeaderboardOpen = true;
        victoryPanelRect.anchoredPosition = new Vector2(-230f, 0f);
        viewLeaderboardButtonLabel.text = "HIDE LEADERBOARD";
        leaderboardDateLabel.text = "CHALLENGE " + DailyRankingSession.ChallengeDate + " UTC";
        leaderboardStatusLabel.text = "LOADING RESULTS...";
        leaderboardEntriesLabel.text = string.Empty;
        leaderboardPanel.SetActive(true);
        StartCoroutine(LoadLeaderboard());
    }

    private IEnumerator LoadLeaderboard()
    {
        isLoadingLeaderboard = true;
        DailyRankingLeaderboard leaderboard = null;
        string error = null;
        yield return DailyRankingApi.GetLeaderboard(DailyRankingSession.ChallengeDate,
            GameMainMenu.GetIdTokenForApi(), (result, requestError) =>
            {
                leaderboard = result;
                error = requestError;
            });
        isLoadingLeaderboard = false;

        if (!isLeaderboardOpen)
        {
            yield break;
        }

        if (error != null || leaderboard == null)
        {
            leaderboardStatusLabel.text = "LEADERBOARD UNAVAILABLE";
            leaderboardEntriesLabel.text = error ?? "COULD NOT LOAD DAILY RESULTS.";
            yield break;
        }

        leaderboardStatusLabel.text = "TOP TIMES / FASTEST WINS";
        RenderLeaderboard(leaderboard);
    }

    private void RenderLeaderboard(DailyRankingLeaderboard leaderboard)
    {
        var output = new StringBuilder();
        if (leaderboard.entries == null || leaderboard.entries.Length == 0)
        {
            output.AppendLine("NO TIMES SUBMITTED YET");
        }
        else
        {
            foreach (var entry in leaderboard.entries)
            {
                output.Append(entry.rank == leaderboard.playerRank ? "> " : "  ");
                output.Append(entry.rank.ToString("00"));
                output.Append("  ");
                var playerName = entry.playerName ?? "PLAYER";
                output.Append(playerName.Length > 14 ? playerName.Substring(0, 14) : playerName.PadRight(14));
                output.Append("  ");
                output.AppendLine(FormatTime(entry.timeMs));
            }
        }

        output.AppendLine();
        if (leaderboard.hasPlayerResult)
        {
            output.Append("YOUR POSITION: #");
            output.Append(leaderboard.playerRank);
            output.AppendLine();
            output.Append("YOUR DAILY BEST: ");
            output.Append(FormatTime(leaderboard.bestTimeMs));
        }
        else
        {
            output.Append("YOUR POSITION: NOT RANKED");
        }

        leaderboardEntriesLabel.text = output.ToString();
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
        var isLeaderboardHovered = viewLeaderboardButtonRect.gameObject.activeSelf &&
                                   RectTransformUtility.RectangleContainsScreenPoint(viewLeaderboardButtonRect,
                                       mousePosition, null);
        var isRankedResultHovered = rankedResultLabel.gameObject.activeSelf &&
                                    RectTransformUtility.RectangleContainsScreenPoint(rankedResultLabel.rectTransform,
                                        mousePosition, null);
        mainMenuButtonImage.color = isHovered ? hoverColor : buttonColor;
        mainMenuButtonRect.localScale = isHovered ? Vector3.one * 1.05f : Vector3.one;
        viewLeaderboardButtonImage.color = isLeaderboardHovered ? hoverColor : buttonColor;
        viewLeaderboardButtonRect.localScale = isLeaderboardHovered ? Vector3.one * 1.05f : Vector3.one;
        var tooltip = isLeaderboardHovered
            ? "View today's top times and your position after your run is submitted."
            : isRankedResultHovered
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

        if (isLeaderboardHovered && mouse.leftButton.wasPressedThisFrame)
        {
            SeaportMenuAudio.PlayButtonClick();
            ToggleLeaderboard();
        }
        else if (isHovered && mouse.leftButton.wasPressedThisFrame)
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