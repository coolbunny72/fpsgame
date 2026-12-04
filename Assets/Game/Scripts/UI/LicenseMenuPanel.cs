using UnityEngine;
using UnityEngine.UI;

namespace FPSGame
{
    /// <summary>
    /// Blocks the main menu until a valid license.key is present for this machine serial.
    /// Built only when the install is not licensed.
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
            var bg = TacticalUI.Box("Bg", transform, Vector2.zero, Vector2.one, new Color(0.012f, 0.03f, 0.05f, 0.94f));
            bg.raycastTarget = true;

            var serialCaption = TacticalUI.Label("SerialCaption", transform, "SERIAL NUMBER", 16, m_Font,
                new Color(0.55f, 0.78f, 0.9f), new Vector2(0.06f, 0.68f), new Vector2(0.94f, 0.88f),
                TMPro.TextAlignmentOptions.Center);
            serialCaption.fontStyle = TMPro.FontStyles.Bold;

            m_Serial = TacticalUI.Label("Serial", transform, LicenseManager.SerialDisplay, 28, m_Font,
                new Color(0.85f, 0.98f, 1f), new Vector2(0.04f, 0.34f), new Vector2(0.96f, 0.66f),
                TMPro.TextAlignmentOptions.Center);
            m_Serial.fontStyle = TMPro.FontStyles.Bold;
            m_Serial.enableAutoSizing = true;
            m_Serial.fontSizeMin = 16f;
            m_Serial.fontSizeMax = 28f;
            m_Serial.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
            m_Serial.characterSpacing = 1.5f;

            var quit = TacticalUI.Button("Quit", transform, "QUIT", m_Font,
                new Vector2(0.30f, 0.08f), new Vector2(0.70f, 0.28f), QuitGame, true);
            var quitImage = quit != null ? quit.targetGraphic as UnityEngine.UI.Image : null;
            if (quitImage != null)
                quitImage.color = new Color(0.45f, 0.92f, 1f, 1f);
            EnlargeButtonLabel(quit, 22f);
        }

        static void EnlargeButtonLabel(Button button, float size)
        {
            if (button == null) return;
            var label = button.GetComponentInChildren<TMPro.TextMeshProUGUI>();
            if (label == null) return;
            label.fontSize = size;
            label.enableAutoSizing = true;
            label.fontSizeMin = size - 4f;
            label.fontSizeMax = size;
            label.fontStyle = TMPro.FontStyles.Bold;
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
