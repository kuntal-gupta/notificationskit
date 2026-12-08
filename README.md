# Notifications Kit

Local notifications for Unity mobile games, on Android and iOS. Set up reminders in a window, call `Notifications` from your game, and let the kit handle the permission dialog, quiet hours and the player's on/off switch.

- **Permission at the right moment:** ask when it makes sense to the player, never at launch unless you want to, and never again after a "no"
- **Schedule by id:** one-off after a delay or at a time, or daily at a local time. Scheduling the same id again replaces the old one
- **Comeback reminders:** scheduled when the player leaves and cancelled when they return (1, 3 and 7 days by default), with random messages
- **Quiet hours:** nothing fires overnight; a notification due then waits until morning
- **Player switch:** a saved on/off setting for your options screen
- **Opened by notification:** the id and your custom data of the notification the player tapped
- **One-click setup:** the setup window installs Unity Mobile Notifications and checks your settings

**New here? Follow the [Setup Guide](Documentation~/SetupGuide.md).**

## Requirements

- Unity 2022.3 or newer
- Android or iOS build target
- [Mobile Notifications](https://docs.unity3d.com/Packages/com.unity.mobile.notifications@2.4/manual/index.html) (`com.unity.mobile.notifications`) 2.4 or newer. Version 2.5 needs Unity 6. The setup window installs it for you.

## Installation

### 1. Add the package

**Package Manager → + → Add package from git URL…**

```
https://github.com/kuntal-gupta/notificationskit.git#v1.1.0
```

Or add it to `Packages/manifest.json`:

```json
"com.puzzlecraftgames.notificationskit": "https://github.com/kuntal-gupta/notificationskit.git#v1.1.0"
```

The `#v1.1.0` tag pins a version. Use `#main` to follow the latest changes. Package Manager does not show updates for git packages: change the tag to upgrade.

### 2. Install Mobile Notifications

Open **Tools → Notifications Kit → Setup Window** and click **Install** next to Mobile Notifications. The kit turns its Android and iOS code on by itself once the package is there (`NOTIFICATIONS_ENABLED`). Without the package it still compiles, simulates notifications in the Editor, and sends nothing on devices.

## Quick start

```csharp
using System;
using NotificationsKit;
using UnityEngine;

// After the first level, when a reminder makes sense to the player:
if (Notifications.CanAskPermission)
    Notifications.RequestPermission(result => Debug.Log("Notifications: " + result));

// A one-off reminder. Scheduling "energy_full" again replaces it.
Notifications.ScheduleIn("energy_full", TimeSpan.FromHours(2), "Energy is full", "Come back and play!");

// Every day at 19:00 local time, with data you read back when it opens the game.
Notifications.ScheduleDaily("daily_puzzle", 19, 0, "Your daily puzzle is ready", "Solve it before midnight!",
    new NotificationOptions { Data = "open:daily" });

// Which notification opened the game?
if (Notifications.TryConsumeLaunchNotification(out var opened) && opened.Data == "open:daily")
    OpenDailyPuzzle();
Notifications.OnNotificationOpened += n => { /* the player tapped one while the game was in the background */ };

// The player's switch in your options screen. Off cancels everything.
Notifications.Enabled = toggle.isOn;
```

Comeback reminders need no code: edit them in the setup window.

## API

| Member | What it does |
|---|---|
| `Permission` | `NotRequested`, `Pending`, `Allowed`, `Denied` or `Unsupported` |
| `CanAskPermission` | True when `RequestPermission` would show the system dialog |
| `RequestPermission(onDone)` | Shows the dialog once; after a "no" returns `Denied` without asking |
| `OpenSettings()` | Opens the system settings for the game's notifications |
| `Enabled` | The player's saved on/off switch |
| `ScheduleIn(id, delay, title, body, options)` | One-off after a delay |
| `ScheduleAt(id, localTime, title, body, options)` | One-off at a local date and time |
| `ScheduleDaily(id, hour, minute, title, body, options)` | Every day at a local time |
| `ScheduleDailyReminders()` | Schedules the Daily Reminders list from the settings again |
| `Cancel(id)` / `CancelAll()` | Cancels one or all scheduled notifications |
| `ClearDelivered()` / `ResetBadge()` | Clears the notification shade / the iOS app badge |
| `LaunchNotification`, `TryConsumeLaunchNotification(out n)` | The notification that opened the game |
| `OnNotificationOpened` | The player tapped a notification |
| `OnNotificationReceived` | A notification fired while the game was open |
| `OnPermissionChanged`, `OnEnabledChanged` | Permission answered / switch changed |

Schedule methods return `false` when nothing was scheduled: notifications are off, the id is empty, or the time is not in the future. All times are the device's local time, and quiet hours move a notification to their end unless `NotificationOptions.IgnoreQuietHours` is set.

## Scripting define

The kit adds `NOTIFICATIONS_KIT` to the Scripting Define Symbols for Android, iOS and Standalone when it is installed, and removes it just before it is uninstalled. Wrap game code that names kit types in it, with a fallback, so the game still compiles if the kit is removed:

```csharp
#if NOTIFICATIONS_KIT
using NotificationsKit;
#endif

public static bool RemindersOn
{
#if NOTIFICATIONS_KIT
    get => Notifications.Enabled;
#else
    get => false;
#endif
}
```

## Using a GameServices prefab

If your game keeps shared services on one prefab loaded before the first scene, add **Notifications Service** (`NotificationsService`) to that prefab and turn off **Auto Create Service** in the setup window. Otherwise the kit adds a `[NotificationsService]` object when the first scene loads.

## Documentation

- [Setup Guide](Documentation~/SetupGuide.md): installing, settings, icons, permission, testing and a release checklist
- [Changelog](CHANGELOG.md)

## License

MIT. See [LICENSE.md](LICENSE.md).
