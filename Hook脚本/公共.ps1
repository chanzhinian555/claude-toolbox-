# Claude HUD: Hook 脚本公共函数
# 兼容 Windows PowerShell 5.1

# 安全网：吞掉本文件初始化阶段（编码设置/建目录）的任何终止性错误，收敛成 exit 0。
# 注意：经实测，dot-source 进来的 trap 只对本文件自身代码生效，
# 不会向上作用到调用它的入口脚本——所以每个入口脚本必须各自在首行再写一遍 trap。
trap { exit 0 }

# 强制 stdin/stdout 用 UTF-8。
# 坑：当宿主进程没有真正的控制台（如桌面端/IDE 派生的纯管道子进程）时，
# 这两个 setter 会抛 IOException，必须吞掉，否则整个 hook 进程在初始化阶段就非零退出，
# 表现为 “Stop hook error: Failed with non-blocking status code: No stderr output”。
try {
    [Console]::InputEncoding  = [System.Text.UTF8Encoding]::new($false)
    [Console]::OutputEncoding = [System.Text.UTF8Encoding]::new($false)
} catch { }

$状态目录 = "D:\chenzongheng\Config\HUD状态"
try {
    if (-not (Test-Path $状态目录)) {
        New-Item -Path $状态目录 -ItemType Directory -Force | Out-Null
    }
} catch { }

function 读取Hook输入 {
    $原始 = [Console]::In.ReadToEnd()
    if ([string]::IsNullOrWhiteSpace($原始)) { return $null }
    try { return $原始 | ConvertFrom-Json -ErrorAction Stop } catch { return $null }
}

function 获取末级目录名 {
    param([string]$工作目录)
    if ([string]::IsNullOrWhiteSpace($工作目录)) { return "" }
    return Split-Path $工作目录.TrimEnd('\','/') -Leaf
}

function 强制转字符串 {
    param($值)
    if ($null -eq $值) { return "" }
    return "$值"
}

function 截断 {
    param([string]$文本, [int]$上限)
    if ([string]::IsNullOrEmpty($文本)) { return $文本 }
    if ($文本.Length -le $上限) { return $文本 }
    return $文本.Substring(0, $上限 - 3) + "..."
}

# 直接覆盖写目标文件
function 写入状态 {
    param(
        [Parameter(Mandatory=$true)][string]$会话ID,
        [Parameter(Mandatory=$true)][hashtable]$新字段
    )
    if ([string]::IsNullOrWhiteSpace($会话ID)) { return }
    $目标文件 = Join-Path $状态目录 "实例_$会话ID.json"

    $合并 = [ordered]@{}
    if (Test-Path $目标文件) {
        try {
            $现有 = Get-Content $目标文件 -Raw -Encoding UTF8 | ConvertFrom-Json -ErrorAction Stop
            foreach ($p in $现有.PSObject.Properties) { $合并[$p.Name] = $p.Value }
        } catch { }
    }
    foreach ($k in $新字段.Keys) { $合并[$k] = $新字段[$k] }
    $合并["最后心跳"] = (Get-Date).ToString("o")

    try {
        $json = $合并 | ConvertTo-Json -Depth 10
        [System.IO.File]::WriteAllText($目标文件, $json, (New-Object System.Text.UTF8Encoding($true)))
    } catch { }
}