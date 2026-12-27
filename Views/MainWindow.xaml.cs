using System;
using System.Windows;
using Elite_Dangerous_Addon_Launcher_V2.Services;
using Elite_Dangerous_Addon_Launcher_V2.ViewModels;
using Prefs = Elite_Dangerous_Addon_Launcher_V2.Properties.Settings;

namespace Elite_Dangerous_Addon_Launcher_V2.Views
{
    /// <summary>
    /// Window placement, tray and startup only. Behaviour belongs in <see cref="MainWindowViewModel"/>.
    /// </summary>
    public partial class MainWindow : Window
    {
        private readonly MainWindowViewModel _viewModel;
        private readonly SystemTrayManager _tray;

        public MainWindow()
        {
            InitializeComponent();
            LoggingConfig.Configure();
            RestorePlacement();

            _viewModel = new MainWindowViewModel(
                new ProfileService(), new SettingsService(), new ProcessLaunchService(), new DialogService(this));
            DataContext = _viewModel;
            _tray = new SystemTrayManager(_viewModel, this);

            _viewModel.LaunchCompleted += (_, _) => WindowState = WindowState.Minimized;
            Loaded += OnLoaded;
        }

        private async void OnLoaded(object sender, RoutedEventArgs e)
        {
            Loaded -= OnLoaded; // Raised again whenever the window returns from the tray
            ShowWhatsNewAfterUpdate();
            await _viewModel.InitializeAsync(App.ProfileName, App.AutoLaunch);
        }

        protected override void OnStateChanged(EventArgs e)
        {
            base.OnStateChanged(e);
            if (WindowState == WindowState.Minimized && _viewModel.MinimizeToTray)
                _tray.MinimizeWindow();
        }

        protected override void OnClosed(EventArgs e)
        {
            _viewModel.Cleanup();
            _tray.Dispose();
            SavePlacement();
            base.OnClosed(e);
        }

        private void RestorePlacement()
        {
            if (Prefs.Default.UpdateSettings)
            {
                Prefs.Default.Upgrade();
                Prefs.Default.UpdateSettings = false;
                Prefs.Default.Save();
            }

            var size = Prefs.Default.MainWindowSize;
            if (size.Width >= MinWidth) Width = size.Width;
            if (size.Height >= MinHeight) Height = size.Height;

            var screen = new Rect(SystemParameters.VirtualScreenLeft, SystemParameters.VirtualScreenTop,
                SystemParameters.VirtualScreenWidth, SystemParameters.VirtualScreenHeight);
            var place = Prefs.Default.MainWindowLocation;

            // Enough of the title bar has to be on a screen to drag it.
            if (!place.IsEmpty && screen.Contains(new Rect(place.X + 40, place.Y, 100, 30)))
            {
                WindowStartupLocation = WindowStartupLocation.Manual;
                Left = place.X;
                Top = place.Y;
            }
        }

        private void SavePlacement()
        {
            // RestoreBounds, because Left and Top are meaningless while minimised.
            var bounds = RestoreBounds;
            if (bounds.IsEmpty)
                return;
            Prefs.Default.MainWindowSize = new System.Drawing.Size((int)bounds.Width, (int)bounds.Height);
            Prefs.Default.MainWindowLocation = new System.Drawing.Point((int)bounds.Left, (int)bounds.Top);
            Prefs.Default.Save();
        }

        private void ShowWhatsNewAfterUpdate()
        {
            var version = GetType().Assembly.GetName().Version!;
            if (Version.TryParse(Prefs.Default.LastSeenVersion, out var seen) && seen >= version)
                return;

            _viewModel.ShowWhatsNewCommand.Execute(null);
            Prefs.Default.LastSeenVersion = version.ToString();
            Prefs.Default.Save();
        }
    }
}
