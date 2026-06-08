# SessionEnd hook: 会话退出 → 删除该实例状态文件 → HUD 里灯消失
trap { exit 0 }   # 安全网：任何未捕获错误（含 dot-source 阶段）都收敛成 exit 0，绝不让 HUD hook 报非零码
. "$PSScriptRoot\公共.ps1"

$输入 = 读取Hook输入
if ($null -eq $输入) { exit 0 }

$会话ID = 强制转字符串 $输入.session_id
if ([string]::IsNullOrWhiteSpace($会话ID)) { exit 0 }

$目标文件 = Join-Path $状态目录 "实例_$会话ID.json"
if (Test-Path $目标文件) {
    try { Remove-Item -Path $目标文件 -Force -ErrorAction SilentlyContinue } catch { }
}

exit 0
