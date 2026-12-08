# Changelog

All notable changes to this package are documented here.
The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/) and the package uses [Semantic Versioning](https://semver.org/).

## [1.1.1] - 2026-12-08

### Fixed
- The `NOTIFICATIONS_KIT` scripting define keeps its place in the list when it is already there. 1.1.0 moved it to the end on every load, so beside another kit that did the same (Player Kit 1.0.1) Unity recompiled without end.

## [1.1.0] - 2026-12-08

### Added
- **`NOTIFICATIONS_KIT` scripting define**, set by the kit itself. It is added to the Android, iOS and Standalone Scripting Define Symbols whenever the kit is installed, and removed just before the package is uninstalled. Wrap game code that names kit types in `#if NOTIFICATIONS_KIT`, so the game still compiles without the kit. The kit's own code does not use it.

## [1.0.0] - 2026-12-07

### Added
- `Notifications`, one static API for local notifications on Android and iOS, built on Unity Mobile Notifications (`com.unity.mobile.notifications` 2.4 or newer). Every call is safe at any time: the kit starts itself on first use and does nothing where notifications do not exist.
- **Permission when the game chooses:** `RequestPermission(onDone)` shows the system dialog only if the player has not answered it. After a "no" it never asks again and reports `Denied` at once. `Permission`, `CanAskPermission`, `OnPermissionChanged` and `OpenSettings()` cover the rest. **Request Permission On Start** is off by default.
- **Schedule by id:** `ScheduleIn(id, delay, …)`, `ScheduleAt(id, localTime, …)` and `ScheduleDaily(id, hour, minute, …)`. Scheduling an id again replaces the old notification. `NotificationOptions` adds custom data, an Android channel, a badge number, a large icon, and a way past quiet hours.
- **Comeback reminders:** a list in the settings (by default 1, 3 and 7 days) scheduled when the game goes to the background and cancelled when the player returns, with several messages per reminder picked at random.
- **Daily reminders** from the settings, scheduled at start and when the player turns notifications back on.
- **Quiet hours** (22:00 to 09:00 by default): a notification due inside them fires when they end.
- **Player switch:** `Notifications.Enabled` is saved between sessions. Off cancels everything and stops scheduling; `OnEnabledChanged` tells the game when to schedule its own notifications again.
- **Opened by notification:** `OnNotificationOpened`, `LaunchNotification` and `TryConsumeLaunchNotification` give the id and custom data of the notification the player tapped, on both platforms. `OnNotificationReceived` fires for notifications that arrive while the game is open.
- `Cancel(id)`, `CancelAll()`, `ClearDelivered()` and `ResetBadge()`. Delivered notifications and the iOS badge are cleared when the game opens (both can be turned off).
- **Android channels** from the settings, with a default channel, and small and large icon ids.
- `NotificationsService`, the component that follows the app's background and return. The kit adds one when the first scene loads, or put it on your GameServices prefab and turn off **Auto Create Service**.
- **Setup window** (**Tools → Notifications Kit → Setup Window**): creates the settings asset, installs Mobile Notifications with one click, checks the settings for mistakes, offers to turn off the package's iOS ask-at-launch and to keep Android notifications after a restart, and in Play Mode shows the scheduled notifications with buttons to fire or tap them, a test notification, and a background/return simulation.
- Editor simulation: in the Editor the kit keeps scheduled notifications in a list and logs them instead of sending them.
- Plain C# scheduling rules (`QuietHours`, `ScheduleMath`, `ComebackPlanner`, `NotificationPayload`, `NotificationIds`, `PermissionPolicy`) with EditMode tests.
- Basic Integration sample.
