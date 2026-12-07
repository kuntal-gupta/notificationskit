using UnityEditor;

namespace NotificationsKit.Editor
{
    /// <summary>
    /// Reads and changes the Mobile Notifications package's own Project Settings that matter to the kit.
    /// Without the package every value reads as "nothing to fix".
    /// </summary>
    internal static class MobileNotificationsProjectSettings
    {
        public const string SettingsPath = "Project/Mobile Notifications";

        /// <summary>True when the package is set to ask for permission the moment an iOS build launches.</summary>
        public static bool IosAsksOnLaunch
        {
            get
            {
#if NOTIFICATIONS_ENABLED
                return Unity.Notifications.NotificationSettings.iOSSettings.RequestAuthorizationOnAppLaunch;
#else
                return false;
#endif
            }
        }

        /// <summary>Stops the package from asking at launch, so the game asks at a moment it chooses.</summary>
        public static void TurnOffIosAskOnLaunch()
        {
#if NOTIFICATIONS_ENABLED
            Unity.Notifications.NotificationSettings.iOSSettings.RequestAuthorizationOnAppLaunch = false;
            UnityEngine.Debug.Log(NotificationsKitSettings.LogPrefix +
                                  "Turned off Project Settings → Mobile Notifications → iOS → Request Authorization on App Launch.");
#endif
        }

        /// <summary>True when scheduled notifications survive a device restart on Android.</summary>
        public static bool AndroidReschedulesOnRestart
        {
            get
            {
#if NOTIFICATIONS_ENABLED
                return Unity.Notifications.NotificationSettings.AndroidSettings.RescheduleOnDeviceRestart;
#else
                return true;
#endif
            }
        }

        public static void TurnOnAndroidRescheduleOnRestart()
        {
#if NOTIFICATIONS_ENABLED
            Unity.Notifications.NotificationSettings.AndroidSettings.RescheduleOnDeviceRestart = true;
            UnityEngine.Debug.Log(NotificationsKitSettings.LogPrefix +
                                  "Turned on Project Settings → Mobile Notifications → Android → Reschedule on Device Restart.");
#endif
        }

        public static void Open() => SettingsService.OpenProjectSettings(SettingsPath);
    }
}
