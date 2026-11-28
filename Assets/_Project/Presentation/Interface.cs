using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Ceniza.Domain;

namespace Ceniza.Presentation
{
    public sealed class Interface
    {
        public static readonly Color Gold = Hex("E9BF83"), Bone = Hex("F5E9DC"), Muted = Hex("BDB0B5"), Wine = Hex("CC6D69");
        private readonly TMP_FontAsset body, title;
        private readonly Dictionary<string, Texture2D> images = new();
        public RectTransform Root { get; }
        private readonly RectTransform canvasRect;
        private Rect screen;
        private Vector2 dimensions;
        public const float Width = 1600, Height = 900;

        public Interface(Transform host)
        {
            var canvasObject = new GameObject("Lienzo táctil", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.transform.SetParent(host, false);
            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvasRect = (RectTransform)canvas.transform;
            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(Width, Height);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 1;
            var input = new GameObject("Entrada táctil", typeof(EventSystem), typeof(StandaloneInputModule));
            input.transform.SetParent(host, false);
            Root = Rect(canvasObject.transform, "Área segura", 0, 0, Width, Height);
            body = Resources.Load<TMP_FontAsset>("Art/Lectura SDF");
            title = Resources.Load<TMP_FontAsset>("Art/Titulo SDF") ?? body;
            Layout();
        }

        public void Layout()
        {
            if (Screen.width == 0 || Screen.height == 0) return;
            var safe = Screen.safeArea;
            var size = canvasRect.rect.size;
            if (safe == screen && dimensions == size) return;
            screen = safe;
            dimensions = size;
            Root.anchorMin = Root.anchorMax = new Vector2(safe.center.x / Screen.width, safe.center.y / Screen.height);
            Root.pivot = new Vector2(.5f, .5f);
            Root.anchoredPosition = Vector2.zero;
            float shrink = Mathf.Min(size.x * safe.width / Screen.width / Width, size.y * safe.height / Screen.height / Height);
            Root.localScale = Vector3.one * Mathf.Max(.01f, shrink);
        }

        public void Clear()
        {
            for (int i = Root.childCount - 1; i >= 0; i--)
            {
                var child = Root.GetChild(i);
                child.gameObject.SetActive(false);
                UnityEngine.Object.Destroy(child.gameObject);
            }
        }

        private static RectTransform Rect(Transform parent, string name, float x, float y, float w, float h)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = new Vector2(0, 1);
            rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(w, h);
            return rect;
        }

        public RectTransform Container(Transform parent, float x, float y, float w, float h) => Rect(parent, "Grupo", x, y, w, h);

        public Image Flat(Transform parent, float x, float y, float w, float h, Color color)
        {
            var image = Rect(parent, "Superficie", x, y, w, h).gameObject.AddComponent<Image>();
            image.raycastTarget = false;
            image.color = color;
            return image;
        }

        public RectTransform Panel(Transform parent, float x, float y, float w, float h, Color accent, float opacity = .97f)
        {
            var frame = Rect(parent, "Viñeta", x, y, w, h);
            Flat(frame, 4, 8, w, h, new Color(0,0,0,.57f));
            Flat(frame, 0, 0, w, h, With(Hex("322833"), opacity));
            Flat(frame, 2, 2, w-4, h-4, With(Hex("16131E"), opacity));
            Flat(frame, 0, 0, w, 2, With(accent, .75f));
            Flat(frame, 0, 0, 3, h, accent);
            Flat(frame, w-29, h-4, 26, 2, accent);
            return frame;
        }

        public TextMeshProUGUI Label(Transform parent, string text, float x, float y, float w, float h,
            float size, Color color, bool heading = false, TextAlignmentOptions align = TextAlignmentOptions.MidlineLeft)
        {
            var label = Rect(parent, text, x, y, w, h).gameObject.AddComponent<TextMeshProUGUI>();
            label.font = heading ? title : body;
            label.fontSize = size;
            label.fontSizeMin = Mathf.Max(12, size * .76f);
            label.fontSizeMax = size;
            label.enableAutoSizing = true;
            label.richText = false;
            label.text = text;
            label.color = color;
            label.alignment = align;
            label.raycastTarget = false;
            label.overflowMode = TextOverflowModes.Ellipsis;
            label.textWrappingMode = TextWrappingModes.Normal;
            return label;
        }

        public Button Button(Transform parent, string text, float x, float y, float w, float h, Action action,
            Color? accent = null, bool primary = false, bool enabled = true, string icon = null)
        {
            var color = accent ?? Gold;
            var rect = Rect(parent, text, x, y, w, h);
            var target = rect.gameObject.AddComponent<Image>();
            target.color = primary ? color : Hex("2C2331");
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = target;
            button.interactable = enabled;
            var colors = button.colors;
            colors.highlightedColor = Hex("DAD4D5");
            colors.pressedColor = Hex("A49AA5");
            colors.selectedColor = Color.white;
            colors.disabledColor = Hex("5D5361");
            colors.fadeDuration = .08f;
            button.colors = colors;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            if (action != null) button.onClick.AddListener(() => action());
            Flat(rect, 0, 0, 3, h, With(color, enabled ? 1 : .4f));
            if (icon != null) Icon(rect, icon, 12, (h-31)/2, 31, primary ? Hex("211923") : color);
            Label(rect, text, icon == null ? 10 : 51, 0, w-(icon == null ? 20 : 61), h,
                h >= 66 ? 29 : 25, enabled ? primary ? Hex("1C1420") : Bone : Muted, false,
                icon == null ? TextAlignmentOptions.Center : TextAlignmentOptions.MidlineLeft);
            return button;
        }

        public void Icon(Transform parent, string key, float x, float y, float size, Color color)
        {
            var texture = Texture("iconos");
            if (texture == null) return;
            int index = Array.IndexOf(Art.Icons, key);
            if (index < 0) index = 0;
            var icon = Rect(parent, key, x, y, size, size).gameObject.AddComponent<RawImage>();
            icon.texture = texture;
            icon.uvRect = new Rect(index%8/8f, (4-index/8)/5f, 1/8f, 1/5f);
            icon.color = color;
            icon.raycastTarget = false;
        }

        public RawImage Portrait(Transform parent, Species entry, bool shiny, float x, float y, float size)
        {
            int index = int.Parse(entry.portrait);
            var image = Rect(parent, entry.id, x, y, size, size).gameObject.AddComponent<RawImage>();
            image.texture = Texture((shiny ? "luz" : "sello") + (index/20).ToString("00"));
            int local = index % 20;
            image.uvRect = new Rect((local%5+.014f)/5f, (3-local/5+.014f)/4f, .972f/5, .972f/4);
            image.raycastTarget = false;
            return image;
        }

        public void Trama(Transform parent, float x, float y, float w, float h)
        {
            var graphic = Rect(parent, "Trama de tinta", x,y,w,h).gameObject.AddComponent<RawImage>();
            graphic.texture = Texture("trama");
            graphic.color = new Color(.85f,.7f,.58f,.17f);
            graphic.uvRect = new Rect(0,0,w/14,h/14);
            graphic.raycastTarget = false;
        }

        private Texture2D Texture(string id)
        {
            if (!images.TryGetValue(id, out var texture))
            {
                texture = Resources.Load<Texture2D>("Art/" + id);
                images[id] = texture;
            }
            return texture;
        }

        public Slider Slider(Transform parent, float x, float y, float w, float h, float value, Action<float> action)
        {
            var rect = Rect(parent, "Volumen", x, y, w, h);
            Flat(rect, 0, h/2-4, w, 8, Hex("433943"));
            var slider = rect.gameObject.AddComponent<Slider>();
            var area = Rect(rect, "Guía", 0, 0, w, h);
            var handle = Flat(area, 0, h/2-18, 29, 36, Gold);
            var touch = rect.gameObject.AddComponent<Image>();
            touch.color = Color.clear;
            slider.targetGraphic = handle;
            slider.handleRect = handle.rectTransform;
            slider.navigation = new Navigation { mode = Navigation.Mode.None };
            slider.value = value;
            slider.onValueChanged.AddListener(v => action(v));
            return slider;
        }

        public static Color Hex(string hex) => ColorUtility.TryParseHtmlString("#" + hex, out var color) ? color : Color.white;
        public static Color With(Color color, float alpha) => new Color(color.r, color.g, color.b, alpha);
    }

    public static class Art
    {
        public static readonly string[] Icons = { "tipo0","tipo1","tipo2","tipo3","tipo4","tipo5","tipo6","tipo7","tipo8","tipo9","tipo10","tipo11","tipo12","tipo13","tipo14","tipo15","tipo16","tipo17",
            "luna","insecto","calavera","hembra","macho","neutro","estrella","palabra","mentira","amenaza","espada","runa0","runa1","runa2","libro","cerrado","bandera","logro","audio","equipo","volver","ojo" };
    }
}
