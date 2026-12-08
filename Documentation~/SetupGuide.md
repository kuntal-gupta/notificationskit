# Notifications Kit: Setup Guide

This guide takes a project from an empty install to a game that sends good reminders: the permission dialog at the right moment, comeback and daily reminders, quiet hours, an on/off switch for players, and acting on the notification that opened the game. Each step happens in the setup window (**Tools → Notifications Kit → Setup Window**) unless it says otherwise.

1. [Install the kit](#1-install-the-kit)
2. [The setup window](#2-the-setup-window)
3. [Asking for permission](#3-asking-for-permission)
4. [Scheduling notifications](#4-scheduling-notifications)
5. [Comeback and daily reminders](#5-comeback-and-daily-reminders)
6. [Quiet hours and the player switch](#6-quiet-hours-and-the-player-switch)
7. [When a notification opens the game](#7-when-a-notification-opens-the-game)
8. [Android channels and icons](#8-android-channels-and-icons)
9. [iOS](#9-ios)
10. [Testing](#10-testing)
11. [Release checklist](#11-release-checklist)
12. [Troubleshooting](#12-troubleshooting)

---

## 1. Install the kit

Use **Package Manager → + → Add package from git URL…**:

```
https://github.com/kuntal-gupta/notificationskit.git#v1.1.1
```

Then open **Tools → Notifications Kit → Setup Window**. The first time, it creates `Assets/Resources/NotificationsKit/NotificationsKitSettings.asset`, which holds every setting. Commit it: it belongs to your project, and updating the package never touches it. Without the asset the kit still runs, with the default settings.

At the top of the window, click **Install** next to **Mobile Notifications** (`com.unity.mobile.notifications`). Unity recompiles, and the kit's Android and iOS code switches on by itself. Version 2.4 or newer is needed; 2.5 needs Unity 6.

### Scripting define

Once installed, the kit adds `NOTIFICATIONS_KIT` to **Project Settings → Player → Scripting Define Symbols** for Android, iOS and Standalone. Just before the package is uninstalled, it removes it again. Put every line of game code that names a kit type (the `using NotificationsKit;` too) inside `#if NOTIFICATIONS_KIT`, with a fallback in `#else` where a value is returned, and the game keeps compiling without the kit. You never need to set the symbol by hand.

## 2. The setup window

| Area | What it does |
|---|---|
| **Package** | Mobile Notifications status and **Install**. With the package, buttons to fix two of its Project Settings (see below) and to open them |
| Warnings | Mistakes in your settings, such as a reminder with no message or a duplicate id |
| **Play Mode** | Only while playing: permission, the player switch, a test notification, a background/return simulation, and the scheduled list with **Fire** and **Tap** buttons |
| **General** | Verbose logs, service creation, the player switch default, ask on start, show while open, clear on open |
| **Quiet Hours** | The nightly window when nothing fires |
| **Comeback Reminders** | Reminders for players who leave |
| **Daily Reminders** | Reminders at a fixed time every day |
| **Android** | Channels, default channel, icon ids |
| **iOS** | What the permission dialog asks for |

The window may offer two fixes to the Mobile Notifications Project Settings:

- **Turn Off Request Authorization on App Launch** (iOS). With it on, iOS shows the permission dialog the moment the game starts, before you can choose a better moment.
- **Turn On Reschedule on Device Restart** (Android). Without it, Android forgets scheduled notifications when the phone restarts, so a 7-day comeback reminder is easily lost. It adds the `RECEIVE_BOOT_COMPLETED` permission, which players are not asked about.

### General settings

| Setting | Default | Meaning |
|---|---|---|
| Verbose Logs | off | Logs every schedule, cancel and permission step |
| Auto Create Service | on | Adds a `[NotificationsService]` object when the first scene loads. Turn off if you put the component on your own GameServices prefab |
| Enabled By Default | on | The player switch for a new player. The player's own choice is saved and wins |
| Request Permission On Start | off | Ask as soon as the game starts. Usually worse than asking at a good moment |
| Show While Game Is Open | off | Show notifications that fire while the player is in the game |
| Clear Delivered On Open | on | Remove the game's notifications from the shade when the game opens or comes back |
| Reset Badge On Open | on | Set the iOS app badge to 0 when the game opens or comes back |

### The Notifications Service

`NotificationsService` is a small component that tells the kit when the game goes to the background and comes back. Comeback reminders and the "opened by notification" check depend on it, and it runs the kit's waits for the permission dialog.

- **Default:** leave **Auto Create Service** on and do nothing.
- **With a GameServices prefab** (one shared prefab loaded before the first scene and kept across scenes): add **Notifications Kit → Notifications Service** to it and turn **Auto Create Service** off. A second copy removes itself.

## 3. Asking for permission

Android 13 and newer, and every iOS version, need the player's permission before notifications show. The system shows its dialog only once or twice, so ask when a reminder clearly helps the player, for example after they finish the first level or when they collect a reward that refills later.

```csharp
if (Notifications.CanAskPermission)
{
    // Optional: show your own short screen first ("Want a reminder when your energy is full?").
    Notifications.RequestPermission(result =>
    {
        if (result == NotificationPermission.Allowed) ScheduleMyReminders();
    });
}
```

What the kit does for you:

- `RequestPermission` shows the system dialog only if the player has not answered it.
- After a "no", the kit never shows the dialog again. `RequestPermission` calls back with `Denied` at once, and `CanAskPermission` is false.
- `Permission` tells you the current state: `NotRequested`, `Pending`, `Allowed`, `Denied`, or `Unsupported` (desktop, or Mobile Notifications not installed).
- To let a player who said no turn notifications on later, show a button that calls `Notifications.OpenSettings()`. It opens the system page for your game's notifications. Read `Permission` again when the game comes back.

On Android 12 and older, permission is always `Allowed`: the player can only turn notifications off in the system settings.

You can schedule before permission is given, but nothing shows until the player allows notifications. To be safe on both platforms, schedule your reminders again in the `RequestPermission` callback when the result is `Allowed`, as above.

## 4. Scheduling notifications

Every notification has an id you choose, such as `"energy_full"`. Scheduling the same id again replaces the old one, so you never need to cancel first.

```csharp
// After a delay.
Notifications.ScheduleIn("energy_full", TimeSpan.FromHours(2), "Energy is full", "Come back and play!");

// At a local date and time.
Notifications.ScheduleAt("event_start", eventStart, "The weekend event has started", "Play now for double coins.");

// Every day at 19:00 local time.
Notifications.ScheduleDaily("daily_puzzle", 19, 0, "Your daily puzzle is ready", "Solve it before midnight!");

Notifications.Cancel("energy_full");   // one
Notifications.CancelAll();             // every scheduled notification of the game
```

Each schedule method returns `false` and schedules nothing when notifications are off, the id is empty, or the time is not in the future. Times are always the device's local time.

`NotificationOptions` adds optional details:

| Field | Meaning |
|---|---|
| `Data` | Your own text, read back when the notification opens the game (see section 7) |
| `ChannelId` | Android channel. Empty or unknown uses the default channel |
| `IgnoreQuietHours` | Fire even inside quiet hours |
| `Badge` | iOS app badge number (Android: the notification count) |
| `LargeIcon` | Android large icon id for this notification |

```csharp
Notifications.ScheduleIn("chest_ready", TimeSpan.FromHours(4), "Your chest is ready", "Open it now!",
    new NotificationOptions { Data = "open:chest", Badge = 1 });
```

**Android timing:** Android delivers notifications within a few minutes of the time you set, to save battery. Exact timing needs extra permissions that Google Play only allows for alarm and calendar apps, so the kit does not ask for them.

## 5. Comeback and daily reminders

### Comeback reminders

These are for players who stop playing. When the game goes to the background, the kit schedules every reminder in the list; when the player returns, it cancels them. A player who plays every day never sees one.

The defaults are three reminders, after 1, 3 and 7 days. For each reminder:

| Field | Meaning |
|---|---|
| Id | A short unique name. The notification id is `comeback.` plus this |
| Delay Hours | Hours after the player leaves: 24 is one day |
| Messages | One or more title and body pairs. Each time, one is picked at random |
| Data | Optional text you read back when it opens the game |

Write messages that give a reason to come back ("Your daily puzzle is waiting") rather than only "We miss you". Two or three messages per reminder keep them from feeling repetitive.

If quiet hours would push two reminders onto the same minute, only the earlier one is kept.

### Daily reminders

The Daily Reminders list fires at the same local time every day. The kit schedules them when the game starts and again when the player turns notifications back on. When a reminder has several messages, one is picked each time the game starts and then repeats.

For daily reminders that depend on game state (for example only while a streak is active), schedule them from code with `ScheduleDaily` and `Cancel` instead.

## 6. Quiet hours and the player switch

### Quiet hours

By default nothing fires between 22:00 and 09:00, local time. A notification due in that window fires at its end instead: one due at 23:30 fires at 09:00 the next morning. A daily reminder set inside quiet hours fires at their end every day, and the window shows a warning.

Turn quiet hours off, or change the times, in the **Quiet Hours** section. To let a single notification through, use `IgnoreQuietHours`.

### The player switch

Give players an option to turn reminders off:

```csharp
toggle.isOn = Notifications.Enabled;
toggle.onValueChanged.AddListener(on => Notifications.Enabled = on);

Notifications.OnEnabledChanged += on => { if (on) ScheduleMyReminders(); };
```

- The choice is saved and survives restarts.
- Turning it off cancels every scheduled notification and clears the shade. While off, every schedule call does nothing and returns `false`.
- Turning it on schedules the Daily Reminders list again. Notifications you schedule from code are gone, so schedule them again in `OnEnabledChanged`.

This switch is separate from the system permission: a player can have permission on and your switch off, or the other way round.

## 7. When a notification opens the game

When the player taps a notification, you get its id and your `Data`:

```csharp
// In your first scene: the notification that started the game.
if (Notifications.TryConsumeLaunchNotification(out var opened))
    HandleNotification(opened);

// Taps that bring the game back from the background.
Notifications.OnNotificationOpened += HandleNotification;

void HandleNotification(NotificationInfo n)
{
    if (n.Data == "open:daily") OpenDailyPuzzle();
    if (n.Id == "chest_ready")  OpenChestScreen();
}
```

`TryConsumeLaunchNotification` returns the notification once and then forgets it, so reloading a scene does not repeat it. `Notifications.LaunchNotification` reads it without clearing it.

`OnNotificationReceived` fires for a notification that fires while the player is in the game.

The same tap is reported once. One limit to know: if the player taps the same id twice while the game stays in memory (for example a daily reminder on two days without the game being closed), the second tap may not be reported, because Android and iOS hand back the same "last notification" both times.

## 8. Android channels and icons

### Channels

Android 8 and newer group notifications into channels, and players can turn each one off in the system settings. The default settings have one channel, `default` ("Reminders"). Add more if players might want to turn kinds of notification off separately, for example "Energy and lives" and "Events".

| Field | Meaning |
|---|---|
| Id | Never change it after release: Android remembers the player's choices per id |
| Name / Description | Shown to players in the system settings |
| Importance | Low (no sound), Default (sound), High (sound and pops up) |
| Show Badge / Vibrate | Launcher badge dot and vibration |

Android only lets an app change a channel's name and description after it is created. To change its importance, create a new channel with a new id.

### Icons

Android draws the small icon (in the status bar and the corner of the notification) in a single color, using only its transparent and non-transparent parts. A normal app icon becomes a plain white square.

1. Make a **small icon**: a simple white shape on a transparent background, 96×96 pixels or larger, PNG.
2. Optionally make a **large icon**: a full-color picture shown on the notification, 192×192 or larger.
3. Open **Project Settings → Mobile Notifications → Android → Notification Icons** (the setup window has a button for it), add each image and give it an id, for example `icon_small` and `icon_large`. Set the small icon's type to **Small** and the large one's to **Large**.
4. In the setup window's **Android** section, enter those ids in **Small Icon Id** and **Large Icon Id**.

If an id does not match an icon in the Project Settings, Android shows the app icon.

## 9. iOS

- iOS always uses the app icon. There is nothing to set up for icons.
- **Ask For Alerts / Badge / Sound** choose what the permission dialog asks for. Keep all three for reminders.
- The dialog shows only once per install. After a "no", only the system settings (`Notifications.OpenSettings()`) can turn notifications on.
- Turn off **Project Settings → Mobile Notifications → iOS → Request Authorization on App Launch** (the setup window offers it), so the game decides when to ask.
- The app badge is set to 0 when the game opens unless you turn off **Reset Badge On Open**.

## 10. Testing

### In the Editor

The Editor has no notification system, so the kit simulates one: scheduled notifications go into a list and are logged with **Verbose Logs** on. Enter Play Mode and open the setup window:

- **Request Permission** answers "allow" at once.
- **Schedule Test** schedules a test notification.
- **Simulate Going To Background** schedules the comeback reminders; **Simulate Return To Game** cancels them and reports any tapped notification.
- In the **Scheduled** list, **Fire** acts as if the notification fired while the game was open (`OnNotificationReceived`), and **Tap** acts as if the player tapped it: press **Simulate Going To Background** and then **Simulate Return To Game** to get `OnNotificationOpened`.

### On a device

1. Build to a phone with the Basic Integration sample (Package Manager → Notifications Kit → Samples) or your own test button.
2. Allow notifications, schedule a notification 10 seconds ahead with **IgnoreQuietHours**, and close the game (send it to the background).
3. Check the notification appears, then tap it and check the game reports it.
4. For comeback reminders, set a reminder to a short delay such as 0.02 hours (about a minute) in a test build, leave the game, and wait.
5. Test a "no" to the permission dialog: the game should not ask again, and **Open Settings** should open the right page.

Remember quiet hours when testing in the evening: a test notification at 22:30 waits until morning unless it ignores them.

## 11. Release checklist

- [ ] Mobile Notifications is installed and the setup window shows no warnings.
- [ ] **Request Permission On Start** is off and the game asks at a good moment (unless you chose otherwise).
- [ ] iOS **Request Authorization on App Launch** is off.
- [ ] Android **Reschedule on Device Restart** is on.
- [ ] A small icon is set for Android and looks right in the status bar.
- [ ] Comeback messages are written for your game and translated if the game is.
- [ ] The options screen has a notifications switch tied to `Notifications.Enabled`.
- [ ] The game handles every `Data` value it sends.
- [ ] Verbose Logs is off.
- [ ] Tested on a real Android 13+ phone and a real iPhone.

## 12. Troubleshooting

| Problem | What to check |
|---|---|
| Nothing shows on the device | `Notifications.Permission` is `Allowed`; the player switch is on; the time is not inside quiet hours; the game is in the background (unless **Show While Game Is Open** is on); Mobile Notifications is installed (the window shows ✓) |
| The permission dialog never appears | The player already answered it. On Android 12 and older there is no dialog. Check `CanAskPermission` |
| The dialog appears at launch | Turn off **Request Authorization on App Launch** (iOS) and **Request Permission On Start** |
| Android shows a white square | Set a small icon (section 8) |
| Notifications arrive a few minutes late on Android | Normal: Android groups alarms to save battery |
| Scheduled notifications disappear after a phone restart | Turn on **Reschedule on Device Restart** |
| Comeback reminders never arrive | A `NotificationsService` must be running: leave **Auto Create Service** on, or add the component to your GameServices prefab. Check the reminders have a delay and a message |
| `OnNotificationOpened` never fires | Subscribe early, and also read `TryConsumeLaunchNotification` in the first scene: the launch tap is reported before most scenes subscribe |
| "No settings asset found, using defaults" | Open the setup window once to create the asset |
