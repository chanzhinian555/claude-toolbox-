using System.Globalization;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;
using claude工作展示.信号源;
using claude工作展示.状态;

namespace claude工作展示.视图;

// 文件路径(.exe/.lnk) → 真实软件图标 ImageSource (取不到返回 null, XAML 端 emoji 兜底)
public class 路径转图标 : IValueConverter
{
    public static readonly 路径转图标 实例 = new();
    public object? Convert(object value, Type targetType, object? parameter, CultureInfo culture)
        => 图标提取.取图标(value as string);
    public object ConvertBack(object value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

// 工作状态 → 三色灯颜色
public class 状态转灯色 : IValueConverter
{
    public object Convert(object value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is not 工作状态 状态) return new SolidColorBrush(Colors.Gray);
        return new SolidColorBrush(状态 switch
        {
            工作状态.思考中 => Color.FromRgb(0xE7, 0x4C, 0x3C),
            工作状态.执行工具中 => Color.FromRgb(0xF3, 0x9C, 0x12),
            工作状态.空闲 => Color.FromRgb(0x27, 0xAE, 0x60),
            工作状态.离线 => Color.FromRgb(0xBD, 0xC3, 0xC7),
            _ => Colors.Gray
        });
    }
    public object ConvertBack(object value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

// 交通灯单灯亮度: ConverterParameter = "红"/"黄"/"绿",
// 只有"当前状态==该灯对应"时返回亮色,否则返回暗灰
public class 状态转灯泡亮度 : IValueConverter
{
    public object Convert(object value, Type targetType, object? parameter, CultureInfo culture)
    {
        var 暗 = new SolidColorBrush(Color.FromRgb(0x2A, 0x2A, 0x2A));
        if (value is not 工作状态 状态) return 暗;
        var 灯色 = parameter as string ?? "";
        bool 亮 = (灯色 == "红" && 状态 == 工作状态.思考中)
              || (灯色 == "黄" && 状态 == 工作状态.执行工具中)
              || (灯色 == "绿" && (状态 == 工作状态.空闲 || 状态 == 工作状态.离线));
        if (!亮) return 暗;
        return new SolidColorBrush(灯色 switch
        {
            "红" => Color.FromRgb(0xE7, 0x4C, 0x3C),
            "黄" => Color.FromRgb(0xF3, 0x9C, 0x12),
            "绿" => Color.FromRgb(0x27, 0xAE, 0x60),
            _ => Colors.Gray
        });
    }
    public object ConvertBack(object value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

// 工作状态 → 状态文字
public class 状态转文字 : IValueConverter
{
    public object Convert(object value, Type targetType, object? parameter, CultureInfo culture)
        => value is 工作状态 状态 ? 状态.ToString() : "未知";
    public object ConvertBack(object value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

// Color → SolidColorBrush
public class 颜色转画刷 : IValueConverter
{
    public object Convert(object value, Type targetType, object? parameter, CultureInfo culture)
        => value is Color c ? new SolidColorBrush(c) : new SolidColorBrush(Colors.Gray);
    public object ConvertBack(object value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

// TimeSpan? → "4.2s" 或空
public class 耗时转文字 : IValueConverter
{
    public object Convert(object value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is not TimeSpan span) return "";
        return span.TotalSeconds switch
        {
            < 1 => $"{span.TotalMilliseconds:0}ms",
            < 60 => $"{span.TotalSeconds:0.0}s",
            < 3600 => $"{(int)span.TotalMinutes}m{span.Seconds:00}s",
            _ => $"{(int)span.TotalHours}h{span.Minutes:00}m"
        };
    }
    public object ConvertBack(object value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

// bool → Visibility（展开/折叠用）
public class 布尔转可见 : IValueConverter
{
    public bool 反向 { get; set; }
    public object Convert(object value, Type targetType, object? parameter, CultureInfo culture)
    {
        bool v = value is bool b && b;
        if (反向) v = !v;
        return v ? Visibility.Visible : Visibility.Collapsed;
    }
    public object ConvertBack(object value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

// string?(非空) → Visible / Collapsed,作为静态单例方便 XAML x:Static 调用
public class 命令名转可见 : IValueConverter
{
    public static readonly 命令名转可见 实例 = new();
    public object Convert(object value, Type targetType, object? parameter, CultureInfo culture)
    {
        bool 有 = value is string s && !string.IsNullOrWhiteSpace(s);
        return 有 ? Visibility.Visible : Visibility.Collapsed;
    }
    public object ConvertBack(object value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

// 百分比(0~100) → 进度条填充宽度 (ConverterParameter 传最大宽度)
public class 百分比转宽度 : IValueConverter
{
    public static readonly 百分比转宽度 实例 = new();
    public object Convert(object value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is null) return 0.0;
        double 百分比 = value is double d ? d : 0;

        double 最大宽度 = 200;
        if (parameter is string p && double.TryParse(p, NumberStyles.Any, CultureInfo.InvariantCulture, out var mw))
            最大宽度 = mw;

        return Math.Clamp(百分比, 0, 100) / 100.0 * 最大宽度;
    }
    public object ConvertBack(object value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
