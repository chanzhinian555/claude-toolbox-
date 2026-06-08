using System.IO;
using System.Text.Json;
using claude工作展示.状态;

namespace claude工作展示.信号源;

public class 状态文件监听器 : IDisposable
{
    public static readonly string 状态目录 = @"D:\chenzongheng\Config\HUD状态";
    private const string 文件通配 = "实例_*.json";
    private const string 额度文件名 = "_额度.json";

    private readonly 状态聚合器 _聚合器;
    private readonly FileSystemWatcher _监视器;
    private readonly FileSystemWatcher _额度监视器;

    private static readonly JsonSerializerOptions JSON选项 = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip
    };

    public 状态文件监听器(状态聚合器 聚合器)
    {
        _聚合器 = 聚合器;

        Directory.CreateDirectory(状态目录);

        // 启动时先把已有文件全部读一遍
        foreach (var 文件 in Directory.GetFiles(状态目录, 文件通配))
        {
            _ = Task.Run(() => 读取并应用(文件));
        }

        _监视器 = new FileSystemWatcher(状态目录, 文件通配)
        {
            NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.CreationTime
                         | NotifyFilters.FileName | NotifyFilters.Size,
            EnableRaisingEvents = true,
            IncludeSubdirectories = false
        };
        _监视器.Changed += 文件变化;
        _监视器.Created += 文件变化;
        _监视器.Renamed += (s, e) => 文件变化(s, e);
        _监视器.Deleted += 文件删除;

        // 启动时尝试读一次额度文件
        var 额度路径 = Path.Combine(状态目录, 额度文件名);
        if (File.Exists(额度路径)) _ = Task.Run(() => 读取额度(额度路径));

        _额度监视器 = new FileSystemWatcher(状态目录, 额度文件名)
        {
            NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.CreationTime | NotifyFilters.Size,
            EnableRaisingEvents = true,
            IncludeSubdirectories = false
        };
        _额度监视器.Changed += (s, e) => _ = Task.Run(() => 读取额度(e.FullPath));
        _额度监视器.Created += (s, e) => _ = Task.Run(() => 读取额度(e.FullPath));
    }

    private async Task 读取额度(string 文件路径)
    {
        for (int 次 = 0; 次 < 3; 次++)
        {
            try
            {
                if (!File.Exists(文件路径)) return;
                using var 流 = new FileStream(文件路径, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
                var 载荷 = await JsonSerializer.DeserializeAsync<额度载荷>(流, JSON选项);
                if (载荷 is null) return;
                _聚合器.应用额度(载荷);
                return;
            }
            catch (IOException) { await Task.Delay(50); }
            catch (JsonException) { await Task.Delay(50); }
            catch { return; }
        }
    }

    private void 文件变化(object sender, FileSystemEventArgs e)
    {
        // 异步读避免阻塞文件系统通知线程
        _ = Task.Run(() => 读取并应用(e.FullPath));
    }

    private void 文件删除(object sender, FileSystemEventArgs e)
    {
        // 从文件名提取会话ID: "实例_{会话ID}.json"
        var 文件名 = Path.GetFileNameWithoutExtension(e.Name ?? "");
        if (!文件名.StartsWith("实例_")) return;
        var 会话ID = 文件名.Substring(3);
        if (string.IsNullOrWhiteSpace(会话ID)) return;

        // 防御: hook 用 Move-Item 替换文件时会触发"伪 Deleted"事件,
        // 等 300ms 看文件是否又出现 — 出现就是 Move,跳过;不出现才是真删除
        _ = Task.Run(async () =>
        {
            await Task.Delay(300);
            if (File.Exists(e.FullPath)) return;
            _聚合器.移除实例(会话ID);
        });
    }

    private async Task 读取并应用(string 文件路径)
    {
        // 写入是"先临时文件再 move"，但仍可能撞上读到一半。简单重试 3 次。
        for (int 次 = 0; 次 < 3; 次++)
        {
            try
            {
                if (!File.Exists(文件路径)) return;
                using var 流 = new FileStream(文件路径, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
                var 载荷 = await JsonSerializer.DeserializeAsync<状态文件载荷>(流, JSON选项);
                if (载荷 is null) return;
                _聚合器.应用载荷(载荷);
                return;
            }
            catch (IOException)
            {
                await Task.Delay(50);
            }
            catch (JsonException)
            {
                // 半截 JSON, 等下次写完再读
                await Task.Delay(50);
            }
            catch
            {
                return;
            }
        }
    }

    public void Dispose()
    {
        _监视器.EnableRaisingEvents = false;
        _监视器.Dispose();
        _额度监视器.EnableRaisingEvents = false;
        _额度监视器.Dispose();
    }
}
