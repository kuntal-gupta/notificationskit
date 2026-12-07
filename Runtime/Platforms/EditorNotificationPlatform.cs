using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace NotificationsKit
{
    /// <summary>
    /// Stands in for the device in the Editor and in tests: keeps the scheduled notifications in a list and
    /// logs what a device would do. The setup window shows the list in Play Mode and can simulate a tap.
    /// </summary>
    internal sealed class EditorNotificationPlatform : INotificationPlatform
    {
        private readonly Dictionary<string, PlatformNotification> _scheduled = new Dictionary<string, PlatformNotification>();
        private Action<NotificationInfo> _onReceived;
        private NotificationInfo _pendingTap;
        private int _tapCount;

        /// <summary>The answer the simulated permission dialog gives.</summary>
        public NotificationPermission AnswerToRequest = NotificationPermission.Allowed;

        public int Badge { get; private set; }
        public int RequestCount { get; private set; }

        public string Name => "Editor (simulated)";
        public NotificationPermission Permission { get; set; } = NotificationPermission.NotRequested;

        /// <summary>Scheduled notifications, earliest first.</summary>
        public List<PlatformNotification> Scheduled
        {
            get
            {
                var list = new List<PlatformNotification>(_scheduled.Values);
                list.Sort((a, b) => a.FireTime.CompareTo(b.FireTime));
                return list;
            }
        }

        public bool IsScheduled(string id) => _scheduled.ContainsKey(id);

        public bool TryGet(string id, out PlatformNotification notification) => _scheduled.TryGetValue(id, out notification);

        public void Initialize(NotificationsKitSettings settings, Action<NotificationInfo> onReceived) => _onReceived = onReceived;

        public IEnumerator RequestPermission(NotificationsKitSettings settings)
        {
            RequestCount++;
            Permission = AnswerToRequest;
            NotificationsKitSettings.Log($"(Editor) Permission dialog answered: {Permission}.");
            yield break;
        }

        public void Schedule(PlatformNotification notification)
        {
            _scheduled[notification.Id] = notification;
            if (notification.Badge >= 0) Badge = notification.Badge;
            NotificationsKitSettings.Log($"(Editor) Scheduled '{notification.Id}' for {notification.FireTime:yyyy-MM-dd HH:mm}" +
                                         (notification.RepeatDaily ? ", every day" : "") + $": {notification.Title}");
        }

        public void Cancel(string id) => _scheduled.Remove(id);
        public void CancelAll() => _scheduled.Clear();
        public void ClearDelivered() { }
        public void ResetBadge() => Badge = 0;

        public void OpenSettings() =>
            Debug.Log(NotificationsKitSettings.LogPrefix + "(Editor) A device would open the app's notification settings now.");

        public IEnumerator CheckOpened(Action<NotificationInfo, string> found)
        {
            if (_pendingTap != null)
            {
                var tap = _pendingTap;
                _pendingTap = null;
                found(tap, "editor-tap-" + _tapCount);
            }
            yield break;
        }

        /// <summary>Acts as if the player tapped this notification: the next return to the game reports it.</summary>
        public void SimulateTap(PlatformNotification notification)
        {
            _tapCount++;
            _pendingTap = new NotificationInfo(notification.Id, notification.Data, notification.Title, notification.Body);
            if (!notification.RepeatDaily) _scheduled.Remove(notification.Id);
        }

        /// <summary>Acts as if this notification fired while the game was open.</summary>
        public void SimulateReceived(PlatformNotification notification)
        {
            if (!notification.RepeatDaily) _scheduled.Remove(notification.Id);
            _onReceived?.Invoke(new NotificationInfo(notification.Id, notification.Data, notification.Title, notification.Body));
        }
    }
}
