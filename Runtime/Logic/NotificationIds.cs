using System;

namespace NotificationsKit
{
    /// <summary>
    /// Turns the kit's string ids into the whole-number ids Android needs. The same string always gives
    /// the same number, on every device and every launch, so scheduling an id again replaces the old one.
    /// Plain C#: no Unity types.
    /// </summary>
    public static class NotificationIds
    {
        /// <summary>A positive number for <paramref name="id"/> (32-bit FNV-1a hash, top bit cleared, never 0).</summary>
        public static int ToInt(string id)
        {
            if (string.IsNullOrEmpty(id)) throw new ArgumentException("A notification id cannot be empty.", nameof(id));

            unchecked
            {
                var hash = 2166136261u;
                foreach (var c in id)
                {
                    hash ^= c;
                    hash *= 16777619u;
                }
                var value = (int)(hash & 0x7FFFFFFF);
                return value == 0 ? 1 : value;
            }
        }

        /// <summary>True when the id can be used: not empty and not only spaces.</summary>
        public static bool IsValid(string id) => !string.IsNullOrWhiteSpace(id);
    }
}
