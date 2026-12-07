namespace NotificationsKit
{
    /// <summary>Whether the game may show notifications.</summary>
    public enum NotificationPermission
    {
        /// <summary>The player has not been asked yet.</summary>
        NotRequested = 0,

        /// <summary>The system dialog is on screen.</summary>
        Pending = 1,

        /// <summary>Notifications will show.</summary>
        Allowed = 2,

        /// <summary>The player said no, or turned notifications off in the system settings.</summary>
        Denied = 3,

        /// <summary>This platform has no notifications, or the Mobile Notifications package is not installed.</summary>
        Unsupported = 4,
    }

    /// <summary>When the kit may show the system permission dialog. Plain C#: no Unity types.</summary>
    public static class PermissionPolicy
    {
        /// <summary>
        /// True only when the system still has to ask and the kit has never seen the player say no.
        /// A denial is final: after it the kit never shows the dialog again, and the game can offer
        /// <c>Notifications.OpenSettings()</c> instead.
        /// </summary>
        public static bool ShouldPrompt(NotificationPermission current, NotificationPermission lastAnswer) =>
            current == NotificationPermission.NotRequested && lastAnswer != NotificationPermission.Denied;
    }
}
