using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace FPSGame.Bluetooth
{
    /// <summary>
    /// Platform BLE adapter. Implementations must never throw out of public methods —
    /// return false / empty results and set error messages instead.
    /// </summary>
    public interface IBluetoothSuitTransport
    {
        /// <summary>Human-readable transport name (Simulated / Windows BLE / Unavailable).</summary>
        string DisplayName { get; }

        /// <summary>True when this transport can actually talk to hardware or a simulation.</summary>
        bool IsAvailable { get; }

        /// <summary>Start (or refresh) a device scan. Safe to call repeatedly.</summary>
        Task<IReadOnlyList<SuitDeviceInfo>> ScanAsync(int timeoutMs = 4000);

        /// <summary>Connect one suit into a slot (0..MaxSuits-1).</summary>
        Task<bool> ConnectAsync(int slotIndex, SuitDeviceInfo device);

        /// <summary>Disconnect a slot. Always safe.</summary>
        Task DisconnectAsync(int slotIndex);

        /// <summary>
        /// Write the same payload to every connected slot at once.
        /// Failures on individual suits must not abort the others.
        /// </summary>
        Task SendToAllConnectedAsync(byte[] payload);

        /// <summary>Optional status text for UI (last error, adapter state, etc.).</summary>
        string LastStatus { get; }
    }
}




