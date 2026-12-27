using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using HarmonyLib;
using Image = UnityEngine.UI.Image;
using Button = UnityEngine.UI.Button;

#if TIMELINE
namespace TradeJournal
#else
namespace CounterTools
#endif
{
    [HarmonyPatch(typeof(StoreUIManager), nameof(StoreUIManager.ResolveEscape))]
    internal static class WindowEscape
    {
        internal static CustomUIWindow Active;

        [HarmonyPrefix]
        private static bool CloseWindow(ref bool __result)
        {
            if (Active == null || !Active.IsVisible) return true;
            Active.Close();
            __result = true;
            return false;
        }

        internal static void Unload(Scene scene)
        {
            Active?.Close();
        }
    }

    internal static class DeskUI
    {
        internal static readonly Color Ink = new Color32(19, 27, 34, 255);
        internal static readonly Color Card = new Color32(36, 49, 59, 255);
        internal static readonly Color Edge = new Color32(61, 80, 90, 255);
        internal static readonly Color Paper = new Color32(241, 235, 210, 255);
        internal static readonly Color Soft = new Color32(169, 192, 194, 255);
        internal static readonly Color Amber = new Color32(253, 192, 92, 255);
        internal static readonly Color Mint = new Color32(114, 222, 183, 255);
        internal static readonly Color Red = new Color32(255, 135, 112, 255);

        internal static bool Ready => PlayerStore.HasInstance && StoreUIManager.Instance != null
            && CustomUIManager.Instance != null && EmporiumEntry.Instance != null
            && !PlayerStore.Instance.IsLoadingSave && !ModHelper.IsGameOver();

        internal static CustomUIWindow Window(string id, string title, int width, int height)
        {
            var builder = CustomUIManager.Instance.CreateWindow(id, title, "overlay",
                style: CustomUIManager.Style.Machinery);
            var window = builder.SetSize(width + 32, height + 74).Center().OnClose(() =>
            {
                SceneManager.sceneUnloaded -= WindowEscape.Unload;
                WindowEscape.Active = null;
            }).Show();
            WindowEscape.Active = window;
            SceneManager.sceneUnloaded += WindowEscape.Unload;
            window.ContentRoot.GetComponent<VerticalLayoutGroup>().enabled = false;
            window.ContentRoot.gameObject.AddComponent<Image>().color = Ink;
            float available = 1920f * Screen.height / Screen.width;
            window.Rect.localScale = Vector3.one * Mathf.Min(1f, (available - 24f) / (height + 74));
            return window;
        }

        internal static RectTransform Rect(Transform parent, string name, float x, float y, float w, float h)
        {
            var rt = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0, 1);
            rt.sizeDelta = new Vector2(w, h);
            rt.anchoredPosition = new Vector2(x, -y);
            return rt;
        }

        internal static Image Box(Transform parent, Color color, float x, float y, float w, float h)
        {
            var image = Rect(parent, "Plate", x, y, w, h).gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        internal static TextMeshProUGUI Text(Transform parent, string value, float x, float y, float w,
            float h, float size, Color color, TextAlignmentOptions align = TextAlignmentOptions.MidlineLeft)
        {
            var label = Rect(parent, "Label", x, y, w, h).gameObject.AddComponent<TextMeshProUGUI>();
            var font = CustomUIMachineryStyle.Font();
            if (font != null) label.font = font;
            label.fontSize = size;
            label.alignment = align;
            label.color = color;
            label.enableWordWrapping = false;
            label.overflowMode = TextOverflowModes.Ellipsis;
            label.raycastTarget = false;
            label.richText = false;
            label.text = value;
            return label;
        }

        internal static Button ButtonOn(Image plate, Action click)
        {
            plate.raycastTarget = true;
            var button = plate.gameObject.AddComponent<Button>();
            button.targetGraphic = plate;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            var colors = button.colors;
            colors.highlightedColor = new Color(1.35f, 1.35f, 1.35f);
            colors.pressedColor = new Color(.75f, .75f, .75f);
            colors.fadeDuration = .08f;
            button.colors = colors;
            button.onClick.AddListener(() => click());
            return button;
        }

        internal static Image ActionButton(Transform parent, string title, int x, int y, int w, int h, Action click)
        {
            var plate = Box(parent, Edge, x, y, w, h);
            ButtonOn(plate, click);
            Text(plate.transform, title, 0, 0, w, h, 19, Paper, TextAlignmentOptions.Center);
            return plate;
        }

        internal static TMP_InputField Field(Transform parent, string hint, int x, int y, int w, int limit)
        {
            var plate = Box(parent, Card, x, y, w, 48);
            plate.raycastTarget = true;
            plate.gameObject.SetActive(false);
            var viewport = Rect(plate.transform, "Viewport", 14, 0, w - 28, 48);
            viewport.gameObject.AddComponent<RectMask2D>();
            var placeholder = Text(viewport, hint, 0, 0, w - 28, 48, 19, Soft);
            var label = Text(viewport, "", 0, 0, w - 28, 48, 20, Paper);
            label.overflowMode = TextOverflowModes.Overflow;
            var field = plate.gameObject.AddComponent<TMP_InputField>();
            field.textViewport = viewport;
            field.textComponent = label;
            field.placeholder = placeholder;
            field.targetGraphic = plate;
            field.characterLimit = limit;
            field.richText = false;
            field.lineType = TMP_InputField.LineType.SingleLine;
            field.navigation = new Navigation { mode = Navigation.Mode.None };
            plate.gameObject.SetActive(true);
            Box(plate.transform, Amber, 0, 46, w, 2);
            return field;
        }

        internal static ScrollRect Scroll(Transform parent, int x, int y, int width, int height)
        {
            var view = Box(parent, Ink, x, y, width, height);
            view.raycastTarget = true;
            view.gameObject.AddComponent<RectMask2D>();
            var scroll = view.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = view.rectTransform;
            scroll.content = Rect(view.transform, "Rows", 0, 0, width, height);
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 72f;
            scroll.decelerationRate = .095f;
            return scroll;
        }
    }
}
