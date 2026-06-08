using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text.Json.Serialization;

namespace claude工作展示.状态;

// 来自 statusline 脚本的额度上报载荷
public class 额度载荷
{
    [JsonPropertyName("5h_percent")] public double? 五小时百分比 { get; set; }
    [JsonPropertyName("7d_percent")] public double? 七天百分比 { get; set; }
    [JsonPropertyName("模型")]       public string? 模型 { get; set; }
    [JsonPropertyName("最后心跳")]   public DateTime? 最后心跳 { get; set; }
}

public class 额度状态 : INotifyPropertyChanged
{
    private double? _五小时百分比;
    private double? _七天百分比;
    private string? _模型;
    private DateTime _最后心跳 = DateTime.MinValue;

    public double? 五小时百分比 { get => _五小时百分比; set => 设置(ref _五小时百分比, value); }
    public double? 七天百分比   { get => _七天百分比;   set => 设置(ref _七天百分比, value); }
    public string? 模型         { get => _模型;         set => 设置(ref _模型, value); }
    public DateTime 最后心跳    { get => _最后心跳;     set => 设置(ref _最后心跳, value); }

    public bool 有数据 => _五小时百分比.HasValue || _七天百分比.HasValue;

    public event PropertyChangedEventHandler? PropertyChanged;
    private void 设置<T>(ref T 字段, T 新值, [CallerMemberName] string? 属性名 = null)
    {
        if (EqualityComparer<T>.Default.Equals(字段, 新值)) return;
        字段 = 新值;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(属性名));
        if (属性名 == nameof(五小时百分比) || 属性名 == nameof(七天百分比))
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(有数据)));
    }
}
