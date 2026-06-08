using System.IO;

namespace claude工作展示.信号源;

// 在 Windows Startup 目录创建/删除指向本 exe 的 .lnk
// Startup 目录: C:\Users\<user>\AppData\Roaming\Microsoft\Windows\Start Menu\Programs\Startup
public static class 开机自启服务
{
    private const string 快捷方式名 = "Claude百宝箱.lnk";
    private const string 旧快捷方式名 = "Claude HUD.lnk";  // 历史名, 迁移时一并清理避免开机启动两次

    private static string Startup目录 => Environment.GetFolderPath(Environment.SpecialFolder.Startup);
    private static string 快捷方式路径 => Path.Combine(Startup目录, 快捷方式名);
    private static string 旧快捷方式路径 => Path.Combine(Startup目录, 旧快捷方式名);

    // 新旧任一存在都算已启用(平滑迁移)
    public static bool 已启用 => File.Exists(快捷方式路径) || File.Exists(旧快捷方式路径);

    public static bool 设置(bool 启用)
    {
        try
        {
            if (启用) 创建快捷方式();
            else 删除快捷方式();
            return true;
        }
        catch
        {
            return false;
        }
    }

    private static void 创建快捷方式()
    {
        var exe路径 = Environment.ProcessPath;
        if (string.IsNullOrWhiteSpace(exe路径) || !File.Exists(exe路径)) return;

        // 用 WScript.Shell COM 创建 .lnk, 不需要额外引用
        var shellType = Type.GetTypeFromProgID("WScript.Shell");
        if (shellType is null) return;

        dynamic? shell = Activator.CreateInstance(shellType);
        if (shell is null) return;

        try
        {
            dynamic shortcut = shell.CreateShortcut(快捷方式路径);
            shortcut.TargetPath = exe路径;
            shortcut.WorkingDirectory = Path.GetDirectoryName(exe路径) ?? "";
            shortcut.IconLocation = exe路径;
            shortcut.Description = "Claude百宝箱 - Claude Code 桌面面板";
            shortcut.WindowStyle = 7;  // 7 = 最小化启动 (但 HUD 本身 ShowInTaskbar=false, 实际效果是常驻不抢焦点)
            shortcut.Save();
            // 迁移: 新快捷方式建好后清掉历史同功能快捷方式, 避免开机启动两次
            if (File.Exists(旧快捷方式路径)) { try { File.Delete(旧快捷方式路径); } catch { /* 删不掉不致命 */ } }
        }
        finally
        {
            System.Runtime.InteropServices.Marshal.FinalReleaseComObject(shell);
        }
    }

    private static void 删除快捷方式()
    {
        if (File.Exists(快捷方式路径)) File.Delete(快捷方式路径);
        if (File.Exists(旧快捷方式路径)) File.Delete(旧快捷方式路径);  // 一并清掉历史名
    }
}
