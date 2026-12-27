namespace Elite_Dangerous_Addon_Launcher_V2.Services
{
    /// <summary>
    /// Everything that interrupts the user. Keeps windows and file pickers out of the ViewModels.
    /// </summary>
    public interface IDialogService
    {
        void ShowMessage(string title, string message);

        /// <summary>Asks before doing something. <paramref name="action"/> labels the confirm button.</summary>
        bool Confirm(string title, string message, string action);

        /// <summary>Asks for a profile name that is not already in use. Returns null if cancelled.</summary>
        string? PromptProfileName(string title, string action, string initialName, string[] namesInUse);

        /// <summary>Edits an app in place, or fills in a new one. Returns false if cancelled.</summary>
        bool EditApp(MyApp app, bool isNew);

        /// <summary>Chooses how Elite is started. Returns false if cancelled.</summary>
        bool ConfigureElite(MyApp app, bool isNew);

        string? PickFileToOpen(string filter);

        string? PickFileToSave(string filter, string suggestedName);

        void ShowWhatsNew();
    }
}
