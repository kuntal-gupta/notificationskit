using System;
using System.Collections.Generic;

namespace NotificationsKit
{
    /// <summary>
    /// Works out the comeback reminders to schedule when the player leaves the game. Plain C#: no Unity types.
    /// </summary>
    public static class ComebackPlanner
    {
        /// <summary>Notification ids of comeback reminders start with this.</summary>
        public const string IdPrefix = "comeback.";

        public static string NotificationId(ComebackReminder reminder) => IdPrefix + reminder.id;

        /// <summary>
        /// One planned reminder per usable entry, earliest first. Entries with no id, no delay or no text are
        /// skipped, as is a later entry that quiet hours would move onto the same minute as an earlier one.
        /// </summary>
        public static List<PlannedReminder> Plan(DateTime nowLocal, IEnumerable<ComebackReminder> reminders,
            QuietHours quietHours, Random random)
        {
            var plan = new List<PlannedReminder>();
            if (reminders == null) return plan;

            var ordered = new List<ComebackReminder>();
            foreach (var reminder in reminders)
                if (IsUsable(reminder)) ordered.Add(reminder);
            // Stable order by delay, so equal delays keep the order they have in the settings.
            ordered = StableSortByDelay(ordered);

            var usedIds = new HashSet<string>();
            DateTime? last = null;
            foreach (var reminder in ordered)
            {
                if (!usedIds.Add(reminder.id)) continue;

                var fire = quietHours.Shift(nowLocal + TimeSpan.FromHours(reminder.delayHours));
                if (last.HasValue && fire <= last.Value) continue;
                last = fire;

                var text = TextPicker.Pick(reminder.messages, random);
                plan.Add(new PlannedReminder(NotificationId(reminder), fire, text.title, text.body,
                    string.IsNullOrEmpty(reminder.data) ? null : reminder.data));
            }
            return plan;
        }

        public static bool IsUsable(ComebackReminder reminder) =>
            reminder != null && NotificationIds.IsValid(reminder.id) && reminder.delayHours > 0f &&
            TextPicker.HasAny(reminder.messages);

        private static List<ComebackReminder> StableSortByDelay(List<ComebackReminder> list)
        {
            var indexed = new List<KeyValuePair<int, ComebackReminder>>();
            for (var i = 0; i < list.Count; i++) indexed.Add(new KeyValuePair<int, ComebackReminder>(i, list[i]));
            indexed.Sort((a, b) =>
            {
                var byDelay = a.Value.delayHours.CompareTo(b.Value.delayHours);
                return byDelay != 0 ? byDelay : a.Key.CompareTo(b.Key);
            });
            var sorted = new List<ComebackReminder>(indexed.Count);
            foreach (var pair in indexed) sorted.Add(pair.Value);
            return sorted;
        }
    }

    /// <summary>Picks one text from a list at random, skipping empty ones. Plain C#: no Unity types.</summary>
    public static class TextPicker
    {
        public static bool HasAny(IList<NotificationText> messages)
        {
            if (messages == null) return false;
            foreach (var message in messages)
                if (message != null && message.HasContent) return true;
            return false;
        }

        /// <summary>A random text with content, or an empty one when the list has none.</summary>
        public static NotificationText Pick(IList<NotificationText> messages, Random random)
        {
            var usable = new List<NotificationText>();
            if (messages != null)
                foreach (var message in messages)
                    if (message != null && message.HasContent) usable.Add(message);

            if (usable.Count == 0) return new NotificationText("", "");
            var index = usable.Count == 1 || random == null ? 0 : random.Next(usable.Count);
            return usable[index];
        }
    }
}
