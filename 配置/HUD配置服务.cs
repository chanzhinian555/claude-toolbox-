using System.IO;
using System.Xml.Serialization;

namespace claude工作展示.配置;

public class HUD配置服务
{
    private static readonly string 配置目录 = @"D:\chenzongheng\Config";
    private static readonly string 配置文件 = Path.Combine(配置目录, "HUD配置.xml");
    private static readonly XmlSerializer 序列化器 = new(typeof(HUD配置));

    private readonly System.Threading.Timer _防抖保存定时器;
    private HUD配置 _当前配置;

    public HUD配置 当前 => _当前配置;
    public event Action? 配置已变更;

    public HUD配置服务()
    {
        _当前配置 = 加载();
        // 首次使用 / 配置里没快捷按钮 → 填默认 4 个
        if (_当前配置.快捷按钮.Count == 0)
        {
            _当前配置.快捷按钮.Add(new 快捷按钮项 { 图标 = "📦", 名字 = "版本", 路径 = @"C:\ProgramData\chenzongheng\Config\" });
            _当前配置.快捷按钮.Add(new 快捷按钮项 { 图标 = "⚙",  名字 = "配置", 路径 = @"D:\chenzongheng\Config" });
            _当前配置.快捷按钮.Add(new 快捷按钮项 { 图标 = "📜", 名字 = "日志", 路径 = @"D:\chenzongheng\Logs\All" });
            _当前配置.快捷按钮.Add(new 快捷按钮项 { 图标 = "▶",  名字 = "主程序", 路径 = @"D:\chenzongheng\陈纵横\Shell\bin\Debug\chenzongheng-TES.exe" });
            _当前配置.快捷按钮.Add(new 快捷按钮项 { 图标 = "▶",  名字 = "主程序472", 路径 = @"D:\chenzongheng\陈纵横\Shell\bin\Debug\net472\chenzongheng-TES.exe" });
        }
        // 首次使用 / 配置里没看板分类 → 给一个空的默认分类, 让用户开箱即见入口
        if (_当前配置.看板分类.Count == 0)
        {
            _当前配置.看板分类.Add(new 看板分类项 { 图标 = "📦", 名字 = "软件" });
        }
        _防抖保存定时器 = new System.Threading.Timer(_ => 真正保存(), null,
            System.Threading.Timeout.Infinite, System.Threading.Timeout.Infinite);
    }

    private HUD配置 加载()
    {
        try
        {
            if (!File.Exists(配置文件)) return new HUD配置();
            using var 流 = File.OpenRead(配置文件);
            return (HUD配置?)序列化器.Deserialize(流) ?? new HUD配置();
        }
        catch
        {
            return new HUD配置();
        }
    }

    public void 请求保存()
    {
        // 防抖：2 秒内多次调用只保存一次
        _防抖保存定时器.Change(2000, System.Threading.Timeout.Infinite);
        配置已变更?.Invoke();
    }

    public string? 取别名(string 会话ID)
        => _当前配置.会话别名.FirstOrDefault(x => x.会话ID == 会话ID)?.别名;

    public void 设别名(string 会话ID, string 别名)
    {
        var 项 = _当前配置.会话别名.FirstOrDefault(x => x.会话ID == 会话ID);
        if (string.IsNullOrWhiteSpace(别名))
        {
            if (项 != null) _当前配置.会话别名.Remove(项);
        }
        else if (项 == null)
            _当前配置.会话别名.Add(new 会话别名项 { 会话ID = 会话ID, 别名 = 别名 });
        else
            项.别名 = 别名;
        请求保存();
    }

    private void 真正保存()
    {
        try
        {
            Directory.CreateDirectory(配置目录);
            using var 流 = File.Create(配置文件);
            序列化器.Serialize(流, _当前配置);
        }
        catch { /* 配置保存失败不致命，忽略 */ }
    }
}
