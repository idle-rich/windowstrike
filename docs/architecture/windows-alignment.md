---
id: architecture-windowstrike-windows-alignment
domain: windowstrike
type: architecture
title: WindowStrike — Windows 与 macOS 功能对齐方案
created: 2026-08-28
updated: 2026-08-28
status: implementation-complete-pending-windows-validation
---

# WindowStrike — Windows 与 macOS 功能对齐方案

关联文档：

- [产品需求](../features/prd-windowstrike.md)
- [实施说明](../features/imp-windowstrike.md)
- [总体架构](./windowstrike.md)
- [Windows 真机验收表](../plans/windows-validation.md)

## 1. 目标与口径

Windows 版本不是重写一套游戏，而是给现有共享玩法补齐 Win32 平台适配层。人物、武器、敌人、生命模式、窗口平台、固定敌人、补给飞行器、30 秒计时、Boss、死亡重试和结算继续使用同一套 Unity 场景与 C# 逻辑。

“逻辑对齐”和“真机完成”分开判断：

- **逻辑对齐**：Windows Player 能选择 Win32 适配器，共享玩法不出现平台分支，Windows 构建可生成；
- **真机完成**：在 Windows 11 x64 上通过透明、DPI、窗口生命周期、后台动作键、暂停恢复和稳定性验收；
- 没有 Windows 真机结果时，不得把对应条目标记为“已通过”。

首版仅支持 Windows 11 x64、主显示器、单屏窗口。窗口跨越多块显示器时忽略，不尝试裁切或跨屏追踪。

截至 2026-08-28，本文定义的 Windows 适配代码、54 项 EditMode 测试和 `StandaloneWindows64` 交叉构建已经完成，当前测试包为 126MB。Windows 11 真机条目仍全部保持“待测”，不能据此宣称桌面透明、DPI 与输入焦点已经在 Windows 上通过。

## 2. 对齐矩阵

| 用户能力 | macOS 当前行为 | Windows 目标行为 | 实现归属 | 完成门禁 |
| --- | --- | --- | --- | --- |
| 启动与模式 | 困难 1 命、经典 3 命、作弊无限命 | 完全相同 | 共享玩法 | 自动测试 + 真机启动 |
| 桌面成为战场 | 透明、置顶、无边框、同一桌面 Space | 透明、置顶、无边框，不抢占第三方窗口 | Windows Overlay | 真机目视 + 截图 |
| 默认地面 | 屏幕底边全宽可站立 | 完全相同 | 共享玩法 | 自动测试 |
| 窗口平台 | 读取可见窗口顶边，遮挡区不可站立 | 读取 DWM 可见边界，沿用同一遮挡规则 | Windows Window Source + Core | 误差不超过 4 物理像素 |
| 窗口变化 | 100ms 轮询 | WinEvent 标脏 + 100ms 合并读取 + 1s 全量校正 | Windows Window Source | 100 次拖动/缩放/关闭 |
| 角色与窗口 | 窗口移动时角色不跟随 | 完全相同 | 共享平台注册 | 自动测试 + 真机 |
| 窗口顶部过高 | 头部空间不足时角色跌落 | 完全相同 | 共享规则 | 自动测试 |
| 移动敌人承载 | 单个平台最多 3 个，第 4 个跌落 | 完全相同 | 共享规则 | 自动测试 |
| 固定敌人 | 20 秒内随机部署于窗口顶边，部署后与窗口解绑 | 完全相同 | 共享玩法 | 自动测试 + 真机位置 |
| 飞行补给 | Boss 前随机飞过，可击落换枪 | 完全相同 | 共享玩法 | 完整单局 |
| 动作键 | A/D、W/S、J/K，失焦时只读取这 6 个动作 | 完全相同，不读取字符和键历史 | Windows Background Input | 记事本文本输入验收 |
| 拖动窗口 | 鼠标按住期间游戏继续，可同时键盘战斗 | 完全相同 | Windows Focus Mode | 拖动 + 射击验收 |
| 点击普通区域 | 游戏保持显示并继续运行，用户可正常操作桌面 | 完全相同 | Windows Focus Mode | 资源管理器/桌面/普通按钮验收 |
| 点击输入框 | 仅检测到文本 caret 或可编辑控件时暂停时间与音频，隐藏游戏，只留右侧恢复控件 | 完全相同 | Windows Focus Mode | 记事本/浏览器验收 |
| 快捷恢复 | Control+Option+R | Control+Alt+R | Windows Focus Mode | 全局快捷键验收 |
| 死亡/结算 | 恢复鼠标交互，可 Retry/Exit | 完全相同 | Overlay + 共享 UI | 点击验收 |
| Retry | 清理旧局、重置计时和 Boss 后重开 | 完全相同 | 共享玩法 | 连续 10 次 |

## 3. 代码边界

```text
Windows 11
  ├─ WindowsDesktopWindowSource
  │    ├─ User32 EnumWindows / SetWinEventHook
  │    └─ DWM extended frame bounds / cloaked
  ├─ WindowsOverlayWindowRuntime
  │    └─ Unity HWND / borderless / topmost / layered / click-through
  ├─ WindowsKeyboardControlModeRuntime
  │    └─ foreground + mouse state / pause / resume control
  └─ WindowsBackgroundGameplayInputRuntime
       └─ A D W S J K action-state polling
                │
                v
       Shared WindowStrike Core + Gameplay
```

平台实现不得引用具体玩家、敌人或 Boss 类型。现有上游 `Contra.Player` 只能通过当前适配器映射到 Move/Jump/Fire 动作，后续再抽成正式 `IPlayerActionSink`。

共享的画面隐藏服务负责记录并恢复原来启用的 `Renderer` 和 `Canvas`，同时给少数 IMGUI 面板提供统一的 `IsHidden` 状态。macOS 与 Windows 都调用该服务，避免两个平台出现不同的暂停画面。

## 4. Windows 窗口源

### 4.1 枚举与边界

每次全量捕获按 `EnumWindows` 返回的前到后顺序处理。候选窗口需要同时满足：

1. `IsWindowVisible(hwnd)` 为真；
2. `IsIconic(hwnd)` 为假；
3. `GetWindowThreadProcessId` 不是 WindowStrike 自身进程；
4. DWM `DWMWA_CLOAKED` 为 0；
5. 不是 child、tool window、no-activate、透明输入辅助层；
6. `DWMWA_EXTENDED_FRAME_BOUNDS` 成功且宽高有效；
7. 边界完整位于主显示器内；
8. 可见顶边经共享遮挡算法裁剪后至少 180 物理像素宽，原窗口至少 80 像素高。

不读取窗口标题、控件文本、缩略图、截图或文件路径。日志只允许记录会话内 HWND 数值、PID、矩形、事件类型、错误码和耗时。

### 4.2 事件与校正

`SetWinEventHook` 监听 SHOW、HIDE、DESTROY、LOCATIONCHANGE、MINIMIZESTART、MINIMIZEEND 和 FOREGROUND。回调可能发生在非 Unity 线程，只允许把 `hwnd + event + sequence` 写入线程安全脏标记，不调用 Unity API，也不在回调中查询 DWM。

Unity 主线程每 100ms 检查脏标记并捕获；即使没有事件，也每 1 秒全量校正一次。Hook 初始化失败时输出明确错误并降级到 10Hz 全量捕获；不得退回模拟窗口后还假装在操作真实桌面。

### 4.3 坐标与 DPI

- Unity Player 构建声明 Per-Monitor DPI Awareness；
- DWM frame bounds 按物理屏幕像素处理；
- 主屏左上为 `(0,0)`，Y 向下；
- `PixelRect` 的右边和下边为开区间；
- 屏幕坐标到 Unity 渲染坐标只经过 `DesktopCoordinateMapping`；
- 运行中 DPI 或主显示器变化时先全量同步；若映射无法保持一致，则暂停并提示重开本局。

## 5. Windows 透明覆盖层

启动后定位当前进程的 Unity 顶层 HWND，并保存原始 style、extended style 和 bounds。覆盖层设置为：

- 去除标题栏和可调整边框；
- 尺寸覆盖主显示器工作坐标之外的完整屏幕；
- `HWND_TOPMOST`，不在任务栏和 Alt+Tab 中显示；
- DWM 玻璃扩展到整个客户区，Unity 保留 framebuffer alpha；
- 战斗时 `WS_EX_TRANSPARENT` 鼠标穿透；
- 死亡、结算和恢复控件需要交互时，临时关闭穿透；
- 恢复键盘控制时把 WindowStrike 设为前台窗口，但不移动第三方窗口。

退出时解除 WinEvent hook。Unity HWND 随进程销毁，不保留后台窗口；正常销毁路径仍恢复保存的窗口样式，方便 Editor/开发构建退出过程排查。

## 6. 键盘、拖动与输入框暂停

### 6.1 动作输入

Windows 首版只轮询 `A/D/W/S/J/K` 的当前按下状态，用于映射移动、瞄准、射击和跳跃；只生成动作状态，不记录键值序列。`J/K` 由“本帧从未按下到按下”生成单次 trigger，同时保留 Unity 前台按键兜底。

这与 Raw Input 的产品边界相同，但实现更小、不会注册任意字符消息。若 Windows 真机发现安全软件、远程桌面或高轮询键盘兼容问题，再替换为 `WM_INPUT + RIDEV_INPUTSINK`，上层动作接口不变。

### 6.2 失焦状态机

```text
WindowStrike 前台
  -> Playing

第三方窗口成为前台 + 普通控件/桌面区域/窗口拖动
  -> Playing（允许继续操作电脑并同时战斗）

第三方窗口成为前台 + 左键已松开 + 文本 caret/编辑控件获得焦点
  -> DesktopInputPaused
     - Time.timeScale = 0
     - AudioListener.pause = true
     - 隐藏 Renderer / Canvas / gameplay IMGUI
     - 只显示右侧 CONTINUE GAME

任意 Playing 状态按 Esc
  -> DesktopInputPaused（不依赖文本焦点检测）

点击 CONTINUE GAME、再次按 Esc 或 Control+Alt+R
  -> 恢复原 timeScale、音频状态、画面和键盘焦点
```

暂停与恢复不改变玩家生命、无敌、武器、计时或敌人状态。Windows 使用 `GetGUIThreadInfo` 的 caret 与标准 Edit/RichEdit/Scintilla 控件类判定文本输入，不读取控件内容。暂停检测启动后延迟 1 秒，恢复后延迟 0.5 秒重新布防，避免切换焦点的同一事件立刻再次暂停。

## 7. 构建方案

Unity 构建入口新增 `WindowStrike/Build Windows Contra Baseline`：

- target：`StandaloneWindows64`；
- 输出：`Builds/Windows/WindowStrike.exe`；
- 架构：x86_64；
- 场景：`Title.unity`、`DesktopPrototype.unity`；
- Development Build，内部学习标记；
- 沿用当前应用图标和产品 ID；
- Player 使用 Windowed 启动，由 Win32 runtime 改造成透明覆盖层。

本机缺少 `Windows Build Support (IL2CPP/Mono)` 时，构建脚本必须清晰失败，不能把 macOS 包误报为 Windows 完成。Windows 交叉构建成功也不等于真机通过。

## 8. 自动测试与真机门禁

macOS 开发机可自动验证：

- Windows 候选窗口纯规则：自身进程、隐藏、最小化、cloaked、tool/noactivate、跨屏；
- 边界裁剪、遮挡顶边、稳定 revision；
- 共享画面隐藏服务不会错误恢复原本禁用的对象；
- 共享玩法全部现有 EditMode 测试；
- Windows C# 脚本在 Unity 程序集内编译；
- 安装 Windows Build Support 后生成 x64 包。

Windows 11 真机必须另行验证：

1. 桌面透明显式正确，无黑底、绿线和白色全屏底；
2. 记事本、资源管理器、Edge/Chrome、微信窗口顶边误差不超过 4px；
3. 快速移动、缩放、最小化和关闭 100 次无残留平台；
4. 拖动窗口、点击桌面或普通按钮后游戏继续；只有点击可输入文字的位置才整局暂停并隐藏；
5. `Control+Alt+R` 和右侧控件都能恢复；
6. 死亡 Retry 连续 10 次不卡住；
7. 100%、125%、150%、200% DPI；
8. 锁屏、睡眠、虚拟桌面和资源管理器重启后能恢复；
9. 正常退出与强制结束后无残留置顶窗口或输入监听；
10. 完成一局 Boss 与结算。

详细记录见 [Windows 真机验收表](../plans/windows-validation.md)。

## 9. 明确不在首版范围

- Windows 10、ARM64、32 位系统；
- 多显示器和跨屏窗口；
- 修改、移动、缩放或关闭第三方窗口；
- 读取标题、窗口内容、文件或输入文本；
- 联机与双人模式；
- 安装包签名、Microsoft Store、自动更新；
- 对外发布 Contra 素材。
