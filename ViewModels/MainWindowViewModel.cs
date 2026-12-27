using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using System.Windows.Threading;
using Elite_Dangerous_Addon_Launcher_V2.Commands;
using Elite_Dangerous_Addon_Launcher_V2.Services;
using Newtonsoft.Json;
using Serilog;

namespace Elite_Dangerous_Addon_Launcher_V2.ViewModels
{
    /// <summary>
    /// All behaviour behind the main window: profiles, their apps, launching and settings.
    /// Anything that needs a window goes through <see cref="IDialogService"/>.
    /// </summary>
    public class MainWindowViewModel : ViewModelBase
    {
        private const string JsonFilter = "JSON file (*.json)|*.json";

        private readonly IProfileService _profileService;
        private readonly ISettingsService _settingsService;
        private readonly IProcessLaunchService _processLaunchService;
        private readonly IDialogService _dialogs;
        private readonly DispatcherTimer _statusTimer;
        private readonly DispatcherTimer _saveTimer;

        private Settings _settings = new Settings();
        private Profile? _currentProfile;
        private MyApp? _selectedApp;
        private string _statusMessage = "";
        private bool _isLoading = true;
        private bool _isLaunching;
        private bool _isWaitingForElite;
        private bool _isSettingsOpen;
        private bool _eliteClosedDuringLaunch;

        public MainWindowViewModel(
            IProfileService profileService,
            ISettingsService settingsService,
            IProcessLaunchService processLaunchService,
            IDialogService dialogs)
        {
            _profileService = profileService;
            _settingsService = settingsService;
            _processLaunchService = processLaunchService;
            _dialogs = dialogs;

            LaunchAllCommand = new AsyncRelayCommand(LaunchAllAppsAsync, () => CanLaunch);
            LaunchSingleCommand = new AsyncRelayCommand(p => LaunchSingleAppAsync((MyApp)p), p => p is MyApp);

            AddAppCommand = new RelayCommand(AddApp, () => CurrentProfile != null);
            AddEliteCommand = new RelayCommand(AddElite, () => CurrentProfile != null);
            EditAppCommand = new RelayCommand(p => EditApp((MyApp)p), p => p is MyApp);
            RemoveAppCommand = new RelayCommand(p => RemoveApp((MyApp)p), p => p is MyApp);
            MoveAppUpCommand = new RelayCommand(p => MoveApp((MyApp)p, -1), p => CanMove(p, -1));
            MoveAppDownCommand = new RelayCommand(p => MoveApp((MyApp)p, 1), p => CanMove(p, 1));
            CopyAppToProfileCommand = new RelayCommand(p => CopyAppToProfile((Profile)p), p => p is Profile && SelectedApp != null);

            AddProfileCommand = new RelayCommand(AddProfile);
            DuplicateProfileCommand = new RelayCommand(DuplicateProfile, () => CurrentProfile != null);
            RenameProfileCommand = new RelayCommand(RenameProfile, () => CurrentProfile != null);
            DeleteProfileCommand = new RelayCommand(DeleteProfile, () => CurrentProfile != null);
            ToggleDefaultProfileCommand = new RelayCommand(ToggleDefaultProfile, () => CurrentProfile != null);

            ExportProfilesCommand = new RelayCommand(ExportProfiles, () => Profiles.Count > 0);
            ImportProfilesCommand = new RelayCommand(ImportProfiles);
            ShowLogsCommand = new RelayCommand(ShowLogs);
            ShowWhatsNewCommand = new RelayCommand(_dialogs.ShowWhatsNew);
            ToggleSettingsCommand = new RelayCommand(() => IsSettingsOpen = !IsSettingsOpen);

            _processLaunchService.EliteClosed += OnEliteClosed;
            _processLaunchService.EliteNotStarted += OnEliteNotStarted;
            _processLaunchService.LaunchProgress += OnLaunchProgress;

            _statusTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(3) };
            _statusTimer.Tick += (_, _) => UpdateRunningStatus();

            // One drag changes several apps, so group the resulting saves into one.
            _saveTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(300) };
            _saveTimer.Tick += async (_, _) =>
            {
                _saveTimer.Stop();
                await SaveProfilesAsync();
            };
        }

        /// <summary>Raised once every app has started, when the window should get out of the way.</summary>
        public event EventHandler? LaunchCompleted;

        #region Profiles and apps

        public ObservableCollection<Profile> Profiles => AppState.Instance.Profiles;

        public IEnumerable<Profile> OtherProfiles => Profiles.Where(p => p != CurrentProfile).ToList();

        public Profile? CurrentProfile
        {
            get => _currentProfile;
            set
            {
                var previous = _currentProfile;
                if (!SetProperty(ref _currentProfile, value))
                    return;

                if (previous != null)
                {
                    previous.Apps.CollectionChanged -= OnAppsCollectionChanged;
                    foreach (var app in previous.Apps)
                        app.PropertyChanged -= OnAppPropertyChanged;
                }

                if (value != null)
                {
                    value.Apps.CollectionChanged += OnAppsCollectionChanged;
                    foreach (var app in value.Apps)
                        app.PropertyChanged += OnAppPropertyChanged;
                }

                AppState.Instance.CurrentProfile = value;
                SelectedApp = null;
                if (value != null)
                    IsSettingsOpen = false;

                OnPropertyChanged(nameof(HasProfile));
                OnPropertyChanged(nameof(OtherProfiles));
                RefreshSequence();
                UpdateRunningStatus();
            }
        }

        public bool HasProfile => CurrentProfile != null;

        public MyApp? SelectedApp
        {
            get => _selectedApp;
            set
            {
                if (SetProperty(ref _selectedApp, value))
                    AppState.Instance.SelectedApp = value;
            }
        }

        public bool IsMissingElite => CurrentProfile != null && !CurrentProfile.Apps.Any(EliteApps.IsElite);

        /// <summary>What Launch will do, in a sentence.</summary>
        public string Summary
        {
            get
            {
                int total = CurrentProfile?.Apps.Count ?? 0;
                int enabled = CurrentProfile?.Apps.Count(a => a.IsEnabled) ?? 0;

                if (total == 0) return "Nothing to launch yet";
                if (enabled == 0) return "Every app is switched off";
                if (enabled == total) return total == 1 ? "1 app will launch" : $"{total} apps will launch in this order";
                return $"{enabled} of {total} apps will launch in this order";
            }
        }

        #endregion

        #region Launch state

        public string StatusMessage { get => _statusMessage; set => SetProperty(ref _statusMessage, value); }

        public bool IsLoading { get => _isLoading; private set => SetProperty(ref _isLoading, value); }

        public bool IsLaunching
        {
            get => _isLaunching;
            private set
            {
                if (SetProperty(ref _isLaunching, value))
                    OnPropertyChanged(nameof(LaunchLabel));
            }
        }

        public bool IsWaitingForElite
        {
            get => _isWaitingForElite;
            private set
            {
                if (SetProperty(ref _isWaitingForElite, value))
                {
                    OnPropertyChanged(nameof(LaunchLabel));
                    CommandManager.InvalidateRequerySuggested();
                }
            }
        }

        public string LaunchLabel => IsLaunching ? "Launching…" : IsWaitingForElite ? "Launched" : "Launch";

        private bool CanLaunch => !IsLoading && !IsLaunching && !IsWaitingForElite &&
                                  CurrentProfile?.Apps.Any(a => a.IsEnabled) == true;

        #endregion

        #region Settings

        public bool IsSettingsOpen { get => _isSettingsOpen; set => SetProperty(ref _isSettingsOpen, value); }

        public bool CloseAllAppsOnExit
        {
            get => _settings.CloseAllAppsOnExit;
            set => ChangeSetting(() => _settings.CloseAllAppsOnExit = value);
        }

        public bool AlsoCloseThisApp
        {
            get => _settings.AlsoCloseThisApp;
            set => ChangeSetting(() => _settings.AlsoCloseThisApp = value);
        }

        public bool MinimizeToTray
        {
            get => _settings.MinimizeToTray;
            set => ChangeSetting(() => _settings.MinimizeToTray = value);
        }

        public bool IsDarkTheme
        {
            get => _settings.Theme != "Light";
            set
            {
                if (value == IsDarkTheme)
                    return;
                ChangeSetting(() => _settings.Theme = value ? "Dark" : "Light");
                ThemeService.Apply(value);
            }
        }

        public string ApplicationVersion { get; } =
            Assembly.GetExecutingAssembly().GetName().Version?.ToString(3) ?? "";

        private async void ChangeSetting(Action change)
        {
            change();
            OnPropertyChanged("");
            try
            {
                await _settingsService.SaveSettingsAsync(_settings);
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Could not save settings");
                StatusMessage = $"Settings not saved: {ex.Message}";
            }
        }

        #endregion

        #region Commands

        public ICommand LaunchAllCommand { get; }
        public ICommand LaunchSingleCommand { get; }
        public ICommand AddAppCommand { get; }
        public ICommand AddEliteCommand { get; }
        public ICommand EditAppCommand { get; }
        public ICommand RemoveAppCommand { get; }
        public ICommand MoveAppUpCommand { get; }
        public ICommand MoveAppDownCommand { get; }
        public ICommand CopyAppToProfileCommand { get; }
        public ICommand AddProfileCommand { get; }
        public ICommand DuplicateProfileCommand { get; }
        public ICommand RenameProfileCommand { get; }
        public ICommand DeleteProfileCommand { get; }
        public ICommand ToggleDefaultProfileCommand { get; }
        public ICommand ExportProfilesCommand { get; }
        public ICommand ImportProfilesCommand { get; }
        public ICommand ShowLogsCommand { get; }
        public ICommand ShowWhatsNewCommand { get; }
        public ICommand ToggleSettingsCommand { get; }

        #endregion

        #region Startup and shutdown

        public async Task InitializeAsync(string? profileName, bool autoLaunch)
        {
            bool profileFound = true;
            try
            {
                _settings = await _settingsService.LoadSettingsAsync();
                ThemeService.Apply(IsDarkTheme);

                AppState.Instance.Profiles = await _profileService.LoadProfilesAsync();
                OnPropertyChanged(""); // Settings and profiles were both replaced

                var requested = string.IsNullOrWhiteSpace(profileName)
                    ? null
                    : _profileService.GetProfileByName(Profiles, profileName);
                profileFound = requested != null || string.IsNullOrWhiteSpace(profileName);

                CurrentProfile = requested ?? _profileService.GetDefaultProfile(Profiles);
                Log.Information("Started with profile {ProfileName}", CurrentProfile?.Name ?? "(none)");

                if (!profileFound)
                    StatusMessage = $"There is no profile called \"{profileName}\".";
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Error during initialization");
                StatusMessage = $"Could not load your profiles: {ex.Message}";
            }
            finally
            {
                IsLoading = false;
                _statusTimer.Start();
                CommandManager.InvalidateRequerySuggested();
            }

            // Never launch a different profile from the one a shortcut asked for.
            if (autoLaunch && profileFound)
                await LaunchAllAppsAsync();
        }

        public void Cleanup()
        {
            _statusTimer.Stop();
            _processLaunchService.StopMonitoringElite();
            _processLaunchService.EliteClosed -= OnEliteClosed;
            _processLaunchService.EliteNotStarted -= OnEliteNotStarted;
            _processLaunchService.LaunchProgress -= OnLaunchProgress;

            if (_saveTimer.IsEnabled)
            {
                _saveTimer.Stop();
                // Off the UI thread, which is blocked here until the file is written.
                Task.Run(SaveProfilesAsync).Wait(TimeSpan.FromSeconds(5));
            }
        }

        #endregion

        #region Launching

        public async Task LaunchAllAppsAsync()
        {
            if (!CanLaunch)
                return;

            var profile = CurrentProfile!;
            var apps = profile.Apps.Where(a => a.IsEnabled).ToList();
            foreach (var app in profile.Apps)
                app.LaunchState = LaunchState.None;

            Log.Information("Launching profile {ProfileName}", profile.Name);
            _eliteClosedDuringLaunch = false;
            IsLaunching = true;
            try
            {
                await _processLaunchService.LaunchAllAppsAsync(apps);
            }
            finally
            {
                IsLaunching = false;
            }

            if (_eliteClosedDuringLaunch)
            {
                EndSession();
                return;
            }

            bool eliteStarted = _processLaunchService.IsEliteSessionActive;
            IsWaitingForElite = eliteStarted;

            var failed = apps.Where(a => a.LaunchState == LaunchState.Failed).ToList();
            if (failed.Count > 0)
            {
                // Stay on screen so the problem is seen.
                StatusMessage = failed.Count == 1
                    ? $"{failed[0].Name} didn't start."
                    : $"{failed.Count} of {apps.Count} apps didn't start.";
                return;
            }

            StatusMessage = eliteStarted
                ? CloseAllAppsOnExit ? "All apps started. They will close when Elite does." : "All apps started."
                : "All apps started.";
            LaunchCompleted?.Invoke(this, EventArgs.Empty);
        }

        private async Task LaunchSingleAppAsync(MyApp app)
        {
            StatusMessage = $"Starting {app.Name}…";
            bool started = await _processLaunchService.LaunchAppAsync(app);
            StatusMessage = started ? $"{app.Name} started." : $"{app.Name} didn't start.";
        }

        private void OnLaunchProgress(object? sender, string message) =>
            Application.Current.Dispatcher.Invoke(() => StatusMessage = message);

        // BeginInvoke, so that closing the app cannot leave the monitor waiting for the UI.
        private void OnEliteClosed(object? sender, EventArgs e) =>
            Application.Current?.Dispatcher.BeginInvoke(() =>
            {
                // Let the remaining apps start first, or they would be missed when closing.
                if (IsLaunching)
                    _eliteClosedDuringLaunch = true;
                else
                    EndSession();
            });

        private void OnEliteNotStarted(object? sender, EventArgs e) =>
            Application.Current?.Dispatcher.BeginInvoke(() =>
            {
                IsWaitingForElite = false;
                StatusMessage = "Elite hasn't started yet. You can launch again, or keep waiting.";
            });

        private async void EndSession()
        {
            IsWaitingForElite = false;
            foreach (var app in Profiles.SelectMany(p => p.Apps))
            {
                if (app.LaunchState == LaunchState.Started)
                    app.LaunchState = LaunchState.None;
            }

            if (!CloseAllAppsOnExit)
            {
                StatusMessage = "Elite closed.";
                return;
            }

            _processLaunchService.CloseAllLaunchedApps();
            StatusMessage = "Elite closed, and the apps started with it.";

            if (AlsoCloseThisApp)
            {
                await Task.Delay(1000); // Long enough to read the message
                Application.Current.Shutdown();
            }
        }

        private void UpdateRunningStatus()
        {
            if (CurrentProfile == null)
                return;

            var running = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var process in Process.GetProcesses())
            {
                using (process)
                {
                    try { running.Add(process.ProcessName); }
                    catch (InvalidOperationException) { } // Exited while we were looking
                }
            }

            bool eliteRunning = running.Contains("EDLaunch") || running.Contains("EliteDangerous64");

            foreach (var app in CurrentProfile.Apps)
            {
                if (app.LaunchState == LaunchState.Starting)
                    continue;
                if (EliteApps.IsElite(app))
                    app.IsRunning = eliteRunning;
                else if (string.IsNullOrEmpty(app.WebAppURL) && !string.IsNullOrEmpty(app.ExeName))
                    app.IsRunning = running.Contains(Path.GetFileNameWithoutExtension(app.ExeName));
            }
        }

        #endregion

        #region App commands

        private void AddApp()
        {
            var app = new MyApp { IsEnabled = true };
            if (_dialogs.EditApp(app, isNew: true))
                CurrentProfile!.Apps.Add(app);
        }

        private void AddElite()
        {
            var app = new MyApp { IsEnabled = true };
            if (_dialogs.ConfigureElite(app, isNew: true))
                CurrentProfile!.Apps.Insert(0, app);
        }

        private void EditApp(MyApp app)
        {
            bool changed = EliteApps.IsElite(app)
                ? _dialogs.ConfigureElite(app, isNew: false)
                : _dialogs.EditApp(app, isNew: false);

            if (changed)
            {
                app.LaunchState = LaunchState.None; // An earlier failure may now be fixed
                RefreshSequence();
            }
        }

        private void RemoveApp(MyApp app)
        {
            if (_dialogs.Confirm("Remove app", $"Remove {app.Name} from {CurrentProfile!.Name}? The program itself stays installed.", "Remove"))
                CurrentProfile.Apps.Remove(app);
        }

        private bool CanMove(object parameter, int offset)
        {
            if (parameter is not MyApp app || CurrentProfile == null)
                return false;
            int index = CurrentProfile.Apps.IndexOf(app);
            return index >= 0 && index + offset >= 0 && index + offset < CurrentProfile.Apps.Count;
        }

        private void MoveApp(MyApp app, int offset)
        {
            int index = CurrentProfile!.Apps.IndexOf(app);
            CurrentProfile.Apps.Move(index, index + offset);
            SelectedApp = app;
        }

        private void CopyAppToProfile(Profile target)
        {
            var copy = SelectedApp!.DeepCopy();
            copy.Order = target.Apps.Count;
            target.Apps.Add(copy);
            QueueSave();
            StatusMessage = $"{copy.Name} copied to {target.Name}.";
        }

        #endregion

        #region Profile commands

        private void AddProfile()
        {
            var name = _dialogs.PromptProfileName("New profile", "Create profile", "", ProfileNames());
            if (name != null)
                AddAndSelect(new Profile { Name = name, IsDefault = Profiles.Count == 0 });
        }

        private void DuplicateProfile()
        {
            var source = CurrentProfile!;
            var name = _dialogs.PromptProfileName("Duplicate profile", "Duplicate", $"{source.Name} copy", ProfileNames());
            if (name == null)
                return;

            var copy = new Profile { Name = name };
            foreach (var app in source.Apps)
                copy.Apps.Add(app.DeepCopy());
            AddAndSelect(copy);
        }

        private void RenameProfile()
        {
            var profile = CurrentProfile!;
            var others = ProfileNames().Where(n => n != profile.Name).ToArray();
            var name = _dialogs.PromptProfileName("Rename profile", "Rename", profile.Name, others);
            if (name == null)
                return;

            profile.Name = name;
            QueueSave();
        }

        private void DeleteProfile()
        {
            var profile = CurrentProfile!;
            if (!_dialogs.Confirm("Delete profile", $"Delete {profile.Name} and its list of apps? The programs themselves stay installed.", "Delete"))
                return;

            CurrentProfile = null;
            Profiles.Remove(profile);
            CurrentProfile = _profileService.GetDefaultProfile(Profiles);
            QueueSave();
        }

        private void ToggleDefaultProfile()
        {
            bool makeDefault = !CurrentProfile!.IsDefault;
            foreach (var profile in Profiles)
                profile.IsDefault = makeDefault && profile == CurrentProfile;
            QueueSave();
        }

        private void AddAndSelect(Profile profile)
        {
            Profiles.Add(profile);
            CurrentProfile = profile;
            QueueSave();
        }

        private string[] ProfileNames() => Profiles.Select(p => p.Name).ToArray();

        private void ExportProfiles()
        {
            var path = _dialogs.PickFileToSave(JsonFilter, "Elite launcher profiles.json");
            if (path == null)
                return;

            try
            {
                File.WriteAllText(path, JsonConvert.SerializeObject(Profiles, Formatting.Indented));
                _dialogs.ShowMessage("Profiles exported", $"Saved to {path}");
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Export failed");
                _dialogs.ShowMessage("Profiles not exported", ex.Message);
            }
        }

        private void ImportProfiles()
        {
            var path = _dialogs.PickFileToOpen(JsonFilter);
            if (path == null)
                return;

            List<Profile>? imported;
            try
            {
                imported = JsonConvert.DeserializeObject<List<Profile>>(File.ReadAllText(path));
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Import failed");
                imported = null;
            }

            if (imported == null || imported.Count == 0 || imported.Any(p => p?.Apps == null || string.IsNullOrEmpty(p.Name)))
            {
                _dialogs.ShowMessage("Nothing imported", "That file doesn't contain any launcher profiles. Your current profiles are unchanged.");
                return;
            }

            if (Profiles.Count > 0 && !_dialogs.Confirm("Import profiles",
                    $"Replace your {Profiles.Count} current profile(s) with {imported.Count} from this file?", "Replace profiles"))
                return;

            CurrentProfile = null;
            Profiles.Clear();
            foreach (var profile in imported)
                Profiles.Add(profile);
            CurrentProfile = _profileService.GetDefaultProfile(Profiles);
            QueueSave();
        }

        private void ShowLogs()
        {
            try
            {
                Process.Start(new ProcessStartInfo(LoggingConfig.logFileFullPath!) { UseShellExecute = true });
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Failed to open log file");
                _dialogs.ShowMessage("Could not open the log", ex.Message);
            }
        }

        #endregion

        #region Saving

        private void OnAppsCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
        {
            if (e.Action != NotifyCollectionChangedAction.Move)
            {
                foreach (MyApp app in e.OldItems ?? Array.Empty<MyApp>())
                    app.PropertyChanged -= OnAppPropertyChanged;
                foreach (MyApp app in e.NewItems ?? Array.Empty<MyApp>())
                    app.PropertyChanged += OnAppPropertyChanged;
            }

            RefreshSequence();
            QueueSave();
        }

        private void OnAppPropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(MyApp.IsEnabled))
                RefreshSequence();
            if (MyApp.IsSaved(e.PropertyName!))
                QueueSave();
        }

        /// <summary>
        /// Makes the launch order match the list on screen, and numbers the apps that will launch.
        /// </summary>
        private void RefreshSequence()
        {
            int order = 0, number = 0;
            foreach (var app in CurrentProfile?.Apps ?? Enumerable.Empty<MyApp>())
            {
                app.Order = order++;
                app.LaunchNumber = app.IsEnabled ? ++number : 0;
            }

            OnPropertyChanged(nameof(Summary));
            OnPropertyChanged(nameof(IsMissingElite));
            CommandManager.InvalidateRequerySuggested();
        }

        private void QueueSave()
        {
            _saveTimer.Stop();
            _saveTimer.Start();
        }

        private async Task SaveProfilesAsync()
        {
            try
            {
                await _profileService.SaveProfilesAsync(Profiles);
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Could not save profiles");
                StatusMessage = $"Profiles not saved: {ex.Message}";
            }
        }

        #endregion
    }
}
