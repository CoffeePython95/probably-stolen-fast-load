using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FastLoad;

internal static class LoadingOverlay
{
    private static GameObject root;
    private static TextMeshProUGUI status;

    internal static void EnsureCreated()
    {
        if (root != null)
        {
            return;
        }

        root = new GameObject("FastLoadLoadingOverlay");
        Object.DontDestroyOnLoad(root);

        Canvas canvas = root.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 32000;

        CanvasScaler scaler = root.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);

        root.AddComponent<GraphicRaycaster>();

        Image background = CreateImage(root.transform, "Background", new Color(0.055f, 0.06f, 0.09f, 1f));
        Stretch(background.rectTransform);

        GameObject panelObject = new GameObject("Panel", typeof(RectTransform), typeof(Image));
        panelObject.transform.SetParent(root.transform, false);
        RectTransform panelRect = (RectTransform)panelObject.transform;
        panelObject.GetComponent<Image>().color = new Color(0.11f, 0.12f, 0.17f, 0.98f);
        panelRect.anchorMin = new Vector2(0.5f, 0.5f);
        panelRect.anchorMax = new Vector2(0.5f, 0.5f);
        panelRect.pivot = new Vector2(0.5f, 0.5f);
        panelRect.sizeDelta = new Vector2(760f, 260f);

        CreateText(panelObject.transform, "Title", "LOADING SAVE", 44f, new Color(0.93f, 0.88f, 0.72f), new Vector2(0f, 58f));
        status = CreateText(panelObject.transform, "Status", "Preparing save...", 24f, new Color(0.80f, 0.82f, 0.90f), new Vector2(0f, 2f));
        CreateText(
            panelObject.transform,
            "Info",
            "The game is loading. This can take a few seconds;\nthe screen may be unresponsive while items are restored.",
            18f,
            new Color(0.58f, 0.60f, 0.68f),
            new Vector2(0f, -58f));

        root.SetActive(false);
    }

    internal static void Show()
    {
        EnsureCreated();
        if (root != null)
        {
            if (status != null)
            {
                status.text = "Preparing save...";
            }
            root.SetActive(true);
        }
    }

    internal static void SetProgress(float value, string text)
    {
        // The game restores items synchronously on Unity's main thread, so a
        // progress bar would sit frozen. Keep only a phase message instead.
        if (status != null && !string.IsNullOrEmpty(text))
        {
            status.text = text;
        }
    }

    internal static void Hide()
    {
        if (root != null)
        {
            root.SetActive(false);
        }
    }

    private static Image CreateImage(Transform parent, string name, Color color)
    {
        GameObject gameObject = new GameObject(name, typeof(RectTransform), typeof(Image));
        gameObject.transform.SetParent(parent, false);
        Image image = gameObject.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    private static TextMeshProUGUI CreateText(Transform parent, string name, string text, float size, Color color, Vector2 position)
    {
        GameObject gameObject = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        gameObject.transform.SetParent(parent, false);
        TextMeshProUGUI label = gameObject.GetComponent<TextMeshProUGUI>();
        label.text = text;
        label.fontSize = size;
        label.color = color;
        label.alignment = TextAlignmentOptions.Center;
        label.raycastTarget = false;

        TMP_FontAsset font = null;
        if (FontLoader.Instance != null)
        {
            font = FontLoader.Instance.notoSans;
        }
        if (font == null)
        {
            font = TMP_Settings.defaultFontAsset;
        }
        if (font != null)
        {
            label.font = font;
        }

        RectTransform rect = label.rectTransform;
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(680f, 80f);
        rect.anchoredPosition = position;
        return label;
    }

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }
}
