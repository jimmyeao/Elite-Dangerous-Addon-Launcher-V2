# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project Overview

Elite Dangerous Addon Launcher V2 is a WPF desktop application that manages the launching of Elite Dangerous alongside companion apps and websites. Users create profiles with different sets of applications (e.g., VR vs Non-VR), and the launcher handles starting all enabled apps in order, monitoring Elite processes, and optionally closing all launched apps when Elite exits.

## Build and Run

**Build the solution:**
```bash
dotnet build "Elite Dangerous Addon Launcher V2.csproj"
```

**Run in Debug mode:**
```bash
dotnet run --project "Elite Dangerous Addon Launcher V2.csproj"
```

**Build for Release:**
```bash
dotnet build "Elite Dangerous Addon Launcher V2.csproj" -c Release
```

**Package a release:** follow the steps at the top of `installer/ClickOnce.proj`. Do not use Publish in Visual Studio, which leaves files unsigned.

**Command-line arguments:**
- `/profile="profilename"` - Load a specific profile
- `/autolaunch` - Automatically launch all enabled apps in the profile

**Develop without touching real profiles:** set the `EDAL_DATA_DIR` environment variable to another folder.

## Technology Stack

- **Framework:** .NET 10 (net10.0-windows10.0.22621.0)
- **UI:** WPF. Own palette and control styles in `Themes/`; Material Design Themes 5.4 supplies icons and menus
- **Logging:** Serilog with file and console sinks
- **Serialization:** Newtonsoft.Json for profile persistence
- **Drag-Drop:** GongSolutions.Wpf.DragDrop for reordering apps

## Architecture

This application follows the **MVVM (Model-View-ViewModel)** pattern with a clean separation of concerns.

### Application Folders Structure

- **Services/** - Business logic (ProfileService, SettingsService, ProcessLaunchService, EliteApps, DialogService, ThemeService)
- **Themes/** - `Palette.Dark.xaml` / `Palette.Light.xaml` (same keys, swapped at runtime) and `Controls.xaml` (all control styles)
- **Helpers/** - Converters, attached behaviours, title bar colouring
- **ViewModels/** - Presentation logic with data binding and commands
- **Commands/** - ICommand implementations (RelayCommand, AsyncRelayCommand)
- **Views/** - XAML files and minimal code-behind
- **Models/** - Data models (Profile, MyApp, Settings)

### Core Data Models

**AppState (AppState.cs)** - Singleton pattern for global application state
- Manages the observable collection of Profiles
- Tracks CurrentProfile and SelectedApp
- Implements INotifyPropertyChanged for UI binding

**Profile (Profile.cs)** - Represents a launch configuration
- Contains an ObservableCollection of MyApp items
- Has Name and IsDefault properties
- Implements custom drag-drop handler (ProfileDropHandler)
- **Important:** Uses `[JsonIgnore]` on DropHandler property to prevent serialization issues
- Uses `[OnDeserialized]` callback to reinitialize DropHandler after JSON deserialization
- Apps property setter reattaches CollectionChanged event handlers after deserialization

**MyApp (MyApp.cs)** - Represents an application or website to launch
- Key properties: Name, Path, ExeName, Args, WebAppURL, IsEnabled, Order
- Supports both local executables and URLs
- InstallationURL field for documentation/download links

**Settings (Settings.cs)** - Stores global settings
- CloseAllAppsOnExit behavior
- Theme preference
- EliteInstallType (Standard, Steam, Epic, Legendary, Manual)

### Services Layer

**IProfileService / ProfileService** - Manages profile persistence
- Location: `%LocalAppData%\Elite Dangerous Addon Launcher V2\profiles.json`
- Automatically migrates from legacy location (`%LocalAppData%\profiles.json`)
- Methods: LoadProfilesAsync(), SaveProfilesAsync(), GetDefaultProfile(), GetProfileByName()

**ISettingsService / SettingsService** - Manages application settings
- Location: `%LocalAppData%\Elite Dangerous Addon Launcher V2\settings.json`
- Automatically migrates from legacy location (`%LocalAppData%\settings.json`)
- Methods: LoadSettingsAsync(), SaveSettingsAsync()

**IProcessLaunchService / ProcessLaunchService** - Handles app launching and process monitoring
- Launches local executables and web URLs
- Raises EliteClosed / EliteNotStarted (background thread); see EliteSessionMonitor and LaunchedApps
- Methods: LaunchAppAsync(), LaunchAllAppsAsync(), StopMonitoringElite(), CloseAllLaunchedApps()

### ViewModels

**MainWindowViewModel** - All main window behaviour: profiles, apps, launching, settings
- Needs a window? Go through `IDialogService`, never create one here
- List order is launch order: `RefreshSequence()` renumbers `Order` and `LaunchNumber` after every change
- Edits save themselves through `QueueSave()` (300 ms debounce, flushed on exit)
- Raises `LaunchCompleted` when everything started, which minimises the window. If anything failed the window stays open

**EliteLauncherDialogViewModel / AppEditorViewModel** - Edit one entry. Nothing is written to the `MyApp` until `Save()` validates

**EliteApps** (Services) - The only place that recognises, locates or configures Elite Dangerous

### Data Persistence

**Profile Storage:**
- New location: `%LocalAppData%\Elite Dangerous Addon Launcher V2\profiles.json`
- Legacy location: `%LocalAppData%\profiles.json` (automatically migrated)
- Handled by ProfileService

**Application Settings:**
- New location: `%LocalAppData%\Elite Dangerous Addon Launcher V2\settings.json`
- Legacy location: `%LocalAppData%\settings.json` (automatically migrated)
- Handled by SettingsService

**User Preferences (WPF Settings):**
- Uses Properties.Settings for window size, position, column widths
- Accessed via `Properties.Settings.Default.*`

### Elite Dangerous Launcher Detection

The application supports multiple Elite Dangerous installation types through **EliteLauncherDialog**:
- **Standard:** Uses edlaunch.exe from standard Frontier installation
- **Steam:** Uses steam:// URL protocol handler
- **Epic:** Uses Epic Games Store launcher
- **Legendary:** Uses Legendary launcher (open-source Epic alternative)
- **Manual:** User browses to any Elite executable

When editing an existing Elite configuration, the dialog shows the current launcher type and path to help users verify their setup.

### Process Monitoring Architecture

**Launch Flow:**
1. User clicks Launch button → `LaunchAllCommand` in MainWindowViewModel
2. Calls `ProcessLaunchService.LaunchAllAppsAsync()`
3. Service iterates through enabled apps and launches each
4. For Elite, starts a session in EliteSessionMonitor
5. Window minimizes once everything has started

**Elite session (EliteSessionMonitor):**
- Polls every second for "EDLaunch" and "EliteDangerous64", with no time limit on starting
- Ends only after both have been gone for 5 s, so the launcher can close before or after the game
- Reports `NotStarted` after 2 minutes so Launch is offered again, but keeps watching

**Closing apps (LaunchedApps):**
- Closes only processes this app started, never by name alone
- If a process exited within 2 minutes of launch it handed over (Steam does this), so same-named processes started since launch count as ours. "X Launcher.exe" also covers "X.exe"
- VoiceAttack is killed because it ignores a close request

### Elite Arguments Support

`/autorun`, `/autoquit` and `/vr` are offered as switches in EliteLauncherDialog, and in AddApp when the program is edlaunch.exe. Use `EliteApps.SetFlag` so other arguments the user typed are kept.

### UI Components (Views)

- **MainWindow** - Profiles on the left; launch sequence or Settings on the right. Code-behind is only window placement, tray and startup. Keep it that way
- **EliteLauncherDialog**, **AddApp**, **ProfileNameDialog**, **CustomDialog**, **WhatsNewWindow** - Opened by `DialogService`
- Colours come from palette keys via `DynamicResource`. Orange (`Accent`) means launching, `Live` means running
- **ProfileDropHandler** moves the item; the ViewModel renumbers and saves

### Elite Dangerous Discovery

`EliteApps.FindEdLaunch()` checks the usual Frontier and Steam folders under Program Files (x86). Anything else is browsed to by the user.

### Logging

**Configuration (LoggingConfig.cs):**
- Logs to both console and file
- File location: `%LocalAppData%\Elite Dangerous Addon Launcher V2\logs\`
- Rolling file policy with date-based naming
- LogPath exposed via `LoggingConfig.logFileFullPath`
- Show Logs button opens most recent log file

### Theme Support

- `ThemeService.Apply(dark)` swaps the palette, updates Material Design and recolours title bars
- Stored in Settings.Theme. New installs start dark

## Common Development Patterns

**Dependency Injection (Services):**
```csharp
// In ViewModel constructor
public MainWindowViewModel(
    IProfileService profileService,
    ISettingsService settingsService,
    IProcessLaunchService processLaunchService)
{
    _profileService = profileService;
    _settingsService = settingsService;
    _processLaunchService = processLaunchService;
}
```

**Working with Profiles (via Service):**
```csharp
// Load profiles
var profiles = await _profileService.LoadProfilesAsync();

// Save profiles
await _profileService.SaveProfilesAsync(Profiles);

// Get default profile
var defaultProfile = _profileService.GetDefaultProfile(profiles);
```

**Launching Apps (via Service):**
```csharp
// Launch single app
await _processLaunchService.LaunchAppAsync(app);

// Launch all enabled apps
await _processLaunchService.LaunchAllAppsAsync(profile.Apps);
```

**Creating Commands in ViewModels:**
```csharp
// Synchronous command
LaunchAllCommand = new RelayCommand(
    execute: () => LaunchAllApps(),
    canExecute: () => CurrentProfile != null);

// Asynchronous command
SaveCommand = new AsyncRelayCommand(
    execute: async () => await SaveAsync(),
    canExecute: () => HasChanges);
```

**Property Change Notification:**
```csharp
private string _statusMessage;
public string StatusMessage
{
    get => _statusMessage;
    set => SetProperty(ref _statusMessage, value); // From ViewModelBase
}
```

**UI Updates from Background Threads:**
```csharp
Application.Current.Dispatcher.Invoke(() => {
    // UI updates here
});
```

## Key Files to Understand

**Services:**
- **Services/ProfileService.cs** - Profile persistence with migration from legacy location
- **Services/SettingsService.cs** - Settings persistence with migration from legacy location
- **Services/ProcessLaunchService.cs** - Process launching and Elite monitoring logic

**ViewModels:**
- **ViewModels/MainWindowViewModel.cs** - Main application presentation logic
- **ViewModels/EliteLauncherDialogViewModel.cs** - Elite launcher configuration logic
- **ViewModels/ViewModelBase.cs** - Base class with INotifyPropertyChanged implementation

**Commands:**
- **Commands/RelayCommand.cs** - Synchronous command implementation
- **Commands/AsyncRelayCommand.cs** - Asynchronous command implementation

**Models:**
- **Profile.cs & MyApp.cs** - Core data models with INotifyPropertyChanged
- **Settings.cs** - Application settings model
- **AppState.cs** - Singleton holding global runtime state

**Infrastructure:**
- **Constants.cs** - Application paths and constants
- **ProfileDropHandler.cs** - Custom drag-drop logic for app reordering

## Important Behaviors

1. **Profile Validation:** An unknown `/profile` name shows a message, selects the default profile and ignores `/autolaunch`
2. **Elite Process Monitoring:** Only closes apps when ALL Elite-related processes exit (handles Steam multi-process)
3. **Window State:** Saves and restores size/position; validates position is on-screen before restoring
4. **Missing Elite:** A profile without Elite shows a banner offering to add it
5. **Default Profile:** If no default is set, uses first profile in list
6. **Version Checking:** Shows WhatsNew dialog on first run after version update (tracked in Properties.Settings.Default.LastSeenVersion)

## Testing Elite Launcher Types

When testing different Elite installation types:
- Standard: Requires edlaunch.exe in a valid path
- Steam: Uses `steam://rungameid/359320` URL
- Epic: Uses Epic launcher protocol
- Legendary: Uses Legendary CLI launcher
- Manual: Accepts any .exe path (useful for EliteDangerous64.exe direct launch)

The Edit dialog shows current launcher configuration with full path for verification.
