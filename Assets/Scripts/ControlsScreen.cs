using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class ControlsScreen : MonoBehaviour
{
    private readonly Color panelColor = new Color(0.018f, 0.035f, 0.06f, 0.99f);
    private readonly Color buttonColor = new Color(0.02f, 0.08f, 0.13f, 1f);
    private readonly Color buttonHoverColor = new Color(0.04f, 0.42f, 0.58f, 1f);

    private GameObject overlay;
    private RectTransform backButtonRect;
    private Image backButtonImage;
    private int openedFrame = -1;

    public bool IsOpen => overlay != null && overlay.activeSelf;

    public void Configure(Transform canvasParent, Font font, Sprite frameSprite, Color accent)
    {
        overlay = new GameObject("Controls Screen", typeof(RectTransform), typeof(Image));
        overlay.transform.SetParent(canvasParent, false);
        SetRect(overlay.GetComponent<RectTransform>(), Vector2.zero, Vector2.one,
            new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        var overlayImage = overlay.GetComponent<Image>();
        overlayImage.color = new Color(0.003f, 0.012f, 0.026f, 0.9f);

        var panel = new GameObject("Controls Panel", typeof(RectTransform), typeof(Image), typeof(Outline));
        panel.transform.SetParent(overlay.transform, false);
        SetRect(panel.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1000f, 700f));
        panel.GetComponent<Image>().color = panelColor;
        var panelOutline = panel.GetComponent<Outline>();
        panelOutline.effectColor = new Color(accent.r, accent.g, accent.b, 0.9f);
        panelOutline.effectDistance = new Vector2(2f, -2f);

        CreateImage("Panel Accent", panel.transform, null, new Vector2(0f, 1f), new Vector2(1f, 1f),
            new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 4f), accent);
        CreateText(panel.transform, font, "CONTROLS", 42, accent,
            new Vector2(0.5f, 0.5f), new Vector2(0f, 278f), new Vector2(700f, 64f));
        CreateText(panel.transform, font, "KEYBOARD & MOUSE", 18, new Color(0.72f, 0.87f, 0.94f, 1f),
            new Vector2(0.5f, 0.5f), new Vector2(0f, 220f), new Vector2(700f, 34f));

        CreateText(panel.transform, font, "ACTION", 18, accent,
            new Vector2(0.5f, 0.5f), new Vector2(-310f, 173f), new Vector2(250f, 38f));
        CreateText(panel.transform, font, "KEYS", 18, accent,
            new Vector2(0.5f, 0.5f), new Vector2(160f, 173f), new Vector2(540f, 38f));

        CreateControlRow(panel.transform, font, "MOVE", "A / D   OR   LEFT / RIGHT ARROW", 120f, accent);
        CreateControlRow(panel.transform, font, "JUMP", "Z   OR   SPACE", 45f, accent);
        CreateControlRow(panel.transform, font, "DASH", "LEFT SHIFT   /   RIGHT CLICK\nDOUBLE-TAP LEFT / RIGHT", -30f, accent);
        CreateControlRow(panel.transform, font, "FIRE", "X   OR   LEFT CLICK", -105f, accent);
        CreateControlRow(panel.transform, font, "PAUSE / RESUME", "ESCAPE   OR   ENTER", -180f, accent);

        if (frameSprite != null)
        {
            CreateImage("Top Left Frame", panel.transform, frameSprite, new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), new Vector2(-450f, 310f), new Vector2(58f, 32f), Color.white);
            var topRightFrame = CreateImage("Top Right Frame", panel.transform, frameSprite,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(450f, 310f), new Vector2(58f, 32f), Color.white);
            topRightFrame.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 180f);
            var bottomLeftFrame = CreateImage("Bottom Left Frame", panel.transform, frameSprite,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-450f, -310f), new Vector2(58f, 32f), Color.white);
            bottomLeftFrame.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 180f);
            CreateImage("Bottom Right Frame", panel.transform, frameSprite, new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), new Vector2(450f, -310f), new Vector2(58f, 32f), Color.white);
        }

        CreateButton(panel.transform, font, "BACK", new Vector2(0f, -300f), accent);
        overlay.SetActive(false);
    }

    private void Update()
    {
        if (!IsOpen)
        {
            return;
        }

        var mouse = Mouse.current;
        if (mouse == null)
        {
            return;
        }

        if (Time.frameCount == openedFrame)
        {
            return;
        }

        var hovered = RectTransformUtility.RectangleContainsScreenPoint(backButtonRect,
            mouse.position.ReadValue(), null);
        backButtonImage.color = hovered ? buttonHoverColor : buttonColor;
        backButtonRect.localScale = hovered ? Vector3.one * 1.05f : Vector3.one;
        if (hovered && mouse.leftButton.wasPressedThisFrame)
        {
            SeaportMenuAudio.PlayButtonClick();
            Close();
        }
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
        if (overlay != null)
        {
            overlay.SetActive(false);
        }
    }

    private void CreateControlRow(Transform parent, Font font, string action, string keys, float y, Color accent)
    {
        var row = new GameObject($"{action} Control Row", typeof(RectTransform));
        row.transform.SetParent(parent, false);
        SetRect(row.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f), new Vector2(0f, y), new Vector2(900f, 68f));

        var actionText = CreateText(row.transform, font, action, 20, Color.white,
            new Vector2(0f, 0.5f), new Vector2(24f, 0f), new Vector2(250f, 58f));
        actionText.rectTransform.pivot = new Vector2(0f, 0.5f);
        actionText.alignment = TextAnchor.MiddleLeft;
        CreateText(row.transform, font, keys, 17, new Color(0.78f, 0.9f, 0.96f, 1f),
            new Vector2(0.5f, 0.5f), new Vector2(160f, 0f), new Vector2(540f, 58f));
    }

    private void CreateButton(Transform parent, Font font, string label, Vector2 position, Color accent)
    {
        var button = new GameObject("Controls Back Button", typeof(RectTransform), typeof(Image), typeof(Outline));
        button.transform.SetParent(parent, false);
        backButtonRect = button.GetComponent<RectTransform>();
        SetRect(backButtonRect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f), position, new Vector2(340f, 56f));
        backButtonImage = button.GetComponent<Image>();
        backButtonImage.color = buttonColor;
        var outline = button.GetComponent<Outline>();
        outline.effectColor = new Color(accent.r, accent.g, accent.b, 0.9f);
        outline.effectDistance = new Vector2(1f, -1f);
        CreateText(button.transform, font, label, 22, Color.white,
            new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(330f, 52f));
    }

    private static Text CreateText(Transform parent, Font font, string value, int fontSize, Color color,
        Vector2 anchor, Vector2 position, Vector2 size)
    {
        var textObject = new GameObject(value + " Text", typeof(RectTransform), typeof(Text), typeof(Outline));
        textObject.transform.SetParent(parent, false);
        SetRect(textObject.GetComponent<RectTransform>(), anchor, anchor, new Vector2(0.5f, 0.5f), position, size);
        var text = textObject.GetComponent<Text>();
        text.font = font;
        text.text = value;
        text.fontSize = fontSize;
        text.fontStyle = FontStyle.Bold;
        text.color = color;
        text.alignment = TextAnchor.MiddleCenter;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.raycastTarget = false;
        var outline = textObject.GetComponent<Outline>();
        outline.effectColor = new Color(0f, 0.02f, 0.05f, 0.9f);
        outline.effectDistance = new Vector2(1f, -1f);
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
        image.raycastTarget = false;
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
}