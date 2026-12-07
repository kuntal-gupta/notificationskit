using System;

namespace NotificationsKit
{
    /// <summary>
    /// A daily window, in local time, when notifications must not fire (for example 22:00 to 08:00).
    /// A time inside the window moves to the end of it. Plain C#: no Unity types.
    /// </summary>
    public readonly struct QuietHours
    {
        private const int MinutesPerDay = 24 * 60;

        /// <summary>False means every time is allowed.</summary>
        public readonly bool Enabled;

        /// <summary>Start of the window, in minutes after midnight (0 to 1439).</summary>
        public readonly int StartMinute;

        /// <summary>End of the window, in minutes after midnight (0 to 1439). Notifications fire again from this minute.</summary>
        public readonly int EndMinute;

        public QuietHours(int startHour, int startMinute, int endHour, int endMinute, bool enabled = true)
        {
            StartMinute = Clamp(startHour * 60 + startMinute);
            EndMinute   = Clamp(endHour * 60 + endMinute);
            Enabled     = enabled;
        }

        /// <summary>No quiet hours: nothing is ever moved.</summary>
        public static QuietHours None => new QuietHours(0, 0, 0, 0, false);

        /// <summary>True when the window is on and has a length. A start equal to the end means no window.</summary>
        public bool IsActive => Enabled && StartMinute != EndMinute;

        /// <summary>True when <paramref name="localTime"/> falls inside the window.</summary>
        public bool IsQuiet(DateTime localTime)
        {
            if (!IsActive) return false;
            var minute = localTime.Hour * 60 + localTime.Minute;
            return StartMinute < EndMinute
                ? minute >= StartMinute && minute < EndMinute     // same day, e.g. 13:00 to 15:00
                : minute >= StartMinute || minute < EndMinute;    // over midnight, e.g. 22:00 to 08:00
        }

        /// <summary>
        /// Returns <paramref name="localTime"/> when it is allowed, otherwise the first allowed time after it
        /// (the end of the window, to the minute).
        /// </summary>
        public DateTime Shift(DateTime localTime)
        {
            if (!IsQuiet(localTime)) return localTime;
            var end = localTime.Date.AddMinutes(EndMinute);
            if (end <= localTime) end = end.AddDays(1);
            return end;
        }

        public override string ToString() =>
            IsActive ? $"{StartMinute / 60:00}:{StartMinute % 60:00}-{EndMinute / 60:00}:{EndMinute % 60:00}" : "off";

        private static int Clamp(int minute)
        {
            minute %= MinutesPerDay;
            return minute < 0 ? minute + MinutesPerDay : minute;
        }
    }
}
