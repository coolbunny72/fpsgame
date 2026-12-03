using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace FPSGame.Bluetooth
{
    /// <summary>
    /// Hard no-op transport used when Bluetooth is disabled or unavailable.
    /// Guarantees the game never crashes on BLE calls.
    /// </summary>
    public sealed class NullBluetoothSuitTransport : IBluetoothSuitTransport
    {
        public string DisplayName => "Bluetooth disabled";
        public bool IsAvailable => false;
        public string LastStatus { get; private set; } = "Disabled";

        public Task<IReadOnlyList<SuitDeviceInfo>> ScanAsync(int timeoutMs = 4000)
        {
            LastStatus = "Bluetooth disabled in config.json";
            IReadOnlyList<SuitDeviceInfo> empty = Array.Empty<SuitDeviceInfo>();
            return Task.FromResult(empty);
        }

        public Task<bool> ConnectAsync(int slotIndex, SuitDeviceInfo device)
        {
            LastStatus = "Bluetooth disabled";
            return Task.FromResult(false);
        }

        public Task DisconnectAsync(int slotIndex) => Task.CompletedTask;

        public Task SendToAllConnectedAsync(byte[] payload) => Task.CompletedTask;
    }
}
