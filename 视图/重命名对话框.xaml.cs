using System.Windows;
using System.Windows.Input;

namespace claude工作展示.视图;

public partial class 重命名对话框 : Window
{
    public string 新名称 { get; private set; } = "";

    public 重命名对话框(string 原目录名, string? 当前别名)
    {
        InitializeComponent();
        原名提示.Text = $"原目录名: {原目录名}";
        输入框.Text = 当前别名 ?? "";
        输入框.SelectAll();
        Loaded += (_, _) => 输入框.Focus();
        MouseLeftButtonDown += (_, e) => { if (e.ChangedButton == MouseButton.Left) DragMove(); };
    }

    private void 保存_点击(object sender, RoutedEventArgs e)
    {
        新名称 = 输入框.Text.Trim();
        DialogResult = true;
        Close();
    }

    private void 取消_点击(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }

    private void 输入框_键盘按下(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter) 保存_点击(sender, new RoutedEventArgs());
        else if (e.Key == Key.Escape) 取消_点击(sender, new RoutedEventArgs());
    }
}
