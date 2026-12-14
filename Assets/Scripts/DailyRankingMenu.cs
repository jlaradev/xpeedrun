using System;
using System.Collections;
using System.Globalization;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class DailyRankingMenu : MonoBehaviour
{
    private readonly Color accent = new Color(0.25f, 0.85f, 1f, 1f);
    private readonly Color buttonColor = new Color(0.02f, 0.08f, 0.13f, 0.98f);
    private readonly Color hoverColor = new Color(0.04f, 0.2f, 0.29f, 1f);

    private Font uiFont;
    private Func<bool> isSignedIn;
    private Func<string> getIdToken;
    private Action<DailyRankingChallenge> startChallenge;
    private Action<string> playerNameChanged;
    private MenuButtonTooltip menuButtonTooltip;
    private GameObject overlay;
    private GameObject usernameSetupPanel;
    private Text dateLabel;
    private Text statusLabel;
    private Text leaderboardLabel;
    private Text usernameInputLabel;
    private Text usernameStatusLabel;
    private RectTransform playButtonRect;
    private Image playButtonImage;
    private RectTransform claimUsernameButtonRect;
    private Image claimUsernameButtonImage;
    private RectTransform closeButtonRect;
    private Image closeButtonImage;
    private RectTransform previousDayButtonRect;
    private Image previousDayButtonImage;
    private RectTransform nextDayButtonRect;
    private Image nextDayButtonImage;
    private RectTransform todayButtonRect;
    private Image todayButtonImage;
    private DailyRankingChallenge challenge;
    private DateTime todayDate;
    private DateTime selectedDate;
    private bool hasLoadedChallengeDate;
    private bool isLoadingLeaderboard;
    private bool isChoosingUsername;
    private bool isSubmittingUsername;
    private string usernameInput = string.Empty;
    private Keyboard usernameKeyboard;

    public bool IsOpen => overlay != null && overlay.activeSelf;

    public void Configure(Font menuFont, Transform canvasParent, Func<bool> signedIn, Func<string> idTokenProvider,
        Action<DailyRankingChallenge> onStartChallenge, Action<string> onPlayerNameChanged)
    {
        uiFont = menuFont;
        isSignedIn = signedIn;
        getIdToken = idTokenProvider;
        startChallenge = onStartChallenge;
        playerNameChanged = onPlayerNameChanged;
        CreateMenu(canvasParent);
    }

    private void Update()
    {
        if (!IsOpen)
        {
            return;
        }

        var keyboard = Keyboard.current;
        if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
        {
            Close();
            return;
        }

        if (isChoosingUsername)
        {
            if (usernameKeyboard == null && Keyboard.current != null)
            {
                SetUsernameInputCapture(true);
            }

            if (keyboard != null && keyboard.backspaceKey.wasPressedThisFrame && usernameInput.Length > 0)
            {
                usernameInput = usernameInput.Substring(0, usernameInput.Length - 1);
                UpdateUsernameInputLabel();
            }

            if (keyboard != null && (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame))
            {
                SeaportMenuAudio.PlayButtonClick();
                SubmitPlayerName();
                return;
            }

            UpdatePointer();
            return;
        }

        if (keyboard != null && (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame) &&
            playButtonRect.gameObject.activeSelf)
        {
            SeaportMenuAudio.PlayButtonClick();
            StartDailyRun();
            return;
        }

        UpdatePointer();
    }

    public void Open()
    {
        if (overlay == null || !isSignedIn())
        {
            return;
        }

        challenge = null;
        hasLoadedChallengeDate = false;
        isLoadingLeaderboard = false;
        isSubmittingUsername = false;
        isChoosingUsername = false;
        usernameInput = string.Empty;
        SetUsernameInputCapture(false);
        dateLabel.text = "DAILY CHALLENGE / UTC";
        statusLabel.text = "LOADING TODAY'S CHALLENGE...";
        leaderboardLabel.text = string.Empty;
        playButtonRect.gameObject.SetActive(false);
        previousDayButtonRect.gameObject.SetActive(false);
        nextDayButtonRect.gameObject.SetActive(false);
        todayButtonRect.gameObject.SetActive(false);
        dateLabel.gameObject.SetActive(true);
        leaderboardLabel.gameObject.SetActive(true);
        overlay.SetActive(true);
        usernameSetupPanel.SetActive(false);
        statusLabel.gameObject.SetActive(true);
        StartCoroutine(LoadPlayerProfile());
    }

    public void Close()
    {
        if (overlay != null)
        {
            overlay.SetActive(false);
        }

        SetUsernameInputCapture(false);
        StopAllCoroutines();
    }

    private void OnDestroy()
    {
        SetUsernameInputCapture(false);
    }

    private void CreateMenu(Transform canvasParent)
    {
        overlay = new GameObject("Daily Ranking Overlay", typeof(RectTransform), typeof(Image));
        overlay.transform.SetParent(canvasParent, false);
        var overlayRect = overlay.GetComponent<RectTransform>();
        SetRect(overlayRect, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        overlay.GetComponent<Image>().color = new Color(0.005f, 0.012f, 0.018f, 0.88f);
        menuButtonTooltip = gameObject.AddComponent<MenuButtonTooltip>();
        menuButtonTooltip.Configure(overlay.transform, uiFont, accent);

        var panel = new GameObject("Daily Ranking Panel", typeof(RectTransform), typeof(Image), typeof(Outline));
        panel.transform.SetParent(overlay.transform, false);
        var panelRect = panel.GetComponent<RectTransform>();
        SetRect(panelRect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            Vector2.zero, new Vector2(900f, 700f));
        panel.GetComponent<Image>().color = new Color(0.025f, 0.035f, 0.045f, 0.99f);
        var outline = panel.GetComponent<Outline>();
        outline.effectColor = new Color(accent.r, accent.g, accent.b, 0.95f);
        outline.effectDistance = new Vector2(2f, -2f);

        var accentLine = new GameObject("Panel Accent", typeof(RectTransform), typeof(Image));
        accentLine.transform.SetParent(panel.transform, false);
        SetRect(accentLine.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(1f, 1f),
            new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 4f));
        accentLine.GetComponent<Image>().color = accent;

        CreateText(panel.transform, "DAILY RANKING", 38, accent, new Vector2(0f, 294f), new Vector2(760f, 58f));
        dateLabel = CreateText(panel.transform, "Challenge Date", 19, Color.white,
            new Vector2(0f, 244f), new Vector2(460f, 34f));
        statusLabel = CreateText(panel.transform, "Ranking Status", 18, new Color(0.72f, 0.87f, 0.94f, 1f),
            new Vector2(0f, 203f), new Vector2(780f, 42f));
        leaderboardLabel = CreateText(panel.transform, "Leaderboard", 18, Color.white,
            new Vector2(0f, -5f), new Vector2(760f, 270f));
        leaderboardLabel.alignment = TextAnchor.UpperCenter;

        previousDayButtonRect = CreateButton(panel.transform, "Previous Ranking Day", "PREV DAY",
            new Vector2(-320f, 244f), new Vector2(130f, 48f), 17, out previousDayButtonImage);
        nextDayButtonRect = CreateButton(panel.transform, "Next Ranking Day", "NEXT DAY",
            new Vector2(320f, 244f), new Vector2(130f, 48f), 17, out nextDayButtonImage);
        todayButtonRect = CreateButton(panel.transform, "Today's Ranking", "TODAY",
            new Vector2(0f, 158f), new Vector2(150f, 40f), 17, out todayButtonImage);
        playButtonRect = CreateButton(panel.transform, "Play Daily Run", "START DAILY RUN",
            new Vector2(0f, -220f), new Vector2(360f, 58f), 21, out playButtonImage);
        closeButtonRect = CreateButton(panel.transform, "Close Ranking", "BACK",
            new Vector2(0f, -290f), new Vector2(360f, 58f), 21, out closeButtonImage);
        playButtonRect.gameObject.SetActive(false);
        previousDayButtonRect.gameObject.SetActive(false);
        nextDayButtonRect.gameObject.SetActive(false);
        todayButtonRect.gameObject.SetActive(false);

        usernameSetupPanel = new GameObject("Choose Public Player Name", typeof(RectTransform), typeof(Image),
            typeof(Outline));
        usernameSetupPanel.transform.SetParent(panel.transform, false);
        var usernamePanelRect = usernameSetupPanel.GetComponent<RectTransform>();
        SetRect(usernamePanelRect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f), new Vector2(0f, -10f), new Vector2(680f, 360f));
        usernameSetupPanel.GetComponent<Image>().color = new Color(0.01f, 0.025f, 0.04f, 1f);
        var usernamePanelOutline = usernameSetupPanel.GetComponent<Outline>();
        usernamePanelOutline.effectColor = new Color(accent.r, accent.g, accent.b, 0.9f);
        usernamePanelOutline.effectDistance = new Vector2(2f, -2f);
        CreateText(usernameSetupPanel.transform, "Choose Player Name Title", 27, accent,
            new Vector2(0f, 126f), new Vector2(600f, 48f)).text = "CHOOSE A PLAYER NAME";
        CreateText(usernameSetupPanel.transform, "Choose Player Name Instructions", 17,
            new Color(0.72f, 0.87f, 0.94f, 1f), new Vector2(0f, 78f), new Vector2(600f, 38f)).text =
            "3–16 characters: letters, numbers, or underscores";
        var usernameInputBox = new GameObject("Player Name Input", typeof(RectTransform), typeof(Image), typeof(Outline));
        usernameInputBox.transform.SetParent(usernameSetupPanel.transform, false);
        SetRect(usernameInputBox.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 24f),
            new Vector2(520f, 58f));
        usernameInputBox.GetComponent<Image>().color = buttonColor;
        var usernameInputOutline = usernameInputBox.GetComponent<Outline>();
        usernameInputOutline.effectColor = new Color(accent.r, accent.g, accent.b, 0.75f);
        usernameInputOutline.effectDistance = new Vector2(1f, -1f);
        usernameInputLabel = CreateText(usernameInputBox.transform, "Player Name Input Text", 22, Color.white,
            Vector2.zero, new Vector2(490f, 48f));
        usernameInputLabel.alignment = TextAnchor.MiddleCenter;
        usernameStatusLabel = CreateText(usernameSetupPanel.transform, "Player Name Status", 16, accent,
            new Vector2(0f, -28f), new Vector2(600f, 38f));
        claimUsernameButtonRect = CreateButton(usernameSetupPanel.transform, "Claim Player Name", "CLAIM NAME",
            new Vector2(0f, -88f), new Vector2(300f, 52f), 19, out claimUsernameButtonImage);
        CreateText(usernameSetupPanel.transform, "Player Name Uniqueness Note", 14,
            new Color(0.62f, 0.73f, 0.82f, 1f), new Vector2(0f, -143f), new Vector2(600f, 30f)).text =
            "Names are unique and cannot be changed later.";
        usernameSetupPanel.SetActive(false);
        overlay.SetActive(false);
    }

    private IEnumerator LoadPlayerProfile()
    {
        var token = getIdToken != null ? getIdToken() : null;
        DailyPlayerProfile profile = null;
        string error = null;
        yield return DailyRankingApi.GetPlayerProfile(token, (result, requestError) =>
        {
            profile = result;
            error = requestError;
        });

        if (!IsOpen)
        {
            yield break;
        }

        if (error != null || profile == null)
        {
            statusLabel.text = error ?? "COULD NOT LOAD PLAYER PROFILE.";
            yield break;
        }

        if (string.IsNullOrWhiteSpace(profile.username))
        {
            ShowUsernameSetup();
            yield break;
        }

        playerNameChanged?.Invoke(profile.username);
        yield return LoadChallenge(token);
    }

    private void ShowUsernameSetup()
    {
        isChoosingUsername = true;
        usernameInput = string.Empty;
        usernameStatusLabel.text = "CHOOSE A NAME THAT ISN'T TAKEN.";
        UpdateUsernameInputLabel();
        dateLabel.gameObject.SetActive(false);
        statusLabel.gameObject.SetActive(false);
        leaderboardLabel.gameObject.SetActive(false);
        previousDayButtonRect.gameObject.SetActive(false);
        nextDayButtonRect.gameObject.SetActive(false);
        todayButtonRect.gameObject.SetActive(false);
        playButtonRect.gameObject.SetActive(false);
        usernameSetupPanel.SetActive(true);
        SetUsernameInputCapture(true);
    }

    private void SetUsernameInputCapture(bool enabled)
    {
        if (usernameKeyboard != null)
        {
            usernameKeyboard.onTextInput -= HandleUsernameTextInput;
            usernameKeyboard = null;
        }

        if (!enabled || Keyboard.current == null)
        {
            return;
        }

        usernameKeyboard = Keyboard.current;
        usernameKeyboard.onTextInput += HandleUsernameTextInput;
    }

    private void HandleUsernameTextInput(char character)
    {
        if (!isChoosingUsername || isSubmittingUsername || usernameInput.Length >= 16 ||
            !IsUsernameCharacter(character))
        {
            return;
        }

        usernameInput += character;
        UpdateUsernameInputLabel();
    }

    private void UpdateUsernameInputLabel()
    {
        if (usernameInputLabel != null)
        {
            usernameInputLabel.text = string.IsNullOrEmpty(usernameInput) ? "TYPE YOUR NAME..." : usernameInput;
        }
    }

    private static bool IsUsernameCharacter(char character)
    {
        return character >= 'A' && character <= 'Z' || character >= 'a' && character <= 'z' ||
               character >= '0' && character <= '9' || character == '_';
    }

    private void SubmitPlayerName()
    {
        if (!isChoosingUsername || isSubmittingUsername)
        {
            return;
        }

        if (usernameInput.Length < 3 || usernameInput.Length > 16)
        {
            usernameStatusLabel.text = "ENTER 3–16 LETTERS, NUMBERS, OR UNDERSCORES.";
            return;
        }

        isSubmittingUsername = true;
        usernameStatusLabel.text = "CHECKING NAME...";
        StartCoroutine(ClaimPlayerName());
    }

    private IEnumerator ClaimPlayerName()
    {
        DailyPlayerProfile profile = null;
        string error = null;
        yield return DailyRankingApi.ClaimPlayerName(getIdToken != null ? getIdToken() : null, usernameInput,
            (result, requestError) =>
            {
                profile = result;
                error = requestError;
            });

        if (!IsOpen)
        {
            yield break;
        }

        isSubmittingUsername = false;
        if (error != null || profile == null || string.IsNullOrEmpty(profile.username))
        {
            usernameStatusLabel.text = error ?? "COULD NOT SAVE THIS NAME. TRY AGAIN.";
            yield break;
        }

        isChoosingUsername = false;
        SetUsernameInputCapture(false);
        usernameSetupPanel.SetActive(false);
        dateLabel.gameObject.SetActive(true);
        statusLabel.gameObject.SetActive(true);
        leaderboardLabel.gameObject.SetActive(true);
        playerNameChanged?.Invoke(profile.username);
        var token = getIdToken != null ? getIdToken() : null;
        yield return LoadChallenge(token);
    }

    private IEnumerator LoadChallenge(string token)
    {
        DailyRankingChallenge loadedChallenge = null;
        string error = null;
        yield return DailyRankingApi.GetChallenge(token, (result, requestError) =>
        {
            loadedChallenge = result;
            error = requestError;
        });

        if (!IsOpen)
        {
            yield break;
        }

        if (error != null || loadedChallenge == null)
        {
            statusLabel.text = error ?? "COULD NOT LOAD TODAY'S CHALLENGE.";
            yield break;
        }

        challenge = loadedChallenge;
        if (!DateTime.TryParseExact(challenge.date, "yyyy-MM-dd", CultureInfo.InvariantCulture,
                DateTimeStyles.None, out todayDate))
        {
            statusLabel.text = "THE RANKING SERVICE RETURNED AN INVALID DATE.";
            yield break;
        }

        todayDate = todayDate.Date;
        selectedDate = todayDate;
        hasLoadedChallengeDate = true;
        UpdateSelectedDateUi();
        yield return LoadLeaderboard(token, selectedDate);
    }

    private IEnumerator LoadLeaderboard(string token, DateTime requestedDate)
    {
        isLoadingLeaderboard = true;
        UpdateDateNavigation();
        leaderboardLabel.text = "LOADING RESULTS...";
        DailyRankingLeaderboard leaderboard = null;
        string error = null;
        var dateText = requestedDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        yield return DailyRankingApi.GetLeaderboard(dateText, token, (result, requestError) =>
        {
            leaderboard = result;
            error = requestError;
        });

        if (!IsOpen)
        {
            yield break;
        }

        isLoadingLeaderboard = false;
        UpdateDateNavigation();
        if (error != null || leaderboard == null)
        {
            leaderboardLabel.text = "LEADERBOARD UNAVAILABLE\n" + (error ?? string.Empty);
            yield break;
        }

        RenderLeaderboard(leaderboard);
    }

    private void UpdateSelectedDateUi()
    {
        var isToday = selectedDate == todayDate;
        dateLabel.text = (isToday ? "DAILY CHALLENGE / " : "HISTORICAL RESULTS / ") +
                         selectedDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) + " UTC";
        statusLabel.text = isToday
            ? challenge.generatorVersion == SeaportLevelGenerator.MapGeneratorVersion
                ? "FASTER COMPLETION TIMES RANK HIGHER"
                : "UPDATE THE GAME TO PLAY THIS DAILY CHALLENGE."
            : "PAST RANKINGS ARE READ ONLY";
        UpdateDateNavigation();
    }

    private void UpdateDateNavigation()
    {
        var canNavigate = hasLoadedChallengeDate && !isLoadingLeaderboard;
        previousDayButtonRect.gameObject.SetActive(canNavigate);
        nextDayButtonRect.gameObject.SetActive(canNavigate && selectedDate < todayDate);
        todayButtonRect.gameObject.SetActive(canNavigate && selectedDate < todayDate);
        playButtonRect.gameObject.SetActive(canNavigate && selectedDate == todayDate && challenge != null &&
                                            challenge.generatorVersion == SeaportLevelGenerator.MapGeneratorVersion);
    }

    private void SelectDate(DateTime date)
    {
        if (isLoadingLeaderboard || !hasLoadedChallengeDate || date > todayDate || date == selectedDate)
        {
            return;
        }

        selectedDate = date.Date;
        isLoadingLeaderboard = true;
        UpdateSelectedDateUi();
        var token = getIdToken != null ? getIdToken() : null;
        StartCoroutine(LoadLeaderboard(token, selectedDate));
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
                output.Append(entry.rank.ToString("00"));
                output.Append("   ");
                output.Append(entry.playerName);
                output.Append("   ");
                output.AppendLine(FormatTime(entry.timeMs));
            }
        }

        if (leaderboard.hasPlayerResult)
        {
            output.AppendLine();
            output.Append("YOUR BEST: #");
            output.Append(leaderboard.playerRank);
            output.Append("  ");
            output.Append(FormatTime(leaderboard.bestTimeMs));
        }
        else
        {
            output.AppendLine();
            output.Append("YOUR BEST: NOT SUBMITTED");
        }

        leaderboardLabel.text = output.ToString();
    }

    private void StartDailyRun()
    {
        if (challenge == null || selectedDate != todayDate || !isSignedIn() ||
            challenge.generatorVersion != SeaportLevelGenerator.MapGeneratorVersion)
        {
            return;
        }

        startChallenge?.Invoke(challenge);
        Close();
    }

    private void UpdatePointer()
    {
        var mouse = Mouse.current;
        if (mouse == null)
        {
            menuButtonTooltip?.Hide();
            return;
        }

        var position = mouse.position.ReadValue();
        var claimUsernameHovered = usernameSetupPanel.activeSelf &&
                                   RectTransformUtility.RectangleContainsScreenPoint(claimUsernameButtonRect,
                                       position, null);
        var playHovered = playButtonRect.gameObject.activeSelf &&
                          RectTransformUtility.RectangleContainsScreenPoint(playButtonRect, position, null);
        var closeHovered = RectTransformUtility.RectangleContainsScreenPoint(closeButtonRect, position, null);
        var previousDayHovered = previousDayButtonRect.gameObject.activeSelf &&
                                 RectTransformUtility.RectangleContainsScreenPoint(previousDayButtonRect, position, null);
        var nextDayHovered = nextDayButtonRect.gameObject.activeSelf &&
                             RectTransformUtility.RectangleContainsScreenPoint(nextDayButtonRect, position, null);
        var todayHovered = todayButtonRect.gameObject.activeSelf &&
                           RectTransformUtility.RectangleContainsScreenPoint(todayButtonRect, position, null);
        claimUsernameButtonImage.color = claimUsernameHovered ? hoverColor : buttonColor;
        playButtonImage.color = playHovered ? hoverColor : buttonColor;
        closeButtonImage.color = closeHovered ? hoverColor : buttonColor;
        previousDayButtonImage.color = previousDayHovered ? hoverColor : buttonColor;
        nextDayButtonImage.color = nextDayHovered ? hoverColor : buttonColor;
        todayButtonImage.color = todayHovered ? hoverColor : buttonColor;
        claimUsernameButtonRect.localScale = claimUsernameHovered ? Vector3.one * 1.05f : Vector3.one;
        playButtonRect.localScale = playHovered ? Vector3.one * 1.05f : Vector3.one;
        closeButtonRect.localScale = closeHovered ? Vector3.one * 1.05f : Vector3.one;
        previousDayButtonRect.localScale = previousDayHovered ? Vector3.one * 1.05f : Vector3.one;
        nextDayButtonRect.localScale = nextDayHovered ? Vector3.one * 1.05f : Vector3.one;
        todayButtonRect.localScale = todayHovered ? Vector3.one * 1.05f : Vector3.one;
        var tooltip = claimUsernameHovered
            ? "Reserve a unique public name for the leaderboard. It cannot be changed later."
            : playHovered
                ? "Play today's shared daily map. Your time is submitted to the leaderboard when you win."
                : closeHovered
                    ? "Close the daily ranking and return to the main menu."
                    : previousDayHovered
                        ? "View the previous day's leaderboard. Past rankings are read-only."
                        : nextDayHovered
                            ? "View the next available day's leaderboard."
                            : todayHovered
                                ? "Return to today's challenge and leaderboard."
                                : null;
        if (tooltip == null)
        {
            menuButtonTooltip.Hide();
        }
        else
        {
            menuButtonTooltip.Show(tooltip, position);
        }

        if (!mouse.leftButton.wasPressedThisFrame)
        {
            return;
        }

        if (claimUsernameHovered || playHovered || closeHovered || previousDayHovered || nextDayHovered || todayHovered)
        {
            SeaportMenuAudio.PlayButtonClick();
        }

        if (claimUsernameHovered)
        {
            SubmitPlayerName();
        }
        else if (playHovered)
        {
            StartDailyRun();
        }
        else if (closeHovered)
        {
            Close();
        }
        else if (previousDayHovered)
        {
            SelectDate(selectedDate.AddDays(-1));
        }
        else if (nextDayHovered)
        {
            SelectDate(selectedDate.AddDays(1));
        }
        else if (todayHovered)
        {
            SelectDate(todayDate);
        }
    }

    private Text CreateText(Transform parent, string objectName, int size, Color color, Vector2 position,
        Vector2 dimensions)
    {
        var textObject = new GameObject(objectName, typeof(RectTransform), typeof(Text), typeof(Outline));
        textObject.transform.SetParent(parent, false);
        SetRect(textObject.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f), position, dimensions);
        var text = textObject.GetComponent<Text>();
        text.font = uiFont;
        text.text = objectName;
        text.fontSize = size;
        text.fontStyle = FontStyle.Bold;
        text.color = color;
        text.alignment = TextAnchor.MiddleCenter;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Truncate;
        text.raycastTarget = false;
        var textOutline = textObject.GetComponent<Outline>();
        textOutline.effectColor = new Color(0f, 0f, 0f, 0.9f);
        textOutline.effectDistance = new Vector2(2f, -2f);
        return text;
    }

    private RectTransform CreateButton(Transform parent, string objectName, string labelText, Vector2 position,
        Vector2 dimensions, int fontSize, out Image buttonImage)
    {
        var button = new GameObject(objectName, typeof(RectTransform), typeof(Image), typeof(Outline));
        button.transform.SetParent(parent, false);
        var buttonRect = button.GetComponent<RectTransform>();
        SetRect(buttonRect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            position, dimensions);
        buttonImage = button.GetComponent<Image>();
        buttonImage.color = buttonColor;
        var buttonOutline = button.GetComponent<Outline>();
        buttonOutline.effectColor = accent;
        buttonOutline.effectDistance = new Vector2(2f, -2f);
        var label = CreateText(button.transform, objectName + " Label", fontSize, Color.white,
            Vector2.zero, dimensions - new Vector2(20f, 4f));
        label.text = labelText;
        return buttonRect;
    }

    private static string FormatTime(long milliseconds)
    {
        var totalSeconds = Math.Max(0L, milliseconds) / 1000L;
        var minutes = totalSeconds / 60L;
        var seconds = totalSeconds % 60L;
        var hundredths = Math.Max(0L, milliseconds) % 1000L / 10L;
        return $"{minutes:00}:{seconds:00}.{hundredths:00}";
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