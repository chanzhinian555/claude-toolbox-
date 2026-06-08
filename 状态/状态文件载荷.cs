namespace claude工作展示.状态;

public class 状态文件载荷
{
    public string 会话ID { get; set; } = "";
    public string 工作目录 { get; set; } = "";
    public string 末级目录名 { get; set; } = "";
    public string 当前状态 { get; set; } = "空闲";
    public string? 当前命令名 { get; set; }
    public string? 命令详情 { get; set; }
    public DateTime? 命令开始时间 { get; set; }
    public DateTime 最后心跳 { get; set; }
    public long 今日Token数 { get; set; }
    public string? 最近改动文件 { get; set; }
    public bool? 等待响应 { get; set; }
}
