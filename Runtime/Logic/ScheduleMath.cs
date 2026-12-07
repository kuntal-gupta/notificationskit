using System;

namespace NotificationsKit
{
    /// <summary>Fire-time rules shared by every platform. Plain C#: no Unity types.</summary>
    public static class ScheduleMath
    {
        /// <summary>
        /// The next time the local clock shows <paramref name="hour"/>:<paramref name="minute"/>,
        /// strictly after <paramref name="nowLocal"/>: today if that time is still ahead, otherwise tomorrow.
        /// </summary>
        public static DateTime NextDaily(DateTime nowLocal, int hour, int minute)
        {
            if (hour < 0 || hour > 23)     throw new ArgumentOutOfRangeException(nameof(hour), hour, "Hour must be 0 to 23.");
            if (minute < 0 || minute > 59) throw new ArgumentOutOfRangeException(nameof(minute), minute, "Minute must be 0 to 59.");

            var today = nowLocal.Date.AddHours(hour).AddMinutes(minute);
            return today > nowLocal ? today : today.AddDays(1);
        }

        /// <summary>
        /// The first daily fire time of a reminder at <paramref name="hour"/>:<paramref name="minute"/>,
        /// moved out of quiet hours. The repeat keeps the moved time of day.
        /// </summary>
        public static DateTime NextDaily(DateTime nowLocal, int hour, int minute, QuietHours quietHours) =>
            quietHours.Shift(NextDaily(nowLocal, hour, minute));   // shifting only moves it later

        /// <summary>
        /// When a one-off notification at <paramref name="localTime"/> should fire, moved out of quiet hours,
        /// or null when the time is not in the future.
        /// </summary>
        public static DateTime? OneOff(DateTime nowLocal, DateTime localTime, QuietHours quietHours)
        {
            if (localTime <= nowLocal) return null;
            return quietHours.Shift(localTime);
        }

        /// <summary>A one-off after <paramref name="delay"/>, or null when the delay is zero or negative.</summary>
        public static DateTime? OneOff(DateTime nowLocal, TimeSpan delay, QuietHours quietHours)
        {
            if (delay <= TimeSpan.Zero) return null;
            return OneOff(nowLocal, nowLocal + delay, quietHours);
        }
    }
}
