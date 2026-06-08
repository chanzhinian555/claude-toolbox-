using System.Runtime.InteropServices;
using System.Windows;
using claude工作展示.配置;
using claude工作展示.视图;
using claude工作展示.状态;

namespace claude工作展示.信号源;

public class 通知服务
{
    // Win32 MessageBeep - 用户主题映射的系统音, WPF 进程也能响
    [DllImport("user32.dll")]
    private static extern bool MessageBeep(uint uType);
    private const uint MB_ICONASTERISK = 0x00000040;     // 信息提示音(温和)
    private const uint MB_ICONEXCLAMATION = 0x00000030;  // 警告音(尖)

    private readonly HUD配置服务 _配置服务;
    private readonly 状态聚合器 _聚合器;

    public 通知服务(HUD配置服务 配置服务, 状态聚合器 聚合器)
    {
        _配置服务 = 配置服务;
        _聚合器 = 聚合器;
        _聚合器.任务完成事件 += 任务完成处理;
        _聚合器.等待响应触发事件 += 等待响应处理;
    }

    private void 等待响应处理(实例状态 实例)
    {
        if (!_配置服务.当前.启用完成提醒 && !_配置服务.当前.启用提示音) return;

        Application.Current?.Dispatcher.BeginInvoke(() =>
        {
            try
            {
                if (_配置服务.当前.启用提示音)
                {
                    var 文本 = $"{实例.用户可见名}, 需要授权";
                    // Exclamation 警告音(比 Asterisk 急促,提示"需要回应")
                    try { System.Media.SystemSounds.Exclamation.Play(); } catch { }
                    _ = Task.Run(async () =>
                    {
                        await Task.Delay(600);
                        if (语音播报.有中文支持) 语音播报.播报(文本);
                    });
                }
                if (_配置服务.当前.启用完成提醒)
                {
                    var 窗口 = new 完成通知窗口(实例.用户可见名, "等待你授权", "#E74C3C");
                    窗口.Show();
                }
            }
            catch { }
        });
    }

    private void 任务完成处理(实例状态 实例)
    {
        if (!_配置服务.当前.启用完成提醒 && !_配置服务.当前.启用提示音) return;

        var 副文 = string.IsNullOrWhiteSpace(实例.命令详情) ? "Claude 完成本轮" : 实例.命令详情!;

        Application.Current?.Dispatcher.BeginInvoke(() =>
        {
            try
            {
                if (_配置服务.当前.启用提示音)
                {
                    var 文本 = $"{实例.用户可见名}, 完成";
                    // 关键: 提示音必须在 UI 线程直接调,放 Task.Run worker 线程里音频会被吞
                    try { System.Media.SystemSounds.Asterisk.Play(); } catch { }
                    // 延迟 600ms 等 Asterisk 播完, 再异步触发 TTS
                    _ = Task.Run(async () =>
                    {
                        await Task.Delay(600);
                        if (语音播报.有中文支持) 语音播报.播报(文本);
                    });
                }
                if (_配置服务.当前.启用完成提醒)
                {
                    var 窗口 = new 完成通知窗口(实例.用户可见名, 副文);
                    窗口.Show();
                }
            }
            catch { /* 弹通知失败不应崩 HUD */ }
        });
    }
}
