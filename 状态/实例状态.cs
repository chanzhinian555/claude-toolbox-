using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Media;

namespace claude工作展示.状态;

public class 实例状态 : INotifyPropertyChanged
{
    private 工作状态 _当前状态 = 工作状态.空闲;
    private string? _当前命令名;
    private string? _命令详情;
    private DateTime? _命令开始时间;
    private DateTime _最后心跳 = DateTime.Now;
    private Color _命令颜色 = Colors.Gray;
    private long _今日Token数;
    private string? _最近改动文件;
    private string? _别名;
    private bool _等待响应;

    public required string 会话ID { get; init; }
    public required string 工作目录 { get; init; }
    public required string 末级目录名 { get; init; }

    // 用户在 HUD 上右键重命名的别名(永久绑定到 session_id, 持久化在 HUD配置.xml)
    public string? 别名
    {
        get => _别名;
        set => 设置(ref _别名, value);
    }

    // UI 显示用:别名优先,末级目录名 fallback
    public string 用户可见名 => string.IsNullOrWhiteSpace(_别名) ? 末级目录名 : _别名!;

    // 排序权重: 数字越小越靠前 (等待响应最紧急 → 运行中 → 空闲 → 离线)
    public int 排序权重
    {
        get
        {
            if (_等待响应) return 0;
            return _当前状态 switch
            {
                工作状态.思考中 => 1,
                工作状态.执行工具中 => 2,
                工作状态.空闲 => 3,
                工作状态.离线 => 4,
                _ => 5
            };
        }
    }

    // Claude 等待用户响应(权限请求/通知),HUD 上闪红警示
    public bool 等待响应
    {
        get => _等待响应;
        set => 设置(ref _等待响应, value);
    }

    // 最近 30 分钟活动 spark line, 每分钟一桶, 优先记录"更忙"的状态
    public ObservableCollection<分钟桶> 活动历史 { get; } = new();

    public void 记录活动(DateTime 时间, 工作状态 状态)
    {
        var 桶起始 = new DateTime(时间.Year, 时间.Month, 时间.Day, 时间.Hour, 时间.Minute, 0);
        var 最新 = 活动历史.Count > 0 ? 活动历史[活动历史.Count - 1] : null;

        if (最新 != null && 最新.开始 == 桶起始)
        {
            // 同一分钟内: 让"更忙"的状态胜出(思考>工具>空闲>离线)
            if (忙度(状态) < 忙度(最新.状态))
                最新.状态 = 状态;
        }
        else
        {
            活动历史.Add(new 分钟桶 { 开始 = 桶起始, 状态 = 状态 });
            while (活动历史.Count > 30) 活动历史.RemoveAt(0);
        }
    }

    private static int 忙度(工作状态 s) => s switch
    {
        工作状态.思考中 => 0,
        工作状态.执行工具中 => 1,
        工作状态.空闲 => 2,
        工作状态.离线 => 3,
        _ => 4
    };

    public 工作状态 当前状态
    {
        get => _当前状态;
        set => 设置(ref _当前状态, value);
    }

    public string? 当前命令名
    {
        get => _当前命令名;
        set => 设置(ref _当前命令名, value);
    }

    public string? 命令详情
    {
        get => _命令详情;
        set => 设置(ref _命令详情, value);
    }

    public DateTime? 命令开始时间
    {
        get => _命令开始时间;
        set => 设置(ref _命令开始时间, value);
    }

    public DateTime 最后心跳
    {
        get => _最后心跳;
        set => 设置(ref _最后心跳, value);
    }

    public Color 命令颜色
    {
        get => _命令颜色;
        set => 设置(ref _命令颜色, value);
    }

    public long 今日Token数
    {
        get => _今日Token数;
        set => 设置(ref _今日Token数, value);
    }

    public string? 最近改动文件
    {
        get => _最近改动文件;
        set => 设置(ref _最近改动文件, value);
    }

    public TimeSpan? 当前命令耗时 =>
        命令开始时间 is { } 开始 ? DateTime.Now - 开始 : null;

    public event PropertyChangedEventHandler? PropertyChanged;

    private void 设置<T>(ref T 字段, T 新值, [CallerMemberName] string? 属性名 = null)
    {
        if (EqualityComparer<T>.Default.Equals(字段, 新值)) return;
        字段 = 新值;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(属性名));
        // 别名变化 → 用户可见名 也要刷新
        if (属性名 == nameof(别名))
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(用户可见名)));
        // 状态/等待响应变化 → 排序权重 也要刷新(触发 CollectionView 重排)
        if (属性名 == nameof(当前状态) || 属性名 == nameof(等待响应))
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(排序权重)));
    }

    public void 通知耗时刷新()
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(当前命令耗时)));
    }
}
