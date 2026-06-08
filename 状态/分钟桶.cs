using System.ComponentModel;

namespace claude工作展示.状态;

// 一分钟的活动记录(spark line 的一格)
public class 分钟桶 : INotifyPropertyChanged
{
    private 工作状态 _状态;

    public DateTime 开始 { get; init; }

    public 工作状态 状态
    {
        get => _状态;
        set
        {
            if (_状态 == value) return;
            _状态 = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(状态)));
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;
}
