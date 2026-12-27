using System.ComponentModel;
using System.Runtime.CompilerServices;
using Newtonsoft.Json;

namespace Elite_Dangerous_Addon_Launcher_V2
{
    public enum LaunchState
    {
        None,
        Starting,
        Started,
        Failed
    }

    public class MyApp : INotifyPropertyChanged
    {
        #region Private Fields

        private string _args;
        private string _exeName;
        private string _installationURL;
        private bool _isEnabled;
        private string _name;
        private int _order;
        private string _path;
        private string _webAppURL;
        private int _launchDelay;
        private bool _isRunning;
        private int _launchNumber;
        private LaunchState _launchState;
        private string _launchError;

        #endregion Private Fields

        #region Public Events
        public MyApp DeepCopy()
        {
            return new MyApp
            {
                Args = this.Args,
                ExeName = this.ExeName,
                InstallationURL = this.InstallationURL,
                IsEnabled = this.IsEnabled,
                Name = this.Name,
                Order = this.Order,
                Path = this.Path,
                WebAppURL = this.WebAppURL,
                LaunchDelay = this.LaunchDelay,
                IsRunning = false // Don't copy running state
            };
        }

        public event PropertyChangedEventHandler PropertyChanged;

        #endregion Public Events

        #region Public Properties

        public string Args
        {
            get { return _args; }
            set
            {
                if (_args != value)
                {
                    _args = value;
                    OnPropertyChanged();
                }
            }
        }

        public string ExeName
        {
            get { return _exeName; }
            set
            {
                if (_exeName != value)
                {
                    _exeName = value;
                    OnPropertyChanged();
                }
            }
        }

        public string InstallationURL
        {
            get { return _installationURL; }
            set
            {
                if (_installationURL != value)
                {
                    _installationURL = value;
                    OnPropertyChanged();
                }
            }
        }

        public bool IsEnabled
        {
            get { return _isEnabled; }
            set
            {
                if (_isEnabled != value)
                {
                    _isEnabled = value;
                    OnPropertyChanged();
                }
            }
        }

        public string Name
        {
            get { return _name; }
            set
            {
                if (_name != value)
                {
                    _name = value;
                    OnPropertyChanged();
                }
            }
        }

        public int Order
        {
            get { return _order; }
            set
            {
                if (_order != value)
                {
                    _order = value;
                    OnPropertyChanged();
                }
            }
        }

        public string Path
        {
            get { return _path; }
            set
            {
                if (_path != value)
                {
                    _path = value;
                    OnPropertyChanged();
                }
            }
        }

        public string WebAppURL
        {
            get { return _webAppURL; }
            set
            {
                if (_webAppURL != value)
                {
                    _webAppURL = value;
                    OnPropertyChanged();
                }
            }
        }

        public int LaunchDelay
        {
            get { return _launchDelay; }
            set
            {
                if (_launchDelay != value)
                {
                    _launchDelay = value;
                    OnPropertyChanged();
                }
            }
        }

        [JsonIgnore]
        public bool IsRunning
        {
            get { return _isRunning; }
            set
            {
                if (_isRunning != value)
                {
                    _isRunning = value;
                    if (!value && LaunchState == LaunchState.Started)
                        LaunchState = LaunchState.None;
                    OnPropertyChanged();
                    OnPropertyChanged(nameof(StatusText));
                }
            }
        }

        /// <summary>Position in the launch sequence, or 0 when the app is switched off.</summary>
        [JsonIgnore]
        public int LaunchNumber
        {
            get { return _launchNumber; }
            set
            {
                if (_launchNumber != value)
                {
                    _launchNumber = value;
                    OnPropertyChanged();
                }
            }
        }

        [JsonIgnore]
        public LaunchState LaunchState
        {
            get { return _launchState; }
            set
            {
                if (_launchState != value)
                {
                    _launchState = value;
                    if (value != LaunchState.Failed)
                        LaunchError = null;
                    OnPropertyChanged();
                    OnPropertyChanged(nameof(StatusText));
                }
            }
        }

        /// <summary>Why the last launch failed. Shown in place of the usual detail line.</summary>
        [JsonIgnore]
        public string LaunchError
        {
            get { return _launchError; }
            set
            {
                if (_launchError != value)
                {
                    _launchError = value;
                    OnPropertyChanged();
                    OnPropertyChanged(nameof(Detail));
                }
            }
        }

        [JsonIgnore]
        public string StatusText
        {
            get
            {
                if (LaunchState == LaunchState.Failed) return "Didn't start";
                if (LaunchState == LaunchState.Starting) return "Starting…";
                if (IsRunning) return "Running";
                if (LaunchState == LaunchState.Started) return "Opened";
                return "";
            }
        }

        [JsonIgnore]
        public bool IsWebsite => !string.IsNullOrEmpty(WebAppURL);

        /// <summary>One line describing what this entry starts.</summary>
        [JsonIgnore]
        public string Detail
        {
            get
            {
                if (!string.IsNullOrEmpty(LaunchError))
                    return LaunchError;

                string target;
                if (string.IsNullOrEmpty(WebAppURL))
                    target = ExeName;
                else if (WebAppURL.StartsWith("steam:"))
                    target = "Opens through Steam";
                else if (WebAppURL.StartsWith("com.epicgames"))
                    target = "Opens through Epic Games";
                else if (WebAppURL.StartsWith("legendary:"))
                    target = "Opens through Legendary";
                else
                    target = System.Uri.TryCreate(WebAppURL, System.UriKind.Absolute, out var uri) && uri.Host.Length > 0
                        ? uri.Host
                        : WebAppURL;

                return LaunchDelay > 0 ? $"{target}, then wait {LaunchDelay} s" : target;
            }
        }

        /// <summary>True for properties that are stored in profiles.json.</summary>
        public static bool IsSaved(string propertyName) => propertyName
            is nameof(Name) or nameof(Path) or nameof(ExeName) or nameof(Args) or nameof(WebAppURL)
            or nameof(InstallationURL) or nameof(IsEnabled) or nameof(Order) or nameof(LaunchDelay);

        #endregion Public Properties

        #region Protected Methods

        protected virtual void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));

            if (propertyName is nameof(ExeName) or nameof(WebAppURL) or nameof(LaunchDelay))
                OnPropertyChanged(nameof(Detail));
            if (propertyName == nameof(WebAppURL))
                OnPropertyChanged(nameof(IsWebsite));
        }

        #endregion Protected Methods
    }
}