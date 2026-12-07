using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace NotificationsKit.Tests
{
    public class QuietHoursTests
    {
        private static DateTime At(int hour, int minute = 0, int day = 10) => new DateTime(2026, 3, day, hour, minute, 0);

        [Test]
        public void OverMidnight_QuietLateAndEarly()
        {
            var quiet = new QuietHours(22, 0, 8, 0);
            Assert.IsTrue(quiet.IsQuiet(At(22)));
            Assert.IsTrue(quiet.IsQuiet(At(23, 59)));
            Assert.IsTrue(quiet.IsQuiet(At(0)));
            Assert.IsTrue(quiet.IsQuiet(At(7, 59)));
            Assert.IsFalse(quiet.IsQuiet(At(8)));
            Assert.IsFalse(quiet.IsQuiet(At(21, 59)));
        }

        [Test]
        public void SameDayWindow()
        {
            var quiet = new QuietHours(13, 0, 15, 30);
            Assert.IsFalse(quiet.IsQuiet(At(12, 59)));
            Assert.IsTrue(quiet.IsQuiet(At(13)));
            Assert.IsTrue(quiet.IsQuiet(At(15, 29)));
            Assert.IsFalse(quiet.IsQuiet(At(15, 30)));
        }

        [Test]
        public void Shift_LateEveningMovesToNextMorning()
        {
            var quiet = new QuietHours(22, 0, 8, 0);
            Assert.AreEqual(At(8, 0, 11), quiet.Shift(At(23, 15)));
        }

        [Test]
        public void Shift_EarlyMorningMovesToSameMorning()
        {
            var quiet = new QuietHours(22, 0, 8, 0);
            Assert.AreEqual(At(8), quiet.Shift(At(3, 40)));
        }

        [Test]
        public void Shift_AllowedTimeIsUnchanged()
        {
            var quiet = new QuietHours(22, 0, 8, 0);
            var time = At(12, 34).AddSeconds(17);
            Assert.AreEqual(time, quiet.Shift(time));
        }

        [Test]
        public void DisabledOrZeroLength_NeverQuiet()
        {
            Assert.IsFalse(new QuietHours(22, 0, 8, 0, false).IsQuiet(At(23)));
            Assert.IsFalse(new QuietHours(9, 0, 9, 0).IsQuiet(At(9)));
            Assert.IsFalse(QuietHours.None.IsQuiet(At(3)));
        }
    }

    public class ScheduleMathTests
    {
        private static readonly DateTime Now = new DateTime(2026, 3, 10, 18, 30, 0);

        [Test]
        public void NextDaily_LaterTodayStaysToday() =>
            Assert.AreEqual(new DateTime(2026, 3, 10, 19, 0, 0), ScheduleMath.NextDaily(Now, 19, 0));

        [Test]
        public void NextDaily_EarlierOrSameTimeMovesToTomorrow()
        {
            Assert.AreEqual(new DateTime(2026, 3, 11, 9, 0, 0), ScheduleMath.NextDaily(Now, 9, 0));
            Assert.AreEqual(new DateTime(2026, 3, 11, 18, 30, 0), ScheduleMath.NextDaily(Now, 18, 30));
        }

        [Test]
        public void NextDaily_CrossesMonthEnd() =>
            Assert.AreEqual(new DateTime(2026, 4, 1, 7, 0, 0), ScheduleMath.NextDaily(new DateTime(2026, 3, 31, 20, 0, 0), 7, 0));

        [Test]
        public void NextDaily_InsideQuietHoursMovesToTheirEnd() =>
            Assert.AreEqual(new DateTime(2026, 3, 11, 8, 0, 0),
                ScheduleMath.NextDaily(Now, 23, 0, new QuietHours(22, 0, 8, 0)));

        [Test]
        public void NextDaily_RejectsBadTime()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => ScheduleMath.NextDaily(Now, 24, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => ScheduleMath.NextDaily(Now, 10, 60));
        }

        [Test]
        public void OneOff_PastOrZeroIsNull()
        {
            Assert.IsNull(ScheduleMath.OneOff(Now, Now, QuietHours.None));
            Assert.IsNull(ScheduleMath.OneOff(Now, Now.AddMinutes(-1), QuietHours.None));
            Assert.IsNull(ScheduleMath.OneOff(Now, TimeSpan.Zero, QuietHours.None));
        }

        [Test]
        public void OneOff_DelayIsShiftedOutOfQuietHours() =>
            Assert.AreEqual(new DateTime(2026, 3, 11, 8, 0, 0),
                ScheduleMath.OneOff(Now, TimeSpan.FromHours(5), new QuietHours(22, 0, 8, 0)));
    }

    public class ComebackPlannerTests
    {
        private static readonly DateTime Now = new DateTime(2026, 3, 10, 14, 0, 0);

        private static ComebackReminder Reminder(string id, float hours, string title = "Come back") =>
            new ComebackReminder(id, hours, new NotificationText(title, "Body"));

        [Test]
        public void PlansEachReminderAtItsDelay()
        {
            var plan = ComebackPlanner.Plan(Now, new[] { Reminder("day1", 24), Reminder("day3", 72) }, QuietHours.None, new Random(1));
            Assert.AreEqual(2, plan.Count);
            Assert.AreEqual("comeback.day1", plan[0].Id);
            Assert.AreEqual(Now.AddDays(1), plan[0].FireTime);
            Assert.AreEqual(Now.AddDays(3), plan[1].FireTime);
        }

        [Test]
        public void SortsByDelay()
        {
            var plan = ComebackPlanner.Plan(Now, new[] { Reminder("week", 168), Reminder("day", 24) }, QuietHours.None, new Random(1));
            Assert.AreEqual("comeback.day", plan[0].Id);
            Assert.AreEqual("comeback.week", plan[1].Id);
        }

        [Test]
        public void ShiftsOutOfQuietHours()
        {
            var late = new DateTime(2026, 3, 10, 23, 0, 0);
            var plan = ComebackPlanner.Plan(late, new[] { Reminder("day1", 24) }, new QuietHours(22, 0, 8, 0), new Random(1));
            Assert.AreEqual(new DateTime(2026, 3, 12, 8, 0, 0), plan[0].FireTime);
        }

        [Test]
        public void SkipsUnusableAndDuplicateEntries()
        {
            var reminders = new List<ComebackReminder>
            {
                null,
                Reminder("", 24),
                Reminder("zero", 0),
                new ComebackReminder("empty", 24),
                Reminder("ok", 24),
                Reminder("ok", 48),
            };
            var plan = ComebackPlanner.Plan(Now, reminders, QuietHours.None, new Random(1));
            Assert.AreEqual(1, plan.Count);
            Assert.AreEqual("comeback.ok", plan[0].Id);
        }

        [Test]
        public void SkipsReminderThatQuietHoursMoveOntoAnEarlierOne()
        {
            var late = new DateTime(2026, 3, 10, 21, 0, 0);
            // +2h = 23:00 and +3h = 00:00 both move to 08:00 next day.
            var plan = ComebackPlanner.Plan(late, new[] { Reminder("a", 2), Reminder("b", 3) }, new QuietHours(22, 0, 8, 0), new Random(1));
            Assert.AreEqual(1, plan.Count);
            Assert.AreEqual("comeback.a", plan[0].Id);
        }

        [Test]
        public void PicksEveryMessageOverTime()
        {
            var reminder = new ComebackReminder("r", 24, new NotificationText("A", ""), new NotificationText("B", ""), new NotificationText("", ""));
            var seen = new HashSet<string>();
            var random = new Random(7);
            for (var i = 0; i < 200; i++) seen.Add(ComebackPlanner.Plan(Now, new[] { reminder }, QuietHours.None, random)[0].Title);
            CollectionAssert.AreEquivalent(new[] { "A", "B" }, seen);
        }
    }

    public class PayloadAndIdTests
    {
        [Test]
        public void Payload_RoundTripsIdAndData()
        {
            var payload = NotificationPayload.Encode("comeback.day:1", "{\"level\":12}");
            Assert.IsTrue(NotificationPayload.TryDecode(payload, out var id, out var data));
            Assert.AreEqual("comeback.day:1", id);
            Assert.AreEqual("{\"level\":12}", data);
        }

        [Test]
        public void Payload_NullDataComesBackNull()
        {
            Assert.IsTrue(NotificationPayload.TryDecode(NotificationPayload.Encode("daily", null), out var id, out var data));
            Assert.AreEqual("daily", id);
            Assert.IsNull(data);
        }

        [Test]
        public void Payload_ForeignTextIsDataWithoutId()
        {
            Assert.IsFalse(NotificationPayload.TryDecode("hello", out var id, out var data));
            Assert.IsNull(id);
            Assert.AreEqual("hello", data);
            Assert.IsFalse(NotificationPayload.TryDecode("nk1:99:short", out _, out _));
            Assert.IsFalse(NotificationPayload.TryDecode(null, out _, out _));
        }

        [Test]
        public void Ids_AreStablePositiveAndDistinct()
        {
            Assert.AreEqual(NotificationIds.ToInt("daily"), NotificationIds.ToInt("daily"));
            Assert.Greater(NotificationIds.ToInt("daily"), 0);
            Assert.AreNotEqual(NotificationIds.ToInt("comeback.day1"), NotificationIds.ToInt("comeback.day3"));
            // FNV-1a of "a" is 0xE40C292C; the top bit is cleared.
            Assert.AreEqual(0x640C292C, NotificationIds.ToInt("a"));
            Assert.Throws<ArgumentException>(() => NotificationIds.ToInt(""));
        }

        [Test]
        public void Permission_NeverPromptsAfterDenial()
        {
            Assert.IsTrue(PermissionPolicy.ShouldPrompt(NotificationPermission.NotRequested, NotificationPermission.NotRequested));
            Assert.IsFalse(PermissionPolicy.ShouldPrompt(NotificationPermission.NotRequested, NotificationPermission.Denied));
            Assert.IsFalse(PermissionPolicy.ShouldPrompt(NotificationPermission.Denied, NotificationPermission.NotRequested));
            Assert.IsFalse(PermissionPolicy.ShouldPrompt(NotificationPermission.Allowed, NotificationPermission.NotRequested));
            Assert.IsFalse(PermissionPolicy.ShouldPrompt(NotificationPermission.Unsupported, NotificationPermission.NotRequested));
        }
    }
}
