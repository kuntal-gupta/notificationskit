using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace NotificationsKit.Tests
{
    /// <summary>The public API against the Editor simulation, with a fixed clock and in-memory storage.</summary>
    public class NotificationsTests
    {
        private static readonly DateTime Now = new DateTime(2026, 3, 10, 14, 0, 0);

        private NotificationsKitSettings _settings;
        private EditorNotificationPlatform _platform;
        private MemoryStore _store;

        [SetUp]
        public void SetUp()
        {
            Notifications.ResetStatics();
            _settings = ScriptableObject.CreateInstance<NotificationsKitSettings>();
            _settings.quietHours = new QuietHoursConfig { enabled = true, startHour = 22, endHour = 8 };
            NotificationsKitSettings.Instance = _settings;
            _platform = new EditorNotificationPlatform();
            _store    = new MemoryStore();
        }

        [TearDown]
        public void TearDown()
        {
            Notifications.ResetStatics();
            NotificationsKitSettings.Instance = null;
            UnityEngine.Object.DestroyImmediate(_settings);
        }

        private void Start() => Notifications.Start(_platform, _settings, _store, () => Now, new System.Random(3));

        [Test]
        public void ScheduleIn_UsesDelayAndCarriesData()
        {
            Start();
            Assert.IsTrue(Notifications.ScheduleIn("energy", TimeSpan.FromHours(2), "Energy full", "Play now",
                new NotificationOptions { Data = "energy" }));
            Assert.IsTrue(_platform.TryGet("energy", out var n));
            Assert.AreEqual(Now.AddHours(2), n.FireTime);
            Assert.AreEqual("energy", n.Data);
            Assert.AreEqual("default", n.ChannelId);
            Assert.IsFalse(n.RepeatDaily);
        }

        [Test]
        public void ScheduleAgain_ReplacesTheOldOne()
        {
            Start();
            Notifications.ScheduleIn("chest", TimeSpan.FromHours(1), "Old", "");
            Notifications.ScheduleIn("chest", TimeSpan.FromHours(3), "New", "");
            Assert.AreEqual(1, _platform.Scheduled.Count);
            Assert.IsTrue(_platform.TryGet("chest", out var n));
            Assert.AreEqual("New", n.Title);
            Assert.AreEqual(Now.AddHours(3), n.FireTime);
        }

        [Test]
        public void QuietHoursMoveNotifications_UnlessIgnored()
        {
            Start();
            Notifications.ScheduleIn("late", TimeSpan.FromHours(9), "Late", "");   // 23:00
            Notifications.ScheduleIn("forced", TimeSpan.FromHours(9), "Forced", "", new NotificationOptions { IgnoreQuietHours = true });
            _platform.TryGet("late", out var late);
            _platform.TryGet("forced", out var forced);
            Assert.AreEqual(new DateTime(2026, 3, 11, 8, 0, 0), late.FireTime);
            Assert.AreEqual(Now.AddHours(9), forced.FireTime);
        }

        [Test]
        public void ScheduleDaily_RepeatsFromNextOccurrence()
        {
            Start();
            Assert.IsTrue(Notifications.ScheduleDaily("bonus", 9, 30, "Daily bonus", ""));
            _platform.TryGet("bonus", out var n);
            Assert.IsTrue(n.RepeatDaily);
            Assert.AreEqual(new DateTime(2026, 3, 11, 9, 30, 0), n.FireTime);
            Assert.IsFalse(Notifications.ScheduleDaily("bad", 25, 0, "", ""));
        }

        [Test]
        public void ScheduleAt_PastTimeIsRejected()
        {
            Start();
            UnityEngine.TestTools.LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("not in the future"));
            Assert.IsFalse(Notifications.ScheduleAt("old", Now.AddMinutes(-5), "", ""));
            Assert.AreEqual(0, _platform.Scheduled.Count);
        }

        [Test]
        public void UnknownChannelFallsBackToDefault()
        {
            Start();
            Notifications.ScheduleIn("x", TimeSpan.FromHours(1), "x", "", new NotificationOptions { ChannelId = "nope" });
            _platform.TryGet("x", out var n);
            Assert.AreEqual("default", n.ChannelId);
        }

        [Test]
        public void TurningOff_CancelsAndBlocksScheduling_AndIsSaved()
        {
            Start();
            var changes = new List<bool>();
            Notifications.OnEnabledChanged += changes.Add;
            Notifications.ScheduleIn("a", TimeSpan.FromHours(1), "A", "");

            Notifications.Enabled = false;
            Assert.AreEqual(0, _platform.Scheduled.Count);
            Assert.IsFalse(Notifications.ScheduleIn("b", TimeSpan.FromHours(1), "B", ""));
            Assert.AreEqual(0, _store.GetInt(Notifications.EnabledKey, 1));
            CollectionAssert.AreEqual(new[] { false }, changes);

            Notifications.Enabled = true;
            Assert.IsTrue(Notifications.ScheduleIn("b", TimeSpan.FromHours(1), "B", ""));
        }

        [Test]
        public void SavedPlayerChoiceWinsOverDefault()
        {
            _store.SetInt(Notifications.EnabledKey, 0);
            Start();
            Assert.IsFalse(Notifications.Enabled);
        }

        [Test]
        public void DailyRemindersFromSettingsAreScheduledAtStart()
        {
            _settings.dailyReminders.Add(new DailyReminder
            {
                id = "evening", hour = 19, minute = 0, data = "daily",
                messages = new List<NotificationText> { new NotificationText("Evening puzzle", "Ready!") },
            });
            Start();
            Assert.IsTrue(_platform.TryGet("evening", out var n));
            Assert.AreEqual(new DateTime(2026, 3, 10, 19, 0, 0), n.FireTime);
            Assert.AreEqual("daily", n.Data);
        }

        [Test]
        public void ComebackReminders_ScheduledInBackground_CancelledOnReturn()
        {
            Start();
            _platform.Permission = NotificationPermission.Allowed;

            Notifications.HandleBackground();
            Assert.IsTrue(_platform.IsScheduled("comeback.day1"));
            Assert.IsTrue(_platform.IsScheduled("comeback.day3"));
            Assert.IsTrue(_platform.IsScheduled("comeback.day7"));
            _platform.TryGet("comeback.day1", out var day1);
            Assert.AreEqual(Now.AddDays(1), day1.FireTime);

            Notifications.HandleForeground();
            Assert.AreEqual(0, _platform.Scheduled.Count);
        }

        [Test]
        public void ComebackReminders_SkippedWhenDenied()
        {
            Start();
            _platform.Permission = NotificationPermission.Denied;
            Notifications.HandleBackground();
            Assert.AreEqual(0, _platform.Scheduled.Count);
        }

        [Test]
        public void ComebackReminders_OldIdsAreCancelledAfterSettingsChange()
        {
            Start();
            _platform.Permission = NotificationPermission.Allowed;
            Notifications.HandleBackground();
            _settings.comebackReminders.Clear();   // a game update removed them
            Notifications.HandleForeground();
            Assert.AreEqual(0, _platform.Scheduled.Count);
        }

        [Test]
        public void RequestPermission_AsksOnce_NeverAgainAfterDenial()
        {
            Start();
            _platform.AnswerToRequest = NotificationPermission.Denied;
            NotificationPermission? first = null, second = null;

            Assert.IsTrue(Notifications.CanAskPermission);
            Notifications.RequestPermission(p => first = p);
            Assert.AreEqual(NotificationPermission.Denied, first);

            _platform.Permission = NotificationPermission.NotRequested;   // e.g. the system forgot
            Assert.IsFalse(Notifications.CanAskPermission);
            Notifications.RequestPermission(p => second = p);
            Assert.AreEqual(1, _platform.RequestCount);
            Assert.AreEqual(NotificationPermission.NotRequested, second);
        }

        [Test]
        public void RequestPermission_RaisesEventWhenAllowed()
        {
            Start();
            NotificationPermission? changed = null;
            Notifications.OnPermissionChanged += p => changed = p;
            Notifications.RequestPermission();
            Assert.AreEqual(NotificationPermission.Allowed, changed);
            Assert.IsFalse(Notifications.CanAskPermission);
        }

        [Test]
        public void RequestPermissionOnStart_AsksWhenSet()
        {
            _settings.requestPermissionOnStart = true;
            Start();
            Assert.AreEqual(1, _platform.RequestCount);
        }

        [Test]
        public void OpenedNotification_ReportedOnceAndConsumable()
        {
            Start();
            Notifications.ScheduleIn("reward", TimeSpan.FromHours(1), "Reward", "", new NotificationOptions { Data = "gems:5" });
            _platform.TryGet("reward", out var n);
            var opened = new List<NotificationInfo>();
            Notifications.OnNotificationOpened += opened.Add;

            _platform.SimulateTap(n);
            Notifications.HandleForeground();
            Notifications.HandleForeground();   // same tap seen again

            Assert.AreEqual(1, opened.Count);
            Assert.AreEqual("reward", opened[0].Id);
            Assert.AreEqual("gems:5", opened[0].Data);
            Assert.IsTrue(Notifications.TryConsumeLaunchNotification(out var launch));
            Assert.AreEqual("reward", launch.Id);
            Assert.IsFalse(Notifications.TryConsumeLaunchNotification(out _));
        }

        [Test]
        public void ReceivedWhileOpen_RaisesEvent()
        {
            Start();
            Notifications.ScheduleIn("ping", TimeSpan.FromMinutes(1), "Ping", "");
            _platform.TryGet("ping", out var n);
            NotificationInfo received = null;
            Notifications.OnNotificationReceived += info => received = info;
            _platform.SimulateReceived(n);
            Assert.AreEqual("ping", received?.Id);
        }

        [Test]
        public void ResetBadge_OnForegroundWhenSet()
        {
            Start();
            Notifications.ScheduleIn("b", TimeSpan.FromHours(1), "B", "", new NotificationOptions { Badge = 3 });
            Assert.AreEqual(3, _platform.Badge);
            Notifications.HandleForeground();
            Assert.AreEqual(0, _platform.Badge);
        }

        [Test]
        public void ThrowingListenerDoesNotStopOthers()
        {
            Start();
            var reached = false;
            Notifications.OnEnabledChanged += _ => throw new InvalidOperationException("listener bug");
            Notifications.OnEnabledChanged += _ => reached = true;
            UnityEngine.TestTools.LogAssert.Expect(LogType.Exception, new System.Text.RegularExpressions.Regex("listener bug"));
            Notifications.Enabled = false;
            Assert.IsTrue(reached);
        }
    }

    public class SettingsTests
    {
        private NotificationsKitSettings _settings;

        [SetUp]    public void SetUp()    => _settings = ScriptableObject.CreateInstance<NotificationsKitSettings>();
        [TearDown] public void TearDown() => UnityEngine.Object.DestroyImmediate(_settings);

        [Test]
        public void Defaults_HaveNoProblems() => CollectionAssert.IsEmpty(_settings.Validate());

        [Test]
        public void Defaults_HaveThreeComebackRemindersAndOneChannel()
        {
            Assert.AreEqual(3, _settings.comebackReminders.Count);
            Assert.AreEqual(1, _settings.androidChannels.Count);
            Assert.AreEqual("default", _settings.ResolveChannel(null));
            Assert.IsFalse(_settings.requestPermissionOnStart);
        }

        [Test]
        public void Validate_FindsMistakes()
        {
            _settings.comebackReminders.Add(new ComebackReminder("day1", 0));
            _settings.dailyReminders.Add(new DailyReminder { id = "night", hour = 23 });
            _settings.defaultChannelId = "missing";
            var problems = string.Join("\n", _settings.Validate());
            StringAssert.Contains("'day1' is used twice", problems);
            StringAssert.Contains("delay above 0", problems);
            StringAssert.Contains("'night' has no message", problems);
            StringAssert.Contains("inside quiet hours", problems);
            StringAssert.Contains("'missing' is not in the channel list", problems);
        }
    }
}
