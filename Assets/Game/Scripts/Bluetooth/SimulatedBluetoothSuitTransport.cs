using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

namespace FPSGame.Bluetooth
{
    /// <summary>
    /// Offline-safe transport used until real BLE hardware/plugins are available.
    /// Simulates up to four discoverable suits and logs outbound packets.
    /// </summary>
    public sealed class SimulatedBluetoothSuitTransport : IBluetoothSuitTransport
    {
        readonly object m_Gate = new object();
        readonly Dictionary<int, SuitDeviceInfo> m_Connected = new Dictionary<int, SuitDeviceInfo>();
        readonly List<SuitDeviceInfo> m_Discovered = new List<SuitDeviceInfo>();

        public string DisplayName => "Simulated BLE (no hardware)";
        public bool IsAvailable => true;
        public string LastStatus { get; private set; } = "Simulation ready";

        public async Task<IReadOnlyList<SuitDeviceInfo>> ScanAsync(int timeoutMs = 4000)
        {
            try
            {
                LastStatus = "Scanning (simulated)…";
                int wait = Mathf.Clamp(timeoutMs, 200, 1500);
                await Task.Delay(wait);

                lock (m_Gate)
                {
                    m_Discovered.Clear();
                    for (int i = 0; i < BluetoothSuitProtocol.MaxSuits; i++)
                    {
                        m_Discovered.Add(new SuitDeviceInfo(
                            id: $"sim-suit-{i + 1:00}",
                            name: $"VibeSuit {i + 1}",
                            rssi: -40 - i * 5));
                    }
                }

                LastStatus = $"Found {m_Discovered.Count} simulated suit(s)";
                return m_Discovered.ToArray();
            }
            catch (Exception e)
            {
                LastStatus = "Scan failed: " + e.Message;
                Debug.LogWarning("[BluetoothSuit] Simulated scan error: " + e.Message);
                return Array.Empty<SuitDeviceInfo>();
            }
        }

        public async Task<bool> ConnectAsync(int slotIndex, SuitDeviceInfo device)
        {
            try
            {
                if (device == null || string.IsNullOrEmpty(device.id))
                {
                    LastStatus = "Connect failed: invalid device";
                    return false;
                }
                if (slotIndex < 0 || slotIndex >= BluetoothSuitProtocol.MaxSuits)
                {
                    LastStatus = "Connect failed: bad slot";
                    return false;
                }

                LastStatus = $"Connecting slot {slotIndex + 1} → {device.name}…";
                await Task.Delay(250);

                lock (m_Gate)
                {
                    foreach (var pair in m_Connected)
                    {
                        if (pair.Value != null && pair.Value.id == device.id && pair.Key != slotIndex)
                        {
                            LastStatus = "Device already in another slot";
                            return false;
                        }
                    }
                    m_Connected[slotIndex] = new SuitDeviceInfo(device.id, device.name, device.rssi);
                }

                LastStatus = $"Slot {slotIndex + 1} connected: {device.name}";
                Debug.Log($"[BluetoothSuit] Simulated connect slot {slotIndex} → {device.name} ({device.id})");
                return true;
            }
            catch (Exception e)
            {
                LastStatus = "Connect error: " + e.Message;
                Debug.LogWarning("[BluetoothSuit] Simulated connect error: " + e.Message);
                return false;
            }
        }

        public async Task DisconnectAsync(int slotIndex)
        {
            try
            {
                await Task.Yield();
                lock (m_Gate)
                {
                    m_Connected.Remove(slotIndex);
                }
                LastStatus = $"Slot {slotIndex + 1} disconnected";
            }
            catch (Exception e)
            {
                LastStatus = "Disconnect error: " + e.Message;
                Debug.LogWarning("[BluetoothSuit] Simulated disconnect error: " + e.Message);
            }
        }

        public async Task SendToAllConnectedAsync(byte[] payload)
        {
            try
            {
                if (payload == null || payload.Length == 0)
                {
                    LastStatus = "Send skipped: empty payload";
                    return;
                }

                SuitDeviceInfo[] targets;
                lock (m_Gate)
                {
                    targets = new SuitDeviceInfo[m_Connected.Count];
                    int i = 0;
                    foreach (var pair in m_Connected)
                        targets[i++] = pair.Value;
                }

                if (targets.Length == 0)
                {
                    LastStatus = "Send skipped: no connected suits";
                    return;
                }

                // Fan-out simultaneously — one suit failing must not block the others.
                var tasks = new Task[targets.Length];
                for (int i = 0; i < targets.Length; i++)
                {
                    var device = targets[i];
                    tasks[i] = SendOneAsync(device, payload);
                }

                await Task.WhenAll(tasks);
                LastStatus = $"Sent to {targets.Length} suit(s)";
            }
            catch (Exception e)
            {
                LastStatus = "Send error: " + e.Message;
                Debug.LogWarning("[BluetoothSuit] Simulated send error: " + e.Message);
            }
        }

        static async Task SendOneAsync(SuitDeviceInfo device, byte[] payload)
        {
            try
            {
                await Task.Yield();
                Debug.Log($"[BluetoothSuit] → {device.name} ({device.id}) bytes={BitConverter.ToString(payload)}");
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[BluetoothSuit] Simulated send to {device?.name} failed: {e.Message}");
            }
        }
    }
}
