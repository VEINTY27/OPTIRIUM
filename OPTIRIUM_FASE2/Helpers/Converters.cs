using System;
using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace OPTIRIUM_FASE2.Helpers
{
    /// <summary>Convierte un porcentaje de uso en "Ok" (&lt;70), "Nominal" (70-85) o "High" (&gt;=85).</summary>
    public class LevelConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            double v = value is double ? (double)value : 0;
            return v < 70 ? "Ok" : (v < 85 ? "Nominal" : "High");
        }
        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        { throw new NotSupportedException(); }
    }

    public class InverseBoolToVisibilityConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        { return (value is bool && (bool)value) ? Visibility.Collapsed : Visibility.Visible; }
        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        { throw new NotSupportedException(); }
    }

    public class InverseBoolConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        { return !(value is bool && (bool)value); }
        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        { return !(value is bool && (bool)value); }
    }
}
