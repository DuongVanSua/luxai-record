using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace LuxAI.Record.Desktop.Presentation.Converters;

public class BoolToVisibilityConverter : IValueConverter
{
    public static readonly BoolToVisibilityConverter Instance = new();
    public object Convert(object value, Type t, object param, CultureInfo c)
        => value is true ? Visibility.Visible : Visibility.Collapsed;
    public object ConvertBack(object value, Type t, object param, CultureInfo c)
        => value is Visibility.Visible;
}

public class InverseBoolToVisibilityConverter : IValueConverter
{
    public static readonly InverseBoolToVisibilityConverter Instance = new();
    public object Convert(object value, Type t, object param, CultureInfo c)
        => value is true ? Visibility.Collapsed : Visibility.Visible;
    public object ConvertBack(object value, Type t, object param, CultureInfo c)
        => value is Visibility.Collapsed;
}

/// <summary>Chuá»—i rá»—ng/null â†’ Visible (Ä‘á»ƒ hiá»‡n placeholder), cÃ³ chá»¯ â†’ Collapsed.</summary>
public class StringEmptyToVisibilityConverter : IValueConverter
{
    public static readonly StringEmptyToVisibilityConverter Instance = new();
    public object Convert(object value, Type t, object param, CultureInfo c)
        => string.IsNullOrEmpty(value as string) ? Visibility.Visible : Visibility.Collapsed;
    public object ConvertBack(object value, Type t, object param, CultureInfo c)
        => throw new NotSupportedException();
}

public class SliderFillConverter : IMultiValueConverter
{
    public static readonly SliderFillConverter Instance = new();
    public object Convert(object[] values, Type t, object param, CultureInfo c)
    {
        if (values.Length < 3) return 0.0;
        double val = System.Convert.ToDouble(values[0]);
        double max = System.Convert.ToDouble(values[1]);
        double width = System.Convert.ToDouble(values[2]);
        if (max <= 0) return 0.0;
        return Math.Max(0, Math.Min(width, width * val / max));
    }
    public object[] ConvertBack(object value, Type[] t, object param, CultureInfo c)
        => throw new NotSupportedException();
}

public class TimeSpanToSecondsConverter : IValueConverter
{
    public static readonly TimeSpanToSecondsConverter Instance = new();
    public object Convert(object value, Type t, object param, CultureInfo c)
        => value is TimeSpan ts ? ts.TotalSeconds : 0.0;
    public object ConvertBack(object value, Type t, object param, CultureInfo c)
        => value is double d ? TimeSpan.FromSeconds(d) : TimeSpan.Zero;
}

public class TimeSpanFormatConverter : IValueConverter
{
    public static readonly TimeSpanFormatConverter Instance = new();
    public object Convert(object value, Type t, object param, CultureInfo c)
    {
        if (value is not TimeSpan ts) return "0:00";
        return ts.TotalHours >= 1
            ? ts.ToString(@"h\:mm\:ss")
            : ts.ToString(@"m\:ss");
    }
    public object ConvertBack(object value, Type t, object param, CultureInfo c)
        => throw new NotSupportedException();
}
