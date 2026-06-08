using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using claude工作展示.配置;
using claude工作展示.状态;

namespace claude工作展示.信号源;

// 高德天气服务: 启动后定时拉取 IP 定位 + 实况天气, 写入状态聚合器
public class 天气服务 : IDisposable
{
    private static readonly HttpClient _http = new() { Timeout = TimeSpan.FromSeconds(8) };

    private readonly HUD配置服务 _配置服务;
    private readonly 状态聚合器 _聚合器;
    private readonly CancellationTokenSource _cts = new();

    public 天气服务(HUD配置服务 配置服务, 状态聚合器 聚合器)
    {
        _配置服务 = 配置服务;
        _聚合器 = 聚合器;
    }

    public void 启动()
    {
        _ = Task.Run(后台循环, _cts.Token);
    }

    private async Task 后台循环()
    {
        while (!_cts.IsCancellationRequested)
        {
            try
            {
                if (_配置服务.当前.启用天气 && !string.IsNullOrWhiteSpace(_配置服务.当前.高德Key))
                    await 拉一次();
            }
            catch { /* 网络错误等下次再试 */ }

            try
            {
                var 间隔分钟 = Math.Max(5, _配置服务.当前.天气刷新分钟);
                await Task.Delay(TimeSpan.FromMinutes(间隔分钟), _cts.Token);
            }
            catch (OperationCanceledException) { break; }
        }
    }

    private async Task 拉一次()
    {
        var key = _配置服务.当前.高德Key.Trim();
        var adcode = _配置服务.当前.城市adcode.Trim();

        // 1. 没存 adcode 就先按 IP 自动定位
        if (string.IsNullOrWhiteSpace(adcode))
        {
            adcode = await IP定位(key) ?? "";
            if (!string.IsNullOrWhiteSpace(adcode))
            {
                _配置服务.当前.城市adcode = adcode;
                _配置服务.请求保存();
            }
            else return;
        }

        // 2. 查实况天气
        var 数据 = await 查询天气(key, adcode);
        if (数据 is not null) _聚合器.应用天气(数据);
    }

    private async Task<string?> IP定位(string key)
    {
        var url = $"https://restapi.amap.com/v3/ip?key={Uri.EscapeDataString(key)}";
        var resp = await _http.GetFromJsonAsync<IP响应>(url, _cts.Token);
        if (resp is null || resp.status != "1") return null;
        return string.IsNullOrWhiteSpace(resp.adcode) ? null : resp.adcode;
    }

    private async Task<天气数据?> 查询天气(string key, string adcode)
    {
        var url = $"https://restapi.amap.com/v3/weather/weatherInfo?key={Uri.EscapeDataString(key)}&city={adcode}&extensions=base&output=JSON";
        var resp = await _http.GetFromJsonAsync<天气响应>(url, _cts.Token);
        if (resp is null || resp.status != "1" || resp.lives is null || resp.lives.Length == 0)
            return null;

        var live = resp.lives[0];
        DateTime? 时 = DateTime.TryParse(live.reporttime, out var t) ? t : null;
        return new 天气数据
        {
            城市 = live.city,
            天气 = live.weather,
            温度 = live.temperature,
            风向 = live.winddirection,
            风力 = live.windpower,
            湿度 = live.humidity,
            更新时间 = 时
        };
    }

    public void Dispose()
    {
        _cts.Cancel();
        _cts.Dispose();
    }

    // ---- 高德返回 schema ----
    private class IP响应
    {
        public string? status { get; set; }
        public string? adcode { get; set; }
        public string? city { get; set; }
        public string? province { get; set; }
    }
    private class 天气响应
    {
        public string? status { get; set; }
        public 天气实况[]? lives { get; set; }
    }
    private class 天气实况
    {
        public string? city { get; set; }
        public string? weather { get; set; }
        public string? temperature { get; set; }
        public string? winddirection { get; set; }
        public string? windpower { get; set; }
        public string? humidity { get; set; }
        public string? reporttime { get; set; }
    }
}

// 给聚合器的载荷(独立于高德 schema)
public class 天气数据
{
    public string? 城市 { get; set; }
    public string? 天气 { get; set; }
    public string? 温度 { get; set; }
    public string? 风向 { get; set; }
    public string? 风力 { get; set; }
    public string? 湿度 { get; set; }
    public DateTime? 更新时间 { get; set; }
}
