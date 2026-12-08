using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.PackageManager;
using UnityEngine;

namespace NotificationsKit.Editor
{
    /// <summary>
    /// Keeps the NOTIFICATIONS_KIT scripting define in step with this package: added for Android, iOS and
    /// Standalone whenever the kit is loaded, and removed just before the package is uninstalled, so game code
    /// wrapped in <c>#if NOTIFICATIONS_KIT</c> still compiles once the kit is gone. The kit's own code never uses it.
    /// </summary>
    [InitializeOnLoad]
    internal static class KitDefineSymbol
    {
        internal const string Symbol      = "NOTIFICATIONS_KIT";
        internal const string PackageName = "com.puzzlecraftgames.notificationskit";

        private static readonly NamedBuildTarget[] Targets =
            { NamedBuildTarget.Android, NamedBuildTarget.iOS, NamedBuildTarget.Standalone };

        static KitDefineSymbol()
        {
            Events.registeringPackages += OnRegisteringPackages;
            EditorApplication.delayCall += () => Apply(true);
        }

        // Runs before the Package Manager removes anything, while this code still exists.
        private static void OnRegisteringPackages(PackageRegistrationEventArgs args)
        {
            foreach (var package in args.removed)
            {
                if (package.name != PackageName) continue;
                Apply(false);
                return;
            }
        }

        /// <summary>Adds or removes the symbol on every target, writing only targets that change.</summary>
        internal static void Apply(bool on)
        {
            foreach (var target in Targets)
            {
                try
                {
                    PlayerSettings.GetScriptingDefineSymbols(target, out string[] defines);
                    var updated = WithSymbol(defines, Symbol, on);
                    if (SameList(defines, updated)) continue;
                    PlayerSettings.SetScriptingDefineSymbols(target, updated);
                    Debug.Log(NotificationsKitSettings.LogPrefix + (on ? "Added " : "Removed ") + Symbol +
                              (on ? " to " : " from ") + target.TargetName + " Scripting Define Symbols.");
                }
                catch (Exception exception)
                {
                    // A target whose build support is not installed can refuse; the others still update.
                    Debug.LogWarning(NotificationsKitSettings.LogPrefix + $"Could not update {Symbol} for {target.TargetName}: {exception.Message}");
                }
            }
        }

        /// <summary>
        /// The defines with <paramref name="symbol"/> present once (<paramref name="on"/>) or absent.
        /// Keeps the order, trims entries, and drops empty and repeated ones. A symbol already in the list keeps
        /// its place, so two kits never keep rewriting the list after each other; a new one goes last.
        /// </summary>
        internal static string[] WithSymbol(string[] defines, string symbol, bool on)
        {
            var result = new List<string>();
            var seen   = new HashSet<string>(StringComparer.Ordinal);
            if (defines != null)
            {
                foreach (var raw in defines)
                {
                    var define = raw?.Trim();
                    if (string.IsNullOrEmpty(define) || !seen.Add(define)) continue;
                    if (define == symbol && !on) continue;
                    result.Add(define);
                }
            }
            if (on && !seen.Contains(symbol)) result.Add(symbol);
            return result.ToArray();
        }

        private static bool SameList(string[] a, string[] b)
        {
            a = a ?? Array.Empty<string>();
            if (a.Length != b.Length) return false;
            for (var i = 0; i < a.Length; i++)
                if (a[i] != b[i]) return false;
            return true;
        }
    }
}
