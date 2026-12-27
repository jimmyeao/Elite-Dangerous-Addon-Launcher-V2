using System;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using Serilog;

namespace Elite_Dangerous_Addon_Launcher_V2.Services
{
    /// <summary>
    /// Watches one play session, from launch until neither the Frontier launcher nor the game is
    /// left running. It polls because the processes come and go independently: Steam can take
    /// minutes to start the launcher, and the launcher may close while the game carries on.
    /// Events are raised on a background thread.
    /// </summary>
    public sealed class EliteSessionMonitor
    {
        private readonly Func<bool> _isEliteRunning;
        private readonly TimeSpan _pollEvery;
        private readonly TimeSpan _handOverTime;
        private readonly TimeSpan _startNotice;
        private CancellationTokenSource? _current;

        /// <param name="isEliteRunning">True while the launcher or the game is running.</param>
        /// <param name="pollEvery">Time between checks.</param>
        /// <param name="handOverTime">How long both must be gone. Covers the gap between launcher and game.</param>
        /// <param name="startNotice">How long to wait before reporting that Elite has not started.</param>
        public EliteSessionMonitor(Func<bool> isEliteRunning, TimeSpan pollEvery, TimeSpan handOverTime, TimeSpan startNotice)
        {
            _isEliteRunning = isEliteRunning;
            _pollEvery = pollEvery;
            _handOverTime = handOverTime;
            _startNotice = startNotice;
        }

        /// <summary>Elite ran and has now closed.</summary>
        public event EventHandler? Ended;

        /// <summary>Elite has not appeared yet. Watching continues in case it is only slow.</summary>
        public event EventHandler? NotStarted;

        /// <summary>True while Elite is running or is still expected to start.</summary>
        public bool IsActive { get; private set; }

        /// <summary>Starts watching a new session, replacing any earlier one.</summary>
        public void Start()
        {
            Stop();
            _current = new CancellationTokenSource();
            IsActive = true;
            var token = _current.Token;
            _ = Task.Run(() => WatchAsync(token));
        }

        public void Stop()
        {
            _current?.Cancel();
            IsActive = false;
        }

        private async Task WatchAsync(CancellationToken token)
        {
            try
            {
                Log.Information("Waiting for Elite to start");
                var waiting = Stopwatch.StartNew();
                bool noticeGiven = false;

                while (!_isEliteRunning())
                {
                    if (!noticeGiven && waiting.Elapsed >= _startNotice)
                    {
                        Log.Warning("Elite has not started after {Seconds} s, still watching", (int)waiting.Elapsed.TotalSeconds);
                        noticeGiven = true;
                        IsActive = false;
                        NotStarted?.Invoke(this, EventArgs.Empty);
                    }
                    await Task.Delay(_pollEvery, token);
                }

                token.ThrowIfCancellationRequested();
                Log.Information("Elite is running");
                IsActive = true;

                var gone = new Stopwatch();
                while (gone.Elapsed < _handOverTime)
                {
                    await Task.Delay(_pollEvery, token);
                    if (_isEliteRunning())
                        gone.Reset();
                    else
                        gone.Start();
                }

                token.ThrowIfCancellationRequested();
                Log.Information("Elite has closed");
                IsActive = false;
                Ended?.Invoke(this, EventArgs.Empty);
            }
            catch (OperationCanceledException)
            {
                // Replaced by a newer session, or the app is closing
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Elite monitoring stopped unexpectedly");
            }
        }
    }
}
