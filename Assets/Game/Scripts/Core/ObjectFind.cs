using UnityEngine;

namespace FPSGame
{
    /// <summary>
    /// Cross-Unity find helpers. Prefer these over FindObjectsByType / FindAnyObjectByType
    /// overloads that differ between 6000.3 and newer editors.
    /// </summary>
    public static class ObjectFind
    {
        public static T[] All<T>(bool includeInactive = false) where T : Object
        {
#pragma warning disable CS0618 // FindObjectsOfType is obsolete on newer Unity but works across versions.
            return Object.FindObjectsOfType<T>(includeInactive);
#pragma warning restore CS0618
        }

        public static T Any<T>(bool includeInactive = false) where T : Object
        {
            var all = All<T>(includeInactive);
            return all != null && all.Length > 0 ? all[0] : null;
        }
    }
}
