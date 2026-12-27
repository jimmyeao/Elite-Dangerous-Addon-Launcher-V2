using Serilog;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace Elite_Dangerous_Addon_Launcher_V2.Services
{
    /// <summary>
    /// Service for launching and monitoring processes
    /// </summary>
    public class ProcessLaunchService : IProcessLaunchService
    {
        private readonly LaunchedApps _launchedApps = new();
        private readonly EliteSessionMonitor _session = new(
            EliteApps.IsRunning,
            pollEvery: TimeSpan.FromSeconds(1),
            handOverTime: TimeSpan.FromSeconds(5),
            startNotice: TimeSpan.FromMinutes(2));

        public event EventHandler<string> LaunchProgress;

        public event EventHandler EliteClosed
        {
            add => _session.Ended += value;
            remove => _session.Ended -= value;
        }

        public event EventHandler EliteNotStarted
        {
            add => _session.NotStarted += value;
            remove => _session.NotStarted -= value;
        }

        public bool IsEliteSessionActive => _session.IsActive;

        public async Task<bool> LaunchAppAsync(MyApp app)
        {
            if (app == null)
            {
                Log.Warning("Attempted to launch null app");
                return false;
            }

            Log.Information("Launching app: {AppName}", app.Name);

            app.LaunchState = LaunchState.Starting;

            // Web launches cover Steam, Epic, Legendary and websites
            bool started = !string.IsNullOrEmpty(app.WebAppURL)
                ? LaunchWebApp(app)
                : LaunchLocalApp(app);

            app.LaunchState = started ? LaunchState.Started : LaunchState.Failed;
            return started;
        }

        public async Task LaunchAllAppsAsync(IEnumerable<MyApp> apps)
        {
            if (apps == null)
                return;

            var enabledApps = apps.Where(a => a.IsEnabled).OrderBy(a => a.Order).ToList();
            int totalApps = enabledApps.Count;
            int currentApp = 0;

            foreach (var app in enabledApps)
            {
                currentApp++;
                LaunchProgress?.Invoke(this, $"Launching {app.Name} ({currentApp}/{totalApps})...");

                await LaunchAppAsync(app);

                // Apply configured launch delay
                if (app.LaunchDelay > 0)
                {
                    Log.Information("Waiting {Delay} seconds before next launch (configured delay for {AppName})", app.LaunchDelay, app.Name);

                    // Report countdown for delays > 1 second
                    if (app.LaunchDelay > 1)
                    {
                        for (int i = app.LaunchDelay; i > 0; i--)
                        {
                            LaunchProgress?.Invoke(this, $"Waiting {i} second(s) before next app...");
                            await Task.Delay(1000);
                        }
                    }
                    else
                    {
                        await Task.Delay(app.LaunchDelay * 1000);
                    }
                }
                else
                {
                    // Default small delay to prevent race conditions
                    await Task.Delay(100);
                }
            }

            LaunchProgress?.Invoke(this, "All apps launched!");
            Log.Information("Finished launching all enabled apps");
        }

        public void StopMonitoringElite() => _session.Stop();

        public void CloseAllLaunchedApps() => _launchedApps.CloseAll();

        private bool LaunchWebApp(MyApp app)
        {
            try
            {
                Process.Start(new ProcessStartInfo(app.WebAppURL) { UseShellExecute = true });
                Log.Information("Launched {AppName} via {WebAppURL}", app.Name, app.WebAppURL);

                if (EliteApps.IsElite(app))
                {
                    app.IsRunning = true;
                    _session.Start();
                }

                return true;
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Error launching {AppName}", app.Name);
                app.LaunchError = ex.Message;
                return false;
            }
        }

        private bool LaunchLocalApp(MyApp app)
        {
            string path = Path.Combine(app.Path ?? "", app.ExeName ?? "");
            string args = PrepareArguments(app);

            if (!File.Exists(path))
            {
                Log.Warning("File not found: {Path}", path);
                app.LaunchError = path.Length == 0 ? "No program chosen. Edit this app to pick one." : $"Not found: {path}";
                return false;
            }

            try
            {
                var info = new ProcessStartInfo(path)
                {
                    Arguments = args,
                    UseShellExecute = true,
                    WorkingDirectory = app.Path
                };

                var launchedAt = DateTime.Now;

                // This is null when the shell hands over to a process that is already running,
                // as it does for ClickOnce shortcuts. The app has still been started.
                Process proc = Process.Start(info);
                app.IsRunning = proc != null;

                if (EliteApps.IsElite(app))
                {
                    proc?.Dispose();
                    _session.Start();
                }
                else
                {
                    _launchedApps.Add(app.ExeName, proc, launchedAt);
                }

                Log.Information("Launched {AppName}", app.Name);
                return true;
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Error launching {AppName}", app.Name);
                app.LaunchError = ex.Message;
                return false;
            }
        }

        private string PrepareArguments(MyApp app)
        {
            // Special handling for TARGET
            if (string.Equals(app.ExeName, "targetgui.exe", StringComparison.OrdinalIgnoreCase))
            {
                return $"-r \"{app.Args}\"";
            }

            return app.Args ?? string.Empty;
        }
    }
}
