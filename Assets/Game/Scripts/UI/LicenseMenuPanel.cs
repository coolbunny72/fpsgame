using UnityEngine;
using UnityEngine.UI;

namespace FPSGame
{
    /// <summary>
    /// Blocks the main menu until a valid license.key is present for this machine serial.
    /// Built only when the install is not licensed. Matches MainMenu frame styling.
    /// </summary>
    public class LicenseMenuPanel : MonoBehaviour
    {
        TMPro.TMP_FontAsset m_Font;
        TMPro.TextMeshProUGUI m_Serial;
        System.Action m_OnLicensed;
        float m_NextPoll;

        public static LicenseMenuPanel Build(Transform menuRoot, TMPro.TMP_FontAsset font, System.Action onLicensed)
        {
            var go = new GameObject("LicensePanel", typeof(RectTransform));
            go.transform.SetParent(menuRoot, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = new Vector2(0.30f, 0.34f);
            rect.anchorMax = new Vector2(0.70f, 0.66f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            var panel = go.AddComponent<LicenseMenuPanel>();
            panel.m_Font = font;
            panel.m_OnLicensed = onLicensed;
            panel.BuildUi();
            return panel;
        }

        void Update()
        {
            if (Time.unscaledTime < m_NextPoll) return;
            m_NextPoll = Time.unscaledTime + 1.5f;
            if (LicenseManager.Refresh())
                CompleteLicensed();
        }

        void OnApplicationFocus(bool hasFocus)
        {
            if (hasFocus && LicenseManager.Refresh())
                CompleteLicensed();
        }

        void BuildUi()
        {
            const float framePpu = 0.6f;
            var frameGlow = Shape(transform, "FrameGlow", MenuArt.Glow, new Color(0.15f, 0.7f, 1f, 0.75f), framePpu, -MenuArt.GlowPad / framePpu);
            frameGlow.gameObject.AddComponent<MenuGlowPulse>().BaseAlpha = 0.75f;
            var body = Shape(transform, "FrameBody", MenuArt.Fill, new Color(0.012f, 0.03f, 0.05f, 0.88f), framePpu, 0f);
            body.raycastTarget = true;
            Shape(transform, "FrameEdge", MenuArt.Stroke, new Color(0.35f, 0.85f, 1f, 0.95f), framePpu, 0f);
            Shape(transform, "FrameInner", MenuArt.Stroke, new Color(0.35f, 0.85f, 1f, 0.22f), 0.8f, 12f);
            Accent(transform, new Vector2(0.5f, 1f), new Vector2(180f, 4f));
            Accent(transform, new Vector2(0.5f, 0f), new Vector2(140f, 4f));
            Accent(transform, new Vector2(0f, 0.5f), new Vector2(4f, 90f));
            Accent(transform, new Vector2(1f, 0.5f), new Vector2(4f, 90f));

            var serialCaption = TacticalUI.Label("SerialCaption", transform, "SERIAL NUMBER", 18, m_Font, Color.white,
                new Vector2(0.08f, 0.72f), new Vector2(0.92f, 0.88f), TMPro.TextAlignmentOptions.Center);
            serialCaption.fontStyle = TMPro.FontStyles.Bold;
            serialCaption.characterSpacing = 3f;

            m_Serial = TacticalUI.Label("Serial", transform, LicenseManager.SerialDisplay, 28, m_Font, Color.white,
                new Vector2(0.06f, 0.46f), new Vector2(0.94f, 0.70f), TMPro.TextAlignmentOptions.Center);
            m_Serial.fontStyle = TMPro.FontStyles.Bold;
            m_Serial.enableAutoSizing = true;
            m_Serial.fontSizeMin = 16f;
            m_Serial.fontSizeMax = 28f;
            m_Serial.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
            m_Serial.characterSpacing = 2.5f;
            m_Serial.outlineWidth = 0.12f;
            m_Serial.outlineColor = new Color(0.02f, 0.08f, 0.12f, 0.95f);

            StyledQuitButton(transform, new Vector2(0.28f, 0.22f), new Vector2(0.72f, 0.40f));
        }

        void StyledQuitButton(Transform parent, Vector2 min, Vector2 max)
        {
            var rect = TacticalUI.Rect("Quit", parent, min, max);
            const float ppu = 0.8f;
            var glow = Shape(rect, "Glow", MenuArt.Glow, new Color(0.15f, 0.72f, 1f, 0.7f), ppu, -MenuArt.GlowPad / ppu);
            glow.gameObject.AddComponent<MenuGlowPulse>().BaseAlpha = 0.7f;
            var plate = Shape(rect, "Plate", MenuArt.Fill, Color.white, ppu, 0f);
            plate.raycastTarget = true;
            var edge = Shape(rect, "Edge", MenuArt.Stroke, Color.white, ppu, 0f);

            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = plate;
            var colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.18f, 1.18f, 1.18f, 1f);
            colors.pressedColor = new Color(0.75f, 0.8f, 0.85f, 1f);
            colors.selectedColor = Color.white;
            colors.disabledColor = new Color(0.45f, 0.5f, 0.55f, 0.6f);
            button.colors = colors;
            button.onClick.AddListener(UiClick.Play);
            button.onClick.AddListener(QuitGame);

            const string text = "QUIT";
            const float fontSize = 20f;
            var label = TacticalUI.Label("Label", rect, text, fontSize, m_Font, Color.white, Vector2.zero, Vector2.one, TMPro.TextAlignmentOptions.Center);
            label.fontStyle = TMPro.FontStyles.Bold;
            label.characterSpacing = 2.5f;
            label.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
            label.overflowMode = TMPro.TextOverflowModes.Overflow;

            float iconSize = Mathf.Round(fontSize * 1.3f);
            const float gap = 12f;
            float textWidth = label.GetPreferredValues(text).x;
            label.margin = new Vector4(iconSize + gap, 0f, 0f, 0f);
            var iconImage = TacticalUI.Box("Icon", rect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Color.white);
            iconImage.sprite = MenuArt.Exit;
            iconImage.preserveAspect = true;
            iconImage.rectTransform.sizeDelta = new Vector2(iconSize, iconSize);
            iconImage.rectTransform.anchoredPosition = new Vector2(-(iconSize + gap + textWidth) * 0.5f + iconSize * 0.5f, 0f);

            var choice = rect.gameObject.AddComponent<MenuChoice>();
            choice.Plate = plate;
            choice.Edge = edge;
            choice.Glow = glow;
            choice.Icon = iconImage;
            choice.Label = label;
            choice.IconSprite = MenuArt.Exit;
            choice.Paint(true);
        }

        static Image Shape(Transform parent, string name, Sprite sprite, Color color, float pixelsPerUnit, float inset)
        {
            var image = TacticalUI.Box(name, parent, Vector2.zero, Vector2.one, color);
            image.sprite = sprite;
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = pixelsPerUnit;
            image.rectTransform.offsetMin = new Vector2(inset, inset);
            image.rectTransform.offsetMax = new Vector2(-inset, -inset);
            image.raycastTarget = false;
            return image;
        }

        static void Accent(Transform parent, Vector2 anchor, Vector2 size)
        {
            var glow = TacticalUI.Box("AccentGlow", parent, anchor, anchor, new Color(0.3f, 0.85f, 1f, 0.55f));
            glow.sprite = MainMenuController.SoftDotSprite();
            glow.rectTransform.sizeDelta = size + new Vector2(44f, 44f);
            var bar = TacticalUI.Box("Accent", parent, anchor, anchor, new Color(0.7f, 0.97f, 1f, 1f));
            bar.rectTransform.sizeDelta = size;
        }

        void CompleteLicensed()
        {
            m_OnLicensed?.Invoke();
            gameObject.SetActive(false);
        }

        static void QuitGame()
        {
            Application.Quit();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#endif
        }
    }
}
