using System;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using Elite_Dangerous_Addon_Launcher_V2.Helpers;
using MaterialDesignThemes.Wpf;

namespace Elite_Dangerous_Addon_Launcher_V2.Services
{
    /// <summary>Swaps the app palette and keeps Material Design controls in step with it.</summary>
    public static class ThemeService
    {
        public static bool IsDark { get; private set; } = true;

        public static void Apply(bool dark)
        {
            IsDark = dark;

            var palette = new ResourceDictionary
            {
                Source = new Uri($"/Themes/Palette.{(dark ? "Dark" : "Light")}.xaml", UriKind.Relative)
            };

            var dictionaries = Application.Current.Resources.MergedDictionaries;
            var current = dictionaries.First(d => d.Source?.OriginalString.Contains("Palette.") == true);
            dictionaries[dictionaries.IndexOf(current)] = palette;

            Color Get(string key) => ((SolidColorBrush)palette[key]).Color;

            var helper = new PaletteHelper();
            var theme = helper.GetTheme();
            theme.SetBaseTheme(dark ? BaseTheme.Dark : BaseTheme.Light);
            theme.SetPrimaryColor(Get("Accent"));
            theme.Background = Get("Raised");
            theme.Foreground = Get("Text");
            helper.SetTheme(theme);

            foreach (Window window in Application.Current.Windows)
                TitleBar.Refresh(window);
        }
    }
}
