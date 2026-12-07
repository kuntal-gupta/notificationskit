using UnityEngine;

namespace NotificationsKit
{
    /// <summary>
    /// Tells the kit when the game starts, goes to the background and comes back, which drives comeback
    /// reminders and the "opened by notification" check, and runs the kit's waits (permission dialog, iOS queries).
    /// <para>
    /// Put it on your GameServices prefab (and turn off Auto Create Service in the settings), or leave Auto
    /// Create Service on and the kit adds one when the first scene loads. A second copy removes itself.
    /// </para>
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("Notifications Kit/Notifications Service")]
    public sealed class NotificationsService : MonoBehaviour
    {
        /// <summary>The running service, or null when there is none yet.</summary>
        public static NotificationsService Current { get; private set; }

        private bool _inBackground;

        private void Awake()
        {
            if (Current != null && Current != this)
            {
                NotificationsKitSettings.Log("A second NotificationsService was removed.");
                Destroy(this);
                return;
            }
            Current = this;
            if (transform.parent == null) DontDestroyOnLoad(gameObject);
        }

        private void Start()
        {
            Notifications.Initialize();
            Notifications.HandleForeground();
        }

        private void OnApplicationPause(bool paused)
        {
            if (Current != this) return;
            if (paused) GoToBackground();
            else        ComeBack();
        }

        private void OnApplicationQuit()
        {
            if (Current == this) GoToBackground();
        }

        private void OnDestroy()
        {
            if (Current == this) Current = null;
        }

        private void GoToBackground()
        {
            if (_inBackground) return;
            _inBackground = true;
            Notifications.HandleBackground();
        }

        private void ComeBack()
        {
            if (!_inBackground) return;
            _inBackground = false;
            Notifications.HandleForeground();
        }

        /// <summary>Plays the background and return steps in the Editor, where the app never pauses. Used by the setup window.</summary>
        internal void SimulateBackground(bool background)
        {
            if (background) GoToBackground();
            else            ComeBack();
        }

        internal static bool InBackground => Current != null && Current._inBackground;

        // ── Auto create ────────────────────────────────────────────────────────
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoCreate() => CreateIfAllowed();

        /// <summary>Adds a service object when none exists, the game is playing and Auto Create Service is on.</summary>
        internal static NotificationsService CreateIfAllowed()
        {
            if (Current != null) return Current;
            if (!Application.isPlaying || !NotificationsKitSettings.Instance.autoCreateService) return null;

            var existing = FindAnyObjectByType<NotificationsService>();
            if (existing != null) return existing;

            var go = new GameObject("[NotificationsService]");
            return go.AddComponent<NotificationsService>();   // Awake sets Current and keeps it across scenes
        }

        // Supports Enter Play Mode without a domain reload.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Current = null;
    }
}
