using System.Diagnostics;
using System.IO;
using System.Windows;

namespace claude工作展示.信号源;

// 统一的"打开路径"逻辑, 供 HUD 快捷按钮 与 看板软件项 共用。
// 三分支: .exe/.lnk 等文件 → ShellExecute 启动; 目录 → 资源管理器打开; 不存在 → 提示。
public static class 启动工具
{
    public static void 打开(string? 路径)
    {
        if (string.IsNullOrWhiteSpace(路径)) return;
        try
        {
            if (File.Exists(路径))
            {
                // UseShellExecute=true: 让 Windows 按文件类型处理。
                // 对 .lnk 会解析快捷方式(含其参数/工作目录); 对 .exe 直接运行。
                Process.Start(new ProcessStartInfo(路径)
                {
                    UseShellExecute = true,
                    WorkingDirectory = Path.GetDirectoryName(路径) ?? ""
                });
            }
            else if (Directory.Exists(路径))
            {
                Process.Start(new ProcessStartInfo("explorer.exe", $"\"{路径}\"")
                {
                    UseShellExecute = true
                });
            }
            else
            {
                MessageBox.Show($"路径不存在：\n{路径}", "Claude HUD",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show($"打开失败：\n{ex.Message}", "Claude HUD",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }
}
