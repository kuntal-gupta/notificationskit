using UnityEditor;
using UnityEngine;

namespace NotificationsKit.Editor
{
    /// <summary>Package rows for the setup window.</summary>
    internal static class KitPackageGUI
    {
        private static readonly Color Green = new Color(0.30f, 0.80f, 0.45f);

        private static GUIStyle _wrapMini;
        private static GUIStyle WrapMini => _wrapMini ??= new GUIStyle(EditorStyles.miniLabel) { wordWrap = true };

        public static void DrawRow(KitPackage package)
        {
            var version = KitPackageInstaller.InstalledVersion(package.Id);

            using (new EditorGUILayout.HorizontalScope())
            {
                var previous = GUI.contentColor;
                GUI.contentColor = version != null ? Green : Color.gray;
                GUILayout.Label(version != null ? "✓" : "○", EditorStyles.boldLabel, GUILayout.Width(16));
                GUI.contentColor = previous;

                GUILayout.Label(package.DisplayName, EditorStyles.label);
                GUILayout.FlexibleSpace();

                using (new EditorGUI.DisabledScope(KitPackageInstaller.IsBusy))
                {
                    if (version == null)
                    {
                        if (GUILayout.Button("Install", GUILayout.Width(70)))
                            KitPackageInstaller.Install(package);
                    }
                    else
                    {
                        GUILayout.Label("v" + version, EditorStyles.miniLabel, GUILayout.Width(70));
                    }
                }

                if (GUILayout.Button("Docs", EditorStyles.miniButton, GUILayout.Width(42)))
                    Application.OpenURL(package.DocsUrl);
            }

            var detail = package.Id + (string.IsNullOrEmpty(package.Note) ? "" : "  ·  " + package.Note);
            GUILayout.Label(detail, WrapMini);
            DrawBusy();
        }

        public static void DrawBusy()
        {
            if (!KitPackageInstaller.IsBusy) return;
            EditorGUILayout.HelpBox(KitPackageInstaller.BusyLabel + " Unity recompiles when it finishes.", MessageType.None);
        }
    }
}
