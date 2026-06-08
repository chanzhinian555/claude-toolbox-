using System.Windows;
using claude工作展示.信号源;
using claude工作展示.配色;
using claude工作展示.配置;
using claude工作展示.状态;
using claude工作展示.视图;

namespace claude工作展示;

public partial class App : Application
{
    private 状态文件监听器? _监听器;
    private 天气服务? _天气;
    private 通知服务? _通知;

    private void Application_Startup(object sender, StartupEventArgs e)
    {
        // 简化版"穷人 DI"：手工组装。规模小,引入容器反而是过度设计
        var 配置服务 = new HUD配置服务();
        var 配色服务 = new 命令配色服务(配置服务);
        var 聚合器 = new 状态聚合器(配置服务, 配色服务);
        var 视图模型 = new 主HUD窗口视图模型(聚合器, 配置服务);

        _监听器 = new 状态文件监听器(聚合器);

        _天气 = new 天气服务(配置服务, 聚合器);
        _天气.启动();

        _通知 = new 通知服务(配置服务, 聚合器);

        var 窗口 = new MainWindow(视图模型, 配置服务);
        窗口.Show();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _监听器?.Dispose();
        _天气?.Dispose();
        base.OnExit(e);
    }
}
