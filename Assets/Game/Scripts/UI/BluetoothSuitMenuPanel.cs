using FPSGame.Bluetooth;
using UnityEngine;
using UnityEngine.UI;

namespace FPSGame
{
    /// <summary>
    /// Main-menu Bluetooth pairing UI for up to four vibrating suits.
    /// Only built when config.json → bluetooth is true.
    /// </summary>
    public class BluetoothSuitMenuPanel : MonoBehaviour
    {
        TMPro.TMP_FontAsset m_Font;
        TMPro.TextMeshProUGUI m_Status;
        TMPro.TextMeshProUGUI[] m_SlotLabels;
        Button[] m_SlotButtons;
        BluetoothSuitManager m_Manager;

        public static BluetoothSuitMenuPanel Build(Transform menuRoot, TMPro.TMP_FontAsset font)
        {
            if (GameConfig.Current == null || !GameConfig.Current.bluetooth) return null;

            var go = new GameObject("BluetoothSuitPanel", typeof(RectTransform));
            go.transform.SetParent(menuRoot, false);
            var rect = (RectTransform)go.transform;
            // Left column only — main menu frame starts at ~0.34 when bluetooth is on.
            rect.anchorMin = new Vector2(0.015f, 0.06f);
            rect.anchorMax = new Vector2(0.315f, 0.94f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            var panel = go.AddComponent<BluetoothSuitMenuPanel>();
            panel.m_Font = font;
            panel.BuildUi();
            panel.m_Manager = BluetoothSuitManager.Ensure();
            if (panel.m_Manager != null)
                panel.m_Manager.SlotsChanged += panel.Refresh;
            panel.Refresh();
            return panel;
        }

        void OnDestroy()
        {
            if (m_Manager != null)
                m_Manager.SlotsChanged -= Refresh;
        }

        void BuildUi()
        {
            var bg = TacticalUI.Box("Bg", transform, Vector2.zero, Vector2.one, new Color(0.012f, 0.03f, 0.05f, 0.88f));
            bg.raycastTarget = true;

            var title = TacticalUI.Label("Title", transform, "VIBE SUITS", 34, m_Font, Color.white,
                new Vector2(0.05f, 0.90f), new Vector2(0.95f, 0.98f), TMPro.TextAlignmentOptions.Center);
            title.fontStyle = TMPro.FontStyles.Bold;
            title.enableAutoSizing = true;
            title.fontSizeMin = 26f;
            title.fontSizeMax = 34f;

            m_Status = TacticalUI.Label("Status", transform, "Bluetooth ready", 22, m_Font,
                new Color(0.75f, 0.92f, 1f), new Vector2(0.05f, 0.80f), new Vector2(0.95f, 0.90f),
                TMPro.TextAlignmentOptions.Center);
            m_Status.enableAutoSizing = true;
            m_Status.fontSizeMin = 18f;
            m_Status.fontSizeMax = 22f;
            m_Status.fontStyle = TMPro.FontStyles.Bold;

            var scan = TacticalUI.Button("Scan", transform, "SCAN", m_Font,
                new Vector2(0.05f, 0.70f), new Vector2(0.48f, 0.79f), OnScan, true);
            var test = TacticalUI.Button("Test", transform, "TEST", m_Font,
                new Vector2(0.52f, 0.70f), new Vector2(0.95f, 0.79f), OnTest, false);
            EnlargeButtonLabel(scan, 26f);
            EnlargeButtonLabel(test, 26f);

            m_SlotLabels = new TMPro.TextMeshProUGUI[BluetoothSuitManager.MaxSuits];
            m_SlotButtons = new Button[BluetoothSuitManager.MaxSuits];

            for (int i = 0; i < BluetoothSuitManager.MaxSuits; i++)
            {
                float top = 0.66f - i * 0.145f;
                float bottom = top - 0.125f;
                var row = TacticalUI.Box("Slot" + i, transform,
                    new Vector2(0.05f, bottom), new Vector2(0.95f, top),
                    new Color(0.02f, 0.06f, 0.1f, 0.9f));
                row.raycastTarget = false;

                m_SlotLabels[i] = TacticalUI.Label("Info", row.transform, $"Suit {i + 1}\nEmpty", 22, m_Font,
                    Color.white, new Vector2(0.03f, 0.08f), new Vector2(0.58f, 0.92f),
                    TMPro.TextAlignmentOptions.MidlineLeft);
                m_SlotLabels[i].enableAutoSizing = true;
                m_SlotLabels[i].fontSizeMin = 18f;
                m_SlotLabels[i].fontSizeMax = 22f;
                m_SlotLabels[i].fontStyle = TMPro.FontStyles.Bold;
                m_SlotLabels[i].overflowMode = TMPro.TextOverflowModes.Ellipsis;

                int slot = i;
                m_SlotButtons[i] = TacticalUI.Button("Action", row.transform, "PAIR", m_Font,
                    new Vector2(0.60f, 0.16f), new Vector2(0.97f, 0.84f), () => OnSlotClicked(slot), false);
                EnlargeButtonLabel(m_SlotButtons[i], 24f);
            }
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

        void OnScan()
        {
            m_Manager?.Scan();
            Refresh();
        }

        void OnTest()
        {
            m_Manager?.SendTestPulse();
            Refresh();
        }

        void OnSlotClicked(int slot)
        {
            if (m_Manager == null) return;
            var status = m_Manager.GetSlot(slot);
            if (status != null && status.state == SuitSlotState.Connected)
                m_Manager.DisconnectSlot(slot);
            else
                m_Manager.ConnectSlot(slot);
            Refresh();
        }

        void Refresh()
        {
            if (m_Manager == null)
            {
                if (m_Status != null) m_Status.text = "Bluetooth manager missing";
                return;
            }

            if (m_Status != null)
            {
                m_Status.text = $"{m_Manager.TransportName}\n{m_Manager.LastStatus}\nConnected: {m_Manager.ConnectedCount}/{BluetoothSuitManager.MaxSuits}";
            }

            for (int i = 0; i < BluetoothSuitManager.MaxSuits; i++)
            {
                var slot = m_Manager.GetSlot(i);
                if (slot == null || m_SlotLabels == null || m_SlotLabels[i] == null) continue;

                string name = string.IsNullOrEmpty(slot.deviceName) ? $"Suit {i + 1}" : slot.deviceName;
                m_SlotLabels[i].text = $"{name}\n{slot.state} — {slot.message}";

                if (m_SlotButtons[i] != null)
                {
                    var label = m_SlotButtons[i].GetComponentInChildren<TMPro.TextMeshProUGUI>();
                    if (label != null)
                    {
                        label.text = slot.state == SuitSlotState.Connected ? "DROP" : "PAIR";
                        label.fontSize = 24f;
                        label.enableAutoSizing = true;
                        label.fontSizeMin = 20f;
                        label.fontSizeMax = 24f;
                        label.fontStyle = TMPro.FontStyles.Bold;
                    }
                    m_SlotButtons[i].interactable = !m_Manager.IsBusy
                        || slot.state == SuitSlotState.Connected;
                }
            }
        }
    }
}
