using System.IO;
using Elite_Dangerous_Addon_Launcher_V2.Services;

namespace Elite_Dangerous_Addon_Launcher_V2.ViewModels
{
    /// <summary>Chooses how Elite Dangerous is started for one profile.</summary>
    public class EliteLauncherDialogViewModel : ViewModelBase
    {
        private readonly MyApp _app;
        private EliteLauncherType _launcher;
        private string _manualPath = "";
        private string? _error;

        public EliteLauncherDialogViewModel(MyApp app, bool isNew)
        {
            _app = app;
            IsNew = isNew;
            _launcher = isNew ? EliteLauncherType.Standard : EliteApps.DetectType(app);
            if (_launcher == EliteLauncherType.Manual)
                _manualPath = Path.Combine(app.Path ?? "", app.ExeName ?? "");

            AutoRun = isNew || EliteApps.HasFlag(app.Args, "/autorun");
            AutoQuit = isNew || EliteApps.HasFlag(app.Args, "/autoquit");
            Vr = EliteApps.HasFlag(app.Args, "/vr");
        }

        public bool IsNew { get; }
        public string Title => IsNew ? "Add Elite Dangerous" : "Edit Elite Dangerous";
        public string SaveLabel => IsNew ? "Add Elite Dangerous" : "Save changes";

        public EliteLauncherType Launcher
        {
            get => _launcher;
            set
            {
                if (SetProperty(ref _launcher, value))
                {
                    OnPropertyChanged(nameof(IsManual));
                    OnPropertyChanged(nameof(OptionsMayNotApply));
                    Error = null;
                }
            }
        }

        public bool IsManual => Launcher == EliteLauncherType.Manual;

        /// <summary>Store launchers do not reliably pass switches on to edlaunch.exe.</summary>
        public bool OptionsMayNotApply =>
            Launcher is EliteLauncherType.Steam or EliteLauncherType.Epic or EliteLauncherType.Legendary;

        public string ManualPath { get => _manualPath; set => SetProperty(ref _manualPath, value); }
        public bool AutoRun { get; set; }
        public bool AutoQuit { get; set; }
        public bool Vr { get; set; }
        public string? Error { get => _error; private set => SetProperty(ref _error, value); }

        public bool Save()
        {
            // Only these three switches are managed here. Anything else the user added stays.
            var args = EliteApps.SetFlag(_app.Args, "/autorun", AutoRun);
            args = EliteApps.SetFlag(args, "/autoquit", AutoQuit);
            args = EliteApps.SetFlag(args, "/vr", Vr);

            if (!EliteApps.Configure(_app, Launcher, ManualPath.Trim().Trim('"'), args))
            {
                Error = IsManual
                    ? "No program at that path. Use Browse to find it."
                    : "edlaunch.exe isn't in the usual Frontier or Steam folders. Choose \"Another location\" and browse to it.";
                return false;
            }

            if (IsNew)
                _app.Name = EliteApps.DefaultName(Launcher);
            Error = null;
            return true;
        }
    }
}
