using BooWin.view.parts;
using io.github.toyota32k.BooLib.Utils;
using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Media;
using System;
using System.Text.RegularExpressions;

namespace BooWin.view;

public class BoolVisibilityConverter : IValueConverter {
    public object Convert(object value, Type targetType, object parameter, string language) {
        return ((bool)value) ? Visibility.Visible : Visibility.Collapsed;
    }

    public object ConvertBack(object value, Type targetType, object parameter, string language) {
        throw new NotImplementedException();
    }
}
public class NegBoolVisibilityConverter : IValueConverter {
    public object Convert(object value, Type targetType, object parameter, string language) {
        return (!(bool)value) ? Visibility.Visible : Visibility.Collapsed;
    }

    public object ConvertBack(object value, Type targetType, object parameter, string language) {
        throw new NotImplementedException();
    }
}

public class NegBoolConverter : IValueConverter {
    public object Convert(object value, Type targetType, object parameter, string language) {
        return !(bool)value; 
    }

    public object ConvertBack(object value, Type targetType, object parameter, string language) {
        return value as bool? != true;
    }
}


/// <summary>
/// int値 ⇔ インデックス の変換（parameter: オフセット = インデックス0に対応する値）
/// </summary>
public class IntIndexConverter : IValueConverter {
    private static int GetOffset(object parameter) {
        return int.TryParse(parameter as string, out var offset) ? offset : 0;
    }

    public object Convert(object value, Type targetType, object parameter, string language) {
        return (int)value - GetOffset(parameter);
    }

    public object ConvertBack(object value, Type targetType, object parameter, string language) {
        var index = (int)value;
        if (index < 0) {
            return 0;
        }
        return index + GetOffset(parameter);
    }
}

/// <summary>
/// int ⇔ double の変換（Slider.Value 用）
/// </summary>
public class IntDoubleConverter : IValueConverter {
    public object Convert(object value, Type targetType, object parameter, string language) {
        return System.Convert.ToDouble(value);
    }
    public object ConvertBack(object value, Type targetType, object parameter, string language) {
        return (int)Math.Round(System.Convert.ToDouble(value));
    }
}

/// <summary>
/// enum値 ⇔ インデックス の変換（RadioButtons.SelectedIndex 用）
/// </summary>
public class EnumIndexConverter : IValueConverter {
    public object Convert(object value, Type targetType, object parameter, string language) {
        return System.Convert.ToInt32(value);
    }

    public object ConvertBack(object value, Type targetType, object parameter, string language) {
        var index = Math.Max(0, (int)value);
        return targetType.IsEnum ? Enum.ToObject(targetType, index) : index;
    }
}

public class EnumBooleanConverter : IValueConverter {
    public object Convert(object value, Type targetType, object parameter, string language) {
        string? parameterString = parameter as string;
        if (parameterString == null) {
            return DependencyProperty.UnsetValue;
        }

        if (Enum.IsDefined(value.GetType(), value) == false) {
            return DependencyProperty.UnsetValue;
        }

        object paramValue = Enum.Parse(value.GetType(), parameterString);

        if (paramValue.Equals(value)) {
            return true;
        }
        else {
            return false;
        }
    }

    public object ConvertBack(object value, Type targetType, object parameter, string language) {
        if (!(bool)value) {
            // true の場合以外は値が不定
            return DependencyProperty.UnsetValue;
        }
        string? parameterString = parameter as string;
        if (parameterString == null) {
            return DependencyProperty.UnsetValue;
        }

        return Enum.Parse(targetType, parameterString);
    }
}

public class NegEnumBooleanConverter : IValueConverter {
    public object Convert(object value, Type targetType, object parameter, string language) {
        string? parameterString = parameter as string;
        if (parameterString == null) {
            return DependencyProperty.UnsetValue;
        }

        if (Enum.IsDefined(value.GetType(), value) == false) {
            return DependencyProperty.UnsetValue;
        }

        object paramValue = Enum.Parse(value.GetType(), parameterString);

        if (paramValue.Equals(value)) {
            return false;
        }
        else {
            return true;
        }
    }

    public object ConvertBack(object value, Type targetType, object parameter, string language) {
        if ((bool)value) {
            // falseの場合以外は値が不定
            return DependencyProperty.UnsetValue;
        }
        string? parameterString = parameter as string;
        if (parameterString == null) {
            return DependencyProperty.UnsetValue;
        }

        return Enum.Parse(targetType, parameterString);
    }
}

public class EnumVisibilityConverter : IValueConverter {
    public object Convert(object value, Type targetType, object parameter, string language) {
        string? parameterString = parameter as string;
        if (parameterString == null) {
            return DependencyProperty.UnsetValue;
        }

        if (Enum.IsDefined(value.GetType(), value) == false) {
            return DependencyProperty.UnsetValue;
        }

        object paramValue = Enum.Parse(value.GetType(), parameterString);

        if (paramValue.Equals(value)) {
            return Visibility.Visible;
        }
        else {
            return Visibility.Collapsed;
        }
    }

    public object ConvertBack(object value, Type targetType, object parameter, string language) {
        return DependencyProperty.UnsetValue;
    }
}

public class NegEnumVisibilityConverter : IValueConverter {
    public object Convert(object value, Type targetType, object parameter, string language) {
        string? parameterString = parameter as string;
        if (parameterString == null) {
            return DependencyProperty.UnsetValue;
        }

        if (Enum.IsDefined(value.GetType(), value) == false) {
            return DependencyProperty.UnsetValue;
        }

        object paramValue = Enum.Parse(value.GetType(), parameterString);

        if (paramValue.Equals(value)) {
            return Visibility.Collapsed;
        }
        else {
            return Visibility.Visible;
        }
    }

    public object ConvertBack(object value, Type targetType, object parameter, string language) {
        return DependencyProperty.UnsetValue;
    }
}

//public class DateStringConverter : IValueConverter {
//    public object Convert(object value, Type targetType, object parameter, string language) {
//        if (value is long) {
//            value = TimeUtils.javaTime2dateTime((long)value);
//        }
//        if (value is DateTime dateTime) {
//            if (!DateTime.MinValue.Equals(value)) {
//                return dateTime.ToLocalTime().ToString("yyyy/MM/dd HH:mm:ss");
//            }
//        }
//        return "";
//    }

//    public object ConvertBack(object value, Type targetType, object parameter, string language) {
//        throw new NotSupportedException();
//    }
//}

public class DecimalStringConverter : IValueConverter {
    public object Convert(object value, Type targetType, object parameter, string language) {
        return $"{value:#,0}";
    }

    public object ConvertBack(object value, Type targetType, object parameter, string language) {
        throw new NotSupportedException();
    }
}

public class SizeStringConverter : IValueConverter {
    public static string formatSizeString(long size) {
        double kb = (double)size / 1000;
        if (kb < 1000) {
            return String.Format(" {0} KB", kb.ToString("n3"));
        }

        double mb = kb / 1000;
        if (mb < 1000) {
            return String.Format(" {0} MB", mb.ToString("n3"));
        }

        double gb = mb / 1000;
        return String.Format(" {0} GB", gb.ToString("n3"));
    }

    public object Convert(object value, Type targetType, object parameter, string language) {
        if (value is long size) {
            return formatSizeString(size);
        }
        return "";
    }
    public object ConvertBack(object value, Type targetType, object parameter, string language) {
        throw new NotSupportedException();
    }
}

public class EmptyStringToVisibilityConverter : IValueConverter {
    public object Convert(object value, Type targetType, object parameter, string language) {
        if (string.IsNullOrEmpty(value as string)) {
            return Visibility.Visible;
        }
        else {
            return Visibility.Collapsed;
        }
    }

    public object ConvertBack(object value, Type targetType, object parameter, string language) {
        throw new NotSupportedException();
    }
}


public class IntVisibilityConverter : IValueConverter {
    public object Convert(object value, Type targetType, object parameter, string language) {
        if((int)value == System.Convert.ToInt32(parameter)) { 
            return Visibility.Visible;
        }
        else {
            return Visibility.Collapsed;
        }
    }

    public object ConvertBack(object value, Type targetType, object parameter, string language) {
        return DependencyProperty.UnsetValue;
    }
}

// PrivateCamera 固有のコンバータ
// ファイル名から日付文字列を取得して整形する。
// CreationDate属性を持っているが、時差が補正できないので、ファイル名から取得する。
// ファイル名は (img|mov)-yyyy.MM.dd-HH:mm:ss.(jpg|mp4) の形式であることを前提とする。

public class FileNameToDateStringConverter : IValueConverter {
    private static Regex regex = new Regex(@"(img|mov)-(\d{4}.\d{2}.\d{2}-\d{2}:\d{2}:\d{2}).(jpg|mp4)");
    public object Convert(object value, Type targetType, object parameter, string language) {
        if (value is string fileName) {
            var match = regex.Match(fileName);
            if (match.Success) {
                return match.Groups[2].Value.Replace(".", "/").Replace("-", " ");
            }
        }
        return "";
    }

    public object ConvertBack(object value, Type targetType, object parameter, string language) {
        throw new NotSupportedException();
    }
}

public class LogLevelToColorConverter : IValueConverter {
    public object Convert(object value, Type targetType, object parameter, string language) {
        if (value is LogLevel level) {
            return level switch {
                LogLevel.ERROR or LogLevel.FATAL => new SolidColorBrush(Colors.Red),
                LogLevel.WARN => new SolidColorBrush(Colors.Blue),
                LogLevel.INFO => new SolidColorBrush(Colors.Green),
                LogLevel.DEBUG => new SolidColorBrush(Colors.Black),
                _ => new SolidColorBrush(Colors.Gray),
            };
        }
        return new SolidColorBrush(Colors.Gray);
    }

    public object ConvertBack(object value, Type targetType, object parameter, string language) {
        throw new NotImplementedException();
    }
}

public class LogLevelSliderToolTipConverter : IValueConverter {
    public object Convert(object value, Type targetType, object parameter, string language) {
        return LogView.LogLevelToText((LogLevel)(int)(double)value);
    }

    public object ConvertBack(object value, Type targetType, object parameter, string language) {
        throw new NotSupportedException();
    }
}

public static class Conv {
    public static double ToDouble(long v) => v;
    public static long ToLong(double v) => (long)v;
}