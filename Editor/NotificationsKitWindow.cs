using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace NotificationsKit.Editor
{
    /// <summary>The setup window: Tools → Notifications Kit → Setup Window.</summary>
    public class NotificationsKitWindow : EditorWindow
    {
        internal const string SettingsAssetPath = "Assets/Resources/NotificationsKit/NotificationsKitSettings.asset";
        internal const string GuideUrl = "https://github.com/kuntal-gupta/notificationskit/blob/main/Documentation~/SetupGuide.md";

        [MenuItem("Tools/Notifications Kit/Setup Window", priority = 1)]
        public static void Open()
        {
            var window = GetWindow<NotificationsKitWindow>("Notifications Kit");
            window.minSize = new Vector2(460, 520);
            window.Show();
        }

        [MenuItem("Tools/Notifications Kit/Select Settings", priority = 2)]
        public static void SelectSettings()
        {
            var settings = LoadOrCreateSettings();
            if (settings != null) Selection.activeObject = settings;
        }

        private NotificationsKitSettings _settings;
        private SerializedObject _serialized;
        private Vector2 _scroll;
        private bool _showGeneral = true, _showQuiet = true, _showComeback = true, _showDaily, _showAndroid, _showIos;
        private string _testTitle = "Test notification";
        private string _testBody  = "It works!";
        private int    _testSeconds = 10;

        // ── Lifecycle ──────────────────────────────────────────────────────────
        private void OnEnable() => Bind();
        private void OnFocus()  => Bind();

        private void OnInspectorUpdate()
        {
            if (KitPackageInstaller.IsBusy || EditorApplication.isPlaying) Repaint();
        }

        private void Bind()
        {
            _settings   = LoadOrCreateSettings();
            _serialized = _settings != null ? new SerializedObject(_settings) : null;
        }

        /// <summary>Loads the settings asset, creating it (and its folders) the first time.</summary>
        internal static NotificationsKitSettings LoadOrCreateSettings()
        {
            var settings = AssetDatabase.LoadAssetAtPath<NotificationsKitSettings>(SettingsAssetPath);
            if (settings != null) return settings;

            var folder = Path.GetDirectoryName(SettingsAssetPath)?.Replace('\\', '/');
            if (!string.IsNullOrEmpty(folder) && !AssetDatabase.IsValidFolder(folder))
            {
                Directory.CreateDirectory(folder);
                AssetDatabase.Refresh();
            }

            settings = CreateInstance<NotificationsKitSettings>();
            AssetDatabase.CreateAsset(settings, SettingsAssetPath);
            AssetDatabase.SaveAssets();
            Debug.Log(NotificationsKitSettings.LogPrefix + "Created " + SettingsAssetPath);
            return settings;
        }

        // ── Drawing ────────────────────────────────────────────────────────────
        private void OnGUI()
        {
            DrawHeader();
            if (_serialized == null || _settings == null)
            {
                EditorGUILayout.HelpBox("The settings asset could not be created.", MessageType.Error);
                if (GUILayout.Button("Try Again")) Bind();
                return;
            }

            _serialized.Update();
            _scroll = EditorGUILayout.BeginScrollView(_scroll);

            DrawPackage();
            DrawProblems();
            if (EditorApplication.isPlaying) DrawPlayMode();

            _showGeneral = Section(_showGeneral, "General", () =>
            {
                Field("enableVerboseLogs", "Verbose Logs");
                Field("autoCreateService");
                if (!_settings.autoCreateService)
                    EditorGUILayout.HelpBox("Add the Notifications Service component to your GameServices prefab, " +
                                            "or comeback reminders and the opened-by-notification check will not run.", MessageType.Info);
                Field("enabledByDefault");
                Field("requestPermissionOnStart");
                Field("showWhileGameIsOpen");
                Field("clearDeliveredOnOpen");
                Field("resetBadgeOnOpen", "Reset Badge On Open (iOS)");
            });

            _showQuiet = Section(_showQuiet, "Quiet Hours", () =>
            {
                var quiet = _serialized.FindProperty("quietHours");
                EditorGUILayout.PropertyField(quiet.FindPropertyRelative("enabled"));
                using (new EditorGUI.DisabledScope(!_settings.quietHours.enabled))
                {
                    TimeRow("From", quiet.FindPropertyRelative("startHour"), quiet.FindPropertyRelative("startMinute"));
                    TimeRow("Until", quiet.FindPropertyRelative("endHour"), quiet.FindPropertyRelative("endMinute"));
                }
                EditorGUILayout.HelpBox("Local time on the player's device. A notification due inside this window fires at its end instead.",
                    MessageType.None);
            });

            _showComeback = Section(_showComeback, "Comeback Reminders", () =>
            {
                Field("comebackEnabled", "Enabled");
                using (new EditorGUI.DisabledScope(!_settings.comebackEnabled))
                    Field("comebackReminders", "Reminders");
                EditorGUILayout.HelpBox("Scheduled when the game goes to the background and cancelled when the player comes back. " +
                                        "Delay is in hours (24 = 1 day). With several messages, one is picked at random.", MessageType.None);
            });

            _showDaily = Section(_showDaily, "Daily Reminders", () =>
            {
                Field("dailyReminders", "Reminders");
                EditorGUILayout.HelpBox("Fire every day at the local time you set. Scheduled at start and when the player turns notifications on. " +
                                        "Schedule your own with Notifications.ScheduleDaily.", MessageType.None);
            });

            _showAndroid = Section(_showAndroid, "Android", DrawAndroid);
            _showIos     = Section(_showIos, "iOS", DrawIos);

            EditorGUILayout.EndScrollView();

            if (_serialized.ApplyModifiedProperties())
            {
                EditorUtility.SetDirty(_settings);
                AssetDatabase.SaveAssetIfDirty(_settings);
            }
        }

        private void DrawHeader()
        {
            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                GUILayout.Label("Notifications Kit", EditorStyles.boldLabel);
                GUILayout.FlexibleSpace();
                if (GUILayout.Button("Select Settings", EditorStyles.toolbarButton)) SelectSettings();
                if (GUILayout.Button("📖 Guide", EditorStyles.toolbarButton)) Application.OpenURL(GuideUrl);
            }
        }

        private void DrawPackage()
        {
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                GUILayout.Label("Package", EditorStyles.boldLabel);
                KitPackageGUI.DrawRow(KitPackages.MobileNotifications);

#if NOTIFICATIONS_ENABLED
                if (MobileNotificationsProjectSettings.IosAsksOnLaunch && !_settings.requestPermissionOnStart)
                {
                    EditorGUILayout.HelpBox("Mobile Notifications is set to ask for permission as soon as an iOS build starts, " +
                                            "before the game can choose a better moment.", MessageType.Warning);
                    if (GUILayout.Button("Turn Off Request Authorization on App Launch"))
                        MobileNotificationsProjectSettings.TurnOffIosAskOnLaunch();
                }
                if (!MobileNotificationsProjectSettings.AndroidReschedulesOnRestart)
                {
                    EditorGUILayout.HelpBox("Android forgets scheduled notifications when the phone restarts, so a 3 or 7 day " +
                                            "comeback reminder can be lost. Reschedule on Device Restart keeps them.", MessageType.Info);
                    if (GUILayout.Button("Turn On Reschedule on Device Restart"))
                        MobileNotificationsProjectSettings.TurnOnAndroidRescheduleOnRestart();
                }
                if (GUILayout.Button("Open Mobile Notifications Project Settings", EditorStyles.miniButton))
                    MobileNotificationsProjectSettings.Open();
#else
                EditorGUILayout.HelpBox("Without this package the kit compiles and runs, but sends nothing on devices. " +
                                        "In the Editor it simulates notifications either way.", MessageType.Info);
#endif
            }
        }

        private void DrawProblems()
        {
            var problems = _settings.Validate();
            if (problems.Count == 0) return;
            EditorGUILayout.HelpBox("• " + string.Join("\n• ", problems), MessageType.Warning);
        }

        private void DrawAndroid()
        {
            Field("androidChannels", "Channels");
            Field("defaultChannelId", "Default Channel");
            EditorGUILayout.HelpBox("Players see each channel as its own switch in the app's notification settings. " +
                                    "Do not change a channel id after release.", MessageType.None);

            GUILayout.Space(4);
            Field("androidSmallIcon", "Small Icon Id");
            Field("androidLargeIcon", "Large Icon Id");
            EditorGUILayout.HelpBox(
                "Icons are added in Project Settings → Mobile Notifications → Android → Notification Icons, each with an id; put that id here.\n" +
                "• Small icon: a white shape on a transparent background (Android draws it in one color). 96×96 or larger. " +
                "Left empty, Android shows the app icon as a plain white square.\n" +
                "• Large icon: optional full-color picture shown on the right, 192×192 or larger.",
                MessageType.None);
#if NOTIFICATIONS_ENABLED
            if (GUILayout.Button("Open Notification Icons", EditorStyles.miniButton)) MobileNotificationsProjectSettings.Open();
#endif
        }

        private void DrawIos()
        {
            Field("iosAlert", "Ask For Alerts");
            Field("iosBadge", "Ask For Badge");
            Field("iosSound", "Ask For Sound");
            EditorGUILayout.HelpBox("iOS uses the app icon for notifications, so there is nothing to set up for icons. " +
                                    "The permission dialog shows only once; after a no, offer Notifications.OpenSettings().",
                MessageType.None);
        }

        // ── Play Mode tools ────────────────────────────────────────────────────
        private void DrawPlayMode()
        {
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                GUILayout.Label("Play Mode", EditorStyles.boldLabel);
                EditorGUILayout.LabelField("Platform", Notifications.PlatformName);
                EditorGUILayout.LabelField("Permission", Notifications.Permission.ToString());

                using (new EditorGUILayout.HorizontalScope())
                {
                    var enabled = EditorGUILayout.Toggle("Enabled (player switch)", Notifications.Enabled);
                    if (enabled != Notifications.Enabled) Notifications.Enabled = enabled;
                }

                using (new EditorGUILayout.HorizontalScope())
                {
                    using (new EditorGUI.DisabledScope(!Notifications.CanAskPermission))
                        if (GUILayout.Button("Request Permission")) Notifications.RequestPermission();
                    if (GUILayout.Button("Cancel All")) Notifications.CancelAll();
                }

                using (new EditorGUILayout.HorizontalScope())
                {
                    _testSeconds = Mathf.Max(1, EditorGUILayout.IntField("Test In (s)", _testSeconds));
                    if (GUILayout.Button("Schedule Test", GUILayout.Width(110)))
                        Notifications.ScheduleIn("test", TimeSpan.FromSeconds(_testSeconds), _testTitle, _testBody,
                            new NotificationOptions { Data = "test", IgnoreQuietHours = true });
                }
                _testTitle = EditorGUILayout.TextField("Test Title", _testTitle);
                _testBody  = EditorGUILayout.TextField("Test Body", _testBody);

                var service = NotificationsService.Current;
                using (new EditorGUI.DisabledScope(service == null))
                {
                    var background = NotificationsService.InBackground;
                    if (GUILayout.Button(background ? "Simulate Return To Game" : "Simulate Going To Background"))
                        service.SimulateBackground(!background);
                }
                if (service == null)
                    EditorGUILayout.HelpBox("No NotificationsService is running.", MessageType.Warning);

                if (Notifications.Platform is EditorNotificationPlatform simulated) DrawScheduled(simulated);
            }
        }

        private static void DrawScheduled(EditorNotificationPlatform simulated)
        {
            var scheduled = simulated.Scheduled;
            GUILayout.Label($"Scheduled ({scheduled.Count})", EditorStyles.miniBoldLabel);
            foreach (var n in scheduled)
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    GUILayout.Label($"{n.FireTime:ddd dd MMM HH:mm}{(n.RepeatDaily ? " daily" : "")}  {n.Id}: {n.Title}",
                        EditorStyles.miniLabel);
                    GUILayout.FlexibleSpace();
                    if (GUILayout.Button(new GUIContent("Fire", "As if it fired while the game is open."), EditorStyles.miniButton, GUILayout.Width(40)))
                        simulated.SimulateReceived(n);
                    if (GUILayout.Button(new GUIContent("Tap", "As if the player tapped it: reported on the next return to the game."),
                            EditorStyles.miniButton, GUILayout.Width(40)))
                        simulated.SimulateTap(n);
                }
            }
            if (Notifications.LaunchNotification != null)
                EditorGUILayout.LabelField("Opened by", Notifications.LaunchNotification.ToString());
        }

        // ── Helpers ────────────────────────────────────────────────────────────
        private void Field(string name, string label = null)
        {
            var property = _serialized.FindProperty(name);
            if (property == null)
            {
                EditorGUILayout.HelpBox($"Missing setting '{name}'.", MessageType.Error);
                return;
            }
            if (label == null) EditorGUILayout.PropertyField(property, true);
            else EditorGUILayout.PropertyField(property, new GUIContent(label, property.tooltip), true);
        }

        private static void TimeRow(string label, SerializedProperty hour, SerializedProperty minute)
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUILayout.PrefixLabel(label);
                hour.intValue   = Mathf.Clamp(EditorGUILayout.IntField(hour.intValue, GUILayout.Width(40)), 0, 23);
                GUILayout.Label(":", GUILayout.Width(8));
                minute.intValue = Mathf.Clamp(EditorGUILayout.IntField(minute.intValue, GUILayout.Width(40)), 0, 59);
                GUILayout.FlexibleSpace();
            }
        }

        private static bool Section(bool open, string title, Action draw)
        {
            // A plain foldout: lists drawn inside a foldout header group log a nesting error.
            open = EditorGUILayout.Foldout(open, title, true, EditorStyles.foldoutHeader);
            if (open)
            {
                EditorGUI.indentLevel++;
                draw();
                EditorGUI.indentLevel--;
                GUILayout.Space(4);
            }
            return open;
        }
    }
}
