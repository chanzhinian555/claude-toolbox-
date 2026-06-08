# 模拟若干 Claude Code 实例上报,用于不接真实 hooks 时调样式
# 用法:  pwsh .\模拟数据.ps1   (或 powershell.exe -ExecutionPolicy Bypass -File .\模拟数据.ps1)

. "$PSScriptRoot\公共.ps1"

$实例集 = @(
    @{ 会话ID="sim-electron"; 工作目录="D:\chenzongheng\陈纵横";     末级目录名="陈纵横"     },
    @{ 会话ID="sim-translate"; 工作目录="D:\Docs\翻译";        末级目录名="翻译"        },
    @{ 会话ID="sim-sandbox";   工作目录="C:\Sandbox\测试";     末级目录名="测试"        },
    @{ 会话ID="sim-misc";      工作目录="C:\Misc\隔壁";        末级目录名="隔壁"        }
)

$状态序列 = @(
    @{ 状态="思考中"; 命令名=$null;          详情=$null              },
    @{ 状态="执行工具中"; 命令名="Bash";     详情="dotnet build"     },
    @{ 状态="执行工具中"; 命令名="Edit";     详情="MainWindow.xaml"  },
    @{ 状态="执行工具中"; 命令名="Read";     详情="App.xaml.cs"      },
    @{ 状态="执行工具中"; 命令名="Grep";     详情="pattern: Window"  },
    @{ 状态="执行工具中"; 命令名="WebFetch"; 详情="https://anthropic.com" },
    @{ 状态="空闲"; 命令名=$null;            详情=$null              }
)

Write-Host "模拟数据循环中, Ctrl+C 退出..."

$轮次 = 0
while ($true) {
    foreach ($实例 in $实例集) {
        $选 = $状态序列[(Get-Random -Maximum $状态序列.Length)]
        $新字段 = @{
            会话ID     = $实例.会话ID
            工作目录   = $实例.工作目录
            末级目录名 = $实例.末级目录名
            当前状态   = $选.状态
            当前命令名 = $选.命令名
            命令详情   = $选.详情
            命令开始时间 = if ($选.命令名) { (Get-Date).AddSeconds(-1.5).ToString("o") } else { $null }
        }
        写入状态 -会话ID $实例.会话ID -新字段 $新字段
    }
    $轮次++
    Start-Sleep -Seconds 2
}
