using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Elite_Dangerous_Addon_Launcher_V2.Services
{
    /// <summary>
    /// Starts apps, watches the Elite session that follows, and closes what it started.
    /// </summary>
    public interface IProcessLaunchService
    {
        /// <summary>The launcher and the game have both closed. Raised on a background thread.</summary>
        event EventHandler EliteClosed;

        /// <summary>Elite was launched but has not appeared yet. Raised on a background thread.</summary>
        event EventHandler EliteNotStarted;

        /// <summary>Describes each step while a profile launches.</summary>
        event EventHandler<string> LaunchProgress;

        /// <summary>True while Elite is running or is still expected to start.</summary>
        bool IsEliteSessionActive { get; }

        Task<bool> LaunchAppAsync(MyApp app);

        Task LaunchAllAppsAsync(IEnumerable<MyApp> apps);

        void StopMonitoringElite();

        /// <summary>Closes apps started by this service. Copies the user opened are left alone.</summary>
        void CloseAllLaunchedApps();
    }
}
