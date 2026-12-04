using UnityEditor;
using UnityEngine;

namespace FPSGame.EditorTools
{
    /// <summary>
    /// Standalone editor toggles for config.json → vr / bluetooth (not part of Round Tools).
    /// </summary>
    public class VrBluetoothEditorWindow : EditorWindow
    {
        bool m_Vr;
        bool m_Bluetooth;
        bool m_Loaded;

        [MenuItem("FPSGame/VR & Bluetooth", priority = 10)]
        public static void Open()
        {
            var window = GetWindow<VrBluetoothEditorWindow>("VR & Bluetooth");
            window.minSize = new Vector2(280f, 140f);
            window.RefreshFromConfig();
            window.Show();
        }

        void OnEnable() => RefreshFromConfig();

        void OnFocus() => RefreshFromConfig();

        void RefreshFromConfig()
        {
            var config = GameConfig.Load();
            m_Vr = config != null && config.vr;
            m_Bluetooth = config != null && config.bluetooth;
            m_Loaded = true;
            Repaint();
        }

        void OnGUI()
        {
            if (!m_Loaded) RefreshFromConfig();

            EditorGUILayout.Space(10f);
            EditorGUILayout.LabelField("config.json toggles", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(
                "Changes are written to StreamingAssets/config.json.\nRestart Play Mode to apply in-game.",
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
    }
}
