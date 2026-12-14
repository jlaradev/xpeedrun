using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Canvas), typeof(CanvasScaler))]
public class SeaportHealthHud : MonoBehaviour
{
    private readonly List<Action> unsubscribeActions = new List<Action>();
    private readonly List<Image> playerHealthUnits = new List<Image>();

    private RectTransform encounterPanel;
    private Sprite healthBarSprite;
    private Sprite playerFullHealthSprite;
    private Sprite playerEmptyHealthSprite;
    private Sprite[] timerDigitSprites;
    private Image[] timerDigitImages;
    private Font timerFont;
    private RectTransform runTimerPanel;
    private double runElapsedTime;
    private double runStartedAt;
    private bool runTimerStopped;
    private Image bossFill;
    private Image guardFill;

    public void Configure(Health player, Health boss, Health guard, Sprite barSprite, Sprite playerFullSprite,
        Sprite playerEmptySprite, Sprite[] digits, Sprite cursorSprite, Font menuFont)
    {
        UnsubscribeFromHealth();
        healthBarSprite = barSprite;
        playerFullHealthSprite = playerFullSprite;
        playerEmptyHealthSprite = playerEmptySprite;
        timerDigitSprites = digits;
        timerFont = menuFont;
        runElapsedTime = 0f;
        runStartedAt = Time.realtimeSinceStartupAsDouble;
        runTimerStopped = false;
        if (timerDigitSprites != null)
        {
            foreach (var digit in timerDigitSprites)
            {
                if (digit != null)
                {
                    digit.texture.filterMode = FilterMode.Point;
                }
            }
        }

        if (cursorSprite != null)
        {
            cursorSprite.texture.filterMode = FilterMode.Point;
            Cursor.SetCursor(cursorSprite.texture, Vector2.zero, CursorMode.Auto);
        }

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = false;

        var canvas = GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.pixelPerfect = true;

        var scaler = GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280f, 720f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        foreach (Transform child in transform)
        {
            Destroy(child.gameObject);
        }

        var playerHealthCount = player != null ? player.MaxHealth : 0;
        var playerUnitSize = new Vector2(42f, 18.375f);
        const float playerUnitSpacing = 8f;
        var playerPanelWidth = 24f + playerHealthCount * playerUnitSize.x +
                               Mathf.Max(0, playerHealthCount - 1) * playerUnitSpacing;
        var playerPanel = CreatePanel("Player Health Panel", new Vector2(0f, 1f), new Vector2(24f, -24f),
            new Vector2(playerPanelWidth, 48f), PlayerAccent);
        CreatePanelAccent(playerPanel, PlayerAccent);
        playerHealthUnits.Clear();
        CreatePlayerHealthUnits(playerPanel, playerHealthCount, playerUnitSize, playerUnitSpacing);

        encounterPanel = CreatePanel("Boss Encounter Panel", new Vector2(1f, 1f),
            new Vector2(-24f, -24f), new Vector2(286f, 72f), BossAccent);
        CreateEncounterHealthRows(encounterPanel);
        encounterPanel.gameObject.SetActive(false);
        CreateRunTimerPanel();

        BindPlayerHealth(player);
        BindHealth(boss, bossFill);
        BindHealth(guard, guardFill);
    }

    private void Update()
    {
        if (timerDigitImages == null || runTimerStopped)
        {
            return;
        }

        runElapsedTime = Time.realtimeSinceStartupAsDouble - runStartedAt;
        UpdateRunTimer();
    }

    public void StopRunTimer()
    {
        if (runTimerStopped)
        {
            return;
        }

        runElapsedTime = Time.realtimeSinceStartupAsDouble - runStartedAt;
        UpdateRunTimer();
        runTimerStopped = true;
    }

    public long GetRunElapsedMilliseconds()
    {
        return (long)Math.Floor(runElapsedTime * 1000d);
    }

    public void HideRunTimerPanel()
    {
        if (runTimerPanel != null)
        {
            runTimerPanel.gameObject.SetActive(false);
        }
    }

    public void ShowEncounterBars()
    {
        if (encounterPanel != null)
        {
            encounterPanel.gameObject.SetActive(true);
        }
    }

    private void CreateEncounterHealthRows(RectTransform panel)
    {
        CreatePanelAccent(panel, BossAccent);
        CreateImage("Boss Health Marker", panel, null, BossAccent, new Vector2(0f, 1f),
            new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(12f, -15f), new Vector2(3f, 12f));
        bossFill = CreateHealthBar("Boss Health Bar", panel, healthBarSprite, BossAccent, new Vector2(21f, -14f),
            new Vector2(250f, 14f));
        CreateImage("Guard Health Marker", panel, null, GuardAccent, new Vector2(0f, 1f),
            new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(12f, -43f), new Vector2(3f, 12f));
        guardFill = CreateHealthBar("Guard Health Bar", panel, healthBarSprite, GuardAccent, new Vector2(21f, -42f),
            new Vector2(250f, 14f));
    }

    private void CreateRunTimerPanel()
    {
        runTimerPanel = CreatePanel("Run Timer Panel", new Vector2(1f, 0f), new Vector2(-24f, 24f),
            new Vector2(230f, 82f), PlayerAccent);
        var panel = runTimerPanel;
        CreatePanelAccent(panel, PlayerAccent);

        var labelObject = new GameObject("Run Timer Label", typeof(RectTransform), typeof(Text), typeof(Outline));
        labelObject.transform.SetParent(panel, false);
        SetRect(labelObject.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f), new Vector2(0f, 22f), new Vector2(190f, 20f));
        var label = labelObject.GetComponent<Text>();
        label.font = timerFont;
        label.text = "RUN TIME";
        label.fontSize = 14;
        label.fontStyle = FontStyle.Bold;
        label.color = new Color(0.62f, 0.9f, 0.98f, 1f);
        label.alignment = TextAnchor.MiddleCenter;
        label.raycastTarget = false;
        labelObject.GetComponent<Outline>().effectColor = new Color(0f, 0f, 0f, 0.9f);

        timerDigitImages = new Image[6];
        var digitPositions = new[] { -71f, -49f, -7f, 15f, 57f, 79f };
        for (var i = 0; i < timerDigitImages.Length; i++)
        {
            timerDigitImages[i] = CreateImage("Run Timer Digit", panel,
                timerDigitSprites != null && timerDigitSprites.Length > 0 ? timerDigitSprites[0] : null,
                PlayerAccent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(digitPositions[i], -17f), new Vector2(18f, 27f));
            timerDigitImages[i].preserveAspect = true;
        }

        CreateTimerSeparator(panel, ":", new Vector2(-30f, -17f), new Vector2(16f, 28f));
        CreateTimerSeparator(panel, ".", new Vector2(39f, -17f), new Vector2(14f, 28f));
        UpdateRunTimer();
    }

    private void CreateTimerSeparator(Transform parent, string value, Vector2 position, Vector2 size)
    {
        var separatorObject = new GameObject("Run Timer Separator", typeof(RectTransform), typeof(Text));
        separatorObject.transform.SetParent(parent, false);
        SetRect(separatorObject.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), position, size);
        var separator = separatorObject.GetComponent<Text>();
        separator.font = timerFont;
        separator.text = value;
        separator.fontSize = 22;
        separator.fontStyle = FontStyle.Bold;
        separator.color = PlayerAccent;
        separator.alignment = TextAnchor.MiddleCenter;
        separator.raycastTarget = false;
    }

    private void UpdateRunTimer()
    {
        if (timerDigitImages == null)
        {
            return;
        }

        var totalCentiseconds = (long)Math.Floor(runElapsedTime * 100d);
        var minutes = (int)(totalCentiseconds / 6000 % 100);
        var seconds = (int)(totalCentiseconds / 100 % 60);
        var centiseconds = (int)(totalCentiseconds % 100);
        SetTimerDigit(0, minutes / 10);
        SetTimerDigit(1, minutes % 10);
        SetTimerDigit(2, seconds / 10);
        SetTimerDigit(3, seconds % 10);
        SetTimerDigit(4, centiseconds / 10);
        SetTimerDigit(5, centiseconds % 10);
    }

    private void SetTimerDigit(int index, int value)
    {
        if (timerDigitSprites != null && value >= 0 && value < timerDigitSprites.Length &&
            timerDigitImages[index] != null)
        {
            timerDigitImages[index].sprite = timerDigitSprites[value];
        }
    }

    private void CreatePlayerHealthUnits(RectTransform panel, int unitCount, Vector2 unitSize, float spacing)
    {
        for (var i = 0; i < unitCount; i++)
        {
            var unit = CreateImage("Player Health Unit", panel, playerFullHealthSprite, Color.white,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(12f + i * (unitSize.x + spacing), -15f), unitSize);
            unit.preserveAspect = true;
            playerHealthUnits.Add(unit);
        }
    }

    private void CreatePanelAccent(RectTransform panel, Color accent)
    {
        CreateImage("Panel Accent", panel, null, accent, new Vector2(0f, 1f), new Vector2(1f, 1f),
            new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 3f));
    }

    private RectTransform CreatePanel(string objectName, Vector2 anchor, Vector2 position, Vector2 size,
        Color accent)
    {
        var rect = CreateRect(objectName, transform, anchor, anchor, anchor, position, size);
        var image = rect.gameObject.AddComponent<Image>();
        image.color = new Color(0.025f, 0.04f, 0.075f, 0.94f);
        image.raycastTarget = false;
        var outline = rect.gameObject.AddComponent<Outline>();
        outline.effectColor = new Color(accent.r, accent.g, accent.b, 0.8f);
        outline.effectDistance = new Vector2(1f, -1f);
        outline.useGraphicAlpha = true;
        return rect;
    }

    private Image CreateHealthBar(string objectName, RectTransform parent, Sprite barSprite, Color accent,
        Vector2 position, Vector2 size)
    {
        var trackRect = CreateRect(objectName + " Track", parent, new Vector2(0f, 1f), new Vector2(0f, 1f),
            new Vector2(0f, 1f), position, size);
        var track = trackRect.gameObject.AddComponent<Image>();
        track.color = new Color(0.012f, 0.02f, 0.04f, 1f);
        track.raycastTarget = false;

        var fillRect = CreateRect(objectName + " Fill", trackRect, Vector2.zero, Vector2.one,
            new Vector2(0f, 0.5f), Vector2.zero, Vector2.zero);
        var fill = fillRect.gameObject.AddComponent<Image>();
        fill.sprite = barSprite;
        fill.color = accent;
        fill.type = Image.Type.Filled;
        fill.fillMethod = Image.FillMethod.Horizontal;
        fill.fillOrigin = (int)Image.OriginHorizontal.Left;
        fill.fillAmount = 1f;
        fill.raycastTarget = false;
        return fill;
    }

    private Image CreateImage(string objectName, RectTransform parent, Sprite sprite, Color color,
        Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 position, Vector2 size)
    {
        var rect = CreateRect(objectName, parent, anchorMin, anchorMax, pivot, position, size);
        var image = rect.gameObject.AddComponent<Image>();
        image.sprite = sprite;
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    private static RectTransform CreateRect(string objectName, Transform parent, Vector2 anchorMin,
        Vector2 anchorMax, Vector2 pivot, Vector2 position, Vector2 size)
    {
        var rect = new GameObject(objectName, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = pivot;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        return rect;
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

    private void BindHealth(Health health, Image fill)
    {
        if (health == null || fill == null)
        {
            return;
        }

        Action refresh = () => RefreshHealth(health, fill);
        health.Damaged += refresh;
        health.Healed += refresh;
        health.Died += refresh;
        unsubscribeActions.Add(() =>
        {
            if (health != null)
            {
                health.Damaged -= refresh;
                health.Healed -= refresh;
                health.Died -= refresh;
            }
        });
        refresh();
    }

    private void BindPlayerHealth(Health health)
    {
        if (health == null || playerHealthUnits.Count == 0)
        {
            return;
        }

        Action refresh = () => RefreshPlayerHealth(health, playerHealthUnits, playerFullHealthSprite,
            playerEmptyHealthSprite);
        health.Damaged += refresh;
        health.Healed += refresh;
        health.Died += refresh;
        unsubscribeActions.Add(() =>
        {
            if (health != null)
            {
                health.Damaged -= refresh;
                health.Healed -= refresh;
                health.Died -= refresh;
            }
        });
        refresh();
    }

    private static void RefreshPlayerHealth(Health health, List<Image> units, Sprite fullHealthSprite,
        Sprite emptyHealthSprite)
    {
        if (health == null || units == null)
        {
            return;
        }

        for (var i = 0; i < units.Count; i++)
        {
            if (units[i] != null)
            {
                units[i].sprite = i < health.CurrentHealth ? fullHealthSprite : emptyHealthSprite;
            }
        }
    }

    private static void RefreshHealth(Health health, Image fill)
    {
        if (health == null || fill == null)
        {
            return;
        }

        fill.fillAmount = health.MaxHealth > 0 ? (float)health.CurrentHealth / health.MaxHealth : 0f;
    }

    private void UnsubscribeFromHealth()
    {
        foreach (var unsubscribe in unsubscribeActions)
        {
            unsubscribe();
        }

        unsubscribeActions.Clear();
    }

    private void OnDestroy()
    {
        UnsubscribeFromHealth();
    }

    private static readonly Color PlayerAccent = new Color(0.2f, 0.95f, 0.8f, 1f);
    private static readonly Color BossAccent = new Color(1f, 0.35f, 0.72f, 1f);
    private static readonly Color GuardAccent = new Color(1f, 0.62f, 0.2f, 1f);
}