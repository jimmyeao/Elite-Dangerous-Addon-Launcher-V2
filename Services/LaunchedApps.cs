using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using Serilog;

namespace Elite_Dangerous_Addon_Launcher_V2.Services
{
    /// <summary>
    /// Remembers which processes this app started, so that only those are closed afterwards and
    /// never a copy the user opened themselves.
    /// </summary>
    public sealed class LaunchedApps
    {
        /// <summary>
        /// A process that exits this soon has probably handed over to another copy of itself.
        /// Programs installed by Steam do this so that Steam becomes their parent.
        /// </summary>
        private static readonly TimeSpan HandOverTime = TimeSpan.FromMinutes(2);

        private const string LauncherSuffix = " Launcher";

        private readonly List<Entry> _entries = new();

        /// <param name="process">Null when the shell did not say which process it started.</param>
        private sealed record Entry(string ExeName, Process? Process, DateTime LaunchedAt);

        /// <param name="launchedAt">Local time from just before the process was started.</param>
        public void Add(string exeName, Process? process, DateTime launchedAt) =>
            _entries.Add(new Entry(Path.GetFileNameWithoutExtension(exeName), process, launchedAt));

        /// <summary>Closes everything that was added and is still running, then forgets it all.</summary>
        public void CloseAll()
        {
            var closed = new HashSet<int>();
            foreach (var entry in _entries)
            {
                foreach (var process in FindRunning(entry))
                {
                    using (process)
                    {
                        if (closed.Add(process.Id))
                            Close(process, entry.ExeName);
                    }
                }
                entry.Process?.Dispose();
            }
            _entries.Clear();
        }

        private static List<Process> FindRunning(Entry entry)
        {
            var found = new List<Process>();
            bool handedOver = true;

            if (entry.Process != null)
            {
                try
                {
                    if (!entry.Process.HasExited)
                    {
                        found.Add(entry.Process);
                        handedOver = false;
                    }
                    else
                    {
                        handedOver = entry.Process.ExitTime - entry.LaunchedAt < HandOverTime;
                    }
                }
                catch (Exception ex)
                {
                    // Runs as administrator, so fall back to looking for it by name and start time
                    Log.Debug(ex, "Cannot query {ExeName}", entry.ExeName);
                }
            }

            if (handedOver)
                found.AddRange(StartedSince(entry.ExeName, entry.LaunchedAt));

            // "Something Launcher.exe" exists to update and start "Something.exe"
            if (entry.ExeName.EndsWith(LauncherSuffix, StringComparison.OrdinalIgnoreCase))
                found.AddRange(StartedSince(entry.ExeName[..^LauncherSuffix.Length], entry.LaunchedAt));

            return found;
        }

        private static IEnumerable<Process> StartedSince(string name, DateTime since)
        {
            return Process.GetProcessesByName(name).Where(process =>
            {
                try
                {
                    if (process.StartTime >= since)
                        return true;
                }
                catch (Exception ex)
                {
                    // Can't tell whose it is, so leave it alone
                    Log.Debug(ex, "Cannot read the start time of {Name}", name);
                }
                process.Dispose();
                return false;
            }).ToList();
        }

        private static void Close(Process process, string name)
        {
            try
            {
                // VoiceAttack does not close when asked
                bool asked = true;
                if (name.Equals("VoiceAttack", StringComparison.OrdinalIgnoreCase))
                    process.Kill();
                else
                    asked = process.CloseMainWindow();

                if (asked)
                    Log.Information("Closed {Name} (ID: {ProcessId})", name, process.Id);
                else
                    Log.Warning("{Name} (ID: {ProcessId}) has no window to close", name, process.Id);
            }
            catch (Exception ex)
            {
                Log.Warning(ex, "Failed to close {Name}", name);
            }
        }
    }
}
