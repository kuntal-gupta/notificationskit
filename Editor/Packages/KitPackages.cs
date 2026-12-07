namespace NotificationsKit.Editor
{
    /// <summary>A UPM package the kit can install from the setup window. All of them come from the Unity registry.</summary>
    internal sealed class KitPackage
    {
        public readonly string Id;
        public readonly string DisplayName;
        public readonly string DocsUrl;
        public string Note;

        public KitPackage(string id, string displayName, string docsUrl)
        {
            Id          = id;
            DisplayName = displayName;
            DocsUrl     = docsUrl;
        }
    }

    /// <summary>Every package the kit knows how to install.</summary>
    internal static class KitPackages
    {
        public static readonly KitPackage MobileNotifications = new KitPackage(
            "com.unity.mobile.notifications", "Mobile Notifications",
            "https://docs.unity3d.com/Packages/com.unity.mobile.notifications@2.4/manual/index.html")
        { Note = "Unity registry. Version 2.4 or newer (2.5 needs Unity 6)." };
    }
}
