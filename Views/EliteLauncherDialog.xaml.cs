using System.Windows;
using Elite_Dangerous_Addon_Launcher_V2.ViewModels;
using Microsoft.Win32;

namespace Elite_Dangerous_Addon_Launcher_V2.Views
{
    /// <summary>Adds or edits the Elite Dangerous entry in a profile.</summary>
    public partial class EliteLauncherDialog : Window
    {
        private readonly EliteLauncherDialogViewModel _viewModel;

        public EliteLauncherDialog(EliteLauncherDialogViewModel viewModel)
        {
            InitializeComponent();
            DataContext = _viewModel = viewModel;
        }

        private void Browse_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new OpenFileDialog
            {
                Title = "Find Elite Dangerous",
                Filter = "Elite Dangerous|edlaunch.exe;EliteDangerous64.exe|All programs|*.exe"
            };
            if (dialog.ShowDialog(this) == true)
                _viewModel.ManualPath = dialog.FileName;
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            if (_viewModel.Save())
                DialogResult = true;
        }
    }
}
