using System.Globalization;

namespace NotificationsKit
{
    /// <summary>
    /// Packs the kit's string id and the game's custom data into the single text field a notification
    /// carries (Android intent data), and reads them back when the notification opens the app.
    /// Format: <c>nk1:&lt;id length&gt;:&lt;id&gt;&lt;data&gt;</c>, so ids and data may contain any character.
    /// Plain C#: no Unity types.
    /// </summary>
    public static class NotificationPayload
    {
        private const string Prefix = "nk1:";

        public static string Encode(string id, string data)
        {
            id = id ?? "";
            return Prefix + id.Length.ToString(CultureInfo.InvariantCulture) + ":" + id + (data ?? "");
        }

        /// <summary>
        /// Reads a payload. Text the kit did not write (for example from another plugin) comes back as
        /// data with a null id, and the method returns false.
        /// </summary>
        public static bool TryDecode(string payload, out string id, out string data)
        {
            id   = null;
            data = payload;
            if (string.IsNullOrEmpty(payload) || !payload.StartsWith(Prefix, System.StringComparison.Ordinal)) return false;

            var colon = payload.IndexOf(':', Prefix.Length);
            if (colon < 0) return false;
            if (!int.TryParse(payload.Substring(Prefix.Length, colon - Prefix.Length), NumberStyles.None,
                    CultureInfo.InvariantCulture, out var length)) return false;

            var start = colon + 1;
            if (length < 0 || start + length > payload.Length) return false;

            id   = payload.Substring(start, length);
            var rest = payload.Substring(start + length);
            data = rest.Length == 0 ? null : rest;
            return true;
        }
    }
}
