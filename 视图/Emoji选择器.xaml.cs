using System.Windows;
using System.Windows.Controls;

namespace claude工作展示.视图;

public partial class Emoji选择器 : Window
{
    private static readonly string[] 备选 = new[]
    {
        // 文件/工具
        "📁", "📦", "📂", "📜", "📄", "📋", "📌", "📎",
        // 配置/工具
        "⚙", "🔧", "🛠", "🔨", "🔩", "🧰", "⚡", "💡",
        // 运行/控制
        "🚀", "▶", "⏸", "⏹", "🔄", "✅", "❌", "⭕",
        // 设备
        "💻", "🖥", "📱", "🖨", "⌨", "🖱", "💾", "💿",
        // 数据/分析
        "📊", "📈", "📉", "🗂", "🌐", "🔗", "🔍", "🔎",
        // 标记/状态
        "⭐", "🎯", "🔔", "🛡", "🔐", "🔓", "☀", "🌙"
    };

    public string 选中Emoji { get; private set; } = "";

    public Emoji选择器(string? 当前)
    {
        InitializeComponent();
        网格.ItemsSource = 备选;
        自定义框.Text = 当前 ?? "";
        MouseLeftButtonDown += (_, e) => { if (e.ChangedButton == System.Windows.Input.MouseButton.Left) DragMove(); };
    }

    private void Emoji_点击(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Content is string s && !string.IsNullOrEmpty(s))
        {
            选中Emoji = s;
            DialogResult = true;
            Close();
        }
    }

    private void 自定义_点击(object sender, RoutedEventArgs e)
    {
        var 文本 = 自定义框.Text?.Trim() ?? "";
        if (string.IsNullOrEmpty(文本)) return;
        选中Emoji = 文本;
        DialogResult = true;
        Close();
    }

    private void 取消_点击(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }
}
