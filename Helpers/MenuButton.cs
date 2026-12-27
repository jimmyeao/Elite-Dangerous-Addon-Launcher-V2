using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace Elite_Dangerous_Addon_Launcher_V2.Helpers
{
    /// <summary>Opens a button's context menu on click, selecting the list row it belongs to.</summary>
    public static class MenuButton
    {
        public static readonly DependencyProperty OpensMenuProperty = DependencyProperty.RegisterAttached(
            "OpensMenu", typeof(bool), typeof(MenuButton), new PropertyMetadata(false, OnChanged));

        public static void SetOpensMenu(DependencyObject o, bool value) => o.SetValue(OpensMenuProperty, value);
        public static bool GetOpensMenu(DependencyObject o) => (bool)o.GetValue(OpensMenuProperty);

        private static void OnChanged(DependencyObject o, DependencyPropertyChangedEventArgs e)
        {
            if (o is Button button)
                button.Click += OnClick;
        }

        private static void OnClick(object sender, RoutedEventArgs e)
        {
            var button = (Button)sender;
            if (button.ContextMenu == null)
                return;

            DependencyObject? parent = button;
            while (parent != null && parent is not ListBoxItem)
                parent = VisualTreeHelper.GetParent(parent);
            if (parent is ListBoxItem row)
                row.IsSelected = true;

            button.ContextMenu.PlacementTarget = button;
            button.ContextMenu.Placement = PlacementMode.Bottom;
            button.ContextMenu.IsOpen = true;
        }
    }
}
