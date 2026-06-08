using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using claude工作展示.信号源;
using claude工作展示.配置;

namespace claude工作展示.视图;

public partial class 设置窗口 : Window
{
    private readonly HUD配置服务 _配置服务;

    public 设置窗口(HUD配置服务 配置服务)
    {
        _配置服务 = 配置服务;
        InitializeComponent();
        DataContext = 配置服务.当前;
        // 读取当前 Startup .lnk 实际状态,反映到 CheckBox
        Loaded += (_, _) => 开机自启CheckBox.IsChecked = 开机自启服务.已启用;
    }

    private void 开机自启_点击(object sender, RoutedEventArgs e)
    {
        if (sender is not CheckBox cb) return;
        bool 想要 = cb.IsChecked == true;
        bool 成功 = 开机自启服务.设置(想要);
        if (!成功)
        {
            MessageBox.Show("设置开机自启失败,请检查 Startup 目录权限",
                "Claude HUD", MessageBoxButton.OK, MessageBoxImage.Warning);
            // 回滚 UI 状态以匹配实际
            cb.IsChecked = 开机自启服务.已启用;
        }
    }

    private void 关闭_点击(object sender, RoutedEventArgs e)
    {
        _配置服务.请求保存();
        Close();
    }

    // 点击图标按钮 → 弹 Emoji 选择器
    private void 选图标_点击(object sender, RoutedEventArgs e)
    {
        if (sender is not Button btn) return;
        if (btn.Tag is not 快捷按钮项 项) return;
        var 选择器 = new Emoji选择器(项.图标) { Owner = this };
        if (选择器.ShowDialog() == true)
        {
            项.图标 = 选择器.选中Emoji;
            _配置服务.请求保存();
        }
    }

    // 添加一个新的快捷按钮(默认空内容,等用户填)
    private void 添加快捷按钮_点击(object sender, RoutedEventArgs e)
    {
        _配置服务.当前.快捷按钮.Add(new 快捷按钮项
        {
            图标 = "📁",
            名字 = "新按钮",
            路径 = ""
        });
        _配置服务.请求保存();
    }

    // 删除指定快捷按钮
    private void 删除快捷按钮_点击(object sender, RoutedEventArgs e)
    {
        if (sender is not Button btn) return;
        if (btn.Tag is not 快捷按钮项 项) return;
        _配置服务.当前.快捷按钮.Remove(项);
        _配置服务.请求保存();
    }

    // ---- 看板分类 ----

    // 点分类图标按钮 → 弹 Emoji 选择器
    private void 选分类图标_点击(object sender, RoutedEventArgs e)
    {
        if (sender is not Button btn) return;
        if (btn.Tag is not 看板分类项 项) return;
        var 选择器 = new Emoji选择器(项.图标) { Owner = this };
        if (选择器.ShowDialog() == true)
        {
            项.图标 = 选择器.选中Emoji;
            _配置服务.请求保存();
        }
    }

    // 添加一个新看板分类(空软件列表, 软件靠拖拽进看板添加)
    private void 添加分类_点击(object sender, RoutedEventArgs e)
    {
        _配置服务.当前.看板分类.Add(new 看板分类项
        {
            图标 = "📋",
            名字 = "新分类"
        });
        _配置服务.请求保存();
    }

    // 删除指定看板分类(连同其软件项)
    private void 删除分类_点击(object sender, RoutedEventArgs e)
    {
        if (sender is not Button btn) return;
        if (btn.Tag is not 看板分类项 项) return;
        _配置服务.当前.看板分类.Remove(项);
        _配置服务.请求保存();
    }

    // 按键捕获: 用户按下任意组合时自动填入"Ctrl+Alt+H"格式文本
    private void 快捷键_按键捕获(object sender, KeyEventArgs e)
    {
        e.Handled = true;
        var 键 = e.Key == Key.System ? e.SystemKey : e.Key;

        // 单按修饰键不算,等用户按主键
        if (键 is Key.LeftCtrl or Key.RightCtrl
                or Key.LeftAlt or Key.RightAlt
                or Key.LeftShift or Key.RightShift
                or Key.LWin or Key.RWin) return;

        // Esc 清空(取消快捷键)
        if (键 == Key.Escape)
        {
            if (sender is TextBox tb1) tb1.Text = "";
            return;
        }

        var 修饰 = Keyboard.Modifiers;
        var 片段 = new List<string>();
        if ((修饰 & ModifierKeys.Control) != 0) 片段.Add("Ctrl");
        if ((修饰 & ModifierKeys.Alt) != 0)     片段.Add("Alt");
        if ((修饰 & ModifierKeys.Shift) != 0)   片段.Add("Shift");
        if ((修饰 & ModifierKeys.Windows) != 0) 片段.Add("Win");
        片段.Add(键.ToString());

        if (sender is TextBox tb) tb.Text = string.Join("+", 片段);
    }
}
