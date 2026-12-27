using System;
using System.IO;
using Elite_Dangerous_Addon_Launcher_V2.Services;

namespace Elite_Dangerous_Addon_Launcher_V2.ViewModels
{
    public enum AppKind
    {
        Program,
        Website
    }

    /// <summary>Edits a copy of an app's fields and writes them back only on <see cref="Save"/>.</summary>
    public class AppEditorViewModel : ViewModelBase
    {
        private readonly MyApp _app;
        private AppKind _kind;
        private string _name;
        private string _programPath;
        private string _args;
        private string _url;
        private string _launchDelay;
        private string? _error;

        public AppEditorViewModel(MyApp app, bool isNew)
        {
            _app = app;
            IsNew = isNew;
            _kind = string.IsNullOrEmpty(app.WebAppURL) ? AppKind.Program : AppKind.Website;
            _name = app.Name ?? "";
            _programPath = Path.Combine(app.Path ?? "", app.ExeName ?? "");
            _args = app.Args ?? "";
            _url = app.WebAppURL ?? "";
            _launchDelay = app.LaunchDelay.ToString();
            DownloadPage = app.InstallationURL ?? "";
        }

        public bool IsNew { get; }
        public string Title => IsNew ? "Add app" : "Edit app";
        public string SaveLabel => IsNew ? "Add app" : "Save changes";

        public AppKind Kind
        {
            get => _kind;
            set
            {
                if (SetProperty(ref _kind, value))
                {
                    OnPropertyChanged(nameof(IsProgram));
                    OnPropertyChanged(nameof(IsEdLaunch));
                    Error = null;
                }
            }
        }

        public bool IsProgram => Kind == AppKind.Program;

        public string Name { get => _name; set => SetProperty(ref _name, value); }
        public string Url { get => _url; set => SetProperty(ref _url, value); }
        public string LaunchDelay { get => _launchDelay; set => SetProperty(ref _launchDelay, value); }
        public string DownloadPage { get; set; }

        public string ProgramPath
        {
            get => _programPath;
            set
            {
                if (SetProperty(ref _programPath, value))
                    OnPropertyChanged(nameof(IsEdLaunch));
            }
        }

        public string Args
        {
            get => _args;
            set
            {
                if (SetProperty(ref _args, value))
                {
                    OnPropertyChanged(nameof(AutoRun));
                    OnPropertyChanged(nameof(AutoQuit));
                    OnPropertyChanged(nameof(Vr));
                }
            }
        }

        /// <summary>edlaunch.exe takes switches worth offering as checkboxes.</summary>
        public bool IsEdLaunch => IsProgram &&
            CleanPath.EndsWith("edlaunch.exe", StringComparison.OrdinalIgnoreCase);

        public bool AutoRun { get => EliteApps.HasFlag(Args, "/autorun"); set => Args = EliteApps.SetFlag(Args, "/autorun", value); }
        public bool AutoQuit { get => EliteApps.HasFlag(Args, "/autoquit"); set => Args = EliteApps.SetFlag(Args, "/autoquit", value); }
        public bool Vr { get => EliteApps.HasFlag(Args, "/vr"); set => Args = EliteApps.SetFlag(Args, "/vr", value); }

        public string? Error { get => _error; private set => SetProperty(ref _error, value); }

        /// <summary>Called when a program is picked with Browse.</summary>
        public void UseProgram(string path)
        {
            ProgramPath = path;
            if (string.IsNullOrWhiteSpace(Name))
                Name = Path.GetFileNameWithoutExtension(path);
        }

        /// <summary>Validates, then writes to the app. Returns false with <see cref="Error"/> set.</summary>
        public bool Save()
        {
            Error = Validate(out int delay);
            if (Error != null)
                return false;

            _app.Name = Name.Trim();
            _app.LaunchDelay = delay;
            _app.InstallationURL = DownloadPage.Trim();

            if (IsProgram)
            {
                _app.Path = Path.GetDirectoryName(CleanPath);
                _app.ExeName = Path.GetFileName(CleanPath);
                _app.Args = Args.Trim();
                _app.WebAppURL = "";
            }
            else
            {
                _app.WebAppURL = Url.Trim();
            }

            return true;
        }

        // Explorer's "Copy as path" wraps the path in quotes.
        private string CleanPath => ProgramPath.Trim().Trim('"');

        private string? Validate(out int delay)
        {
            if (!int.TryParse(LaunchDelay, out delay) || delay < 0 || delay > 600)
                return "Enter a wait between 0 and 600 seconds.";
            if (string.IsNullOrWhiteSpace(Name))
                return "Enter a name.";
            if (IsProgram && !File.Exists(CleanPath))
                return "No program at that path. Use Browse to find it.";
            if (!IsProgram && !Uri.TryCreate(Url.Trim(), UriKind.Absolute, out _))
                return "Enter a full address, such as https://inara.cz.";
            return null;
        }
    }
}
