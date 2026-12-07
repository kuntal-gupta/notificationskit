using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace NotificationsKit
{
    /// <summary>
    /// Local notifications for the game: permission, scheduling by id, daily and comeback reminders,
    /// quiet hours, a player on/off switch, and the notification that opened the game.
    /// Every call is safe at any time: the kit starts itself on first use, and does nothing on platforms
    /// without notifications.
    /// </summary>
    public static class Notifications
    {
        internal const string EnabledKey       = "NotificationsKit.Enabled";
        internal const string PermissionKey    = "NotificationsKit.PermissionAnswer";
        internal const string ComebackIdsKey   = "NotificationsKit.ComebackIds";

        // ── Events ─────────────────────────────────────────────────────────────
        /// <summary>The player tapped a notification to open the game or return to it.</summary>
        public static event Action<NotificationInfo> OnNotificationOpened;

        /// <summary>A notification fired while the game was open.</summary>
        public static event Action<NotificationInfo> OnNotificationReceived;

        /// <summary>The permission changed after a request.</summary>
        public static event Action<NotificationPermission> OnPermissionChanged;

        /// <summary><see cref="Enabled"/> changed. Turning it back on is the time to schedule your own notifications again.</summary>
        public static event Action<bool> OnEnabledChanged;

        // ── State ──────────────────────────────────────────────────────────────
        private static INotificationPlatform    _platform;
        private static NotificationsKitSettings _settings;
        private static IKeyValueStore           _store;
        private static Func<DateTime>           _clock;
        private static System.Random            _random;
        private static bool                     _requesting;
        private static string                   _lastOpenedKey;
        private static readonly List<Action<NotificationPermission>> PermissionCallbacks = new List<Action<NotificationPermission>>();

        /// <summary>True once the kit has started.</summary>
        public static bool IsInitialized => _platform != null;

        /// <summary>"Android", "iOS", "Editor (simulated)" or "None".</summary>
        public static string PlatformName => Platform.Name;

        /// <summary>The notification that opened the game or brought it back, if any. See <see cref="TryConsumeLaunchNotification"/>.</summary>
        public static NotificationInfo LaunchNotification { get; private set; }

        internal static INotificationPlatform Platform { get { Initialize(); return _platform; } }
        private static NotificationsKitSettings Settings => _settings != null ? _settings : _settings = NotificationsKitSettings.Instance;
        private static DateTime Now => _clock != null ? _clock() : DateTime.Now;

        // ── Start-up ───────────────────────────────────────────────────────────
        /// <summary>
        /// Starts the kit. Called for you by <see cref="NotificationsService"/> and by the first call to any
        /// other method; calling it again does nothing.
        /// </summary>
        public static void Initialize()
        {
            if (_platform != null) return;
            Start(CreatePlatform(), NotificationsKitSettings.Instance, new PlayerPrefsStore(), null, new System.Random());
        }

        private static INotificationPlatform CreatePlatform()
        {
#if UNITY_EDITOR
            return new EditorNotificationPlatform();
#elif NOTIFICATIONS_ENABLED && UNITY_ANDROID
            return new AndroidNotificationPlatform();
#elif NOTIFICATIONS_ENABLED && UNITY_IOS
            return new IosNotificationPlatform();
#else
#if (UNITY_ANDROID || UNITY_IOS)
            Debug.LogWarning(NotificationsKitSettings.LogPrefix +
                             "The Mobile Notifications package (com.unity.mobile.notifications) is not installed, so no notifications are sent.");
#endif
            return new NullNotificationPlatform();
#endif
        }

        /// <summary>Starts the kit with a given platform and storage. Used by <see cref="Initialize"/> and by tests.</summary>
        internal static void Start(INotificationPlatform platform, NotificationsKitSettings settings, IKeyValueStore store,
            Func<DateTime> clock, System.Random random)
        {
            _platform = platform;
            _settings = settings;
            _store    = store;
            _clock    = clock;
            _random   = random ?? new System.Random();

            _platform.Initialize(settings, OnPlatformReceived);
            NotificationsKitSettings.Log($"Started on {_platform.Name}. Enabled: {Enabled}, permission: {Permission}, quiet hours: {settings.QuietHours}.");

            CancelComebackReminders();
            if (Enabled) ScheduleDailyReminders();
            if (settings.requestPermissionOnStart && CanAskPermission) RequestPermission();
        }

        // ── Permission ─────────────────────────────────────────────────────────
        /// <summary>The current permission. Read it again after the player returns from the system settings.</summary>
        public static NotificationPermission Permission => Platform.Permission;

        /// <summary>
        /// True when <see cref="RequestPermission"/> would show the system dialog: the player has not been asked
        /// and has not said no. Use it to decide whether to show your own "Turn on reminders?" screen first.
        /// </summary>
        public static bool CanAskPermission =>
            PermissionPolicy.ShouldPrompt(Permission, (NotificationPermission)_store.GetInt(PermissionKey, 0));

        /// <summary>
        /// Shows the system permission dialog if the player has not answered it yet, then calls
        /// <paramref name="onDone"/> with the result. After a "no" it never shows the dialog again and calls
        /// back with <see cref="NotificationPermission.Denied"/> at once: offer <see cref="OpenSettings"/> instead.
        /// </summary>
        public static void RequestPermission(Action<NotificationPermission> onDone = null)
        {
            var current = Permission;
            if (!CanAskPermission)
            {
                NotificationsKitSettings.Log($"Permission not requested: it is {current}.");
                onDone?.Invoke(current);
                return;
            }

            if (onDone != null) PermissionCallbacks.Add(onDone);
            if (_requesting) return;
            _requesting = true;
            NotificationsKitSettings.Log("Asking for permission.");
            Run(RequestRoutine(), () =>
            {
                _requesting = false;
                var waiting = PermissionCallbacks.ToArray();
                PermissionCallbacks.Clear();
                foreach (var callback in waiting) Invoke(callback, Permission);
            });
        }

        private static IEnumerator RequestRoutine()
        {
            var routine = _platform.RequestPermission(Settings);
            while (true)
            {
                object current;
                try
                {
                    if (!routine.MoveNext()) break;
                    current = routine.Current;
                }
                catch (Exception exception)
                {
                    Debug.LogException(exception);
                    break;
                }
                yield return current;
            }

            _requesting = false;
            var result = _platform.Permission;
            if (result == NotificationPermission.Allowed || result == NotificationPermission.Denied)
            {
                _store.SetInt(PermissionKey, (int)result);
                _store.Save();
            }
            NotificationsKitSettings.Log($"Permission answer: {result}.");

            var callbacks = PermissionCallbacks.ToArray();
            PermissionCallbacks.Clear();
            foreach (var callback in callbacks) Invoke(callback, result);
            Invoke(OnPermissionChanged, result);
        }

        /// <summary>Opens the system settings page for the game's notifications, where a player who said no can turn them on.</summary>
        public static void OpenSettings() => Platform.OpenSettings();

        // ── Player switch ──────────────────────────────────────────────────────
        /// <summary>
        /// The player's own on/off switch, saved between sessions. Off cancels everything scheduled and makes
        /// every schedule call do nothing. On schedules the daily reminders from the settings again; schedule
        /// your own from <see cref="OnEnabledChanged"/>.
        /// </summary>
        public static bool Enabled
        {
            get
            {
                Initialize();
                return _store.GetInt(EnabledKey, Settings.enabledByDefault ? 1 : 0) == 1;
            }
            set
            {
                if (Enabled == value) return;
                _store.SetInt(EnabledKey, value ? 1 : 0);
                _store.Save();
                NotificationsKitSettings.Log("Notifications turned " + (value ? "on." : "off."));

                if (value)
                {
                    ScheduleDailyReminders();
                }
                else
                {
                    _platform.CancelAll();
                    _platform.ClearDelivered();
                    _store.SetString(ComebackIdsKey, "");
                }
                Invoke(OnEnabledChanged, value);
            }
        }

        // ── Scheduling ─────────────────────────────────────────────────────────
        /// <summary>
        /// Shows a notification after <paramref name="delay"/>. Scheduling an id again replaces the old one.
        /// Returns false when nothing was scheduled (notifications off, bad id, or no delay).
        /// </summary>
        public static bool ScheduleIn(string id, TimeSpan delay, string title, string body, NotificationOptions options = null)
        {
            if (!CanSchedule(id)) return false;
            var fire = ScheduleMath.OneOff(Now, delay, QuietFor(options));
            if (fire == null)
            {
                Debug.LogWarning(NotificationsKitSettings.LogPrefix + $"'{id}' not scheduled: the delay must be above zero.");
                return false;
            }
            return Send(id, fire.Value, false, title, body, options);
        }

        /// <summary>
        /// Shows a notification at a local date and time. Scheduling an id again replaces the old one.
        /// Returns false when nothing was scheduled (notifications off, bad id, or a time in the past).
        /// </summary>
        public static bool ScheduleAt(string id, DateTime localTime, string title, string body, NotificationOptions options = null)
        {
            if (!CanSchedule(id)) return false;
            if (localTime.Kind == DateTimeKind.Utc) localTime = localTime.ToLocalTime();
            var fire = ScheduleMath.OneOff(Now, localTime, QuietFor(options));
            if (fire == null)
            {
                Debug.LogWarning(NotificationsKitSettings.LogPrefix + $"'{id}' not scheduled: {localTime:yyyy-MM-dd HH:mm} is not in the future.");
                return false;
            }
            return Send(id, fire.Value, false, title, body, options);
        }

        /// <summary>
        /// Shows a notification every day at <paramref name="hour"/>:<paramref name="minute"/> local time,
        /// starting with the next one. A time inside quiet hours moves to their end. Scheduling an id again
        /// replaces the old one.
        /// </summary>
        public static bool ScheduleDaily(string id, int hour, int minute, string title, string body, NotificationOptions options = null)
        {
            if (!CanSchedule(id)) return false;
            if (hour < 0 || hour > 23 || minute < 0 || minute > 59)
            {
                Debug.LogWarning(NotificationsKitSettings.LogPrefix + $"'{id}' not scheduled: {hour}:{minute:00} is not a time of day.");
                return false;
            }
            return Send(id, ScheduleMath.NextDaily(Now, hour, minute, QuietFor(options)), true, title, body, options);
        }

        /// <summary>Schedules the Daily Reminders list from the settings. Runs at start and when the player turns notifications on.</summary>
        public static void ScheduleDailyReminders()
        {
            var reminders = Settings.dailyReminders;
            if (reminders == null) return;
            foreach (var reminder in reminders)
            {
                if (reminder == null || !NotificationIds.IsValid(reminder.id) || !TextPicker.HasAny(reminder.messages)) continue;
                var text = TextPicker.Pick(reminder.messages, _random);
                ScheduleDaily(reminder.id, reminder.hour, reminder.minute, text.title, text.body,
                    new NotificationOptions { Data = NullIfEmpty(reminder.data), ChannelId = NullIfEmpty(reminder.channelId) });
            }
        }

        /// <summary>Cancels a notification by id, and removes it from the shade if it was shown.</summary>
        public static void Cancel(string id)
        {
            if (!NotificationIds.IsValid(id)) return;
            Platform.Cancel(id);
            NotificationsKitSettings.Log($"Cancelled '{id}'.");
        }

        /// <summary>Cancels every scheduled notification of the game.</summary>
        public static void CancelAll()
        {
            Platform.CancelAll();
            _store.SetString(ComebackIdsKey, "");
            NotificationsKitSettings.Log("Cancelled all scheduled notifications.");
        }

        /// <summary>Removes the game's notifications from the notification shade.</summary>
        public static void ClearDelivered() => Platform.ClearDelivered();

        /// <summary>Sets the iOS app icon badge to 0. Does nothing on Android.</summary>
        public static void ResetBadge() => Platform.ResetBadge();

        /// <summary>
        /// Gives the notification that opened the game once, then forgets it, so a scene that reloads does not
        /// act on it twice. Use it in your first scene; <see cref="OnNotificationOpened"/> covers later returns.
        /// </summary>
        public static bool TryConsumeLaunchNotification(out NotificationInfo notification)
        {
            Initialize();
            notification       = LaunchNotification;
            LaunchNotification = null;
            return notification != null;
        }

        // ── App lifecycle (called by NotificationsService) ─────────────────────
        /// <summary>The game went to the background: schedule the comeback reminders.</summary>
        internal static void HandleBackground()
        {
            Initialize();
            var settings = Settings;
            if (!settings.comebackEnabled || !Enabled) return;
            if (Permission == NotificationPermission.Denied || Permission == NotificationPermission.Unsupported) return;

            CancelComebackReminders();
            var plan = ComebackPlanner.Plan(Now, settings.comebackReminders, settings.QuietHours, _random);
            var ids  = new List<string>();
            foreach (var reminder in plan)
            {
                if (Send(reminder.Id, reminder.FireTime, false, reminder.Title, reminder.Body,
                        new NotificationOptions { Data = reminder.Data, IgnoreQuietHours = true }))
                    ids.Add(reminder.Id);
            }
            _store.SetString(ComebackIdsKey, string.Join("\n", ids));
            _store.Save();
        }

        /// <summary>The game started or came back: cancel comeback reminders, tidy up, and look for a tapped notification.</summary>
        internal static void HandleForeground()
        {
            Initialize();
            CancelComebackReminders();
            if (Settings.clearDeliveredOnOpen) _platform.ClearDelivered();
            if (Settings.resetBadgeOnOpen)     _platform.ResetBadge();
            Run(_platform.CheckOpened(OnPlatformOpened));
        }

        private static void CancelComebackReminders()
        {
            var ids = new HashSet<string>();
            var saved = _store.GetString(ComebackIdsKey, "");
            if (!string.IsNullOrEmpty(saved))
                foreach (var id in saved.Split('\n'))
                    if (NotificationIds.IsValid(id)) ids.Add(id);
            if (Settings.comebackReminders != null)
                foreach (var reminder in Settings.comebackReminders)
                    if (reminder != null && NotificationIds.IsValid(reminder.id)) ids.Add(ComebackPlanner.NotificationId(reminder));

            foreach (var id in ids) _platform.Cancel(id);
            if (!string.IsNullOrEmpty(saved))
            {
                _store.SetString(ComebackIdsKey, "");
                _store.Save();
            }
        }

        // ── Internals ──────────────────────────────────────────────────────────
        private static bool CanSchedule(string id)
        {
            Initialize();
            if (!NotificationIds.IsValid(id))
            {
                Debug.LogError(NotificationsKitSettings.LogPrefix + "A notification needs an id.");
                return false;
            }
            if (!Enabled)
            {
                NotificationsKitSettings.Log($"'{id}' not scheduled: the player turned notifications off.");
                return false;
            }
            return true;
        }

        private static QuietHours QuietFor(NotificationOptions options) =>
            options != null && options.IgnoreQuietHours ? QuietHours.None : Settings.QuietHours;

        private static bool Send(string id, DateTime fireTime, bool daily, string title, string body, NotificationOptions options)
        {
            var settings = Settings;
            var notification = new PlatformNotification
            {
                Id               = id,
                Title            = title,
                Body             = body,
                Data             = options?.Data,
                ChannelId        = settings.ResolveChannel(options?.ChannelId),
                SmallIcon        = NullIfEmpty(settings.androidSmallIcon),
                LargeIcon        = NullIfEmpty(options?.LargeIcon) ?? NullIfEmpty(settings.androidLargeIcon),
                Badge            = options?.Badge ?? -1,
                ShowInForeground = settings.showWhileGameIsOpen,
                FireTime         = fireTime,
                RepeatDaily      = daily,
            };
            try
            {
                _platform.Schedule(notification);
            }
            catch (Exception exception)
            {
                Debug.LogError(NotificationsKitSettings.LogPrefix + $"Could not schedule '{id}': {exception.Message}");
                return false;
            }
            NotificationsKitSettings.Log($"Scheduled '{id}' for {fireTime:yyyy-MM-dd HH:mm}" + (daily ? ", every day." : "."));
            return true;
        }

        private static void OnPlatformReceived(NotificationInfo notification)
        {
            NotificationsKitSettings.Log("Received while open: " + notification);
            Invoke(OnNotificationReceived, notification);
        }

        private static void OnPlatformOpened(NotificationInfo notification, string key)
        {
            if (key == _lastOpenedKey) return;
            _lastOpenedKey     = key;
            LaunchNotification = notification;
            NotificationsKitSettings.Log("Opened by notification: " + notification);
            Invoke(OnNotificationOpened, notification);
        }

        /// <summary>
        /// Runs a routine on the NotificationsService (creating it when Auto Create Service is on), or right away
        /// when there is none and the routine does not need to wait. <paramref name="onAbandoned"/> runs when it had to stop early.
        /// </summary>
        private static void Run(IEnumerator routine, Action onAbandoned = null)
        {
            var runner = NotificationsService.Current;
            if (runner == null) runner = NotificationsService.CreateIfAllowed();
            if (runner != null && runner.isActiveAndEnabled)
            {
                runner.StartCoroutine(routine);
                return;
            }

            // No service (Edit Mode, tests, or Auto Create Service off with none in the game).
            for (var step = 0; step < 1000; step++)
                if (!routine.MoveNext()) return;
            Debug.LogWarning(NotificationsKitSettings.LogPrefix +
                             "No NotificationsService is running, so the kit could not wait for the system. " +
                             "Turn on Auto Create Service or add NotificationsService to your GameServices prefab.");
            onAbandoned?.Invoke();
        }

        private static void Invoke<T>(Action<T> handler, T value)
        {
            if (handler == null) return;
            foreach (var single in handler.GetInvocationList())
            {
                try { ((Action<T>)single)(value); }
                catch (Exception exception) { Debug.LogException(exception); }
            }
        }

        private static string NullIfEmpty(string value) => string.IsNullOrEmpty(value) ? null : value;

        // Supports Enter Play Mode without a domain reload.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        internal static void ResetStatics()
        {
            _platform              = null;
            _settings              = null;
            _store                 = null;
            _clock                 = null;
            _random                = null;
            _requesting            = false;
            _lastOpenedKey         = null;
            LaunchNotification     = null;
            PermissionCallbacks.Clear();
            OnNotificationOpened   = null;
            OnNotificationReceived = null;
            OnPermissionChanged    = null;
            OnEnabledChanged       = null;
        }
    }
}
