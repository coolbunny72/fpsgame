using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

namespace FPSGame.Bluetooth
{
    /// <summary>
    /// Vibrating-suit transport that talks to Truegear_player over WebSocket
    /// (Bluetooth pairing is owned by Truegear_player; this game sends effect JSON).
    /// Implements the existing suit-slot UI: Scan probes the local player, Connect opens WS,
    /// hit/test pulses send <c>play_no_registered</c> envelopes from README_TrueGear_Connection.md.
    /// </summary>
    public sealed class TrueGearSuitTransport : IBluetoothSuitTransport
    {
        public const string DeviceId = "truegear-player";
        public const string DeviceName = "TrueGear Vest (Player)";

        readonly string m_Url;
        readonly TrueGearWebSocketClient m_Client;
        readonly HashSet<int> m_ConnectedSlots = new HashSet<int>();
        readonly object m_Lock = new object();

        public string DisplayName => "TrueGear WebSocket";
        public bool IsAvailable => true;
        public string LastStatus { get; private set; } = "TrueGear ready — start Truegear_player";

        public TrueGearSuitTransport(string url = null)
        {
            m_Url = string.IsNullOrWhiteSpace(url)
                ? TrueGearProtocol.DefaultWebSocketUrl
                : url.Trim();
            m_Client = new TrueGearWebSocketClient(m_Url);
            Debug.Log($"[BluetoothSuit] TrueGear transport → {m_Url}");
        }

        public async Task<IReadOnlyList<SuitDeviceInfo>> ScanAsync(int timeoutMs = 4000)
        {
            try
            {
                LastStatus = "Looking for Truegear_player…";
                int probeMs = Mathf.Clamp(timeoutMs <= 0 ? 4000 : timeoutMs, 500, 15000);
                bool up = await TrueGearWebSocketClient.ProbeServerAsync(m_Url, probeMs).ConfigureAwait(false);
                if (!up)
                {
                    LastStatus = "Truegear_player not reachable on " + m_Url;
                    return Array.Empty<SuitDeviceInfo>();
                }

                LastStatus = "Found Truegear_player — pair a suit slot";
                return new[]
                {
                    new SuitDeviceInfo(DeviceId, DeviceName, rssi: 0)
                };
            }
            catch (Exception e)
            {
                LastStatus = "Scan error: " + e.Message;
                Debug.LogWarning("[TrueGear] Scan error: " + e.Message);
                return Array.Empty<SuitDeviceInfo>();
            }
        }

        public async Task<bool> ConnectAsync(int slotIndex, SuitDeviceInfo device)
        {
            try
            {
                if (device == null || !string.Equals(device.id, DeviceId, StringComparison.Ordinal))
                {
                    LastStatus = "Unknown device (expected TrueGear Player)";
                    return false;
                }

                if (m_Client.IsConnected)
                {
                    lock (m_Lock) m_ConnectedSlots.Add(slotIndex);
                    LastStatus = "Already linked to Truegear_player";
                    return true;
                }

                bool ok = await m_Client.ConnectAsync(5000).ConfigureAwait(false);
                LastStatus = m_Client.LastStatus;
                if (!ok) return false;

                lock (m_Lock) m_ConnectedSlots.Add(slotIndex);
                return true;
            }
            catch (Exception e)
            {
                LastStatus = "Connect error: " + e.Message;
                Debug.LogWarning("[TrueGear] Connect error: " + e.Message);
                return false;
            }
        }

        public async Task DisconnectAsync(int slotIndex)
        {
            try
            {
                bool empty;
                lock (m_Lock)
                {
                    m_ConnectedSlots.Remove(slotIndex);
                    empty = m_ConnectedSlots.Count == 0;
                }

                if (empty && m_Client.IsConnected)
                    await m_Client.DisconnectAsync().ConfigureAwait(false);

                LastStatus = empty ? "Disconnected" : $"Slot {slotIndex + 1} dropped ({m_ConnectedSlots.Count} still linked)";
            }
            catch (Exception e)
            {
                LastStatus = "Disconnect error: " + e.Message;
                Debug.LogWarning("[TrueGear] Disconnect error: " + e.Message);
            }
        }

        /// <summary>Send TrueGear hit shake from damage 0–1.</summary>
        public async Task PlayHitAsync(float damageNormalized, int durationMs = 180)
        {
            if (!await EnsureLiveConnectionAsync().ConfigureAwait(false))
                return;
            bool ok = await m_Client.SendHitAsync(damageNormalized, durationMs).ConfigureAwait(false);
            LastStatus = ok
                ? $"Hit effect sent (intensity≈{Mathf.RoundToInt(Mathf.Clamp01(damageNormalized) * 100f)}%)"
                : m_Client.LastStatus;
        }

        /// <summary>Menu TEST button — short Const shake.</summary>
        public async Task PlayTestAsync()
        {
            if (!await EnsureLiveConnectionAsync().ConfigureAwait(false))
                return;
            bool ok = await m_Client.SendTestAsync().ConfigureAwait(false);
            LastStatus = ok ? "Test effect sent" : m_Client.LastStatus;
        }

        /// <summary>Send arbitrary TrueGear effect content JSON (pre-base64).</summary>
        public async Task PlayContentAsync(string effectJson)
        {
            if (!await EnsureLiveConnectionAsync().ConfigureAwait(false))
                return;
            bool ok = await m_Client.SendPlayByContentAsync(effectJson).ConfigureAwait(false);
            LastStatus = ok ? "Custom effect sent" : m_Client.LastStatus;
        }

        /// <summary>
        /// Legacy byte-packet path used by <see cref="BluetoothSuitManager"/>.
        /// Interprets hit/test packets and maps them to TrueGear JSON.
        /// </summary>
        public async Task SendToAllConnectedAsync(byte[] payload)
        {
            try
            {
                if (payload == null || payload.Length == 0)
                {
                    LastStatus = "Send skipped: empty payload";
                    return;
                }

                if (!HasLinkedSlot())
                {
                    LastStatus = "Send skipped: no connected TrueGear slot";
                    return;
                }

                if (!await EnsureLiveConnectionAsync().ConfigureAwait(false))
                    return;

                byte cmd = payload[0];
                if (cmd == BluetoothSuitProtocol.CmdTest)
                {
                    await PlayTestAsync().ConfigureAwait(false);
                    return;
                }

                if (cmd == BluetoothSuitProtocol.CmdHit)
                {
                    float intensity = payload.Length > 1 ? payload[1] / 255f : 0.4f;
                    int duration = 180;
                    if (payload.Length >= 4)
                        duration = payload[2] | (payload[3] << 8);
                    await PlayHitAsync(intensity, duration).ConfigureAwait(false);
                    return;
                }

                // Unknown / stop — send a very short soft shake so the vest still reacts.
                await PlayHitAsync(0.15f, 80).ConfigureAwait(false);
            }
            catch (Exception e)
            {
                LastStatus = "Send error: " + e.Message;
                Debug.LogWarning("[TrueGear] SendToAll error: " + e.Message);
            }
        }

        bool HasLinkedSlot()
        {
            lock (m_Lock) return m_ConnectedSlots.Count > 0;
        }

        async Task<bool> EnsureLiveConnectionAsync()
        {
            if (!HasLinkedSlot())
            {
                LastStatus = "Send skipped: no connected TrueGear slot";
                return false;
            }

            if (m_Client.IsConnected) return true;

            // Auto-reconnect once if Truegear_player restarted.
            try
            {
                bool ok = await m_Client.ConnectAsync(3000).ConfigureAwait(false);
                LastStatus = m_Client.LastStatus;
                return ok;
            }
            catch (Exception e)
            {
                LastStatus = "Reconnect failed: " + e.Message;
                return false;
            }
        }
    }
}
