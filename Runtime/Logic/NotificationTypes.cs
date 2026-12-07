using System;
using System.Collections.Generic;

namespace NotificationsKit
{
    /// <summary>One title and body pair. A reminder with several picks one at random each time it is scheduled.</summary>
    [Serializable]
    public class NotificationText
    {
        public string title;
        public string body;

        public NotificationText() { }

        public NotificationText(string title, string body)
        {
            this.title = title;
            this.body  = body;
        }

        /// <summary>True when there is something to show.</summary>
        public bool HasContent => !string.IsNullOrWhiteSpace(title) || !string.IsNullOrWhiteSpace(body);
    }

    /// <summary>
    /// A reminder scheduled when the game goes to the background and cancelled when the player comes back,
    /// for example "Your daily puzzle is waiting" one day after the player left.
    /// </summary>
    [Serializable]
    public class ComebackReminder
    {
        /// <summary>Unique name. The notification id is "comeback." plus this.</summary>
        public string id = "comeback";

        /// <summary>Hours after the player leaves (24 = one day). Quiet hours can move it later.</summary>
        public float delayHours = 24f;

        /// <summary>Texts to pick from at random.</summary>
        public List<NotificationText> messages = new List<NotificationText>();

        /// <summary>Optional custom data the game reads when this notification opens the app.</summary>
        public string data;

        public ComebackReminder() { }

        public ComebackReminder(string id, float delayHours, params NotificationText[] messages)
        {
            this.id         = id;
            this.delayHours = delayHours;
            this.messages   = new List<NotificationText>(messages);
        }
    }

    /// <summary>A reminder at the same local time every day, scheduled from the settings.</summary>
    [Serializable]
    public class DailyReminder
    {
        /// <summary>Unique name, used as the notification id.</summary>
        public string id = "daily";

        public int hour = 19;
        public int minute;

        /// <summary>Texts to pick from at random. The pick is made when the reminder is scheduled and then repeats.</summary>
        public List<NotificationText> messages = new List<NotificationText>();

        /// <summary>Optional custom data the game reads when this notification opens the app.</summary>
        public string data;

        /// <summary>Android channel id. Empty uses the default channel.</summary>
        public string channelId;
    }

    /// <summary>Extra options for one notification. Every field is optional.</summary>
    public sealed class NotificationOptions
    {
        /// <summary>Custom text the game reads back from <see cref="NotificationInfo.Data"/> when this notification opens the app.</summary>
        public string Data;

        /// <summary>Android channel id. Null uses the default channel from the settings.</summary>
        public string ChannelId;

        /// <summary>Fire even inside quiet hours.</summary>
        public bool IgnoreQuietHours;

        /// <summary>iOS app badge number (and Android notification count). Negative leaves it unchanged.</summary>
        public int Badge = -1;

        /// <summary>Android large icon id for this notification. Null uses the settings.</summary>
        public string LargeIcon;
    }

    /// <summary>A notification that arrived or opened the game.</summary>
    public sealed class NotificationInfo
    {
        /// <summary>The id it was scheduled with. Null when it was not scheduled by the kit.</summary>
        public string Id { get; }

        /// <summary>The custom data it was scheduled with, or null.</summary>
        public string Data { get; }

        public string Title { get; }
        public string Body  { get; }

        public NotificationInfo(string id, string data, string title, string body)
        {
            Id    = id;
            Data  = data;
            Title = title;
            Body  = body;
        }

        public override string ToString() => $"'{Id}' ({Title})" + (Data != null ? $" data: {Data}" : "");
    }

    /// <summary>A comeback reminder with its fire time and chosen text.</summary>
    public readonly struct PlannedReminder
    {
        public readonly string   Id;
        public readonly DateTime FireTime;
        public readonly string   Title;
        public readonly string   Body;
        public readonly string   Data;

        public PlannedReminder(string id, DateTime fireTime, string title, string body, string data)
        {
            Id       = id;
            FireTime = fireTime;
            Title    = title;
            Body     = body;
            Data     = data;
        }
    }
}
