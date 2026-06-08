using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace claude工作展示.状态;

public class 天气状态 : INotifyPropertyChanged
{
    private string? _城市;
    private string? _天气;
    private string? _温度;
    private string? _风向;
    private string? _风力;
    private string? _湿度;
    private DateTime? _更新时间;

    public string? 城市 { get => _城市; set => 设置(ref _城市, value); }
    public string? 天气 { get => _天气; set => 设置(ref _天气, value); }
    public string? 温度 { get => _温度; set => 设置(ref _温度, value); }
    public string? 风向 { get => _风向; set => 设置(ref _风向, value); }
    public string? 风力 { get => _风力; set => 设置(ref _风力, value); }
    public string? 湿度 { get => _湿度; set => 设置(ref _湿度, value); }
    public DateTime? 更新时间 { get => _更新时间; set => 设置(ref _更新时间, value); }

    public bool 有数据 => !string.IsNullOrWhiteSpace(_温度);

    // 中文天气描述 → emoji
    public string 天气图标 => (_天气 ?? "") switch
    {
        var s when s.Contains("晴")            => "☀",
        var s when s.Contains("多云")          => "⛅",
        var s when s.Contains("阴")            => "☁",
        var s when s.Contains("雷")            => "⛈",
        var s when s.Contains("雨")            => "🌧",
        var s when s.Contains("雪")            => "❄",
        var s when s.Contains("雾") || s.Contains("霾") => "🌫",
        var s when s.Contains("风")            => "💨",
        _ => "🌡"
    };

    public event PropertyChangedEventHandler? PropertyChanged;
    private void 设置<T>(ref T 字段, T 新值, [CallerMemberName] string? 属性名 = null)
    {
        if (EqualityComparer<T>.Default.Equals(字段, 新值)) return;
        字段 = 新值;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(属性名));
        if (属性名 == nameof(温度))
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(有数据)));
        if (属性名 == nameof(天气))
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(天气图标)));
    }
}
