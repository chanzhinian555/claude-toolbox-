using System.Globalization;
using System.Windows.Media;
using claude工作展示.配置;

namespace claude工作展示.配色;

public class 命令配色服务
{
    private readonly HUD配置服务 _配置服务;

    // 第一段：语义白名单（命令名小写关键字 → 颜色）
    private static readonly Dictionary<string, Color> 语义色 = new(StringComparer.OrdinalIgnoreCase)
    {
        // 读类——冷色蓝灰
        ["Read"] = Color.FromRgb(0x6B, 0x9B, 0xD0),
        ["Glob"] = Color.FromRgb(0x6B, 0x9B, 0xD0),
        ["Grep"] = Color.FromRgb(0x4E, 0x8B, 0xC4),
        ["LS"] = Color.FromRgb(0x6B, 0x9B, 0xD0),

        // 写改类——青绿
        ["Edit"] = Color.FromRgb(0x40, 0xC0, 0xA0),
        ["Write"] = Color.FromRgb(0x40, 0xC0, 0xA0),
        ["NotebookEdit"] = Color.FromRgb(0x40, 0xC0, 0xA0),

        // 执行/构建类——橙黄
        ["Bash"] = Color.FromRgb(0xE8, 0x9B, 0x40),
        ["PowerShell"] = Color.FromRgb(0xE8, 0x9B, 0x40),

        // Web 类——紫
        ["WebFetch"] = Color.FromRgb(0xA0, 0x6B, 0xD0),
        ["WebSearch"] = Color.FromRgb(0xA0, 0x6B, 0xD0),

        // 子代理——粉红
        ["Agent"] = Color.FromRgb(0xE0, 0x6B, 0xA0),
        ["Task"] = Color.FromRgb(0xE0, 0x6B, 0xA0)
    };

    // 第二段：编译命令细分（命令详情包含关键字 → 颜色覆盖）
    private static readonly (string 关键字, Color 颜色)[] 详情语义 =
    {
        ("dotnet build", Color.FromRgb(0xFF, 0x80, 0x20)),
        ("msbuild",      Color.FromRgb(0xFF, 0x80, 0x20)),
        ("dotnet run",   Color.FromRgb(0xFF, 0xC0, 0x20)),
        ("dotnet test",  Color.FromRgb(0xC0, 0xE0, 0x40)),
        ("git push",     Color.FromRgb(0x7B, 0x68, 0xEE)),
        ("git commit",   Color.FromRgb(0x9B, 0x88, 0xEE)),
        ("git pull",     Color.FromRgb(0x68, 0x88, 0xEE)),
        ("npm install",  Color.FromRgb(0xCB, 0x36, 0x37)),
        ("npm run",      Color.FromRgb(0xE8, 0x80, 0x60)),
    };

    public 命令配色服务(HUD配置服务 配置服务)
    {
        _配置服务 = 配置服务;
    }

    public Color 解析颜色(string? 命令名, string? 命令详情 = null)
    {
        if (string.IsNullOrWhiteSpace(命令名))
            return Color.FromRgb(0x80, 0x80, 0x80);

        // 优先：用户自定义
        var 自定义 = _配置服务.当前.自定义命令配色.FirstOrDefault(
            x => string.Equals(x.命令名, 命令名, StringComparison.OrdinalIgnoreCase));
        if (自定义 is not null && 尝试解析十六进制(自定义.颜色十六进制, out var 用户色))
            return 用户色;

        // 次优：命令详情关键字
        if (!string.IsNullOrWhiteSpace(命令详情))
        {
            foreach (var (关键字, 颜色) in 详情语义)
            {
                if (命令详情.Contains(关键字, StringComparison.OrdinalIgnoreCase))
                    return 颜色;
            }
        }

        // 再次：语义白名单
        if (语义色.TryGetValue(命令名, out var 语义颜色))
            return 语义颜色;

        // 兜底：命令名 hash 出色相，饱和度/亮度固定，保证可读
        return 从命令名hash(命令名);
    }

    // 同名命令永远同色,但分布尽量散开
    private static Color 从命令名hash(string 命令名)
    {
        unchecked
        {
            int hash = 17;
            foreach (var ch in 命令名)
                hash = hash * 31 + ch;
            // 取 0~359 色相
            int 色相 = (int)((uint)hash % 360);
            return HSL转RGB(色相, 0.55, 0.6);
        }
    }

    private static Color HSL转RGB(double H, double S, double L)
    {
        double C = (1 - Math.Abs(2 * L - 1)) * S;
        double Hp = H / 60.0;
        double X = C * (1 - Math.Abs(Hp % 2 - 1));
        (double r, double g, double b) = Hp switch
        {
            < 1 => (C, X, 0.0),
            < 2 => (X, C, 0.0),
            < 3 => (0.0, C, X),
            < 4 => (0.0, X, C),
            < 5 => (X, 0.0, C),
            _   => (C, 0.0, X)
        };
        double m = L - C / 2;
        return Color.FromRgb(
            (byte)Math.Round((r + m) * 255),
            (byte)Math.Round((g + m) * 255),
            (byte)Math.Round((b + m) * 255));
    }

    private static bool 尝试解析十六进制(string 文本, out Color 颜色)
    {
        颜色 = Colors.Gray;
        if (string.IsNullOrWhiteSpace(文本)) return false;
        var 去井号 = 文本.TrimStart('#');
        if (去井号.Length != 6) return false;
        if (!int.TryParse(去井号, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var n))
            return false;
        颜色 = Color.FromRgb((byte)((n >> 16) & 0xFF), (byte)((n >> 8) & 0xFF), (byte)(n & 0xFF));
        return true;
    }
}
