using System;
using System.Collections.Generic;
using UnityEngine;

namespace NotificationsKit
{
    /// <summary>How strongly an Android channel interrupts the player. Players can change it in the system settings.</summary>
    public enum ChannelImportance
    {
        /// <summary>Shows in the shade, no sound.</summary>
        Low = 2,
        /// <summary>Shows and makes a sound.</summary>
        Default = 3,
        /// <summary>Makes a sound and pops up on screen.</summary>
        High = 4,
    }

    /// <summary>An Android notification channel. Android 8 and newer show channels as separate switches in the app's settings.</summary>
    [Serializable]
    public class AndroidChannelConfig
    {
        [Tooltip("Never change it after release: Android keeps the player's choices per channel id.")]
        public string id = "default";
        [Tooltip("Shown in the app's notification settings.")]
        public string name = "Reminders";
        public string description = "Reminders to come back and play.";
        public ChannelImportance importance = ChannelImportance.Default;
        public bool showBadge = true;
        public bool vibrate = true;
    }

    /// <summary>The daily window when notifications must not fire.</summary>
    [Serializable]
    public class QuietHoursConfig
    {
        public bool enabled = true;
        [Range(0, 23)] public int startHour = 22;
        [Range(0, 59)] public int startMinute;
        [Range(0, 23)] public int endHour = 9;
        [Range(0, 59)] public int endMinute;

        public QuietHours ToQuietHours() => new QuietHours(startHour, startMinute, endHour, endMinute, enabled);
    }

    /// <summary>
    /// All Notifications Kit settings. One asset lives at Resources/NotificationsKit/NotificationsKitSettings,
    /// created by Tools → Notifications Kit → Setup Window. Without it the kit runs with these defaults.
    /// </summary>
    [CreateAssetMenu(fileName = "NotificationsKitSettings", menuName = "Notifications Kit/Settings")]
    public class NotificationsKitSettings : ScriptableObject
    {
        internal const string ResourcePath = "NotificationsKit/NotificationsKitSettings";
        internal const string LogPrefix    = "[NotificationsKit] ";

        [Header("General")]
        [Tooltip("Log every schedule, cancel and permission step to the Console.")]
        public bool enableVerboseLogs;

        [Tooltip("Create a NotificationsService object when the first scene loads if none exists. " +
                 "Turn off when you put NotificationsService on your own GameServices prefab.")]
        public bool autoCreateService = true;

        [Tooltip("Whether notifications are on for a new player. The player's own choice (Notifications.Enabled) is saved and wins.")]
        public bool enabledByDefault = true;

        [Tooltip("Show the system permission dialog when the game starts. Off is better: ask at a moment " +
                 "that makes sense to the player, for example after the first level.")]
        public bool requestPermissionOnStart;

        [Tooltip("Show notifications that fire while the game is open. Usually off: the player is already playing.")]
        public bool showWhileGameIsOpen;

        [Tooltip("Remove the game's notifications from the notification shade when the game opens or comes back.")]
        public bool clearDeliveredOnOpen = true;

        [Tooltip("Set the iOS app icon badge to 0 when the game opens or comes back.")]
        public bool resetBadgeOnOpen = true;

        [Header("Quiet Hours")]
        [Tooltip("Notifications that would fire in this window (local time) move to its end.")]
        public QuietHoursConfig quietHours = new QuietHoursConfig();

        [Header("Comeback Reminders")]
        [Tooltip("Schedule these when the game goes to the background and cancel them when the player returns.")]
        public bool comebackEnabled = true;
        public List<ComebackReminder> comebackReminders = DefaultComebackReminders();

        [Header("Daily Reminders")]
        [Tooltip("Scheduled at start and kept until cancelled. Scheduling one again replaces it.")]
        public List<DailyReminder> dailyReminders = new List<DailyReminder>();

        [Header("Android")]
        public List<AndroidChannelConfig> androidChannels = new List<AndroidChannelConfig> { new AndroidChannelConfig() };
        [Tooltip("Channel used when a notification names none.")]
        public string defaultChannelId = "default";
        [Tooltip("Small icon id from Project Settings → Mobile Notifications (a white shape on transparent). " +
                 "Empty uses the app icon, which Android shows as a plain square.")]
        public string androidSmallIcon = "";
        [Tooltip("Large icon id from Project Settings → Mobile Notifications. Empty shows none.")]
        public string androidLargeIcon = "";

        [Header("iOS")]
        [Tooltip("Ask to show alerts.")]
        public bool iosAlert = true;
        [Tooltip("Ask to set the app icon badge.")]
        public bool iosBadge = true;
        [Tooltip("Ask to play a sound.")]
        public bool iosSound = true;

        // ── Loading ────────────────────────────────────────────────────────────
        private static NotificationsKitSettings _instance;
        private static bool _warnedMissing;

        /// <summary>The settings asset, or built-in defaults when the project has none. Never null.</summary>
        public static NotificationsKitSettings Instance
        {
            get
            {
                if (_instance != null) return _instance;
                _instance = Resources.Load<NotificationsKitSettings>(ResourcePath);
                if (_instance != null) return _instance;

                if (!_warnedMissing)
                {
                    _warnedMissing = true;
                    Debug.LogWarning(LogPrefix + "No settings asset found, using defaults. " +
                                     "Open Tools → Notifications Kit → Setup Window to create one.");
                }
                _instance = CreateInstance<NotificationsKitSettings>();
                _instance.hideFlags = HideFlags.DontSave;
                return _instance;
            }
            internal set => _instance = value;
        }

        /// <summary>True when the settings came from the project's asset, not the built-in defaults.</summary>
        public static bool HasAsset => Resources.Load<NotificationsKitSettings>(ResourcePath) != null;

        // Supports Enter Play Mode without a domain reload.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _instance      = null;
            _warnedMissing = false;
        }

        /// <summary>Writes to the Console when Verbose Logs is on.</summary>
        public static void Log(string message)
        {
            if (Instance.enableVerboseLogs) Debug.Log(LogPrefix + message);
        }

        // ── Helpers ────────────────────────────────────────────────────────────
        public QuietHours QuietHours => quietHours != null ? quietHours.ToQuietHours() : QuietHours.None;

        /// <summary>The channel to use for <paramref name="channelId"/>: itself when it exists, otherwise the default.</summary>
        public string ResolveChannel(string channelId)
        {
            if (!string.IsNullOrEmpty(channelId) && HasChannel(channelId)) return channelId;
            if (HasChannel(defaultChannelId)) return defaultChannelId;
            return androidChannels != null && androidChannels.Count > 0 && androidChannels[0] != null
                ? androidChannels[0].id
                : AndroidFallbackChannelId;
        }

        /// <summary>Registered when the settings list no channel, so Android always has one.</summary>
        internal const string AndroidFallbackChannelId = "default";

        private bool HasChannel(string channelId)
        {
            if (androidChannels == null) return false;
            foreach (var channel in androidChannels)
                if (channel != null && channel.id == channelId) return true;
            return false;
        }

        /// <summary>Problems with the settings, in plain words. Empty when everything is fine.</summary>
        public List<string> Validate()
        {
            var problems = new List<string>();

            var ids = new HashSet<string>();
            foreach (var reminder in comebackReminders ?? new List<ComebackReminder>())
            {
                if (reminder == null) continue;
                var name = string.IsNullOrWhiteSpace(reminder.id) ? "(no id)" : reminder.id;
                if (!NotificationIds.IsValid(reminder.id)) problems.Add("A comeback reminder has no id.");
                else if (!ids.Add(ComebackPlanner.NotificationId(reminder))) problems.Add($"Comeback reminder id '{name}' is used twice.");
                if (reminder.delayHours <= 0f) problems.Add($"Comeback reminder '{name}' needs a delay above 0 hours.");
                if (!TextPicker.HasAny(reminder.messages)) problems.Add($"Comeback reminder '{name}' has no message.");
            }

            foreach (var reminder in dailyReminders ?? new List<DailyReminder>())
            {
                if (reminder == null) continue;
                var name = string.IsNullOrWhiteSpace(reminder.id) ? "(no id)" : reminder.id;
                if (!NotificationIds.IsValid(reminder.id)) problems.Add("A daily reminder has no id.");
                else if (!ids.Add(reminder.id)) problems.Add($"Reminder id '{name}' is used twice.");
                if (reminder.hour < 0 || reminder.hour > 23 || reminder.minute < 0 || reminder.minute > 59)
                    problems.Add($"Daily reminder '{name}' has a time that does not exist ({reminder.hour}:{reminder.minute:00}).");
                if (!TextPicker.HasAny(reminder.messages)) problems.Add($"Daily reminder '{name}' has no message.");
                if (QuietHours.IsQuiet(new DateTime(2000, 1, 1, Mathf.Clamp(reminder.hour, 0, 23), Mathf.Clamp(reminder.minute, 0, 59), 0)))
                    problems.Add($"Daily reminder '{name}' is inside quiet hours, so it fires at {quietHours.endHour:00}:{quietHours.endMinute:00} instead.");
            }

            var channelIds = new HashSet<string>();
            foreach (var channel in androidChannels ?? new List<AndroidChannelConfig>())
            {
                if (channel == null) continue;
                if (string.IsNullOrWhiteSpace(channel.id)) problems.Add("An Android channel has no id.");
                else if (!channelIds.Add(channel.id)) problems.Add($"Android channel id '{channel.id}' is used twice.");
                if (string.IsNullOrWhiteSpace(channel.name)) problems.Add($"Android channel '{channel.id}' has no name. Players see it in the system settings.");
            }
            if (!string.IsNullOrEmpty(defaultChannelId) && !channelIds.Contains(defaultChannelId))
                problems.Add($"Default channel '{defaultChannelId}' is not in the channel list.");

            if (quietHours != null && quietHours.enabled && !QuietHours.IsActive)
                problems.Add("Quiet hours start and end at the same time, so they do nothing.");

            return problems;
        }

        private static List<ComebackReminder> DefaultComebackReminders() => new List<ComebackReminder>
        {
            new ComebackReminder("day1", 24f,
                new NotificationText("Your puzzles miss you!", "A fresh challenge is waiting. Come back and play."),
                new NotificationText("Ready for a quick game?", "Take a short break with a new puzzle.")),
            new ComebackReminder("day3", 72f,
                new NotificationText("It's been a while", "New puzzles are ready for you.")),
            new ComebackReminder("day7", 168f,
                new NotificationText("We saved your progress", "Pick up right where you left off.")),
        };
    }
}
