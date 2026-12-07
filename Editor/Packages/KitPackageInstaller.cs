using System.Collections.Generic;
using UnityEditor;
using UnityEditor.PackageManager;
using UnityEditor.PackageManager.Requests;
using UnityEditorInternal;
using UnityEngine;
using PackageInfo = UnityEditor.PackageManager.PackageInfo;

namespace NotificationsKit.Editor
{
    /// <summary>Installs packages from the setup window through the Package Manager.</summary>
    [InitializeOnLoad]
    internal static class KitPackageInstaller
    {
        private static Dictionary<string, string> _installed;
        private static Request _request;
        private static string  _busyLabel;

        public static bool   IsBusy    => _request != null;
        public static string BusyLabel => _busyLabel;

        static KitPackageInstaller()
        {
            Events.registeredPackages += _ => _installed = null;
        }

        /// <summary>Installed version of a package, or null when it is not installed.</summary>
        public static string InstalledVersion(string packageId)
        {
            if (_installed == null)
            {
                _installed = new Dictionary<string, string>();
                foreach (var info in PackageInfo.GetAllRegisteredPackages())
                    _installed[info.name] = info.version;
            }
            return _installed.TryGetValue(packageId, out var version) ? version : null;
        }

        public static bool IsInstalled(string packageId) => InstalledVersion(packageId) != null;

        public static void Install(KitPackage package)
        {
            if (IsBusy) return;
            _busyLabel = "Installing " + package.DisplayName + "…";
            _request   = Client.Add(package.Id);
            EditorApplication.update += Poll;
            Debug.Log(NotificationsKitSettings.LogPrefix + _busyLabel);
        }

        private static void Poll()
        {
            if (_request == null || !_request.IsCompleted) return;
            EditorApplication.update -= Poll;

            var label = _busyLabel.TrimEnd('…');
            if (_request.Status == StatusCode.Failure)
            {
                var message = _request.Error?.message ?? "Unknown error";
                Debug.LogError(NotificationsKitSettings.LogPrefix + $"{label} failed: {message}");
                EditorUtility.DisplayDialog("Notifications Kit", $"{label} failed.\n\n{message}", "OK");
            }
            else
            {
                Debug.Log(NotificationsKitSettings.LogPrefix + label + " done.");
            }

            _request   = null;
            _busyLabel = null;
            _installed = null;
            InternalEditorUtility.RepaintAllViews();
        }
    }
}
