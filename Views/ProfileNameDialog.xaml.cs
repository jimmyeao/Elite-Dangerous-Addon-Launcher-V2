using System;
using System.Linq;
using System.Windows;

namespace Elite_Dangerous_Addon_Launcher_V2.Views
{
    /// <summary>Asks for a profile name. Used to create, duplicate and rename.</summary>
    public partial class ProfileNameDialog : Window
    {
        private readonly string[] _namesInUse;

        public ProfileNameDialog(string title, string action, string initialName, string[] namesInUse)
        {
            InitializeComponent();
            Title = title;
            OkButton.Content = action;
            NameBox.Text = initialName;
            NameBox.SelectAll();
            _namesInUse = namesInUse;
        }

        public string ProfileName => NameBox.Text.Trim();

        private void Ok_Click(object sender, RoutedEventArgs e)
        {
            string? error =
                ProfileName.Length == 0 ? "Enter a name." :
                _namesInUse.Contains(ProfileName, StringComparer.OrdinalIgnoreCase) ? $"You already have a profile called {ProfileName}." :
                null;

            if (error == null)
            {
                DialogResult = true;
                return;
            }

            ErrorLabel.Text = error;
            ErrorLabel.Visibility = Visibility.Visible;
            NameBox.Focus();
        }
    }
}
