using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using Elite_Dangerous_Addon_Launcher_V2.Services;

namespace Elite_Dangerous_Addon_Launcher_V2.Helpers
{
    /// <summary>
    /// Colours the standard Windows title bar to match the palette. Windows 10 only honours the
    /// dark/light switch; Windows 11 also takes the exact colour. Unsupported calls are ignored.
    /// </summary>
    public static class TitleBar
    {
        private const int UseImmersiveDarkMode = 20;
        private const int CaptionColor = 35;

        public static readonly DependencyProperty MatchPaletteProperty = DependencyProperty.RegisterAttached(
            "MatchPalette", typeof(bool), typeof(TitleBar), new PropertyMetadata(false, OnChanged));

        public static void SetMatchPalette(DependencyObject o, bool value) => o.SetValue(MatchPaletteProperty, value);
        public static bool GetMatchPalette(DependencyObject o) => (bool)o.GetValue(MatchPaletteProperty);

        private static void OnChanged(DependencyObject o, DependencyPropertyChangedEventArgs e)
        {
            if (o is Window window)
                window.SourceInitialized += (_, _) => Refresh(window);
        }

        public static void Refresh(Window window)
        {
            var handle = new WindowInteropHelper(window).Handle;
            if (handle == IntPtr.Zero || !GetMatchPalette(window))
                return;

            int dark = ThemeService.IsDark ? 1 : 0;
            DwmSetWindowAttribute(handle, UseImmersiveDarkMode, ref dark, sizeof(int));

            if (Application.Current.TryFindResource("Side") is SolidColorBrush brush)
            {
                int color = brush.Color.R | brush.Color.G << 8 | brush.Color.B << 16;
                DwmSetWindowAttribute(handle, CaptionColor, ref color, sizeof(int));
            }
        }

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr window, int attribute, ref int value, int size);
    }
}
