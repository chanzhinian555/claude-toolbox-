using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;

namespace claude工作展示.信号源;

// 用 Win32 RegisterHotKey 注册全局热键,触发后回调
public class 全局热键服务 : IDisposable
{
    [DllImport("user32.dll")]
    private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);
    [DllImport("user32.dll")]
    private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

    private const int WM_HOTKEY = 0x0312;
    private const int 热键ID = 9001;

    private IntPtr _hWnd = IntPtr.Zero;
    private HwndSource? _源;
    private bool _已注册;

    public event Action? 触发;

    public bool 注册(Window 宿主, string 快捷键文本)
    {
        var (mod, vk) = 解析(快捷键文本);
        if (vk == 0) return false;

        var helper = new WindowInteropHelper(宿主);
        helper.EnsureHandle();
        _hWnd = helper.Handle;

        _源 = HwndSource.FromHwnd(_hWnd);
        _源?.AddHook(WndProc);

        _已注册 = RegisterHotKey(_hWnd, 热键ID, mod, vk);
        return _已注册;
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == WM_HOTKEY && wParam.ToInt32() == 热键ID)
        {
            try { 触发?.Invoke(); } catch { }
            handled = true;
        }
        return IntPtr.Zero;
    }

    // 解析 "Ctrl+Alt+H" / "Win+Shift+F1" 等
    private static (uint mod, uint vk) 解析(string 文本)
    {
        if (string.IsNullOrWhiteSpace(文本)) return (0, 0);
        uint mod = 0;
        uint vk = 0;
        foreach (var raw in 文本.Split('+'))
        {
            var part = raw.Trim();
            if (part.Length == 0) continue;
            switch (part.ToLowerInvariant())
            {
                case "ctrl": case "control": mod |= 0x0002; break;
                case "alt":                  mod |= 0x0001; break;
                case "shift":                mod |= 0x0004; break;
                case "win": case "windows":  mod |= 0x0008; break;
                default:
                    if (part.Length == 1)
                        vk = char.ToUpperInvariant(part[0]);
                    else if (Enum.TryParse<Key>(part, true, out var k))
                        vk = (uint)KeyInterop.VirtualKeyFromKey(k);
                    break;
            }
        }
        return (mod, vk);
    }

    public void Dispose()
    {
        if (_已注册 && _hWnd != IntPtr.Zero)
        {
            UnregisterHotKey(_hWnd, 热键ID);
            _已注册 = false;
        }
        _源?.RemoveHook(WndProc);
    }
}
