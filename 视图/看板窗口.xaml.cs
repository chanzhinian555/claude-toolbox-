using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using claude工作展示.信号源;
using claude工作展示.配置;

namespace claude工作展示.视图;

public partial class 看板窗口 : Window
{
    private readonly 看板分类项 _分类;
    private readonly HUD配置服务 _配置服务;

    // 拖入的 .lnk 复制到这里, 避免用户事后删了桌面原快捷方式导致看板项失效
    private static readonly string 快捷方式目录 = @"D:\chenzongheng\Config\HUD看板快捷方式";

    public 看板窗口(看板分类项 分类, HUD配置服务 配置服务)
    {
        _分类 = 分类;
        _配置服务 = 配置服务;
        InitializeComponent();
        DataContext = 分类;
    }
    // 注意: 不做失焦自动关闭。否则用户切到资源管理器去选要拖的文件时看板就消失了, 根本拖不进来。
    // 关闭方式: 标题栏 ✕ 按钮, 或再次点主窗口上对应的分类按钮(toggle)。

    private void 标题栏_鼠标按下(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton == MouseButton.Left)
        {
            try { DragMove(); } catch { /* 多点触摸偶发异常, 忽略 */ }
        }
    }

    private void 关闭_点击(object sender, RoutedEventArgs e) => Close();

    // 单击软件项 → 启动
    private void 软件项_点击(object sender, MouseButtonEventArgs e)
    {
        if (sender is not FrameworkElement fe || fe.Tag is not 看板软件项 项) return;
        启动工具.打开(项.目标路径);
    }

    // ---- 拖拽添加 ----

    private void 窗口_拖经(object sender, DragEventArgs e)
    {
        e.Effects = e.Data.GetDataPresent(DataFormats.FileDrop)
            ? DragDropEffects.Copy
            : DragDropEffects.None;
        e.Handled = true;
    }

    private void 窗口_拖入(object sender, DragEventArgs e)
    {
        if (!e.Data.GetDataPresent(DataFormats.FileDrop)) return;
        if (e.Data.GetData(DataFormats.FileDrop) is not string[] 文件列表) return;

        bool 有变化 = false;
        foreach (var 文件 in 文件列表)
        {
            var 路径 = 解析为可存路径(文件);
            if (string.IsNullOrWhiteSpace(路径)) continue;

            var 显示名 = Path.GetFileNameWithoutExtension(文件);
            _分类.软件列表.Add(new 看板软件项 { 显示名 = 显示名, 目标路径 = 路径! });
            有变化 = true;
        }
        if (有变化) _配置服务.请求保存();
    }

    // .lnk → 复制副本到配置目录并返回副本路径; 其它文件 → 直接返回原路径
    private static string? 解析为可存路径(string 文件)
    {
        try
        {
            if (!File.Exists(文件)) return null;
            if (!string.Equals(Path.GetExtension(文件), ".lnk", StringComparison.OrdinalIgnoreCase))
                return 文件;

            Directory.CreateDirectory(快捷方式目录);
            var 副本 = Path.Combine(快捷方式目录, Path.GetFileName(文件));
            // 同名快捷方式通常指向同一软件, 直接覆盖即可
            File.Copy(文件, 副本, overwrite: true);
            图标提取.清缓存(副本);
            return 副本;
        }
        catch
        {
            // 复制失败时退回原路径, 至少功能可用(代价: 原 lnk 被删则失效)
            return 文件;
        }
    }

    // ---- 右键菜单 ----

    private void 重命名_点击(object sender, RoutedEventArgs e)
    {
        if (sender is not MenuItem 项菜单 || 项菜单.CommandParameter is not 看板软件项 项) return;

        var 对话框 = new 重命名对话框(项.显示名, 项.显示名) { Owner = this };
        if (对话框.ShowDialog() == true && !string.IsNullOrWhiteSpace(对话框.新名称))
        {
            项.显示名 = 对话框.新名称;
            _配置服务.请求保存();
        }
    }

    private void 移除_点击(object sender, RoutedEventArgs e)
    {
        if (sender is not MenuItem 项菜单 || 项菜单.CommandParameter is not 看板软件项 项) return;
        _分类.软件列表.Remove(项);
        _配置服务.请求保存();
    }
}
