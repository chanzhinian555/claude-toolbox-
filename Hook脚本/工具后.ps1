# PostToolUse hook: 工具执行完毕 → 回到"思考中"红灯, 记录最近改动文件
trap { exit 0 }   # 安全网：任何未捕获错误（含 dot-source 阶段）都收敛成 exit 0，绝不让 HUD hook 报非零码
. "$PSScriptRoot\公共.ps1"

$输入 = 读取Hook输入
if ($null -eq $输入) { exit 0 }

$会话ID = 强制转字符串 $输入.session_id
$工作目录 = 强制转字符串 $输入.cwd
$末级 = 获取末级目录名 $工作目录
$工具名 = 强制转字符串 $输入.tool_name

$最近改动 = $null
$入参 = $输入.tool_input
if ($工具名 -in @("Edit", "Write", "NotebookEdit") -and $null -ne $入参 -and $入参.file_path) {
    $最近改动 = Split-Path (强制转字符串 $入参.file_path) -Leaf
}

$更新 = @{
    会话ID = $会话ID
    工作目录 = $工作目录
    末级目录名 = $末级
    当前状态 = "思考中"
    当前命令名 = $null
    命令详情 = $null
    命令开始时间 = $null
    等待响应 = $false
}
if (-not [string]::IsNullOrEmpty($最近改动)) {
    $更新["最近改动文件"] = $最近改动
}

写入状态 -会话ID $会话ID -新字段 $更新

exit 0