using System;
using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace UltraChromiumBrowser.Converters
{
    // ADDED: Converter for converting string to visibility (for placeholder text)
    public class StringToVisibilityConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return string.IsNullOrEmpty(value as string) ? Visibility.Visible : Visibility.Collapsed;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}

