using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using claude工作展示.信号源;
using claude工作展示.配置;
using claude工作展示.视图;

namespace claude工作展示;

public partial class MainWindow : Window
{
    private readonly HUD配置服务 _配置服务;
    private readonly 主HUD窗口视图模型 _视图模型;
    private 全局热键服务? _热键;

    public MainWindow(主HUD窗口视图模型 视图模型, HUD配置服务 配置服务)
    {
        _视图模型 = 视图模型;
        _配置服务 = 配置服务;
        InitializeComponent();
        DataContext = 视图模型;

        恢复位置();
        Opacity = 配置服务.当前.不透明度;
        Topmost = 配置服务.当前.总在最前;

        LocationChanged += (_, _) =>
        {
            _配置服务.当前.窗口X = Left;
            _配置服务.当前.窗口Y = Top;
            _配置服务.请求保存();
        };

        // 内容变化时强制重算 SizeToContent (WPF 不会自动跟随集合变化)
        _视图模型.实例列表.CollectionChanged += (_, _) => 重算高度();
        _视图模型.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(主HUD窗口视图模型.展开模式)) 重算高度();
        };
    }

    private void 重算高度()
    {
        Dispatcher.BeginInvoke(new Action(() =>
        {
            SizeToContent = SizeToContent.Manual;
            SizeToContent = SizeToContent.Height;
        }), System.Windows.Threading.DispatcherPriority.Background);
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        // 注册全局热键 (隐藏/显示 HUD)
        _热键 = new 全局热键服务();
        _热键.触发 += 切换显隐;
        if (!_热键.注册(this, _配置服务.当前.全局快捷键))
        {
            // 注册失败也不致命,只是热键不可用
        }
    }

    private void 切换显隐()
    {
        if (Visibility == Visibility.Visible) Hide();
        else
        {
            Show();
            Activate();
            Topmost = false;
            Topmost = _配置服务.当前.总在最前;
        }
    }

    protected override void OnClosed(EventArgs e)
    {
        _热键?.Dispose();
        base.OnClosed(e);
    }

    private void 恢复位置()
    {
        var 工作区 = SystemParameters.WorkArea;
        var x = _配置服务.当前.窗口X;
        var y = _配置服务.当前.窗口Y;

        bool 位置无效 = double.IsNaN(x) || double.IsNaN(y)
                    || x < 工作区.Left - 50 || x > 工作区.Right - 50
                    || y < 工作区.Top - 50 || y > 工作区.Bottom - 50;

        if (位置无效)
        {
            // 默认贴屏幕右下,空状态下也保证完整可见
            Left = 工作区.Right - Width - 20;
            Top = 工作区.Bottom - 360;
        }
        else
        {
            Left = x;
            Top = y;
        }
    }

    private void 标题栏_鼠标按下(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton == MouseButton.Left)
        {
            try { DragMove(); } catch { /* 多点触摸偶发异常,忽略 */ }
        }
    }

    private void 折叠切换_点击(object sender, RoutedEventArgs e)
    {
        _视图模型.用户切换展开();
    }

    private void 设置_点击(object sender, RoutedEventArgs e)
    {
        var 设置 = new 设置窗口(_配置服务) { Owner = this };
        设置.ShowDialog();
        // 应用变更
        Opacity = _配置服务.当前.不透明度;
        Topmost = _配置服务.当前.总在最前;
        _视图模型.最大展示数 = _配置服务.当前.最大展示实例数;
        重新注册全局热键();
    }

    private void 重新注册全局热键()
    {
        _热键?.Dispose();
        _热键 = new 全局热键服务();
        _热键.触发 += 切换显隐;
        _热键.注册(this, _配置服务.当前.全局快捷键);
    }

    private void 关闭_点击(object sender, RoutedEventArgs e)
    {
        Application.Current.Shutdown();
    }

    // 右键菜单: 移除某个实例(状态文件 + 内存集合一起清掉)
    private void 移除实例_点击(object sender, RoutedEventArgs e)
    {
        if (sender is not MenuItem 项) return;
        var 会话ID = 项.CommandParameter as string;
        if (string.IsNullOrWhiteSpace(会话ID)) return;

        // 删状态文件,FileSystemWatcher 会感知并触发聚合器移除
        try
        {
            var 文件 = Path.Combine(信号源.状态文件监听器.状态目录, $"实例_{会话ID}.json");
            if (File.Exists(文件)) File.Delete(文件);
        }
        catch { /* 文件已不存在等情况忽略 */ }
    }

    // 右键菜单: 复制工作目录到剪贴板
    private void 复制工作目录_点击(object sender, RoutedEventArgs e)
    {
        if (sender is not MenuItem 项) return;
        var 目录 = 项.CommandParameter as string;
        if (string.IsNullOrWhiteSpace(目录)) return;
        try { Clipboard.SetText(目录); } catch { }
    }

    // 快捷按钮: Tag 是路径 — 走统一启动逻辑(exe 启动 / 目录开资源管理器 / 不存在提示)
    private void 快捷按钮_点击(object sender, RoutedEventArgs e)
    {
        if (sender is not Button btn) return;
        启动工具.打开(btn.Tag as string);
    }

    // ---- 看板入口 ----
    private 看板窗口? _当前看板;
    private 配置.看板分类项? _当前分类;

    // 点分类按钮 → 在主窗口右侧弹出该分类看板; 再点同一个 → 收起(toggle)。
    // 刻意不做失焦自动关闭: 否则用户切到资源管理器去选要拖的文件时看板就消失了, 根本拖不进来。
    private void 看板入口_点击(object sender, RoutedEventArgs e)
    {
        if (sender is not Button btn || btn.Tag is not 配置.看板分类项 分类) return;

        // 已开着同一个分类 → 收起
        if (_当前看板 != null && ReferenceEquals(_当前分类, 分类))
        {
            _当前看板.Close();
            return;   // Closed 回调会清空 _当前看板/_当前分类
        }

        _当前看板?.Close();   // 切到别的分类: 先关掉旧的, 同一时刻只留一个看板

        var 看板 = new 看板窗口(分类, _配置服务)
        {
            Owner = this,     // 绑定生命周期: 主窗口关闭时看板一并收掉
            Left = Left + ActualWidth + 6,
            Top = Top
        };
        看板.Closed += (_, _) =>
        {
            if (ReferenceEquals(_当前看板, 看板))
            {
                _当前看板 = null;
                _当前分类 = null;
            }
        };
        _当前看板 = 看板;
        _当前分类 = 分类;
        看板.Show();
    }

    // 卡片双击: 打开工作目录(资源管理器)
    private void 卡片_鼠标按下(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton != MouseButton.Left || e.ClickCount != 2) return;
        if (sender is not FrameworkElement fe || fe.DataContext is not 状态.实例状态 实例) return;
        if (string.IsNullOrWhiteSpace(实例.工作目录) || !Directory.Exists(实例.工作目录)) return;
        try { Process.Start(new ProcessStartInfo("explorer.exe", $"\"{实例.工作目录}\"") { UseShellExecute = true }); }
        catch { }
    }

    // 右键菜单: 重命名(别名,持久化到 HUD 配置)
    private void 重命名_点击(object sender, RoutedEventArgs e)
    {
        if (sender is not MenuItem 项) return;
        var 会话ID = 项.CommandParameter as string;
        if (string.IsNullOrWhiteSpace(会话ID)) return;

        var 实例 = _视图模型.实例列表.FirstOrDefault(x => x.会话ID == 会话ID);
        if (实例 == null) return;

        var 对话框 = new 重命名对话框(实例.末级目录名, 实例.别名) { Owner = this };
        if (对话框.ShowDialog() == true)
            _视图模型.设别名(会话ID, 对话框.新名称);
    }
}
