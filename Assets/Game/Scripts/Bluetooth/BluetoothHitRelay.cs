using UnityEngine;

namespace FPSGame.Bluetooth
{
    /// <summary>
    /// Listens for player damage in combat scenes and fans a vibrate packet out to all connected suits.
    /// Auto-created when bluetooth is enabled; safe no-op otherwise.
    /// </summary>
    public class BluetoothHitRelay : MonoBehaviour
    {
        static BluetoothHitRelay s_Instance;
        PlayerController m_Player;
        bool m_Hooked;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Bootstrap()
        {
            if (!Application.isPlaying) return;
            if (GameConfig.Current == null || !GameConfig.Current.bluetooth) return;
            if (s_Instance != null) return;

            var go = new GameObject("BluetoothHitRelay");
            DontDestroyOnLoad(go);
            s_Instance = go.AddComponent<BluetoothHitRelay>();
        }

        void OnDestroy()
        {
            Unhook();
            if (s_Instance == this) s_Instance = null;
        }

        void Update()
        {
            if (GameConfig.Current == null || !GameConfig.Current.bluetooth) return;
            if (m_Hooked && m_Player != null) return;

            var player = ObjectFind.Any<PlayerController>();
            if (player == null || player.Health == null) return;
            Hook(player);
        }

        void Hook(PlayerController player)
        {
            Unhook();
            m_Player = player;
            m_Player.Health.Damaged += OnDamaged;
            m_Hooked = true;
        }

        void Unhook()
        {
            if (m_Player != null && m_Player.Health != null)
                m_Player.Health.Damaged -= OnDamaged;
            m_Player = null;
            m_Hooked = false;
        }

        void OnDamaged(Health health, float amount)
        {
            try
            {
                var mgr = BluetoothSuitManager.Instance ?? BluetoothSuitManager.Ensure();
                if (mgr == null) return;
                mgr.NotifyPlayerHit(amount, health != null ? health.Max : 100f);
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("[BluetoothSuit] Hit relay error: " + e.Message);
            }
        }
    }
}
