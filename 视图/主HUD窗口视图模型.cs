using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Data;
using claude工作展示.配置;
using claude工作展示.状态;

namespace claude工作展示.视图;

public class 主HUD窗口视图模型 : INotifyPropertyChanged
{
    private readonly 状态聚合器 _聚合器;
    private readonly HUD配置服务 _配置服务;

    private bool _展开模式 = true;
    private int _最大展示数;
    private bool _用户已手动切换 = false;

    public ObservableCollection<实例状态> 实例列表 => _聚合器.实例列表;
    public ICollectionView 显示视图 { get; }
    public 额度状态 额度 => _聚合器.额度;
    public 天气状态 天气 => _聚合器.天气;
    public System.Collections.ObjectModel.ObservableCollection<配置.快捷按钮项> 快捷按钮列表 => _配置服务.当前.快捷按钮;
    public System.Collections.ObjectModel.ObservableCollection<配置.看板分类项> 看板分类列表 => _配置服务.当前.看板分类;

    public void 设别名(string 会话ID, string 新名) => _聚合器.设别名(会话ID, 新名);

    public int 总实例数 => _聚合器.实例列表.Count;
    public int 红灯数 => _聚合器.实例列表.Count(x => x.当前状态 == 工作状态.思考中);
    public int 黄灯数 => _聚合器.实例列表.Count(x => x.当前状态 == 工作状态.执行工具中);
    public int 绿灯数 => _聚合器.实例列表.Count(x => x.当前状态 == 工作状态.空闲);

    public bool 是空状态 => _聚合器.实例列表.Count == 0;
    public bool 是折叠态有内容 => !_展开模式 && _聚合器.实例列表.Count > 0;

    public bool 展开模式
    {
        get => _展开模式;
        set
        {
            if (设置(ref _展开模式, value, nameof(展开模式)))
                OnPropertyChanged(nameof(是折叠态有内容));
        }
    }

    // 用户手动切换 ⇕ 时调,之后不再被自动逻辑覆盖
    public void 用户切换展开()
    {
        _用户已手动切换 = true;
        展开模式 = !_展开模式;
    }

    public int 最大展示数
    {
        get => _最大展示数;
        set
        {
            if (设置(ref _最大展示数, value, nameof(最大展示数)))
            {
                _配置服务.当前.最大展示实例数 = value;
                _配置服务.请求保存();
                显示视图.Refresh();
                通知统计();
            }
        }
    }

    public 主HUD窗口视图模型(状态聚合器 聚合器, HUD配置服务 配置服务)
    {
        _聚合器 = 聚合器;
        _配置服务 = 配置服务;
        _最大展示数 = 配置服务.当前.最大展示实例数;

        显示视图 = CollectionViewSource.GetDefaultView(_聚合器.实例列表);
        显示视图.Filter = 是否进入展示;
        // 按状态优先级排序: 等待响应 → 思考中 → 工具中 → 空闲 → 离线; 同级按最后心跳新→旧
        显示视图.SortDescriptions.Add(new System.ComponentModel.SortDescription(
            nameof(实例状态.排序权重), System.ComponentModel.ListSortDirection.Ascending));
        显示视图.SortDescriptions.Add(new System.ComponentModel.SortDescription(
            nameof(实例状态.最后心跳), System.ComponentModel.ListSortDirection.Descending));

        _聚合器.实例列表.CollectionChanged += (_, _) =>
        {
            // 永远默认展开,只有用户主动点 ⇕ 才折叠
            显示视图.Refresh();
            通知统计();
        };

        // 实例内部属性变化（状态切换）也要刷新统计
        foreach (var 实例 in _聚合器.实例列表)
            实例.PropertyChanged += 实例属性已变;

        _聚合器.实例列表.CollectionChanged += (s, e) =>
        {
            if (e.NewItems is not null)
                foreach (实例状态 项 in e.NewItems)
                    项.PropertyChanged += 实例属性已变;
            if (e.OldItems is not null)
                foreach (实例状态 项 in e.OldItems)
                    项.PropertyChanged -= 实例属性已变;
        };
    }

    private void 实例属性已变(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(实例状态.当前状态))
        {
            通知统计();
            显示视图.Refresh();  // 触发重排,让运行中的浮顶
        }
        else if (e.PropertyName == nameof(实例状态.等待响应))
        {
            显示视图.Refresh();
        }
    }

    private bool 是否进入展示(object 候选)
    {
        if (候选 is not 实例状态 实例) return false;
        var 索引 = _聚合器.实例列表.IndexOf(实例);
        return 索引 >= 0 && 索引 < _最大展示数;
    }

    private void 通知统计()
    {
        OnPropertyChanged(nameof(总实例数));
        OnPropertyChanged(nameof(红灯数));
        OnPropertyChanged(nameof(黄灯数));
        OnPropertyChanged(nameof(绿灯数));
        OnPropertyChanged(nameof(是空状态));
        OnPropertyChanged(nameof(是折叠态有内容));
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    private void OnPropertyChanged(string 属性名) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(属性名));
    private bool 设置<T>(ref T 字段, T 新值, string 属性名)
    {
        if (EqualityComparer<T>.Default.Equals(字段, 新值)) return false;
        字段 = 新值;
        OnPropertyChanged(属性名);
        return true;
    }
}
