using System;
using System.Collections.Concurrent;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Data;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Elite_Dangerous_Addon_Launcher_V2.Services;
using Serilog;

namespace Elite_Dangerous_Addon_Launcher_V2.Helpers
{
    /// <summary>Two-way match between an enum value and a radio button.</summary>
    public class EnumMatchConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
            Equals(value?.ToString(), parameter?.ToString());

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
            value is true ? Enum.Parse(targetType, (string)parameter) : Binding.DoNothing;
    }

    /// <summary>Visible for true, non-empty text and non-null values. Parameter "not" inverts it.</summary>
    public class VisibleWhenConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            bool on = value switch
            {
                null => false,
                bool b => b,
                string s => s.Length > 0,
                _ => true
            };
            return on != Equals(parameter, "not") ? Visibility.Visible : Visibility.Collapsed;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
            throw new NotSupportedException();
    }

    /// <summary>
    /// The app's own icon. Bind Path, ExeName and WebAppURL in that order so it follows edits.
    /// Returns null when there is none, and the view shows a generic symbol.
    /// </summary>
    public class AppIconConverter : IMultiValueConverter
    {
        private static readonly ConcurrentDictionary<string, ImageSource?> Cache = new(StringComparer.OrdinalIgnoreCase);
        private static readonly Lazy<ImageSource> Emblem = new(() =>
            new BitmapImage(new Uri("pack://application:,,,/app.png")));

        public object? Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
        {
            var folder = values[0] as string;
            var exe = values[1] as string;
            var url = values[2] as string;

            if (EliteApps.IsElite(new MyApp { ExeName = exe, WebAppURL = url }))
                return Emblem.Value;
            if (!string.IsNullOrEmpty(url) || string.IsNullOrEmpty(folder) || string.IsNullOrEmpty(exe))
                return null;

            return Cache.GetOrAdd(Path.Combine(folder, exe), Load);
        }

        public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture) =>
            throw new NotSupportedException();

        private static ImageSource? Load(string path)
        {
            try
            {
                if (!File.Exists(path))
                    return null;
                using var icon = System.Drawing.Icon.ExtractAssociatedIcon(path);
                if (icon == null)
                    return null;
                var image = Imaging.CreateBitmapSourceFromHIcon(icon.Handle, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
                image.Freeze();
                return image;
            }
            catch (Exception ex)
            {
                Log.Warning(ex, "Could not read icon from {Path}", path);
                return null;
            }
        }
    }
}
