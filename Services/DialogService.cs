using System;
using System.Windows;
using Elite_Dangerous_Addon_Launcher_V2.ViewModels;
using Elite_Dangerous_Addon_Launcher_V2.Views;
using Microsoft.Win32;

namespace Elite_Dangerous_Addon_Launcher_V2.Services
{
    public class DialogService : IDialogService
    {
        private readonly Window _owner;

        public DialogService(Window owner) => _owner = owner;

        public void ShowMessage(string title, string message) =>
            Show(new CustomDialog(title, message, "OK", null));

        public bool Confirm(string title, string message, string action) =>
            Show(new CustomDialog(title, message, action, "Cancel"));

        public string? PromptProfileName(string title, string action, string initialName, string[] namesInUse)
        {
            var dialog = new ProfileNameDialog(title, action, initialName, namesInUse);
            return Show(dialog) ? dialog.ProfileName : null;
        }

        public bool EditApp(MyApp app, bool isNew) =>
            Show(new AddApp(new AppEditorViewModel(app, isNew)));

        public bool ConfigureElite(MyApp app, bool isNew) =>
            Show(new EliteLauncherDialog(new EliteLauncherDialogViewModel(app, isNew)));

        public string? PickFileToOpen(string filter)
        {
            var dialog = new OpenFileDialog { Filter = filter, InitialDirectory = Documents };
            return dialog.ShowDialog(_owner) == true ? dialog.FileName : null;
        }

        public string? PickFileToSave(string filter, string suggestedName)
        {
            var dialog = new SaveFileDialog { Filter = filter, FileName = suggestedName, InitialDirectory = Documents };
            return dialog.ShowDialog(_owner) == true ? dialog.FileName : null;
        }

        public void ShowWhatsNew() => Show(new WhatsNewWindow());

        private static string Documents => Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);

        private bool Show(Window dialog)
        {
            // A window hidden in the tray cannot own a dialog.
            if (_owner.IsVisible)
            {
                dialog.Owner = _owner;
                dialog.WindowStartupLocation = WindowStartupLocation.CenterOwner;
            }
            else
            {
                dialog.WindowStartupLocation = WindowStartupLocation.CenterScreen;
            }
            return dialog.ShowDialog() == true;
        }
    }
}
