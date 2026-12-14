using UnityEngine;
using UnityEngine.UI;

public class MenuButtonTooltip : MonoBehaviour
{
    private const float TooltipWidth = 360f;

    private RectTransform parentRect;
    private RectTransform tooltipRect;
    private Text tooltipText;

    public void Configure(Transform parent, Font font, Color accent)
    {
        parentRect = parent.GetComponent<RectTransform>();
        var tooltipObject = new GameObject("Menu Button Tooltip", typeof(RectTransform), typeof(Image),
            typeof(Outline));
        tooltipObject.transform.SetParent(parent, false);
        tooltipRect = tooltipObject.GetComponent<RectTransform>();
        tooltipRect.anchorMin = new Vector2(0.5f, 0.5f);
        tooltipRect.anchorMax = new Vector2(0.5f, 0.5f);
        tooltipRect.pivot = new Vector2(0.5f, 1f);
        tooltipRect.sizeDelta = new Vector2(TooltipWidth, 58f);

        var background = tooltipObject.GetComponent<Image>();
        background.color = new Color(0.015f, 0.035f, 0.06f, 0.98f);
        background.raycastTarget = false;
        var outline = tooltipObject.GetComponent<Outline>();
        outline.effectColor = new Color(accent.r, accent.g, accent.b, 0.95f);
        outline.effectDistance = new Vector2(1f, -1f);

        var textObject = new GameObject("Tooltip Text", typeof(RectTransform), typeof(Text), typeof(Outline));
        textObject.transform.SetParent(tooltipObject.transform, false);
        var textRect = textObject.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = new Vector2(12f, 8f);
        textRect.offsetMax = new Vector2(-12f, -8f);
        tooltipText = textObject.GetComponent<Text>();
        tooltipText.font = font;
        tooltipText.fontSize = 15;
        tooltipText.color = Color.white;
        tooltipText.alignment = TextAnchor.MiddleLeft;
        tooltipText.horizontalOverflow = HorizontalWrapMode.Wrap;
        tooltipText.verticalOverflow = VerticalWrapMode.Truncate;
        tooltipText.raycastTarget = false;
        var textOutline = textObject.GetComponent<Outline>();
        textOutline.effectColor = new Color(0f, 0f, 0f, 0.9f);
        textOutline.effectDistance = new Vector2(1f, -1f);
        tooltipObject.SetActive(false);
    }

    public void Show(string message, Vector2 screenPosition)
    {
        if (tooltipRect == null || string.IsNullOrEmpty(message))
        {
            Hide();
            return;
        }

        if (tooltipText.text != message)
        {
            tooltipText.text = message;
            Canvas.ForceUpdateCanvases();
            tooltipRect.sizeDelta = new Vector2(TooltipWidth,
                Mathf.Clamp(tooltipText.preferredHeight + 20f, 58f, 112f));
        }

        if (!tooltipRect.gameObject.activeSelf)
        {
            tooltipRect.gameObject.SetActive(true);
        }
        tooltipRect.SetAsLastSibling();

        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(parentRect, screenPosition, null,
                out var localPosition))
        {
            return;
        }

        var bounds = parentRect.rect;
        var halfWidth = tooltipRect.rect.width * 0.5f;
        var height = tooltipRect.rect.height;
        localPosition.x = Mathf.Clamp(localPosition.x + 18f, bounds.xMin + halfWidth + 8f,
            bounds.xMax - halfWidth - 8f);
        localPosition.y = Mathf.Clamp(localPosition.y - 40f, bounds.yMin + height + 8f, bounds.yMax - 8f);
        tooltipRect.anchoredPosition = localPosition;
    }

    public void Hide()
    {
        if (tooltipRect != null && tooltipRect.gameObject.activeSelf)
        {
            tooltipRect.gameObject.SetActive(false);
        }
    }
}