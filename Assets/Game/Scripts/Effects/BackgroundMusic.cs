using UnityEngine;

namespace FPSGame
{
    /// <summary>
    /// Persistent BGM player. Switches between main-menu and round pools from
    /// <see cref="BackgroundMusicCatalog"/>, picking a random clip each time the context changes
    /// or a new round/menu starts.
    /// </summary>
    public class BackgroundMusic : MonoBehaviour
    {
        static BackgroundMusic s_Instance;

        AudioSource m_Source;

        public static BackgroundMusic Ensure()
        {
            if (s_Instance != null) return s_Instance;

            var existing = ObjectFind.Any<BackgroundMusic>(includeInactive: true);
            if (existing != null)
            {
                s_Instance = existing;
                return s_Instance;
            }

            var go = new GameObject("BackgroundMusic");
            DontDestroyOnLoad(go);
            s_Instance = go.AddComponent<BackgroundMusic>();
            return s_Instance;
        }

        /// <summary>
        /// Starts (or restarts) music for the given context. Always re-rolls a random clip
        /// from that pool so each menu visit / round load can sound different.
        /// </summary>
        public static void Play(BackgroundMusicContext context)
        {
            Ensure().PlayContext(context);
        }

        public static void Stop()
        {
            if (s_Instance == null) return;
            s_Instance.StopInternal();
        }

        void Awake()
        {
            if (s_Instance != null && s_Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            s_Instance = this;
            DontDestroyOnLoad(gameObject);

            m_Source = GetComponent<AudioSource>();
            if (m_Source == null)
                m_Source = gameObject.AddComponent<AudioSource>();
            m_Source.playOnAwake = false;
            m_Source.loop = true;
            m_Source.spatialBlend = 0f;
            m_Source.mute = false;
        }

        void OnDestroy()
        {
            if (s_Instance == this) s_Instance = null;
        }

        void PlayContext(BackgroundMusicContext context)
        {
            var catalog = BackgroundMusicCatalog.Current;
            if (catalog == null)
            {
                StopInternal();
                return;
            }

            var clip = catalog.PickRandom(context);
            float volume = catalog.VolumeFor(context);

            if (clip == null)
            {
                StopInternal();
                return;
            }

            // Always re-roll / restart so each menu visit or round load can pick a different track.
            m_Source.Stop();
            m_Source.clip = clip;
            m_Source.volume = volume;
            m_Source.loop = true;
            m_Source.Play();
        }

        void StopInternal()
        {
            if (m_Source == null) return;
            m_Source.Stop();
            m_Source.clip = null;
        }
    }
}
