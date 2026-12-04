using UnityEditor;
using UnityEngine;

namespace FPSGame.EditorTools
{
    /// <summary>
    /// Standalone editor toggles for config.json → vr / bluetooth / irTouch (not part of Round Tools).
    /// IR Touch toggle only enables/disables gameplay remapping in round scenes — it never opens the calibration scene.
    /// </summary>
    public class VrBluetoothEditorWindow : EditorWindow
    {
        bool m_Vr;
        bool m_Bluetooth;
        bool m_IrTouch;
        bool m_Loaded;

        [MenuItem("FPSGame/VR & Bluetooth", priority = 10)]
        public static void Open()
        {
            var window = GetWindow<VrBluetoothEditorWindow>("Device Toggles");
            window.minSize = new Vector2(300f, 240f);
            window.RefreshFromConfig();
            window.Show();
        }

        /// <summary>Quick toggle for round-game IR remapping (config.json → irTouch). Does not open any scene.</summary>
        [MenuItem("FPSGame/IR Touch Frame Events", priority = 11)]
        public static void ToggleIrTouchFromMenu()
        {
            var config = GameConfig.Load();
            if (config == null) return;
            config.irTouch = !config.irTouch;
            GameConfig.Save(config);
            Debug.Log($"[FPSGame] IR touch frame events {(config.irTouch ? "ENABLED" : "DISABLED")} for round games (config.json). Calibration scene was not opened.");
        }

        [MenuItem("FPSGame/IR Touch Frame Events", priority = 11, validate = true)]
        public static bool ToggleIrTouchFromMenuValidate()
        {
            var config = GameConfig.Load();
            Menu.SetChecked("FPSGame/IR Touch Frame Events", config != null && config.irTouch);
            return true;
        }

        void OnEnable() => RefreshFromConfig();

        void OnFocus() => RefreshFromConfig();

        void RefreshFromConfig()
        {
            var config = GameConfig.Load();
            m_Vr = config != null && config.vr;
            m_Bluetooth = config != null && config.bluetooth;
            m_IrTouch = config != null && config.irTouch;
            m_Loaded = true;
            Repaint();
        }

        void OnGUI()
        {
            if (!m_Loaded) RefreshFromConfig();

            EditorGUILayout.Space(10f);
            EditorGUILayout.LabelField("config.json toggles", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(
                "Changes are written to StreamingAssets/config.json.\nRestart Play Mode to apply in rounds.\n\n" +
                "IR Touch Frame Events = remap aim in round games when calibration exists.\n" +
                "This does NOT open the IR calibration scene.\n" +
                "Open calibration from the in-game main menu icon.",
                MessageType.Info);
            EditorGUILayout.Space(8f);

            DrawToggleButton(
                m_Vr ? "VR Glasses: ON" : "VR Glasses: OFF",
                m_Vr,
                () => SetVr(!m_Vr));

            EditorGUILayout.Space(8f);

            DrawToggleButton(
                m_Bluetooth ? "Bluetooth Mode: ON" : "Bluetooth Mode: OFF",
                m_Bluetooth,
                () => SetBluetooth(!m_Bluetooth));

            EditorGUILayout.Space(8f);

            DrawToggleButton(
                m_IrTouch ? "IR Touch Frame Events: ON" : "IR Touch Frame Events: OFF",
                m_IrTouch,
                () => SetIrTouch(!m_IrTouch));
        }

        static void DrawToggleButton(string label, bool on, System.Action onClick)
        {
            var prev = GUI.backgroundColor;
            GUI.backgroundColor = on
                ? new Color(0.35f, 0.85f, 0.55f)
                : new Color(0.75f, 0.75f, 0.78f);
            if (GUILayout.Button(label, GUILayout.Height(36f)))
                onClick?.Invoke();
            GUI.backgroundColor = prev;
        }

        void SetVr(bool enabled)
        {
            var config = GameConfig.Load();
            if (config == null) return;
            config.vr = enabled;
            GameConfig.Save(config);
            m_Vr = enabled;
            Debug.Log($"[FPSGame] VR glasses {(enabled ? "enabled" : "disabled")} in config.json");
            Repaint();
        }

        void SetBluetooth(bool enabled)
        {
            var config = GameConfig.Load();
            if (config == null) return;
            config.bluetooth = enabled;
            GameConfig.Save(config);
            m_Bluetooth = enabled;
            Debug.Log($"[FPSGame] Bluetooth mode {(enabled ? "enabled" : "disabled")} in config.json");
            Repaint();
        }

        void SetIrTouch(bool enabled)
        {
            var config = GameConfig.Load();
            if (config == null) return;
            config.irTouch = enabled;
            GameConfig.Save(config);
            m_IrTouch = enabled;
            Debug.Log($"[FPSGame] IR touch frame events {(enabled ? "enabled" : "disabled")} for round games (config.json). Scene not opened.");
            Repaint();
        }
    }
}
