using System;
using System.Collections;

namespace NotificationsKit
{
    /// <summary>Everything a platform needs to schedule one notification.</summary>
    internal struct PlatformNotification
    {
        public string   Id;
        public string   Title;
        public string   Body;
        public string   Data;
        public string   ChannelId;
        public string   SmallIcon;
        public string   LargeIcon;
        public int      Badge;
        public bool     ShowInForeground;

        /// <summary>Local time of the first delivery.</summary>
        public DateTime FireTime;

        /// <summary>Repeat every day at the time of day of <see cref="FireTime"/>.</summary>
        public bool     RepeatDaily;
    }

    /// <summary>One notification system: Android, iOS, the Editor simulation, or none.</summary>
    internal interface INotificationPlatform
    {
        string Name { get; }

        /// <summary>Sets up channels and event hooks. <paramref name="onReceived"/> runs when a notification arrives while the game is open.</summary>
        void Initialize(NotificationsKitSettings settings, Action<NotificationInfo> onReceived);

        NotificationPermission Permission { get; }

        /// <summary>Shows the system dialog and finishes when the player answers. Read <see cref="Permission"/> afterwards.</summary>
        IEnumerator RequestPermission(NotificationsKitSettings settings);

        /// <summary>Schedules a notification, replacing any with the same id.</summary>
        void Schedule(PlatformNotification notification);

        /// <summary>Cancels a scheduled notification and removes it from the shade if it was shown.</summary>
        void Cancel(string id);

        void CancelAll();
        void ClearDelivered();
        void ResetBadge();
        void OpenSettings();

        /// <summary>
        /// Looks for the notification the player tapped to open or return to the game, and calls
        /// <paramref name="found"/> with it and a key that is the same each time the same tap is seen again.
        /// </summary>
        IEnumerator CheckOpened(Action<NotificationInfo, string> found);
    }

    /// <summary>Used where notifications do not exist (desktop builds, or a build without the Mobile Notifications package).</summary>
    internal sealed class NullNotificationPlatform : INotificationPlatform
    {
        public string Name => "None";
        public NotificationPermission Permission => NotificationPermission.Unsupported;

        public void Initialize(NotificationsKitSettings settings, Action<NotificationInfo> onReceived) { }
        public IEnumerator RequestPermission(NotificationsKitSettings settings) { yield break; }
        public void Schedule(PlatformNotification notification) { }
        public void Cancel(string id) { }
        public void CancelAll() { }
        public void ClearDelivered() { }
        public void ResetBadge() { }
        public void OpenSettings() { }
        public IEnumerator CheckOpened(Action<NotificationInfo, string> found) { yield break; }
    }
}
