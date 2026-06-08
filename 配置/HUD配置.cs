using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Xml.Serialization;

namespace claude工作展示.配置;

[XmlRoot("HUD配置")]
public class HUD配置
{
    public double 窗口X { get; set; } = double.NaN;
    public double 窗口Y { get; set; } = double.NaN;
    public int 最大展示实例数 { get; set; } = 8;
    public int 心跳超时秒 { get; set; } = 300;
    public int 移除超时秒 { get; set; } = 600;
    public bool 总在最前 { get; set; } = true;
    public double 不透明度 { get; set; } = 0.92;

    // 高德天气配置
    public string 高德Key { get; set; } = "";
    public string 城市adcode { get; set; } = "";  // 留空则启动时按 IP 自动定位一次
    public int 天气刷新分钟 { get; set; } = 30;
    public bool 启用天气 { get; set; } = true;

    // 完成提醒 + 全局热键
    public bool 启用完成提醒 { get; set; } = true;
    public bool 启用提示音 { get; set; } = true;
    public string 全局快捷键 { get; set; } = "Ctrl+Alt+H";

    // 超过这个小时数无心跳的实例自动清理(删状态文件 + 从 HUD 移除), 0 = 永不清理
    public int 自动清理小时 { get; set; } = 48;

    [XmlArray("自定义命令配色")]
    [XmlArrayItem("项")]
    public List<自定义配色项> 自定义命令配色 { get; set; } = new();

    // 会话别名 (用户右键重命名 → 永久绑定到 session_id, 跟 Terminal 标签脱钩)
    [XmlArray("会话别名")]
    [XmlArrayItem("项")]
    public List<会话别名项> 会话别名 { get; set; } = new();

    // 快捷按钮 (HUD 底部一排)
    [XmlArray("快捷按钮")]
    [XmlArrayItem("项")]
    public ObservableCollection<快捷按钮项> 快捷按钮 { get; set; } = new();

    // 看板分类 (HUD 看板入口栏: 每个分类 ↔ 一个右侧弹出的看板浮窗)
    [XmlArray("看板")]
    [XmlArrayItem("分类")]
    public ObservableCollection<看板分类项> 看板分类 { get; set; } = new();
}

public class 自定义配色项
{
    [XmlAttribute] public string 命令名 { get; set; } = "";
    [XmlAttribute] public string 颜色十六进制 { get; set; } = "#888888";
}

public class 会话别名项
{
    [XmlAttribute] public string 会话ID { get; set; } = "";
    [XmlAttribute] public string 别名 { get; set; } = "";
}

public class 快捷按钮项 : INotifyPropertyChanged
{
    private string _图标 = "📁";
    private string _名字 = "";
    private string _路径 = "";

    [XmlAttribute] public string 图标 { get => _图标; set => 设置(ref _图标, value); }
    [XmlAttribute] public string 名字 { get => _名字; set => 设置(ref _名字, value); }
    [XmlAttribute] public string 路径 { get => _路径; set => 设置(ref _路径, value); }

    public event PropertyChangedEventHandler? PropertyChanged;
    private void 设置<T>(ref T 字段, T 新值, [CallerMemberName] string? 属性名 = null)
    {
        if (EqualityComparer<T>.Default.Equals(字段, 新值)) return;
        字段 = 新值;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(属性名));
    }
}

// 看板分类: HUD 看板入口栏的一个按钮, 点开对应一个右侧看板浮窗
public class 看板分类项 : INotifyPropertyChanged
{
    private string _图标 = "📋";
    private string _名字 = "";

    [XmlAttribute] public string 图标 { get => _图标; set => 设置(ref _图标, value); }
    [XmlAttribute] public string 名字 { get => _名字; set => 设置(ref _名字, value); }

    // 该分类下的软件启动项 (靠拖拽快捷方式/程序进看板添加)
    [XmlArray("软件")]
    [XmlArrayItem("项")]
    public ObservableCollection<看板软件项> 软件列表 { get; set; } = new();

    public event PropertyChangedEventHandler? PropertyChanged;
    private void 设置<T>(ref T 字段, T 新值, [CallerMemberName] string? 属性名 = null)
    {
        if (EqualityComparer<T>.Default.Equals(字段, 新值)) return;
        字段 = 新值;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(属性名));
    }
}

// 看板里的一个软件启动项
public class 看板软件项 : INotifyPropertyChanged
{
    private string _显示名 = "";
    private string _目标路径 = "";

    [XmlAttribute] public string 显示名 { get => _显示名; set => 设置(ref _显示名, value); }
    // .lnk 副本路径 或 .exe 原始路径; 图标运行时由此路径提取, 不入 XML
    [XmlAttribute] public string 目标路径 { get => _目标路径; set => 设置(ref _目标路径, value); }

    public event PropertyChangedEventHandler? PropertyChanged;
    private void 设置<T>(ref T 字段, T 新值, [CallerMemberName] string? 属性名 = null)
    {
        if (EqualityComparer<T>.Default.Equals(字段, 新值)) return;
        字段 = 新值;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(属性名));
    }
}
