using System.Windows;

namespace Elite_Dangerous_Addon_Launcher_V2.Views
{
    /// <summary>A message with one or two buttons, styled like the rest of the app.</summary>
    public partial class CustomDialog : Window
    {
        public CustomDialog(string title, string message, string action, string? cancel)
        {
            InitializeComponent();
            Title = title;
            MessageText.Text = message;
            ActionButton.Content = action;
            CancelButton.Content = cancel;
            CancelButton.Visibility = cancel == null ? Visibility.Collapsed : Visibility.Visible;
        }

        private void Action_Click(object sender, RoutedEventArgs e) => DialogResult = true;
    }
}
