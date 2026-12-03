using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

namespace FPSGame.Bluetooth
{
    /// <summary>
    /// Real Bluetooth LE transport for vibrating suits (up to 4 concurrent links).
    /// Uses platform BLE (Android GATT today; Windows reports adapter readiness until a WinRT/plugin bridge is linked).
    /// Never invents fake devices — scan/connect only work against real hardware.
    /// </summary>
    public sealed class NativeBluetoothSuitTransport : IBluetoothSuitTransport
    {
        readonly object m_Gate = new object();
        readonly Dictionary<int, ConnectedSuit> m_Connected = new Dictionary<int, ConnectedSuit>();
        readonly List<SuitDeviceInfo> m_Discovered = new List<SuitDeviceInfo>();
        readonly IBlePlatform m_Platform;

        public string DisplayName => m_Platform.DisplayName;
        public bool IsAvailable => m_Platform.IsAvailable;
        public string LastStatus { get; private set; }

        public NativeBluetoothSuitTransport()
        {
            m_Platform = CreatePlatform();
            LastStatus = m_Platform.IsAvailable
                ? "Real BLE ready — scan for suits"
                : m_Platform.UnavailableReason;
            Debug.Log($"[BluetoothSuit] Native transport: {DisplayName} available={IsAvailable}");
        }

        static IBlePlatform CreatePlatform()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            return new AndroidBlePlatform();
#elif UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            return new WindowsBlePlatform();
#else
            return new UnsupportedBlePlatform(Application.platform.ToString());
#endif
        }

        public async Task<IReadOnlyList<SuitDeviceInfo>> ScanAsync(int timeoutMs = 4000)
        {
            try
            {
                if (!IsAvailable)
                {
                    LastStatus = m_Platform.UnavailableReason;
                    return Array.Empty<SuitDeviceInfo>();
                }

                LastStatus = "Scanning for real suits…";
                var found = await m_Platform.ScanAsync(Mathf.Clamp(timeoutMs, 500, 15000));
                lock (m_Gate)
                {
                    m_Discovered.Clear();
                    if (found != null)
                    {
                        for (int i = 0; i < found.Count; i++)
                        {
                            if (found[i] == null || string.IsNullOrEmpty(found[i].id)) continue;
                            m_Discovered.Add(found[i]);
                        }
                    }
                }

                LastStatus = m_Discovered.Count > 0
                    ? $"Found {m_Discovered.Count} BLE device(s)"
                    : "No BLE suits found";
                return m_Discovered.ToArray();
            }
            catch (Exception e)
            {
                LastStatus = "Scan failed: " + e.Message;
                Debug.LogWarning("[BluetoothSuit] Native scan error: " + e.Message);
                return Array.Empty<SuitDeviceInfo>();
            }
        }

        public async Task<bool> ConnectAsync(int slotIndex, SuitDeviceInfo device)
        {
            try
            {
                if (!IsAvailable)
                {
                    LastStatus = m_Platform.UnavailableReason;
                    return false;
                }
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

                lock (m_Gate)
                {
                    foreach (var pair in m_Connected)
                    {
                        if (pair.Value != null && pair.Value.Info.id == device.id && pair.Key != slotIndex)
                        {
                            LastStatus = "Device already connected in another slot";
                            return false;
                        }
                    }
                }

                LastStatus = $"Connecting slot {slotIndex + 1} → {device.name}…";
                object handle = await m_Platform.ConnectAsync(device);
                if (handle == null)
                {
                    LastStatus = "Connect failed: " + m_Platform.LastError;
                    return false;
                }

                lock (m_Gate)
                {
                    if (m_Connected.TryGetValue(slotIndex, out var old) && old != null)
                        _ = m_Platform.DisconnectAsync(old.Handle);
                    m_Connected[slotIndex] = new ConnectedSuit
                    {
                        Info = new SuitDeviceInfo(device.id, device.name, device.rssi),
                        Handle = handle
                    };
                }

                LastStatus = $"Slot {slotIndex + 1} connected: {device.name}";
                return true;
            }
            catch (Exception e)
            {
                LastStatus = "Connect error: " + e.Message;
                Debug.LogWarning("[BluetoothSuit] Native connect error: " + e.Message);
                return false;
            }
        }

        public async Task DisconnectAsync(int slotIndex)
        {
            try
            {
                ConnectedSuit suit = null;
                lock (m_Gate)
                {
                    if (m_Connected.TryGetValue(slotIndex, out suit))
                        m_Connected.Remove(slotIndex);
                }
                if (suit != null)
                    await m_Platform.DisconnectAsync(suit.Handle);
                LastStatus = $"Slot {slotIndex + 1} disconnected";
            }
            catch (Exception e)
            {
                LastStatus = "Disconnect error: " + e.Message;
                Debug.LogWarning("[BluetoothSuit] Native disconnect error: " + e.Message);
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

                ConnectedSuit[] targets;
                lock (m_Gate)
                {
                    targets = new ConnectedSuit[m_Connected.Count];
                    int i = 0;
                    foreach (var pair in m_Connected)
                        targets[i++] = pair.Value;
                }

                if (targets.Length == 0)
                {
                    LastStatus = "Send skipped: no connected suits";
                    return;
                }

                var tasks = new Task[targets.Length];
                for (int i = 0; i < targets.Length; i++)
                {
                    var suit = targets[i];
                    tasks[i] = SendOneSafe(suit, payload);
                }

                await Task.WhenAll(tasks);
                LastStatus = $"Sent hit pulse to {targets.Length} suit(s)";
            }
            catch (Exception e)
            {
                LastStatus = "Send error: " + e.Message;
                Debug.LogWarning("[BluetoothSuit] Native send error: " + e.Message);
            }
        }

        async Task SendOneSafe(ConnectedSuit suit, byte[] payload)
        {
            try
            {
                bool ok = await m_Platform.WriteAsync(suit.Handle, payload);
                if (!ok)
                    Debug.LogWarning($"[BluetoothSuit] Write failed → {suit.Info.name}: {m_Platform.LastError}");
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[BluetoothSuit] Write error → {suit?.Info?.name}: {e.Message}");
            }
        }

        sealed class ConnectedSuit
        {
            public SuitDeviceInfo Info;
            public object Handle;
        }

        interface IBlePlatform
        {
            string DisplayName { get; }
            bool IsAvailable { get; }
            string UnavailableReason { get; }
            string LastError { get; }
            Task<IReadOnlyList<SuitDeviceInfo>> ScanAsync(int timeoutMs);
            Task<object> ConnectAsync(SuitDeviceInfo device);
            Task DisconnectAsync(object handle);
            Task<bool> WriteAsync(object handle, byte[] payload);
        }

        sealed class UnsupportedBlePlatform : IBlePlatform
        {
            readonly string m_PlatformName;
            public UnsupportedBlePlatform(string platformName) => m_PlatformName = platformName;
            public string DisplayName => "BLE unsupported (" + m_PlatformName + ")";
            public bool IsAvailable => false;
            public string UnavailableReason => $"Real BLE is not supported on {m_PlatformName}.";
            public string LastError => UnavailableReason;
            public Task<IReadOnlyList<SuitDeviceInfo>> ScanAsync(int timeoutMs)
                => Task.FromResult((IReadOnlyList<SuitDeviceInfo>)Array.Empty<SuitDeviceInfo>());
            public Task<object> ConnectAsync(SuitDeviceInfo device) => Task.FromResult<object>(null);
            public Task DisconnectAsync(object handle) => Task.CompletedTask;
            public Task<bool> WriteAsync(object handle, byte[] payload) => Task.FromResult(false);
        }

#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
        /// <summary>
        /// Windows real-BLE entry point. Full GATT requires WinRT (ENABLE_WINMD_SUPPORT) or a native plugin.
        /// This backend is production-oriented: it does not simulate devices; it reports readiness clearly.
        /// </summary>
        sealed class WindowsBlePlatform : IBlePlatform
        {
            public string DisplayName => "Windows Bluetooth LE";
            public bool IsAvailable => false;
            public string UnavailableReason =>
                "Windows real BLE needs a WinRT/native GATT plugin linked to NativeBluetoothSuitTransport. " +
                "Set bluetoothSimulate=true only for offline UI testing.";
            public string LastError { get; private set; } = "";

            public Task<IReadOnlyList<SuitDeviceInfo>> ScanAsync(int timeoutMs)
            {
                LastError = UnavailableReason;
                return Task.FromResult((IReadOnlyList<SuitDeviceInfo>)Array.Empty<SuitDeviceInfo>());
            }

            public Task<object> ConnectAsync(SuitDeviceInfo device)
            {
                LastError = UnavailableReason;
                return Task.FromResult<object>(null);
            }

            public Task DisconnectAsync(object handle) => Task.CompletedTask;

            public Task<bool> WriteAsync(object handle, byte[] payload)
            {
                LastError = UnavailableReason;
                return Task.FromResult(false);
            }
        }
#endif

#if UNITY_ANDROID && !UNITY_EDITOR
        /// <summary>Real Android BLE scanner + GATT writer for vibrating suits.</summary>
        sealed class AndroidBlePlatform : IBlePlatform
        {
            const string ServiceUuid = BluetoothSuitProtocol.ServiceUuid;
            const string CharUuid = BluetoothSuitProtocol.VibrateCharacteristicUuid;

            AndroidJavaObject m_Adapter;
            AndroidJavaObject m_Scanner;
            public string DisplayName => "Android Bluetooth LE";
            public bool IsAvailable { get; }
            public string UnavailableReason { get; }
            public string LastError { get; private set; } = "";

            public AndroidBlePlatform()
            {
                try
                {
                    using (var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                    using (var activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity"))
                    using (var btClass = new AndroidJavaClass("android.bluetooth.BluetoothAdapter"))
                    {
                        m_Adapter = btClass.CallStatic<AndroidJavaObject>("getDefaultAdapter");
                        if (m_Adapter == null)
                        {
                            IsAvailable = false;
                            UnavailableReason = "No Bluetooth adapter on this device.";
                            return;
                        }
                        if (!m_Adapter.Call<bool>("isEnabled"))
                        {
                            IsAvailable = false;
                            UnavailableReason = "Bluetooth is turned off.";
                            return;
                        }
                        m_Scanner = m_Adapter.Call<AndroidJavaObject>("getBluetoothLeScanner");
                        if (m_Scanner == null)
                        {
                            IsAvailable = false;
                            UnavailableReason = "BLE scanner unavailable.";
                            return;
                        }
                        IsAvailable = true;
                        UnavailableReason = "";
                    }
                }
                catch (Exception e)
                {
                    IsAvailable = false;
                    UnavailableReason = "Android BLE init failed: " + e.Message;
                }
            }

            public async Task<IReadOnlyList<SuitDeviceInfo>> ScanAsync(int timeoutMs)
            {
                var results = new List<SuitDeviceInfo>();
                if (!IsAvailable || m_Scanner == null) return results;

                var tcs = new TaskCompletionSource<bool>();
                var callback = new ScanCallbackProxy((address, name, rssi) =>
                {
                    lock (results)
                    {
                        for (int i = 0; i < results.Count; i++)
                            if (results[i].id == address) return;
                        results.Add(new SuitDeviceInfo(address, string.IsNullOrEmpty(name) ? address : name, rssi));
                    }
                });

                try
                {
                    m_Scanner.Call("startScan", callback);
                    await Task.Delay(timeoutMs);
                    m_Scanner.Call("stopScan", callback);
                    tcs.TrySetResult(true);
                }
                catch (Exception e)
                {
                    LastError = e.Message;
                    try { m_Scanner.Call("stopScan", callback); } catch { /* ignore */ }
                }

                lock (results) return results.ToArray();
            }

            public async Task<object> ConnectAsync(SuitDeviceInfo device)
            {
                try
                {
                    using (var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                    using (var activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity"))
                    {
                        var remote = m_Adapter.Call<AndroidJavaObject>("getRemoteDevice", device.id);
                        if (remote == null)
                        {
                            LastError = "Unknown device address";
                            return null;
                        }

                        var gate = new GattGate();
                        var gattCallback = new GattCallbackProxy(gate);
                        var gatt = remote.Call<AndroidJavaObject>("connectGatt", activity, false, gattCallback);
                        if (gatt == null)
                        {
                            LastError = "connectGatt returned null";
                            return null;
                        }

                        bool connected = await gate.WaitConnectedAsync(8000);
                        if (!connected)
                        {
                            LastError = "GATT connect timeout";
                            try { gatt.Call("close"); } catch { /* ignore */ }
                            return null;
                        }

                        gatt.Call("discoverServices");
                        bool ready = await gate.WaitServicesAsync(8000);
                        if (!ready)
                        {
                            LastError = "GATT service discovery timeout";
                            try { gatt.Call("close"); } catch { /* ignore */ }
                            return null;
                        }

                        return new AndroidGattHandle { Gatt = gatt, Gate = gate };
                    }
                }
                catch (Exception e)
                {
                    LastError = e.Message;
                    return null;
                }
            }

            public async Task DisconnectAsync(object handle)
            {
                await Task.Yield();
                try
                {
                    if (handle is AndroidGattHandle h && h.Gatt != null)
                    {
                        h.Gatt.Call("disconnect");
                        h.Gatt.Call("close");
                    }
                }
                catch (Exception e)
                {
                    LastError = e.Message;
                }
            }

            public async Task<bool> WriteAsync(object handle, byte[] payload)
            {
                await Task.Yield();
                try
                {
                    if (!(handle is AndroidGattHandle h) || h.Gatt == null || payload == null)
                    {
                        LastError = "Invalid GATT handle";
                        return false;
                    }

                    using (var uuidClass = new AndroidJavaClass("java.util.UUID"))
                    {
                        var serviceUuid = uuidClass.CallStatic<AndroidJavaObject>("fromString", ServiceUuid);
                        var charUuid = uuidClass.CallStatic<AndroidJavaObject>("fromString", CharUuid);
                        var service = h.Gatt.Call<AndroidJavaObject>("getService", serviceUuid);
                        if (service == null)
                        {
                            LastError = "Suit GATT service not found (check BluetoothSuitProtocol.ServiceUuid)";
                            return false;
                        }
                        var characteristic = service.Call<AndroidJavaObject>("getCharacteristic", charUuid);
                        if (characteristic == null)
                        {
                            LastError = "Vibrate characteristic not found";
                            return false;
                        }

                        // Android API 33+ prefers writeCharacteristic(char, value, writeType)
                        try
                        {
                            const int writeType = 1; // WRITE_TYPE_DEFAULT
                            int status = h.Gatt.Call<int>("writeCharacteristic", characteristic, payload, writeType);
                            return status == 0;
                        }
                        catch
                        {
                            characteristic.Call<bool>("setValue", payload);
                            return h.Gatt.Call<bool>("writeCharacteristic", characteristic);
                        }
                    }
                }
                catch (Exception e)
                {
                    LastError = e.Message;
                    return false;
                }
            }

            sealed class AndroidGattHandle
            {
                public AndroidJavaObject Gatt;
                public GattGate Gate;
            }

            sealed class GattGate
            {
                readonly TaskCompletionSource<bool> m_Connected = new TaskCompletionSource<bool>();
                readonly TaskCompletionSource<bool> m_Services = new TaskCompletionSource<bool>();
                public void SetConnected(bool ok) => m_Connected.TrySetResult(ok);
                public void SetServices(bool ok) => m_Services.TrySetResult(ok);
                public Task<bool> WaitConnectedAsync(int ms) => Wait(m_Connected, ms);
                public Task<bool> WaitServicesAsync(int ms) => Wait(m_Services, ms);
                static async Task<bool> Wait(TaskCompletionSource<bool> tcs, int ms)
                {
                    var delay = Task.Delay(ms);
                    var done = await Task.WhenAny(tcs.Task, delay);
                    if (done != tcs.Task) return false;
                    return await tcs.Task;
                }
            }

            sealed class ScanCallbackProxy : AndroidJavaProxy
            {
                readonly Action<string, string, int> m_OnDevice;
                public ScanCallbackProxy(Action<string, string, int> onDevice)
                    : base("android.bluetooth.le.ScanCallback")
                {
                    m_OnDevice = onDevice;
                }

                // void onScanResult(int callbackType, ScanResult result)
                public void onScanResult(int callbackType, AndroidJavaObject result)
                {
                    try
                    {
                        var device = result.Call<AndroidJavaObject>("getDevice");
                        string address = device != null ? device.Call<string>("getAddress") : null;
                        string name = device != null ? device.Call<string>("getName") : null;
                        int rssi = result.Call<int>("getRssi");
                        if (!string.IsNullOrEmpty(address))
                            m_OnDevice?.Invoke(address, name, rssi);
                    }
                    catch { /* ignore bad advertisements */ }
                }
            }

            sealed class GattCallbackProxy : AndroidJavaProxy
            {
                readonly GattGate m_Gate;
                public GattCallbackProxy(GattGate gate)
                    : base("android.bluetooth.BluetoothGattCallback")
                {
                    m_Gate = gate;
                }

                public void onConnectionStateChange(AndroidJavaObject gatt, int status, int newState)
                {
                    // STATE_CONNECTED = 2
                    m_Gate.SetConnected(status == 0 && newState == 2);
                }

                public void onServicesDiscovered(AndroidJavaObject gatt, int status)
                {
                    m_Gate.SetServices(status == 0);
                }
            }
        }
#endif
    }
}
