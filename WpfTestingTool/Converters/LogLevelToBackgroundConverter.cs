using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;

namespace WpfTestingTool.Converters;

public class LogLevelToBackgroundConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is string level)
        {
            return level switch
            {
                "ERROR" => new SolidColorBrush(Color.FromRgb(255, 235, 238)), // Light red
                "WARNING" => new SolidColorBrush(Color.FromRgb(255, 249, 219)), // Light yellow
                "SUCCESS" => new SolidColorBrush(Color.FromRgb(232, 245, 233)), // Light green
                "DEBUG" => new SolidColorBrush(Color.FromRgb(227, 242, 253)), // Light blue
                _ => new SolidColorBrush(Colors.White)
            };
        }

        return new SolidColorBrush(Colors.White);
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}