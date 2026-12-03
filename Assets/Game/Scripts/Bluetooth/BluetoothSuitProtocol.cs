using System;

namespace FPSGame.Bluetooth
{
    /// <summary>
    /// Wire protocol for FPSGame vibrating suits.
    /// Real BLE hardware should expose a writable characteristic that accepts these packets.
    /// Placeholder UUIDs — replace with the suit vendor's service/characteristic when integrating.
    /// </summary>
    public static class BluetoothSuitProtocol
    {
        public const int MaxSuits = 4;

        /// <summary>GATT service UUID (placeholder).</summary>
        public const string ServiceUuid = "6e400001-b5a3-f393-e0a9-e50e24dcca9e";

        /// <summary>Writable characteristic for hit/vibrate commands (placeholder).</summary>
        public const string VibrateCharacteristicUuid = "6e400002-b5a3-f393-e0a9-e50e24dcca9e";

        public const byte CmdHit = 0x01;
        public const byte CmdStop = 0x02;
        public const byte CmdTest = 0x03;

        /// <summary>
        /// Builds a hit packet: [cmd, intensity 0-255, durationMs lo, durationMs hi].
        /// Intensity scales with damage; duration is milliseconds of vibration.
        /// </summary>
        public static byte[] BuildHitPacket(float damageNormalized, int durationMs = 180)
        {
            float n = damageNormalized;
            if (n < 0f) n = 0f;
            if (n > 1f) n = 1f;
            int intensity = (int)Math.Round(n * 255.0);
            if (intensity < 0) intensity = 0;
            if (intensity > 255) intensity = 255;
            if (durationMs < 40) durationMs = 40;
            if (durationMs > 2000) durationMs = 2000;
            return new[]
            {
                CmdHit,
                (byte)intensity,
                (byte)(durationMs & 0xFF),
                (byte)((durationMs >> 8) & 0xFF)
            };
        }

        public static byte[] BuildTestPacket() => new byte[] { CmdTest, 160, 120, 0 };

        public static byte[] BuildStopPacket() => new byte[] { CmdStop, 0, 0, 0 };
    }

    public enum SuitSlotState
    {
        Empty = 0,
        Scanning = 1,
        Connecting = 2,
        Connected = 3,
        Error = 4
    }

    [Serializable]
    public class SuitDeviceInfo
    {
        public string id;
        public string name;
        public int rssi;

        public SuitDeviceInfo() { }

        public SuitDeviceInfo(string id, string name, int rssi = 0)
        {
            this.id = id;
            this.name = name;
            this.rssi = rssi;
        }
    }

    [Serializable]
    public class SuitSlotStatus
    {
        public int index;
        public SuitSlotState state = SuitSlotState.Empty;
        public string deviceId = "";
        public string deviceName = "";
        public string message = "Empty";
    }
}
