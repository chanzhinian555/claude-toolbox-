# Claude百宝箱（claude工作展示）

桌面悬浮窗,实时显示所有正在运行的 Claude Code 实例的工作状态,并集成额度/天气/快捷启动/软件看板。
(项目目录与命名空间仍叫 `claude工作展示`;输出 exe 名为 `Claude百宝箱.exe`,图标为三色灯。)

- 🔴 思考中
- 🟡 执行工具中(命令名按命令自动配色)
- 🟢 空闲

单实例自动展开,多实例自动折叠成一排小灯。可拖动、记位置、配置最多展示实例数。

## 文件结构

```
claude工作展示/
├─ App.xaml / App.xaml.cs          → 启动入口(穷人 DI)
├─ MainWindow.xaml / .cs           → 主 HUD 窗口(无边框 Topmost)
├─ 状态/                            → 数据模型与多实例聚合
│   ├─ 工作状态.cs                  →   枚举: 空闲/思考中/执行工具中/离线
│   ├─ 实例状态.cs                  →   INPC 数据模型
│   ├─ 状态文件载荷.cs              →   JSON 反序列化目标
│   └─ 状态聚合器.cs                →   Dictionary<会话ID, 实例状态> + 心跳检查
├─ 信号源/
│   └─ 状态文件监听器.cs            →   FileSystemWatcher 监 D:\chenzongheng\Config\HUD状态
├─ 配色/
│   └─ 命令配色服务.cs              →   语义白名单 + hash 兜底 + 用户自定义
├─ 配置/
│   ├─ HUD配置.cs                   →   窗口位置、最大展示数、不透明度
│   └─ HUD配置服务.cs               →   XML 持久化 + 2 秒防抖保存
├─ 视图/
│   ├─ 主HUD窗口视图模型.cs
│   ├─ 值转换器.cs                  →   状态→灯色、TimeSpan→文字 等
│   ├─ 设置窗口.xaml / .cs
└─ Hook脚本/
    ├─ 公共.ps1                     →   共用函数(读 stdin、原子写状态文件)
    ├─ 提交时.ps1                   →   UserPromptSubmit → 红灯
    ├─ 工具前.ps1                   →   PreToolUse      → 黄灯 + 命令快照
    ├─ 工具后.ps1                   →   PostToolUse     → 红灯 + 最近改动文件
    └─ 停止时.ps1                   →   Stop            → 绿灯
```

## 数据通路

```
Claude Code (PowerShell 终端)
   ↓ hook 触发
PowerShell Hook 脚本
   ↓ 原子写
D:\chenzongheng\Config\HUD状态\实例_{会话ID}.json
   ↓ FileSystemWatcher
HUD 程序聚合器
   ↓ ObservableCollection<实例状态>
HUD 窗口(单实例展开/多实例折叠)
```

- **主键用 会话ID(session_id)**,比 PID 稳定(同进程切会话也能区分)
- **实例死亡检测**:心跳超时(默认 5 分钟)标"离线",再 5 分钟移除
- **原子写**:hook 先写 `.tmp` 再 `Move-Item -Force`,HUD 读到半截 JSON 会重试

## 接入 Claude Code

把以下 `hooks` 段合并到你的 `.claude/settings.json`(或 `settings.local.json`):

```json
{
  "hooks": {
    "UserPromptSubmit": [
      {
        "hooks": [
          {
            "type": "command",
            "command": "powershell.exe -NoProfile -ExecutionPolicy Bypass -File \"D:\\chenzongheng\\陈纵横\\claude工作展示\\Hook脚本\\提交时.ps1\""
          }
        ]
      }
    ],
    "PreToolUse": [
      {
        "hooks": [
          {
            "type": "command",
            "command": "powershell.exe -NoProfile -ExecutionPolicy Bypass -File \"D:\\chenzongheng\\陈纵横\\claude工作展示\\Hook脚本\\工具前.ps1\""
          }
        ]
      }
    ],
    "PostToolUse": [
      {
        "hooks": [
          {
            "type": "command",
            "command": "powershell.exe -NoProfile -ExecutionPolicy Bypass -File \"D:\\chenzongheng\\陈纵横\\claude工作展示\\Hook脚本\\工具后.ps1\""
          }
        ]
      }
    ],
    "Stop": [
      {
        "hooks": [
          {
            "type": "command",
            "command": "powershell.exe -NoProfile -ExecutionPolicy Bypass -File \"D:\\chenzongheng\\陈纵横\\claude工作展示\\Hook脚本\\停止时.ps1\""
          }
        ]
      }
    ]
  }
}
```

合并完后重启 Claude Code 即可。建议放到全局 `%USERPROFILE%\.claude\settings.json`,这样所有项目都能上报。

## 调试:不接 hooks 也能看效果

`Hook脚本\模拟数据.ps1` 会循环产生几个假实例,直接跑 HUD 就能看见样式。运行:

```powershell
pwsh D:\chenzongheng\陈纵横\claude工作展示\Hook脚本\模拟数据.ps1
```

## 看板(收纳低频软件)

HUD 底部「快捷按钮栏」之下新增一栏「看板入口」。每个分类按钮(如 📦 软件 / 💻 开发)点击后,
在主窗口右侧弹出一个独立浮窗——看板。**把桌面的快捷方式(.lnk)或程序(.exe)直接拖进看板即可添加**,
无需手填路径;条目自动显示软件真实图标。单击启动,右键可改名 / 移除,点窗口外部自动收起。

- 高频入口仍放快捷按钮栏,偶尔才用的软件收进分类看板,按需展开,不占 HUD 垂直空间。
- 分类的增删 / 改名 / 换图标在 ⚙ 设置窗口「看板分类」区;软件项只能靠拖拽进看板。
- 拖入的 `.lnk` 会复制一份到 `D:\chenzongheng\Config\HUD看板快捷方式\`,即使日后删了桌面原快捷方式也不失效。
- 图标用 Win32 `SHGetFileInfo` 运行时提取(零额外依赖),启动统一走 `ShellExecute`。

## 配置文件

- 状态目录: `D:\chenzongheng\Config\HUD状态\实例_{会话ID}.json`
- HUD 配置: `D:\chenzongheng\Config\HUD配置.xml`(窗口位置、最大展示数、不透明度、快捷按钮、看板分类等)
- 看板快捷方式副本: `D:\chenzongheng\Config\HUD看板快捷方式\`

## 后续可扩展

- [ ] 命令颜色 hover 显示完整命令
- [ ] 实例右键菜单(隐藏、重置、复制工作目录到剪贴板)
- [ ] 桌宠皮肤(替换三色灯为表情包动画)
- [ ] 状态变化动画过渡(Storyboard)
- [ ] 累计 token / 改动文件统计推送(需要 hook 里能拿到 token 字段)
- [ ] 联动你们电子束设备的真空 / 高压报警
