using System;
using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;
using Vision.App.Models;

namespace Vision.App.Views.Converters;

public sealed class StatusToBrushConverter : IValueConverter
{
    private static readonly Brush OnlineBrush     = new SolidColorBrush(Color.FromRgb(0x2E, 0x8B, 0x57));
    private static readonly Brush OfflineBrush    = new SolidColorBrush(Color.FromRgb(0x80, 0x80, 0x80));
    private static readonly Brush ConnectingBrush = new SolidColorBrush(Color.FromRgb(0xDA, 0xA5, 0x20));
    private static readonly Brush ErrorBrush      = new SolidColorBrush(Color.FromRgb(0xC0, 0x39, 0x2B));

    static StatusToBrushConverter()
    {
        OnlineBrush.Freeze(); OfflineBrush.Freeze(); ConnectingBrush.Freeze(); ErrorBrush.Freeze();
    }

    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        => value is StationStatus s
            ? s switch
            {
                StationStatus.Online     => OnlineBrush,
                StationStatus.Connecting => ConnectingBrush,
                StationStatus.Error      => ErrorBrush,
                _                        => OfflineBrush,
            }
            : OfflineBrush;

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
