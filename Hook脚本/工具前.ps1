# PreToolUse hook: 工具即将执行 → 进入"执行工具中"黄灯 + 记录命令快照
trap { exit 0 }   # 安全网：任何未捕获错误（含 dot-source 阶段）都收敛成 exit 0，绝不让 HUD hook 报非零码
. "$PSScriptRoot\公共.ps1"

$输入 = 读取Hook输入
if ($null -eq $输入) { exit 0 }

$会话ID = 强制转字符串 $输入.session_id
$工作目录 = 强制转字符串 $输入.cwd
$末级 = 获取末级目录名 $工作目录
$工具名 = 强制转字符串 $输入.tool_name

$详情 = ""
$入参 = $输入.tool_input
if ($null -ne $入参) {
    if ($入参.command)        { $详情 = 强制转字符串 $入参.command }
    elseif ($入参.file_path)  { $详情 = 强制转字符串 $入参.file_path }
    elseif ($入参.pattern)    { $详情 = 强制转字符串 $入参.pattern }
    elseif ($入参.url)        { $详情 = 强制转字符串 $入参.url }
    elseif ($入参.path)       { $详情 = 强制转字符串 $入参.path }
    elseif ($入参.description){ $详情 = 强制转字符串 $入参.description }
    elseif ($入参.query)      { $详情 = 强制转字符串 $入参.query }
}
$详情 = 截断 -文本 $详情 -上限 80

写入状态 -会话ID $会话ID -新字段 @{
    会话ID = $会话ID
    工作目录 = $工作目录
    末级目录名 = $末级
    当前状态 = "执行工具中"
    当前命令名 = $工具名
    命令详情 = $详情
    命令开始时间 = (Get-Date).ToString("o")
    等待响应 = $false
}

exit 0