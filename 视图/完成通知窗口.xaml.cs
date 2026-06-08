using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace claude工作展示.视图;

public partial class 完成通知窗口 : Window
{
    private const int 显示毫秒 = 3000;
    private const int 淡出毫秒 = 400;
    private static int _已弹数 = 0;

    public 完成通知窗口(string 标题, string 副文, string? 圆点颜色十六 = null)
    {
        InitializeComponent();
        标题文本.Text = 标题;
        副文本.Text = 副文;
        if (!string.IsNullOrEmpty(圆点颜色十六))
        {
            try
            {
                var c = (Color)ColorConverter.ConvertFromString(圆点颜色十六)!;
                圆点.Fill = new SolidColorBrush(c);
            }
            catch { }
        }
        Loaded += 窗口已加载;
    }

    private void 窗口已加载(object sender, RoutedEventArgs e)
    {
        // 屏幕右下角堆叠(多个通知顺序排开)
        var 工作区 = SystemParameters.WorkArea;
        var 槽 = System.Threading.Interlocked.Increment(ref _已弹数) - 1;
        Left = 工作区.Right - Width - 20;
        Top = 工作区.Bottom - (槽 + 1) * (ActualHeight + 8) - 20;

        // 淡入
        var 淡入 = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(220));
        BeginAnimation(OpacityProperty, 淡入);

        // 显示一段时间后淡出关闭
        _ = Task.Delay(显示毫秒).ContinueWith(_ =>
        {
            Dispatcher.Invoke(() =>
            {
                var 淡出 = new DoubleAnimation(1, 0, TimeSpan.FromMilliseconds(淡出毫秒));
                淡出.Completed += (_, _) =>
                {
                    System.Threading.Interlocked.Decrement(ref _已弹数);
                    Close();
                };
                BeginAnimation(OpacityProperty, 淡出);
            });
        });
    }
}
