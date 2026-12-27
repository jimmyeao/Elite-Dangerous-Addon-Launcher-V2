using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace Elite_Dangerous_Addon_Launcher_V2.Services
{
    /// <summary>How Elite Dangerous is installed, and therefore how it is started.</summary>
    public enum EliteLauncherType
    {
        Standard,
        Steam,
        Epic,
        Legendary,
        Manual
    }

    /// <summary>
    /// Everything the launcher knows about Elite Dangerous itself: how to recognise it in a
    /// profile, where it is installed, and how to configure an entry for each store.
    /// </summary>
    public static class EliteApps
    {
        private static readonly string[] ProcessNames = { "EDLaunch", "EliteDangerous64" };

        public const string SteamUrl = "steam://rungameid/359320";
        public const string LegendaryUrl = "legendary://launch";
        public const string EpicUrl = "com.epicgames.launcher://apps/9C203B6ED35846E8A4A9FF1E45A45B19%3A0a2d9f6403244d12969e11da6713137b%3A9C203B6ED35846E8A4A9FF1E45A45B19?action=launch&silent=true";

        /// <summary>True while the Frontier launcher or the game itself is running.</summary>
        public static bool IsRunning() => ProcessNames.Any(name =>
        {
            var processes = Process.GetProcessesByName(name);
            foreach (var process in processes)
                process.Dispose();
            return processes.Length > 0;
        });

        public static bool IsElite(MyApp? app)
        {
            if (app == null)
                return false;

            if (IsExe(app, "edlaunch.exe") || IsExe(app, "EliteDangerous64.exe"))
                return true;

            var url = app.WebAppURL ?? "";
            if (url.Contains("rungameid/359320") ||
                url.Contains("com.epicgames.launcher://apps") ||
                url.Contains("legendary://launch"))
                return true;

            var name = (app.Name ?? "").Trim();
            return name.Equals("Elite Dangerous", StringComparison.OrdinalIgnoreCase) ||
                   (name.StartsWith("Elite Dangerous (", StringComparison.OrdinalIgnoreCase) && name.EndsWith(')'));
        }

        /// <summary>
        /// Points <paramref name="app"/> at the chosen installation.
        /// Returns false, leaving the app untouched, when the executable cannot be found.
        /// </summary>
        public static bool Configure(MyApp app, EliteLauncherType type, string? manualPath, string args)
        {
            string? exePath = null;
            string? url = null;

            switch (type)
            {
                case EliteLauncherType.Steam: url = SteamUrl; break;
                case EliteLauncherType.Epic: url = EpicUrl; break;
                case EliteLauncherType.Legendary: url = LegendaryUrl; break;
                case EliteLauncherType.Standard:
                    // Keep a working edlaunch.exe that is already configured, wherever it lives.
                    exePath = ExistingEdLaunch(app) ?? FindEdLaunch();
                    break;
                case EliteLauncherType.Manual: exePath = File.Exists(manualPath) ? manualPath : null; break;
            }

            if (url == null && exePath == null)
                return false;

            app.WebAppURL = url;
            app.ExeName = exePath == null ? null : Path.GetFileName(exePath);
            app.Path = exePath == null ? null : Path.GetDirectoryName(exePath);
            app.Args = args;
            return true;
        }

        public static string DefaultName(EliteLauncherType type) => type switch
        {
            EliteLauncherType.Steam => "Elite Dangerous (Steam)",
            EliteLauncherType.Epic => "Elite Dangerous (Epic)",
            EliteLauncherType.Legendary => "Elite Dangerous (Legendary)",
            _ => "Elite Dangerous"
        };

        public static EliteLauncherType DetectType(MyApp app)
        {
            var url = app.WebAppURL ?? "";
            if (url.Contains("steam://")) return EliteLauncherType.Steam;
            if (url.Contains("epic")) return EliteLauncherType.Epic;
            if (url.Contains("legendary")) return EliteLauncherType.Legendary;
            return string.IsNullOrEmpty(app.ExeName) || IsExe(app, "edlaunch.exe")
                ? EliteLauncherType.Standard
                : EliteLauncherType.Manual;
        }

        public static string? FindEdLaunch()
        {
            var programFiles = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);
            return new List<string>
            {
                Path.Combine(programFiles, "Frontier", "EDLaunch", "edlaunch.exe"),
                Path.Combine(programFiles, "Steam", "steamapps", "common", "Elite Dangerous", "edlaunch.exe")
            }.FirstOrDefault(File.Exists);
        }

        public static bool HasFlag(string? args, string flag) =>
            Regex.IsMatch(args ?? "", FlagPattern(flag), RegexOptions.IgnoreCase);

        /// <summary>Adds or removes one flag, leaving any other arguments as they were.</summary>
        public static string SetFlag(string? args, string flag, bool on)
        {
            args ??= "";
            if (on == HasFlag(args, flag))
                return args.Trim();

            return on
                ? $"{args.Trim()} {flag}".Trim()
                : Regex.Replace(args, FlagPattern(flag), "", RegexOptions.IgnoreCase).Trim();
        }

        private static string FlagPattern(string flag) => $@"(^|\s+){Regex.Escape(flag)}(?=\s|$)";

        private static string? ExistingEdLaunch(MyApp app)
        {
            if (string.IsNullOrEmpty(app.Path) || !IsExe(app, "edlaunch.exe"))
                return null;
            var path = Path.Combine(app.Path, app.ExeName);
            return File.Exists(path) ? path : null;
        }

        private static bool IsExe(MyApp app, string exe) =>
            string.Equals(app.ExeName, exe, StringComparison.OrdinalIgnoreCase);
    }
}
