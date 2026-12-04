using System;
using System.IO;
using System.Text;
using UnityEngine;

namespace FPSGame
{
    /// <summary>
    /// Machine serial (5×4 digits) + license.key validation.
    /// Key algorithm must stay in sync with the external HTML generator.
    /// </summary>
    public static class LicenseManager
    {
        public const string KeyFileName = "license.key";
        /// <summary>Must match FPSGame-LicenseGenerator/index.html.</summary>
        public const string Salt = "FPSW-LIC-K7mQ2pR9xL4n";

        static string s_SerialDigits;
        static string s_SerialDisplay;
        static bool? s_Licensed;

        public static string SerialDisplay
        {
            get
            {
                EnsureSerial();
                return s_SerialDisplay;
            }
        }

        public static string SerialDigits
        {
            get
            {
                EnsureSerial();
                return s_SerialDigits;
            }
        }

        public static bool IsLicensed
        {
            get
            {
                if (s_Licensed == null)
                    s_Licensed = ValidateLicenseFile();
                return s_Licensed == true;
            }
        }

        public static void Invalidate() => s_Licensed = null;

        /// <summary>Re-read license.key and return whether the install is unlocked.</summary>
        public static bool Refresh()
        {
            s_Licensed = ValidateLicenseFile();
            return s_Licensed == true;
        }

        public static string ExpectedKey()
        {
            EnsureSerial();
            return GenerateKey(s_SerialDigits);
        }

        /// <summary>
        /// Deterministic key from 20 serial digits. Identical logic lives in the HTML generator.
        /// </summary>
        public static string GenerateKey(string serialDigits)
        {
            var digits = NormalizeDigits(serialDigits);
            if (digits.Length != 20)
                throw new ArgumentException("Serial must contain exactly 20 digits.", nameof(serialDigits));

            unchecked
            {
                uint h = 2166136261u;
                string input = digits + Salt;
                for (int i = 0; i < input.Length; i++)
                {
                    h ^= input[i];
                    h *= 16777619u;
                }

                var parts = new string[5];
                uint x = h;
                for (int p = 0; p < 5; p++)
                {
                    x = x * 1664525u + 1013904223u;
                    uint mix = digits[p * 4];
                    mix = (mix << 8) | digits[p * 4 + 1];
                    mix = (mix << 8) | digits[p * 4 + 2];
                    mix = (mix << 8) | digits[p * 4 + 3];
                    x ^= mix * 2654435761u;
                    parts[p] = (x % 10000u).ToString("D4");
                }
                return string.Join("-", parts);
            }
        }

        public static string FormatSerialDisplay(string digits)
        {
            var d = NormalizeDigits(digits);
            if (d.Length != 20) return d;
            return $"{d.Substring(0, 4)} {d.Substring(4, 4)} {d.Substring(8, 4)} {d.Substring(12, 4)} {d.Substring(16, 4)}";
        }

        public static string NormalizeDigits(string value)
        {
            if (string.IsNullOrEmpty(value)) return string.Empty;
            var sb = new StringBuilder(20);
            for (int i = 0; i < value.Length; i++)
            {
                char c = value[i];
                if (c >= '0' && c <= '9')
                    sb.Append(c);
            }
            return sb.ToString();
        }

        public static string NormalizeKey(string value)
        {
            var digits = NormalizeDigits(value);
            if (digits.Length != 20) return string.Empty;
            return $"{digits.Substring(0, 4)}-{digits.Substring(4, 4)}-{digits.Substring(8, 4)}-{digits.Substring(12, 4)}-{digits.Substring(16, 4)}";
        }

        static void EnsureSerial()
        {
            if (!string.IsNullOrEmpty(s_SerialDigits)) return;

            string seed = SystemInfo.deviceUniqueIdentifier;
            if (string.IsNullOrEmpty(seed) || seed == SystemInfo.unsupportedIdentifier)
                seed = SystemInfo.deviceName + "|" + SystemInfo.graphicsDeviceID + "|" + Environment.MachineName;

            s_SerialDigits = DigitsFromSeed(seed, 20);
            s_SerialDisplay = FormatSerialDisplay(s_SerialDigits);
        }

        static string DigitsFromSeed(string seed, int count)
        {
            unchecked
            {
                uint h = 2166136261u;
                for (int i = 0; i < seed.Length; i++)
                {
                    h ^= seed[i];
                    h *= 16777619u;
                }

                var sb = new StringBuilder(count);
                uint x = h ^ 0xA5A5A5A5u;
                while (sb.Length < count)
                {
                    x = x * 1664525u + 1013904223u;
                    sb.Append((x % 10u).ToString());
                }
                return sb.ToString(0, count);
            }
        }

        static bool ValidateLicenseFile()
        {
            string expected = ExpectedKey();
            foreach (var path in CandidateKeyPaths())
            {
                try
                {
                    if (!File.Exists(path)) continue;
                    string raw = File.ReadAllText(path).Trim();
                    if (string.IsNullOrEmpty(raw)) continue;
                    // First non-empty line.
                    using (var reader = new StringReader(raw))
                    {
                        string line;
                        while ((line = reader.ReadLine()) != null)
                        {
                            line = line.Trim();
                            if (line.Length == 0 || line.StartsWith("#", StringComparison.Ordinal))
                                continue;
                            string key = NormalizeKey(line);
                            if (string.Equals(key, expected, StringComparison.Ordinal))
                            {
                                Debug.Log($"[License] Valid key loaded from {path}");
                                return true;
                            }
                            Debug.LogWarning($"[License] Key mismatch in {path}");
                            return false;
                        }
                    }
                }
                catch (Exception e)
                {
                    Debug.LogWarning($"[License] Failed reading {path}: {e.Message}");
                }
            }
            return false;
        }

        public static string[] CandidateKeyPaths()
        {
            var list = new System.Collections.Generic.List<string>(4);
            try
            {
                // Built player: next to the .exe (parent of *_Data).
                var dataParent = Directory.GetParent(Application.dataPath);
                if (dataParent != null)
                    list.Add(Path.Combine(dataParent.FullName, KeyFileName));
            }
            catch { /* ignore */ }

            list.Add(Path.Combine(Application.streamingAssetsPath, KeyFileName));
            list.Add(Path.Combine(Application.persistentDataPath, KeyFileName));

#if UNITY_EDITOR
            // Project root (sibling of Assets) for easy Editor testing.
            try
            {
                var projectRoot = Directory.GetParent(Application.dataPath);
                if (projectRoot != null)
                    list.Add(Path.Combine(projectRoot.FullName, KeyFileName));
            }
            catch { /* ignore */ }
#endif
            return list.ToArray();
        }
    }
}
