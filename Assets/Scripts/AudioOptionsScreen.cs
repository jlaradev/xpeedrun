using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class AudioOptionsScreen : MonoBehaviour
{
    private readonly Color panelColor = new Color(0.018f, 0.035f, 0.06f, 0.99f);
    private readonly Color buttonColor = new Color(0.02f, 0.08f, 0.13f, 1f);
    private readonly Color buttonHoverColor = new Color(0.04f, 0.42f, 0.58f, 1f);
    private readonly Color secondaryTextColor = new Color(0.72f, 0.87f, 0.94f, 1f);

    private readonly List<SliderControl> sliderControls = new();
    private GameObject overlay;
    private RectTransform backButtonRect;
    private Image backButtonImage;
    private SliderControl activeSlider;
    private int openedFrame = -1;

    public bool IsOpen => overlay != null && overlay.activeSelf;

    public void Configure(Transform canvasParent, Font font, Sprite frameSprite, Color accent)
    {
        overlay = new GameObject("Audio Options Screen", typeof(RectTransform), typeof(Image));
        overlay.transform.SetParent(canvasParent, false);
        SetRect(overlay.GetComponent<RectTransform>(), Vector2.zero, Vector2.one,
            new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        overlay.GetComponent<Image>().color = new Color(0.003f, 0.012f, 0.026f, 0.9f);

        var panel = new GameObject("Audio Options Panel", typeof(RectTransform), typeof(Image), typeof(Outline));
        panel.transform.SetParent(overlay.transform, false);
        SetRect(panel.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1000f, 700f));
        panel.GetComponent<Image>().color = panelColor;
        var panelOutline = panel.GetComponent<Outline>();
        panelOutline.effectColor = new Color(accent.r, accent.g, accent.b, 0.9f);
        panelOutline.effectDistance = new Vector2(2f, -2f);

        CreateImage("Panel Accent", panel.transform, null, new Vector2(0f, 1f), new Vector2(1f, 1f),
            new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 4f), accent);
        CreateText(panel.transform, font, "AUDIO OPTIONS", 42, accent,
            new Vector2(0.5f, 0.5f), new Vector2(0f, 278f), new Vector2(760f, 64f));
        CreateText(panel.transform, font, "SET EACH LEVEL FROM 0 TO 100%", 18, secondaryTextColor,
            new Vector2(0.5f, 0.5f), new Vector2(0f, 220f), new Vector2(760f, 34f));

        CreateSliderControl(panel.transform, font, "MASTER", "Overall game volume.", 125f, accent,
            SeaportAudioSettings.MasterVolume, SeaportAudioSettings.SetMasterVolume);
        CreateSliderControl(panel.transform, font, "MUSIC", "Main menu, level and boss music.", 15f, accent,
            SeaportAudioSettings.MusicVolume, SeaportAudioSettings.SetMusicVolume);
        CreateSliderControl(panel.transform, font, "SFX", "Shots, attacks, deaths and menu clicks.", -95f,
            accent, SeaportAudioSettings.SfxVolume, SeaportAudioSettings.SetSfxVolume);

        if (frameSprite != null)
        {
            CreateImage("Top Left Frame", panel.transform, frameSprite, new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-450f, 310f),
                new Vector2(58f, 32f), Color.white);
            var topRightFrame = CreateImage("Top Right Frame", panel.transform, frameSprite,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(450f, 310f), new Vector2(58f, 32f), Color.white);
            topRightFrame.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 180f);
            var bottomLeftFrame = CreateImage("Bottom Left Frame", panel.transform, frameSprite,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-450f, -310f), new Vector2(58f, 32f), Color.white);
            bottomLeftFrame.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 180f);
            CreateImage("Bottom Right Frame", panel.transform, frameSprite, new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(450f, -310f),
                new Vector2(58f, 32f), Color.white);
        }

        CreateBackButton(panel.transform, font, accent);
        overlay.SetActive(false);
    }

    public void Open()
    {
        if (overlay == null)
        {
            return;
        }

        overlay.SetActive(true);
        overlay.transform.SetAsLastSibling();
        openedFrame = Time.frameCount;
    }

    public void Close()
    {
        SeaportAudioSettings.Save();
        activeSlider = null;
        if (overlay != null)
        {
            overlay.SetActive(false);
        }
    }

    private void Update()
    {
        if (!IsOpen || Time.frameCount == openedFrame)
        {
            return;
        }

        var mouse = Mouse.current;
        if (mouse == null)
        {
            return;
        }

        var mousePosition = mouse.position.ReadValue();
        var backHovered = RectTransformUtility.RectangleContainsScreenPoint(backButtonRect, mousePosition, null);
        backButtonImage.color = backHovered ? buttonHoverColor : buttonColor;
        backButtonRect.localScale = backHovered ? Vector3.one * 1.05f : Vector3.one;

        if (mouse.leftButton.wasPressedThisFrame && backHovered)
        {
            SeaportMenuAudio.PlayButtonClick();
            Close();
            return;
        }

        if (mouse.leftButton.wasPressedThisFrame)
        {
            foreach (var control in sliderControls)
            {
                if (!RectTransformUtility.RectangleContainsScreenPoint(control.Rect, mousePosition, null))
                {
                    continue;
                }

                activeSlider = control;
                SeaportMenuAudio.PlayButtonClick();
                SetSliderValue(control, mousePosition);
                break;
            }
        }

        if (activeSlider == null)
        {
            return;
        }

        if (mouse.leftButton.isPressed || mouse.leftButton.wasReleasedThisFrame)
        {
            SetSliderValue(activeSlider, mousePosition);
        }

        if (mouse.leftButton.wasReleasedThisFrame)
        {
            SeaportAudioSettings.Save();
            activeSlider = null;
        }
    }

    private void CreateSliderControl(Transform parent, Font font, string title, string description, float y,
        Color accent, float initialValue, Action<float> onValueChanged)
    {
        var row = new GameObject($"{title} Volume Row", typeof(RectTransform));
        row.transform.SetParent(parent, false);
        SetRect(row.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f), new Vector2(0f, y), new Vector2(900f, 100f));

        CreateText(row.transform, font, title, 23, Color.white,
            new Vector2(0.5f, 0.5f), new Vector2(-300f, 17f), new Vector2(260f, 38f), TextAnchor.MiddleLeft);
        CreateText(row.transform, font, description, 15, secondaryTextColor,
            new Vector2(0.5f, 0.5f), new Vector2(-300f, -20f), new Vector2(280f, 34f),
            TextAnchor.MiddleLeft);

        var sliderObject = new GameObject($"{title} Slider", typeof(RectTransform));
        sliderObject.transform.SetParent(row.transform, false);
        var sliderRect = sliderObject.GetComponent<RectTransform>();
        SetRect(sliderRect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f), new Vector2(100f, 0f), new Vector2(430f, 28f));

        var background = CreateImage("Slider Background", sliderObject.transform, null, Vector2.zero, Vector2.one,
            new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, new Color(0.025f, 0.07f, 0.1f, 1f));
        background.raycastTarget = false;
        var fillArea = new GameObject("Fill Area", typeof(RectTransform));
        fillArea.transform.SetParent(sliderObject.transform, false);
        SetRect(fillArea.GetComponent<RectTransform>(), Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
            Vector2.zero, new Vector2(-24f, 0f));
        var fill = CreateImage("Fill", fillArea.transform, null, Vector2.zero, Vector2.one,
            new Vector2(0f, 0.5f), Vector2.zero, Vector2.zero, accent);
        fill.raycastTarget = false;

        var handleArea = new GameObject("Handle Area", typeof(RectTransform));
        handleArea.transform.SetParent(sliderObject.transform, false);
        SetRect(handleArea.GetComponent<RectTransform>(), Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
            Vector2.zero, new Vector2(-24f, 0f));
        var handle = CreateImage("Handle", handleArea.transform, null, new Vector2(0f, 0.5f),
            new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(24f, 36f), Color.white);
        handle.raycastTarget = false;

        var valueLabel = CreateText(row.transform, font, "100%", 20, accent,
            new Vector2(1f, 0.5f), new Vector2(-55f, 0f), new Vector2(90f, 40f));
        var control = new SliderControl(sliderRect, fill.rectTransform, handle.rectTransform, valueLabel,
            onValueChanged);
        sliderControls.Add(control);
        control.SetValue(initialValue);
    }

    private void CreateBackButton(Transform parent, Font font, Color accent)
    {
        var button = new GameObject("Audio Options Back Button", typeof(RectTransform), typeof(Image), typeof(Outline));
        button.transform.SetParent(parent, false);
        backButtonRect = button.GetComponent<RectTransform>();
        SetRect(backButtonRect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f), new Vector2(0f, -295f), new Vector2(280f, 58f));
        backButtonImage = button.GetComponent<Image>();
        backButtonImage.color = buttonColor;
        var outline = button.GetComponent<Outline>();
        outline.effectColor = new Color(accent.r, accent.g, accent.b, 0.9f);
        outline.effectDistance = new Vector2(1f, -1f);
        CreateText(button.transform, font, "BACK", 23, Color.white, Vector2.zero, Vector2.zero,
            Vector2.one, TextAnchor.MiddleCenter, true);
    }

    private static void SetSliderValue(SliderControl control, Vector2 screenPosition)
    {
        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(control.Rect, screenPosition, null,
                out var localPosition))
        {
            var usableMin = control.Rect.rect.xMin + control.Handle.rect.width * 0.5f;
            var usableMax = control.Rect.rect.xMax - control.Handle.rect.width * 0.5f;
            var normalizedValue = Mathf.InverseLerp(usableMin, usableMax, localPosition.x);
            control.SetValue(normalizedValue);
        }
    }

    private static Text CreateText(Transform parent, Font font, string value, int fontSize, Color color,
        Vector2 anchor, Vector2 position, Vector2 size, TextAnchor alignment = TextAnchor.MiddleCenter,
        bool stretch = false)
    {
        var textObject = new GameObject(value + " Text", typeof(RectTransform), typeof(Text), typeof(Outline));
        textObject.transform.SetParent(parent, false);
        var rect = textObject.GetComponent<RectTransform>();
        SetRect(rect, stretch ? Vector2.zero : anchor, stretch ? Vector2.one : anchor,
            new Vector2(0.5f, 0.5f), position, size);

        var text = textObject.GetComponent<Text>();
        text.font = font;
        text.text = value;
        text.fontSize = fontSize;
        text.fontStyle = FontStyle.Bold;
        text.color = color;
        text.alignment = alignment;
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.raycastTarget = false;
        textObject.GetComponent<Outline>().effectColor = new Color(0f, 0.02f, 0.05f, 0.9f);
        textObject.GetComponent<Outline>().effectDistance = new Vector2(1f, -1f);
        return text;
    }

    private static Image CreateImage(string objectName, Transform parent, Sprite sprite,
        Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 position, Vector2 size, Color color)
    {
        var imageObject = new GameObject(objectName, typeof(RectTransform), typeof(Image));
        imageObject.transform.SetParent(parent, false);
        SetRect(imageObject.GetComponent<RectTransform>(), anchorMin, anchorMax, pivot, position, size);
        var image = imageObject.GetComponent<Image>();
        image.sprite = sprite;
        image.color = color;
        return image;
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

    private sealed class SliderControl
    {
        public readonly RectTransform Rect;
        public readonly RectTransform Fill;
        public readonly RectTransform Handle;
        private readonly Text valueLabel;
        private readonly Action<float> onValueChanged;

        public SliderControl(RectTransform rect, RectTransform fill, RectTransform handle, Text label,
            Action<float> valueChanged)
        {
            Rect = rect;
            Fill = fill;
            Handle = handle;
            valueLabel = label;
            onValueChanged = valueChanged;
        }

        public void SetValue(float value)
        {
            value = Mathf.Clamp01(value);
            Fill.anchorMax = new Vector2(value, 1f);
            Handle.anchorMin = new Vector2(value, 0.5f);
            Handle.anchorMax = new Vector2(value, 0.5f);
            valueLabel.text = $"{Mathf.RoundToInt(value * 100f)}%";
            onValueChanged(value);
        }
    }
}