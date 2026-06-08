using System.Collections.ObjectModel;
using System.IO;
using System.Windows;
using System.Windows.Threading;
using claude工作展示.配置;
using claude工作展示.配色;

namespace claude工作展示.状态;

public class 状态聚合器
{
    private readonly Dictionary<string, 实例状态> _实例字典 = new();
    private readonly HUD配置服务 _配置服务;
    private readonly 命令配色服务 _配色服务;
    private readonly DispatcherTimer _心跳检查定时器;
    private readonly DispatcherTimer _耗时刷新定时器;
    private DateTime _上次分钟采样 = DateTime.MinValue;

    public ObservableCollection<实例状态> 实例列表 { get; } = new();
    public 额度状态 额度 { get; } = new();
    public 天气状态 天气 { get; } = new();

    // 任务从"忙"切到"空闲"时触发(用于完成提醒)
    public event Action<实例状态>? 任务完成事件;

    // 等待响应从 false → true 时触发(权限请求)
    public event Action<实例状态>? 等待响应触发事件;

    public 状态聚合器(HUD配置服务 配置服务, 命令配色服务 配色服务)
    {
        _配置服务 = 配置服务;
        _配色服务 = 配色服务;

        // 5 秒检查一次心跳
        _心跳检查定时器 = new DispatcherTimer(DispatcherPriority.Background)
        {
            Interval = TimeSpan.FromSeconds(5)
        };
        _心跳检查定时器.Tick += (_, _) => 检查心跳();
        _心跳检查定时器.Start();

        // 0.2 秒刷新当前命令耗时显示
        _耗时刷新定时器 = new DispatcherTimer(DispatcherPriority.Background)
        {
            Interval = TimeSpan.FromMilliseconds(200)
        };
        _耗时刷新定时器.Tick += (_, _) =>
        {
            foreach (var 实例 in 实例列表)
            {
                if (实例.当前状态 == 工作状态.执行工具中 || 实例.当前状态 == 工作状态.思考中)
                    实例.通知耗时刷新();
            }
        };
        _耗时刷新定时器.Start();
    }

    public void 应用天气(信号源.天气数据 数据)
    {
        if (Application.Current?.Dispatcher is { } d && !d.CheckAccess())
        {
            d.Invoke(() => 应用天气(数据));
            return;
        }
        天气.城市 = 数据.城市;
        天气.天气 = 数据.天气;
        天气.温度 = 数据.温度;
        天气.风向 = 数据.风向;
        天气.风力 = 数据.风力;
        天气.湿度 = 数据.湿度;
        天气.更新时间 = 数据.更新时间;
    }

    public void 应用额度(额度载荷 载荷)
    {
        if (Application.Current?.Dispatcher is { } d && !d.CheckAccess())
        {
            d.Invoke(() => 应用额度(载荷));
            return;
        }
        额度.五小时百分比 = 载荷.五小时百分比;
        额度.七天百分比 = 载荷.七天百分比;
        if (!string.IsNullOrEmpty(载荷.模型)) 额度.模型 = 载荷.模型;
        额度.最后心跳 = 载荷.最后心跳 ?? DateTime.Now;
    }

    public void 设别名(string 会话ID, string 新别名)
    {
        if (Application.Current?.Dispatcher is { } d && !d.CheckAccess())
        {
            d.Invoke(() => 设别名(会话ID, 新别名));
            return;
        }
        if (_实例字典.TryGetValue(会话ID, out var 实例))
            实例.别名 = string.IsNullOrWhiteSpace(新别名) ? null : 新别名;
        _配置服务.设别名(会话ID, 新别名);
    }

    public void 移除实例(string 会话ID)
    {
        if (Application.Current?.Dispatcher is { } d && !d.CheckAccess())
        {
            d.Invoke(() => 移除实例(会话ID));
            return;
        }
        if (_实例字典.Remove(会话ID, out var 实例))
            实例列表.Remove(实例);
    }

    public void 应用载荷(状态文件载荷 载荷)
    {
        // 必须回 UI 线程操作 ObservableCollection
        if (Application.Current?.Dispatcher is { } d && !d.CheckAccess())
        {
            d.Invoke(() => 应用载荷(载荷));
            return;
        }

        if (string.IsNullOrEmpty(载荷.会话ID)) return;

        var 状态枚举 = 解析状态(载荷.当前状态);
        var 颜色 = _配色服务.解析颜色(载荷.当前命令名);

        // 修复 spark line 红色残留 bug:
        // 如果心跳已超时(比如会话强杀,Stop hook 没执行,状态卡在"思考中"),
        // 应用载荷时直接标"离线",避免 spark line 第一格记成红/黄
        var 心跳超时秒 = _配置服务.当前.心跳超时秒;
        if ((DateTime.Now - 载荷.最后心跳).TotalSeconds > 心跳超时秒
            && 状态枚举 != 工作状态.空闲)
        {
            状态枚举 = 工作状态.离线;
        }

        if (_实例字典.TryGetValue(载荷.会话ID, out var 已有))
        {
            var 旧状态 = 已有.当前状态;
            已有.当前状态 = 状态枚举;
            已有.当前命令名 = 载荷.当前命令名;
            已有.命令详情 = 载荷.命令详情;
            已有.命令开始时间 = 载荷.命令开始时间;
            已有.最后心跳 = 载荷.最后心跳;
            已有.命令颜色 = 颜色;
            if (载荷.今日Token数 > 0) 已有.今日Token数 = 载荷.今日Token数;
            if (载荷.最近改动文件 is { Length: > 0 }) 已有.最近改动文件 = 载荷.最近改动文件;

            // 等待响应 false → true: 触发"需要授权"提醒
            if (载荷.等待响应.HasValue)
            {
                var 旧等待 = 已有.等待响应;
                已有.等待响应 = 载荷.等待响应.Value;
                if (!旧等待 && 已有.等待响应)
                    等待响应触发事件?.Invoke(已有);
            }

            // 忙 → 空闲: 触发完成事件 (启动时的初次创建不触发)
            if (旧状态 != 工作状态.空闲 && 旧状态 != 工作状态.离线 && 状态枚举 == 工作状态.空闲)
                任务完成事件?.Invoke(已有);

            // 状态变化时也立即记录一下,让 spark line 反应更快(不必等下一分钟)
            已有.记录活动(DateTime.Now, 状态枚举);
        }
        else
        {
            var 新实例 = new 实例状态
            {
                会话ID = 载荷.会话ID,
                工作目录 = 载荷.工作目录,
                末级目录名 = string.IsNullOrEmpty(载荷.末级目录名)
                    ? Path.GetFileName(载荷.工作目录.TrimEnd('\\', '/'))
                    : 载荷.末级目录名,
                当前状态 = 状态枚举,
                当前命令名 = 载荷.当前命令名,
                命令详情 = 载荷.命令详情,
                命令开始时间 = 载荷.命令开始时间,
                最后心跳 = 载荷.最后心跳,
                命令颜色 = 颜色,
                今日Token数 = 载荷.今日Token数,
                最近改动文件 = 载荷.最近改动文件,
                等待响应 = 载荷.等待响应 ?? false,
                别名 = _配置服务.取别名(载荷.会话ID)  // 别名持久存活于 HUD 重启
            };
            _实例字典[载荷.会话ID] = 新实例;
            // 固定顺序: 新会话挂到末尾(老会话位置稳定,不跳)
            实例列表.Add(新实例);
            新实例.记录活动(DateTime.Now, 新实例.当前状态);
        }
    }

    private void 检查心跳()
    {
        var 现在 = DateTime.Now;
        var 心跳超时 = TimeSpan.FromSeconds(_配置服务.当前.心跳超时秒);
        var 自动清理小时 = _配置服务.当前.自动清理小时;
        var 待清理 = new List<string>();

        foreach (var 实例 in 实例列表)
        {
            var 距离上次心跳 = 现在 - 实例.最后心跳;

            // 超过自动清理小时数 → 删除(0 = 关闭自动清理)
            if (自动清理小时 > 0 && 距离上次心跳 > TimeSpan.FromHours(自动清理小时))
            {
                待清理.Add(实例.会话ID);
                continue;
            }

            // 否则: 心跳超时只标"离线", 不移除
            if (距离上次心跳 > 心跳超时 && 实例.当前状态 != 工作状态.离线)
                实例.当前状态 = 工作状态.离线;
        }

        // 删状态文件 + 从内存集合移除
        foreach (var 会话ID in 待清理)
        {
            try
            {
                var 文件 = System.IO.Path.Combine(信号源.状态文件监听器.状态目录, $"实例_{会话ID}.json");
                if (System.IO.File.Exists(文件)) System.IO.File.Delete(文件);
            }
            catch { }
            if (_实例字典.Remove(会话ID, out var 实例))
                实例列表.Remove(实例);
        }

        // 每分钟自动给所有实例的 spark line 补一格(即使没 hook 触发也延续)
        if ((现在 - _上次分钟采样).TotalSeconds >= 60)
        {
            _上次分钟采样 = 现在;
            foreach (var 实例 in 实例列表)
                实例.记录活动(现在, 实例.当前状态);
        }
    }

    private static 工作状态 解析状态(string 文本) => 文本 switch
    {
        "思考中" => 工作状态.思考中,
        "执行工具中" => 工作状态.执行工具中,
        "离线" => 工作状态.离线,
        _ => 工作状态.空闲
    };
}
