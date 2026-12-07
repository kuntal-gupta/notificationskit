using System;
using NotificationsKit;
using UnityEngine;

namespace NotificationsKit.Samples
{
    /// <summary>
    /// Minimal integration: add this to an empty GameObject and press Play.
    /// Configure the kit first in Tools → Notifications Kit → Setup Window.
    /// The buttons are drawn with OnGUI only to keep the sample to one file; use your own UI in a game.
    /// </summary>
    public class NotificationsKitDemo : MonoBehaviour
    {
        private string _status = "Starting…";

        private void Start()
        {
            // The notification that opened the game, if any. Consume it once so a scene reload does not repeat it.
            if (Notifications.TryConsumeLaunchNotification(out var launch))
                HandleOpened(launch);

            // Taps that bring the game back from the background while it is running.
            Notifications.OnNotificationOpened   += HandleOpened;
            Notifications.OnNotificationReceived += n => _status = $"Received while playing: {n.Title}";
            Notifications.OnEnabledChanged       += on => { if (on) ScheduleMyReminders(); };

            ScheduleMyReminders();
            _status = $"Ready on {Notifications.PlatformName}. Permission: {Notifications.Permission}";
        }

        private void OnDestroy()
        {
            Notifications.OnNotificationOpened -= HandleOpened;
        }

        // Game-specific reminders. Scheduling the same id again replaces the old one, so this is safe to call often.
        private static void ScheduleMyReminders()
        {
            Notifications.ScheduleDaily("daily_puzzle", 19, 0, "Your daily puzzle is ready", "Solve it before midnight!",
                new NotificationOptions { Data = "open:daily" });
        }

        private void HandleOpened(NotificationInfo notification)
        {
            _status = $"Opened by '{notification.Id}' with data '{notification.Data}'";
            // For example: if (notification.Data == "open:daily") OpenDailyPuzzle();
        }

        // Ask at a moment that makes sense to the player, for example after the first win.
        private void AskForPermission()
        {
            if (!Notifications.CanAskPermission)
            {
                _status = Notifications.Permission == NotificationPermission.Denied
                    ? "Notifications are off. Open the settings to turn them on."
                    : $"No need to ask: {Notifications.Permission}";
                return;
            }
            Notifications.RequestPermission(result => _status = $"Permission: {result}");
        }

        private void OnGUI()
        {
            GUI.matrix = Matrix4x4.Scale(Vector3.one * Mathf.Max(1f, Screen.dpi / 160f));
            GUILayout.BeginArea(new Rect(16, 16, 320, 900));
            GUILayout.Label(_status);

            if (GUILayout.Button("Ask for permission"))
                AskForPermission();
            if (Notifications.Permission == NotificationPermission.Denied && GUILayout.Button("Open notification settings"))
                Notifications.OpenSettings();

            var enabled = GUILayout.Toggle(Notifications.Enabled, " Notifications on (player setting)");
            if (enabled != Notifications.Enabled) Notifications.Enabled = enabled;

            if (GUILayout.Button("Test in 10 seconds (close the app)"))
                Notifications.ScheduleIn("test", TimeSpan.FromSeconds(10), "Test notification", "Tap to open the game",
                    new NotificationOptions { Data = "test", IgnoreQuietHours = true });
            if (GUILayout.Button("Energy refill in 2 hours"))
                Notifications.ScheduleIn("energy_full", TimeSpan.FromHours(2), "Energy is full", "Come back and play!");
            if (GUILayout.Button("Cancel energy reminder"))
                Notifications.Cancel("energy_full");
            if (GUILayout.Button("Cancel all"))
                Notifications.CancelAll();

            GUILayout.EndArea();
        }
    }
}
