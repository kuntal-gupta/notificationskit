// Compiled for iOS builds and in the Editor (where the iOS assembly also exists), so mistakes show up as
// Editor compile errors instead of only at build time. The Editor still uses the simulation.
#if NOTIFICATIONS_ENABLED && (UNITY_IOS || UNITY_EDITOR)
using System;
using System.Collections;
using Unity.Notifications.iOS;

namespace NotificationsKit
{
    internal sealed class IosNotificationPlatform : INotificationPlatform
    {
        public string Name => "iOS";

        public void Initialize(NotificationsKitSettings settings, Action<NotificationInfo> onReceived)
        {
            iOSNotificationCenter.OnNotificationReceived += n => onReceived?.Invoke(ToInfo(n));
        }

        public NotificationPermission Permission
        {
            get
            {
                switch (iOSNotificationCenter.GetNotificationSettings().AuthorizationStatus)
                {
                    case AuthorizationStatus.NotDetermined: return NotificationPermission.NotRequested;
                    case AuthorizationStatus.Denied:        return NotificationPermission.Denied;
                    default:                                return NotificationPermission.Allowed;   // authorized, provisional, ephemeral
                }
            }
        }

        public IEnumerator RequestPermission(NotificationsKitSettings settings)
        {
            var options = (AuthorizationOption)0;
            if (settings.iosAlert) options |= AuthorizationOption.Alert;
            if (settings.iosBadge) options |= AuthorizationOption.Badge;
            if (settings.iosSound) options |= AuthorizationOption.Sound;
            if (options == 0)      options  = AuthorizationOption.Alert;

            using (var request = new AuthorizationRequest(options, false))
            {
                while (!request.IsFinished) yield return null;
                if (!string.IsNullOrEmpty(request.Error))
                    UnityEngine.Debug.LogWarning(NotificationsKitSettings.LogPrefix + "Authorization request failed: " + request.Error);
            }
        }

        public void Schedule(PlatformNotification n)
        {
            var notification = new iOSNotification(n.Id)
            {
                Title            = n.Title ?? "",
                Body             = n.Body ?? "",
                Data             = n.Data,
                ShowInForeground = n.ShowInForeground,
                ForegroundPresentationOption = PresentationOption.Alert | PresentationOption.Sound,
            };
            if (n.Badge >= 0) notification.Badge = n.Badge;

            if (n.RepeatDaily)
            {
                notification.Trigger = new iOSNotificationCalendarTrigger
                {
                    Hour    = n.FireTime.Hour,
                    Minute  = n.FireTime.Minute,
                    Repeats = true,
                };
            }
            else
            {
                var wait = n.FireTime - DateTime.Now;
                if (wait < TimeSpan.FromSeconds(1)) wait = TimeSpan.FromSeconds(1);   // iOS needs a positive interval
                notification.Trigger = new iOSNotificationTimeIntervalTrigger { TimeInterval = wait, Repeats = false };
            }

            iOSNotificationCenter.RemoveScheduledNotification(n.Id);
            iOSNotificationCenter.ScheduleNotification(notification);
        }

        public void Cancel(string id)
        {
            iOSNotificationCenter.RemoveScheduledNotification(id);
            iOSNotificationCenter.RemoveDeliveredNotification(id);
        }

        public void CancelAll()      => iOSNotificationCenter.RemoveAllScheduledNotifications();
        public void ClearDelivered() => iOSNotificationCenter.RemoveAllDeliveredNotifications();
        public void ResetBadge()     => iOSNotificationCenter.ApplicationBadge = 0;
        public void OpenSettings()   => iOSNotificationCenter.OpenNotificationSettings();

        public IEnumerator CheckOpened(Action<NotificationInfo, string> found)
        {
            var query = iOSNotificationCenter.QueryLastRespondedNotification();
            yield return query;
            if (query.State != QueryLastRespondedNotificationState.HaveRespondedNotification) yield break;

            var notification = query.Notification;
            if (notification == null) yield break;
            // iOS keeps returning the last tapped notification, so the same tap is seen on every return.
            found(ToInfo(notification), notification.Identifier + "|" + notification.Data);
        }

        private static NotificationInfo ToInfo(iOSNotification n) =>
            new NotificationInfo(n.Identifier, string.IsNullOrEmpty(n.Data) ? null : n.Data, n.Title, n.Body);
    }
}
#endif
