using System;
using System.Text;

namespace FPSGame.Bluetooth
{
    /// <summary>
    /// TrueGear suit wire format for Truegear_player WebSocket
    /// (<c>ws://127.0.0.1:18233/v1/tact/</c>). See README_TrueGear_Connection.md.
    /// Messages use Method <c>play_no_registered</c> with a base64-encoded JSON Body.
    /// </summary>
    public static class TrueGearProtocol
    {
        public const string DefaultWebSocketUrl = "ws://127.0.0.1:18233/v1/tact/";
        public const string MethodPlayNoRegistered = "play_no_registered";

        /// <summary>Front-torso style motor indices used for player-hit feedback.</summary>
        public static readonly int[] HitMotorIndices =
        {
            0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11
        };

        /// <summary>Smaller cluster for the menu TEST pulse.</summary>
        public static readonly int[] TestMotorIndices = { 0, 1, 4, 5 };

        /// <summary>
        /// Builds the outer WebSocket JSON: Method + base64 Body (effect content).
        /// </summary>
        public static string BuildPlayEnvelope(string effectJson)
        {
            if (string.IsNullOrEmpty(effectJson)) effectJson = "{}";
            string bodyB64 = Convert.ToBase64String(Encoding.UTF8.GetBytes(effectJson));
            return "{\"Method\":\"" + MethodPlayNoRegistered + "\",\"Body\":\"" + bodyB64 + "\"}";
        }

        /// <summary>Shake effect scaled by damage (0–1). Duration in ms.</summary>
        public static string BuildHitEffectJson(float damageNormalized, int durationMs = 180)
        {
            float n = damageNormalized;
            if (n < 0f) n = 0f;
            if (n > 1f) n = 1f;
            int intensity = 20 + (int)Math.Round(n * 80.0); // 20–100
            if (intensity < 10) intensity = 10;
            if (intensity > 100) intensity = 100;
            if (durationMs < 40) durationMs = 40;
            if (durationMs > 2000) durationMs = 2000;

            int endIntensity = Math.Max(5, intensity / 4);
            return BuildShakeEffectJson(
                "PlayerHit",
                HitMotorIndices,
                startIntensity: intensity,
                endIntensity: endIntensity,
                durationMs: durationMs,
                priority: 1);
        }

        public static string BuildTestEffectJson()
        {
            return BuildShakeEffectJson(
                "SuitTestPulse",
                TestMotorIndices,
                startIntensity: 45,
                endIntensity: 15,
                durationMs: 160,
                priority: 0);
        }

        /// <summary>
        /// One Const Shake track. Bools are strings ("True"/"False") to match TrueGear samples.
        /// </summary>
        public static string BuildShakeEffectJson(
            string eventName,
            int[] indices,
            int startIntensity,
            int endIntensity,
            int durationMs,
            int priority = 0)
        {
            if (string.IsNullOrEmpty(eventName)) eventName = "Effect";
            if (indices == null || indices.Length == 0) indices = TestMotorIndices;

            var sb = new StringBuilder(256 + indices.Length * 4);
            sb.Append("{\"name\":\"").Append(Escape(eventName)).Append("\",");
            sb.Append("\"uuid\":\"").Append(Escape(eventName)).Append("\",");
            sb.Append("\"keep\":\"False\",");
            sb.Append("\"priority\":").Append(priority).Append(',');
            sb.Append("\"tracks\":[{");
            sb.Append("\"start_time\":0,");
            sb.Append("\"end_time\":").Append(durationMs).Append(',');
            sb.Append("\"stop_name\":\"\",");
            sb.Append("\"start_intensity\":").Append(startIntensity).Append(',');
            sb.Append("\"end_intensity\":").Append(endIntensity).Append(',');
            sb.Append("\"intensity_mode\":\"Const\",");
            sb.Append("\"action_type\":\"Shake\",");
            sb.Append("\"once\":\"False\",");
            sb.Append("\"interval\":0,");
            sb.Append("\"index\":[");
            for (int i = 0; i < indices.Length; i++)
            {
                if (i > 0) sb.Append(',');
                sb.Append(indices[i]);
            }
            sb.Append("]}]}");
            return sb.ToString();
        }

        /// <summary>Envelope ready to <c>ws.Send</c> for a damage hit.</summary>
        public static string BuildHitPlayMessage(float damageNormalized, int durationMs = 180)
            => BuildPlayEnvelope(BuildHitEffectJson(damageNormalized, durationMs));

        /// <summary>Envelope ready to <c>ws.Send</c> for the menu test button.</summary>
        public static string BuildTestPlayMessage()
            => BuildPlayEnvelope(BuildTestEffectJson());

        /// <summary>Custom effect JSON → WebSocket play message.</summary>
        public static string BuildPlayMessageFromEffectJson(string effectJson)
            => BuildPlayEnvelope(effectJson);

        static string Escape(string value)
        {
            if (string.IsNullOrEmpty(value)) return "";
            return value.Replace("\\", "\\\\").Replace("\"", "\\\"");
        }
    }
}
