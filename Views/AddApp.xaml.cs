using System.Windows;
using Elite_Dangerous_Addon_Launcher_V2.ViewModels;
using Microsoft.Win32;

namespace Elite_Dangerous_Addon_Launcher_V2.Views
{
    /// <summary>Adds or edits one app.</summary>
    public partial class AddApp : Window
    {
        private readonly AppEditorViewModel _viewModel;

        public AddApp(AppEditorViewModel viewModel)
        {
            InitializeComponent();
            DataContext = _viewModel = viewModel;
        }

        private void Browse_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new OpenFileDialog
            {
                Title = "Choose a program",
                Filter = "Programs (*.exe;*.appref-ms)|*.exe;*.appref-ms|All files (*.*)|*.*"
            };
            if (dialog.ShowDialog(this) == true)
                _viewModel.UseProgram(dialog.FileName);
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            if (_viewModel.Save())
                DialogResult = true;
        }
    }
}
