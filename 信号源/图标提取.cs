using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace claude工作展示.信号源;

// 从 .exe / .lnk 提取真实软件图标 → WPF ImageSource。
// 用 Win32 SHGetFileInfo 拿 HICON, 再转 BitmapSource, 避免引入 System.Drawing.Common 包。
// 为什么 .lnk 也能直接拿到正确图标: shell 内部会解析快捷方式指向的目标并返回其关联图标。
public static class 图标提取
{
    // 路径 → 图标 缓存; ItemsControl 刷新时不会重复走 P/Invoke 提取
    private static readonly Dictionary<string, ImageSource?> _缓存 = new(StringComparer.OrdinalIgnoreCase);

    public static ImageSource? 取图标(string? 路径)
    {
        if (string.IsNullOrWhiteSpace(路径)) return null;
        if (_缓存.TryGetValue(路径, out var 已有)) return 已有;

        var 结果 = 实际提取(路径);
        _缓存[路径] = 结果;   // 即使为 null 也缓存, 避免反复尝试失败路径
        return 结果;
    }

    // 路径变更/文件被替换时调用, 让下次重新提取
    public static void 清缓存(string 路径) => _缓存.Remove(路径);

    private static ImageSource? 实际提取(string 路径)
    {
        // 文件不存在直接放弃(交给 XAML 端 emoji 兜底), 不然 SHGetFileInfo 会给通用空白图标
        if (!File.Exists(路径)) return null;

        var 信息 = new SHFILEINFO();
        // SHGFI_ICON | SHGFI_LARGEICON: 取大图标(32x32), 看板列表显示更清晰
        nint 句柄 = SHGetFileInfo(路径, 0, ref 信息, (uint)Marshal.SizeOf<SHFILEINFO>(),
            SHGFI_ICON | SHGFI_LARGEICON);
        if (句柄 == 0 || 信息.hIcon == 0) return null;

        try
        {
            var 源 = Imaging.CreateBitmapSourceFromHIcon(
                信息.hIcon,
                Int32Rect.Empty,
                BitmapSizeOptions.FromEmptyOptions());
            源.Freeze();   // 跨线程安全 + 可被缓存长期持有
            return 源;
        }
        catch
        {
            return null;
        }
        finally
        {
            // HICON 是非托管资源, 转成 BitmapSource 后必须销毁, 否则句柄泄漏
            DestroyIcon(信息.hIcon);
        }
    }

    private const uint SHGFI_ICON = 0x000000100;
    private const uint SHGFI_LARGEICON = 0x000000000;
    private const uint SHGFI_SMALLICON = 0x000000001;

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct SHFILEINFO
    {
        public nint hIcon;
        public int iIcon;
        public uint dwAttributes;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)]
        public string szDisplayName;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 80)]
        public string szTypeName;
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern nint SHGetFileInfo(
        string pszPath, uint dwFileAttributes, ref SHFILEINFO psfi, uint cbFileInfo, uint uFlags);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DestroyIcon(nint hIcon);
}
