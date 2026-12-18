using System;
using System.Collections.Generic;
using Asuna.Dialogues;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NeonRenovationMod
{
    internal class UiButton
    {
        public RectTransform Rect;
        public Image Back;
        public TextMeshProUGUI Label;
        public Action OnClick;
        public Color Normal, Hover;
        public bool Enabled = true;
        public int Layer;
    }

    internal class Ui
    {
        public static readonly Color Ink = new Color32(0xF2, 0xF2, 0xF7, 0xFF);
        public static readonly Color Dim = new Color32(0x9A, 0x9F, 0xB5, 0xFF);
        public static readonly Color Accent = new Color32(0x5C, 0xC8, 0xFF, 0xFF);
        public static readonly Color Gold = new Color32(0xFF, 0xD5, 0x4A, 0xFF);
        public static readonly Color Warning = new Color32(0xFF, 0x7A, 0x7A, 0xFF);
        public static readonly Color Panel = new Color32(0x14, 0x16, 0x22, 0xFF);
        public static readonly Color PanelHover = new Color32(0x24, 0x2A, 0x42, 0xFF);
        public static readonly Color Selected = new Color32(0x1C, 0x3A, 0x52, 0xFF);
        public static readonly Color Buy = new Color32(0x1F, 0x6F, 0x4A, 0xFF);
        public static readonly Color BuyHover = new Color32(0x2B, 0x95, 0x63, 0xFF);

        public const float Width = 1920f, Height = 1080f;

        public readonly GameObject Root;
        public readonly List<UiButton> Buttons = new List<UiButton>();
        private readonly Canvas canvas;

        private static TMP_FontAsset font;

        public Ui(string name, int order)
        {
            Root = new GameObject(name, typeof(RectTransform));
            UnityEngine.Object.DontDestroyOnLoad(Root);
            canvas = Root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = order;
            var scaler = Root.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(Width, Height);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            Root.AddComponent<GraphicRaycaster>();
        }

        private static TMP_FontAsset Font
        {
            get
            {
                if (font != null) return font;
                try { font = DialogueManager.UIPrefab.GetComponentInChildren<DialogueUI>(true).Text.font; }
                catch { }
                return font != null ? font : font = TMP_Settings.defaultFontAsset;
            }
        }

        public RectTransform Group(string name, Transform parent = null)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent != null ? parent : Root.transform, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(Width, Height);
            return rect;
        }

        public void Fill(Color color)
        {
            RectTransform rect = Group("Background");
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.sizeDelta = Vector2.zero;
            rect.gameObject.AddComponent<Image>().color = color;
        }

        private static RectTransform Box(string name, Transform parent, float x, float y, float w, float h)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(w, h);
            return rect;
        }

        public Image Rectangle(Transform parent, float x, float y, float w, float h, Color color)
        {
            Image image = Box("Panel", parent, x, y, w, h).gameObject.AddComponent<Image>();
            image.color = color;
            return image;
        }

        public TextMeshProUGUI Text(Transform parent, float x, float y, float w, float h, string text, float size, Color color,
            TextAlignmentOptions align = TextAlignmentOptions.TopLeft, bool wrap = false)
        {
            var label = Box("Text", parent, x, y, w, h).gameObject.AddComponent<TextMeshProUGUI>();
            label.font = Font;
            label.fontSize = size;
            label.color = color;
            label.alignment = align;
            label.enableWordWrapping = wrap;
            label.overflowMode = wrap ? TextOverflowModes.Truncate : TextOverflowModes.Ellipsis;
            label.raycastTarget = false;
            label.text = text;
            return label;
        }

        public void Picture(Transform parent, float x, float y, float w, float h, Texture2D texture, string missing)
        {
            Rectangle(parent, x, y, w, h, new Color32(0x07, 0x07, 0x0C, 0xFF));
            if (texture == null)
            {
                Text(parent, x, y, w, h, missing, 28f, Dim, TextAlignmentOptions.Center);
                return;
            }
            float scale = Mathf.Min((w - 20f) / texture.width, (h - 20f) / texture.height);
            float pw = texture.width * scale, ph = texture.height * scale;
            var image = Box("Picture", parent, x + (w - pw) / 2f, y + (h - ph) / 2f, pw, ph).gameObject.AddComponent<RawImage>();
            image.texture = texture;
            image.raycastTarget = false;
        }

        public UiButton Button(Transform parent, float x, float y, float w, float h, string text, float size, Action onClick,
            Color? normal = null, Color? hover = null, int layer = 0, bool enabled = true)
        {
            Color back = normal ?? Panel;
            Image image = Rectangle(parent, x, y, w, h, back);
            var button = new UiButton
            {
                Rect = image.rectTransform, Back = image, OnClick = onClick, Normal = back, Hover = hover ?? PanelHover, Layer = layer, Enabled = enabled,
                Label = Text(image.transform, 0f, 0f, w, h, text, size, enabled ? Ink : Dim, TextAlignmentOptions.Center)
            };
            Buttons.Add(button);
            return button;
        }

        public void Clear(Transform group)
        {
            Buttons.RemoveAll(b => b.Rect == null || b.Rect.IsChildOf(group));
            for (int i = group.childCount - 1; i >= 0; i--)
            {
                GameObject child = group.GetChild(i).gameObject;
                child.SetActive(false);
                UnityEngine.Object.Destroy(child);
            }
        }

        public void Tick(int layer)
        {
            UiButton over = null;
            foreach (UiButton b in Buttons)
            {
                if (b.Rect == null || b.Layer != layer || !b.Enabled || !b.Rect.gameObject.activeInHierarchy) continue;
                if (RectTransformUtility.RectangleContainsScreenPoint(b.Rect, Input.mousePosition, null)) over = b;
            }
            foreach (UiButton b in Buttons)
                if (b.Back != null) b.Back.color = b == over ? b.Hover : b.Normal;
            if (over == null || !Input.GetMouseButtonDown(0)) return;
            Click();
            over.OnClick?.Invoke();
        }

        public static void Click()
        {
            try { NNStaticAudioAccessor.Get.DialogueChoiceSelected.PlayAsUI(); }
            catch { }
        }

        public void Destroy()
        {
            Buttons.Clear();
            if (Root != null) UnityEngine.Object.Destroy(Root);
        }
    }
}
