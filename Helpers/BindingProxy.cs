using System.Windows;

namespace Elite_Dangerous_Addon_Launcher_V2.Helpers
{
    /// <summary>Lets context menus, which sit outside the visual tree, bind to the ViewModel.</summary>
    public class BindingProxy : Freezable
    {
        public static readonly DependencyProperty DataProperty =
            DependencyProperty.Register(nameof(Data), typeof(object), typeof(BindingProxy));

        public object Data
        {
            get => GetValue(DataProperty);
            set => SetValue(DataProperty, value);
        }

        protected override Freezable CreateInstanceCore() => new BindingProxy();
    }
}
