using System.Collections.Generic;
using UnityEngine;

namespace FPSGame
{
    public enum BackgroundMusicContext
    {
        MainMenu,
        Round
    }

    /// <summary>
    /// Separate track pools for main menu vs round scenes. Edited via FPSGame → Background Music.
    /// Empty pools simply play nothing — clips are assigned in the editor, never generated.
    /// </summary>
    [CreateAssetMenu(fileName = "BackgroundMusicCatalog", menuName = "FPSGame/Background Music Catalog")]
    public class BackgroundMusicCatalog : ScriptableObject
    {
        public const string ResourcesPath = "BackgroundMusicCatalog";

        [Tooltip("Tracks for the main menu. One is chosen at random each time the menu opens.")]
        public List<AudioClip> mainMenuTracks = new List<AudioClip>();

        [Range(0f, 1f)]
        public float mainMenuVolume = 0.125f;

        [Tooltip("Tracks for round / combat scenes. One is chosen at random each round start.")]
        public List<AudioClip> roundTracks = new List<AudioClip>();

        [Range(0f, 1f)]
        public float roundVolume = 0.2f;

        static BackgroundMusicCatalog s_Cached;

        public static BackgroundMusicCatalog Current
        {
            get
            {
                if (s_Cached == null)
                    s_Cached = Resources.Load<BackgroundMusicCatalog>(ResourcesPath);
                return s_Cached;
            }
        }

        public static void InvalidateCache() => s_Cached = null;

        public IList<AudioClip> TracksFor(BackgroundMusicContext context)
            => context == BackgroundMusicContext.MainMenu ? mainMenuTracks : roundTracks;

        public float VolumeFor(BackgroundMusicContext context)
            => context == BackgroundMusicContext.MainMenu ? mainMenuVolume : roundVolume;

        /// <summary>Picks a random non-null clip from the pool, or null if the pool is empty.</summary>
        public AudioClip PickRandom(BackgroundMusicContext context)
        {
            var tracks = TracksFor(context);
            if (tracks == null || tracks.Count == 0) return null;

            int valid = 0;
            for (int i = 0; i < tracks.Count; i++)
                if (tracks[i] != null) valid++;
            if (valid == 0) return null;

            int pick = Random.Range(0, valid);
            for (int i = 0; i < tracks.Count; i++)
            {
                if (tracks[i] == null) continue;
                if (pick == 0) return tracks[i];
                pick--;
            }
            return null;
        }
    }
}
