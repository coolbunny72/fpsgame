using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

namespace FPSGame.Bluetooth
{
    /// <summary>
    /// Owns up to <see cref="BluetoothSuitProtocol.MaxSuits"/> vibrating-suit links.
    /// Created from the main menu when config.json → bluetooth is true, and persists across scenes.
    /// All public entry points are exception-safe.
    /// </summary>
    public class BluetoothSuitManager : MonoBehaviour
    {
        public static BluetoothSuitManager Instance { get; private set; }

        public const int MaxSuits = BluetoothSuitProtocol.MaxSuits;

        IBluetoothSuitTransport m_Transport;
        readonly SuitSlotStatus[] m_Slots = new SuitSlotStatus[MaxSuits];
        SuitDeviceInfo[] m_LastScan = Array.Empty<SuitDeviceInfo>();
        bool m_Busy;

        public bool EnabledByConfig => GameConfig.Current != null && GameConfig.Current.bluetooth;
        public IBluetoothSuitTransport Transport => m_Transport;
        public string TransportName => m_Transport != null ? m_Transport.DisplayName : "None";
        public string LastStatus => m_Transport != null ? m_Transport.LastStatus : "Not started";
        public bool IsBusy => m_Busy;
        public event Action SlotsChanged;

        public static BluetoothSuitManager Ensure()
        {
            try
            {
                if (Instance != null) return Instance;
                var go = new GameObject("BluetoothSuitManager");
                DontDestroyOnLoad(go);
                return go.AddComponent<BluetoothSuitManager>();
            }
            catch (Exception e)
            {
                Debug.LogWarning("[BluetoothSuit] Ensure failed: " + e.Message);
                return null;
            }
        }

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);
            for (int i = 0; i < MaxSuits; i++)
                m_Slots[i] = new SuitSlotStatus { index = i, state = SuitSlotState.Empty, message = "Empty" };

            ChooseTransport();
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        void ChooseTransport()
        {
            try
            {
                if (!EnabledByConfig)
                {
                    m_Transport = new NullBluetoothSuitTransport();
                    return;
                }

                // Production path: TrueGear via Truegear_player WebSocket (README_TrueGear_Connection).
                // Simulation is opt-in only (config.json → bluetoothSimulate).
                bool simulate = GameConfig.Current != null && GameConfig.Current.bluetoothSimulate;
                if (simulate)
                {
                    m_Transport = new SimulatedBluetoothSuitTransport();
                }
                else
                {
                    string url = GameConfig.Current != null
                        ? GameConfig.Current.trueGearWebSocketUrl
                        : TrueGearProtocol.DefaultWebSocketUrl;
                    m_Transport = new TrueGearSuitTransport(url);
                }
                Debug.Log($"[BluetoothSuit] Transport = {m_Transport.DisplayName} (simulate={simulate})");
            }
            catch (Exception e)
            {
                Debug.LogWarning("[BluetoothSuit] Transport init failed, using null: " + e.Message);
                m_Transport = new NullBluetoothSuitTransport();
            }
        }

        public SuitSlotStatus GetSlot(int index)
        {
            if (index < 0 || index >= MaxSuits) return null;
            return m_Slots[index];
        }

        public SuitDeviceInfo[] GetLastScan() => m_LastScan ?? Array.Empty<SuitDeviceInfo>();

        public int ConnectedCount
        {
            get
            {
                int n = 0;
                for (int i = 0; i < MaxSuits; i++)
                    if (m_Slots[i] != null && m_Slots[i].state == SuitSlotState.Connected) n++;
                return n;
            }
        }

        public async void Scan()
        {
            if (!EnabledByConfig || m_Busy || m_Transport == null) return;
            m_Busy = true;
            try
            {
                for (int i = 0; i < MaxSuits; i++)
                {
                    if (m_Slots[i].state != SuitSlotState.Connected)
                    {
                        m_Slots[i].state = SuitSlotState.Scanning;
                        m_Slots[i].message = "Scanning…";
                    }
                }
                RaiseChanged();

                var found = await m_Transport.ScanAsync();
                m_LastScan = CopyScan(found);

                for (int i = 0; i < MaxSuits; i++)
                {
                    if (m_Slots[i].state == SuitSlotState.Scanning)
                    {
                        m_Slots[i].state = SuitSlotState.Empty;
                        m_Slots[i].message = m_LastScan.Length > 0 ? "Ready to pair" : "No devices";
                    }
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning("[BluetoothSuit] Scan error: " + e.Message);
                for (int i = 0; i < MaxSuits; i++)
                {
                    if (m_Slots[i].state == SuitSlotState.Scanning)
                    {
                        m_Slots[i].state = SuitSlotState.Error;
                        m_Slots[i].message = "Scan error";
                    }
                }
            }
            finally
            {
                m_Busy = false;
                RaiseChanged();
            }
        }

        public async void ConnectSlot(int slotIndex)
        {
            if (!EnabledByConfig || m_Busy || m_Transport == null) return;
            if (slotIndex < 0 || slotIndex >= MaxSuits) return;
            if (m_Slots[slotIndex].state == SuitSlotState.Connected) return;

            var scan = GetLastScan();
            if (scan.Length == 0)
            {
                m_Slots[slotIndex].state = SuitSlotState.Error;
                m_Slots[slotIndex].message = "Scan first";
                RaiseChanged();
                return;
            }

            SuitDeviceInfo pick = null;
            if (slotIndex < scan.Length && !IsDeviceInUse(scan[slotIndex].id))
                pick = scan[slotIndex];
            if (pick == null)
            {
                for (int i = 0; i < scan.Length; i++)
                {
                    if (!IsDeviceInUse(scan[i].id))
                    {
                        pick = scan[i];
                        break;
                    }
                }
            }
            if (pick == null)
            {
                m_Slots[slotIndex].message = "No free devices";
                m_Slots[slotIndex].state = SuitSlotState.Error;
                RaiseChanged();
                return;
            }

            m_Busy = true;
            m_Slots[slotIndex].state = SuitSlotState.Connecting;
            m_Slots[slotIndex].message = "Connecting…";
            m_Slots[slotIndex].deviceId = pick.id;
            m_Slots[slotIndex].deviceName = pick.name;
            RaiseChanged();

            try
            {
                bool ok = await m_Transport.ConnectAsync(slotIndex, pick);
                if (ok)
                {
                    m_Slots[slotIndex].state = SuitSlotState.Connected;
                    m_Slots[slotIndex].message = "Connected";
                    m_Slots[slotIndex].deviceId = pick.id;
                    m_Slots[slotIndex].deviceName = pick.name;
                }
                else
                {
                    m_Slots[slotIndex].state = SuitSlotState.Error;
                    m_Slots[slotIndex].message = m_Transport.LastStatus;
                    m_Slots[slotIndex].deviceId = "";
                    m_Slots[slotIndex].deviceName = "";
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning("[BluetoothSuit] Connect error: " + e.Message);
                m_Slots[slotIndex].state = SuitSlotState.Error;
                m_Slots[slotIndex].message = "Connect failed";
                m_Slots[slotIndex].deviceId = "";
                m_Slots[slotIndex].deviceName = "";
            }
            finally
            {
                m_Busy = false;
                RaiseChanged();
            }
        }

        public async void DisconnectSlot(int slotIndex)
        {
            if (slotIndex < 0 || slotIndex >= MaxSuits || m_Transport == null) return;
            try
            {
                await m_Transport.DisconnectAsync(slotIndex);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[BluetoothSuit] Disconnect error: " + e.Message);
            }

            m_Slots[slotIndex].state = SuitSlotState.Empty;
            m_Slots[slotIndex].deviceId = "";
            m_Slots[slotIndex].deviceName = "";
            m_Slots[slotIndex].message = "Empty";
            RaiseChanged();
        }

        /// <summary>Send a hit vibration to every connected suit at the same time.</summary>
        public void NotifyPlayerHit(float damageAmount, float maxHealth)
        {
            if (!EnabledByConfig || m_Transport == null) return;
            if (ConnectedCount <= 0) return;

            try
            {
                float norm = maxHealth > 0.01f ? damageAmount / maxHealth : 0.35f;
                if (m_Transport is TrueGearSuitTransport trueGear)
                {
                    _ = SendTrueGearHitSafe(trueGear, norm);
                    return;
                }

                var packet = BluetoothSuitProtocol.BuildHitPacket(norm);
                _ = SendAllSafe(packet);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[BluetoothSuit] NotifyPlayerHit error: " + e.Message);
            }
        }

        public void SendTestPulse()
        {
            if (!EnabledByConfig || m_Transport == null) return;
            try
            {
                if (m_Transport is TrueGearSuitTransport trueGear)
                {
                    _ = SendTrueGearTestSafe(trueGear);
                    return;
                }

                _ = SendAllSafe(BluetoothSuitProtocol.BuildTestPacket());
            }
            catch (Exception e)
            {
                Debug.LogWarning("[BluetoothSuit] Test pulse error: " + e.Message);
            }
        }

        /// <summary>Send a custom TrueGear effect content JSON (pre-base64 Body).</summary>
        public void SendTrueGearContent(string effectJson)
        {
            if (!EnabledByConfig || m_Transport == null) return;
            if (!(m_Transport is TrueGearSuitTransport trueGear)) return;
            try
            {
                _ = SendTrueGearContentSafe(trueGear, effectJson);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[BluetoothSuit] TrueGear content error: " + e.Message);
            }
        }

        async Task SendAllSafe(byte[] packet)
        {
            try
            {
                await m_Transport.SendToAllConnectedAsync(packet);
                RaiseChanged();
            }
            catch (Exception e)
            {
                Debug.LogWarning("[BluetoothSuit] SendAll error: " + e.Message);
            }
        }

        async Task SendTrueGearHitSafe(TrueGearSuitTransport trueGear, float damageNormalized)
        {
            try
            {
                await trueGear.PlayHitAsync(damageNormalized);
                RaiseChanged();
            }
            catch (Exception e)
            {
                Debug.LogWarning("[BluetoothSuit] TrueGear hit error: " + e.Message);
            }
        }

        async Task SendTrueGearTestSafe(TrueGearSuitTransport trueGear)
        {
            try
            {
                await trueGear.PlayTestAsync();
                RaiseChanged();
            }
            catch (Exception e)
            {
                Debug.LogWarning("[BluetoothSuit] TrueGear test error: " + e.Message);
            }
        }

        async Task SendTrueGearContentSafe(TrueGearSuitTransport trueGear, string effectJson)
        {
            try
            {
                await trueGear.PlayContentAsync(effectJson);
                RaiseChanged();
            }
            catch (Exception e)
            {
                Debug.LogWarning("[BluetoothSuit] TrueGear content send error: " + e.Message);
            }
        }

        bool IsDeviceInUse(string id)
        {
            if (string.IsNullOrEmpty(id)) return false;
            for (int i = 0; i < MaxSuits; i++)
            {
                if (m_Slots[i].state == SuitSlotState.Connected
                    && string.Equals(m_Slots[i].deviceId, id, StringComparison.Ordinal))
                    return true;
            }
            return false;
        }

        static SuitDeviceInfo[] CopyScan(IReadOnlyList<SuitDeviceInfo> list)
        {
            if (list == null || list.Count == 0) return Array.Empty<SuitDeviceInfo>();
            var arr = new SuitDeviceInfo[list.Count];
            for (int i = 0; i < list.Count; i++) arr[i] = list[i];
            return arr;
        }

        void RaiseChanged()
        {
            try { SlotsChanged?.Invoke(); }
            catch (Exception e) { Debug.LogWarning("[BluetoothSuit] SlotsChanged handler error: " + e.Message); }
        }
    }
}

