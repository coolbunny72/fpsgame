using System;
using System.Collections.Generic;
using UnityEngine;

namespace FPSGame
{
    [Serializable]
    public class MuzzleSoundEntry
    {
        [Tooltip("Matches muzzleFlashPrefab.name (e.g. FX_Handgun01_Muzzle).")]
        public string muzzleType = "";
        public AudioClip fireClip;
        public AudioClip impactClip;
    }

    /// <summary>
    /// Per-muzzle fire + impact clips. Edited via FPSGame → Muzzle Sounds.
    /// </summary>
    [CreateAssetMenu(fileName = "MuzzleSoundCatalog", menuName = "FPSGame/Muzzle Sound Catalog")]
    public class MuzzleSoundCatalog : ScriptableObject
    {
        public const string ResourcesPath = "MuzzleSoundCatalog";

        public List<MuzzleSoundEntry> entries = new List<MuzzleSoundEntry>();

        static MuzzleSoundCatalog s_Cached;

        public static MuzzleSoundCatalog Current
        {
            get
            {
                if (s_Cached == null)
                    s_Cached = Resources.Load<MuzzleSoundCatalog>(ResourcesPath);
                return s_Cached;
            }
        }

        public static void InvalidateCache() => s_Cached = null;

        public MuzzleSoundEntry Find(string muzzleType)
        {
            if (string.IsNullOrEmpty(muzzleType) || entries == null) return null;
            for (int i = 0; i < entries.Count; i++)
            {
                var entry = entries[i];
                if (entry != null
                    && !string.IsNullOrEmpty(entry.muzzleType)
                    && string.Equals(entry.muzzleType, muzzleType, StringComparison.OrdinalIgnoreCase))
                    return entry;
            }
            return null;
        }

        public AudioClip GetFireClip(string muzzleType)
        {
            var entry = Find(muzzleType);
            return entry != null ? entry.fireClip : null;
        }

        public AudioClip GetImpactClip(string muzzleType)
        {
            var entry = Find(muzzleType);
            return entry != null ? entry.impactClip : null;
        }

        public MuzzleSoundEntry GetOrCreate(string muzzleType)
        {
            var existing = Find(muzzleType);
            if (existing != null) return existing;
            var created = new MuzzleSoundEntry { muzzleType = muzzleType };
            if (entries == null) entries = new List<MuzzleSoundEntry>();
            entries.Add(created);
            return created;
        }
    }
}
