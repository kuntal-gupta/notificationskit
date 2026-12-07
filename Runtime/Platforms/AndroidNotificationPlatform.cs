// Compiled for Android builds and in the Editor (where the Android assembly also exists), so mistakes
// show up as Editor compile errors instead of only at build time. The Editor still uses the simulation.
#if NOTIFICATIONS_ENABLED && (UNITY_ANDROID || UNITY_EDITOR)
using System;
using System.Collections;
using System.Globalization;
using Unity.Notifications.Android;

namespace NotificationsKit
{
    internal sealed class AndroidNotificationPlatform : INotificationPlatform
    {
        public string Name => "Android";

        public void Initialize(NotificationsKitSettings settings, Action<NotificationInfo> onReceived)
        {
            if (!AndroidNotificationCenter.Initialize())
            {
                UnityEngine.Debug.LogWarning(NotificationsKitSettings.LogPrefix + "AndroidNotificationCenter could not start.");
                return;
            }

            var registered = 0;
            if (settings.androidChannels != null)
            {
                foreach (var config in settings.androidChannels)
                {
                    if (config == null || string.IsNullOrWhiteSpace(config.id)) continue;
                    AndroidNotificationCenter.RegisterNotificationChannel(ToChannel(config));
                    registered++;
                }
            }
            if (registered == 0)
                AndroidNotificationCenter.RegisterNotificationChannel(ToChannel(new AndroidChannelConfig
                    { id = NotificationsKitSettings.AndroidFallbackChannelId }));

            AndroidNotificationCenter.OnNotificationReceived += data => onReceived?.Invoke(ToInfo(data));
        }

        public NotificationPermission Permission => Map(AndroidNotificationCenter.UserPermissionToPost);

        public IEnumerator RequestPermission(NotificationsKitSettings settings)
        {
            // Before Android 13 this finishes at once with Allowed.
            var request = new PermissionRequest();
            while (request.Status == PermissionStatus.RequestPending) yield return null;
        }

        public void Schedule(PlatformNotification n)
        {
            var notification = new AndroidNotification(n.Title ?? "", n.Body ?? "", n.FireTime)
            {
                IntentData       = NotificationPayload.Encode(n.Id, n.Data),
                ShowInForeground = n.ShowInForeground,
                ShowTimestamp    = true,
                ShouldAutoCancel = true,
            };
            if (n.RepeatDaily)                         notification.RepeatInterval = TimeSpan.FromDays(1);
            if (!string.IsNullOrEmpty(n.SmallIcon))    notification.SmallIcon      = n.SmallIcon;
            if (!string.IsNullOrEmpty(n.LargeIcon))    notification.LargeIcon      = n.LargeIcon;
            if (n.Badge >= 0)                          notification.Number         = n.Badge;

            var id = NotificationIds.ToInt(n.Id);
            AndroidNotificationCenter.CancelScheduledNotification(id);
            AndroidNotificationCenter.SendNotificationWithExplicitID(notification, n.ChannelId, id);
        }

        public void Cancel(string id) => AndroidNotificationCenter.CancelNotification(NotificationIds.ToInt(id));
        public void CancelAll()       => AndroidNotificationCenter.CancelAllScheduledNotifications();
        public void ClearDelivered()  => AndroidNotificationCenter.CancelAllDisplayedNotifications();
        public void ResetBadge()      { }   // Android launchers count the notifications in the shade.
        public void OpenSettings()    => AndroidNotificationCenter.OpenNotificationSettings();

        public IEnumerator CheckOpened(Action<NotificationInfo, string> found)
        {
            var intent = AndroidNotificationCenter.GetLastNotificationIntent();
            if (intent != null)
            {
                // The activity keeps its intent while the game runs, so the same tap is seen on every return.
                var key = intent.Id.ToString(CultureInfo.InvariantCulture) + "|" +
                          intent.Notification.FireTime.Ticks.ToString(CultureInfo.InvariantCulture);
                found(ToInfo(intent), key);
            }
            yield break;
        }

        private static NotificationInfo ToInfo(AndroidNotificationIntentData data)
        {
            var notification = data.Notification;
            NotificationPayload.TryDecode(notification.IntentData, out var id, out var custom);
            return new NotificationInfo(id, custom, notification.Title, notification.Text);
        }

        private static AndroidNotificationChannel ToChannel(AndroidChannelConfig config) =>
            new AndroidNotificationChannel(config.id, string.IsNullOrWhiteSpace(config.name) ? config.id : config.name,
                config.description ?? "", (Importance)(int)config.importance)
            {
                CanShowBadge    = config.showBadge,
                EnableVibration = config.vibrate,
            };

        private static NotificationPermission Map(PermissionStatus status)
        {
            switch (status)
            {
                case PermissionStatus.NotRequested:   return NotificationPermission.NotRequested;
                case PermissionStatus.Allowed:        return NotificationPermission.Allowed;
                case PermissionStatus.RequestPending: return NotificationPermission.Pending;
                default:                              return NotificationPermission.Denied;
            }
        }
    }
}
#endif
