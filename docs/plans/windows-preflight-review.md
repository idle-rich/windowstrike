---
id: review-windows-preflight
domain: windowstrike
type: review
title: WindowStrike — Windows 11 真机验收前代码预审
created: 2026-12-08
updated: 2026-12-08
status: active
---

# WindowStrike — Windows 11 真机验收前代码预审

关联文档：

- [Windows 11 真机验收表](./windows-validation.md)
- [架构说明](../architecture/windowstrike.md)
- [MVP 计划](./mvp-plan.md)

> 本文是静态预审，不是验收结果。在 [windows-validation.md](./windows-validation.md)
> 的 WIN-01 至 WIN-16 全部通过前，Windows 端仍应视为未验证。

## 1. 结论

- 代码链路完整：Win32 枚举、DWM 几何、WinEvent hook、10 Hz 轮询兜底、透明覆盖层、后台按键、文本焦点暂停都已实现。
- 渲染基线基本正确：内置 Windows 可执行文件清单声明了 `PerMonitorV2`，构建只启用 D3D11，`preserveFramebufferAlpha = true`，相机背景 alpha 为 0。
- **必须优先验证 4 个高风险点**：透明合成是否真的透出桌面、顶边与视觉是否在 4px 内、浏览器/Electron 输入框能否触发暂停、暂停后键盘恢复是否会被 Windows 前台锁挡住。
- 建议真机执行顺序：WIN-01/02 → WIN-07B/08/09 → WIN-12/04 → 其余条目。

## 2. 已确认的基线（静态证据）

| 项 | 证据 |
| --- | --- |
| DPI 感知 | `Builds/Windows/WindowStrike.exe` 清单含 `dpiAware=True/PM` 与 `dpiAwareness=PerMonitorV2`；该文件可能早于当前 HEAD，验收前必须用验收 commit 重新构建 |
| 图形 API | 仅 D3D11（[WindowStrikeBuild.cs:399](../../Assets/WindowStrike/Editor/WindowStrikeBuild.cs#L399)） |
| 透明度 | `preserveFramebufferAlpha = true`（[WindowStrikeBuild.cs:323](../../Assets/WindowStrike/Editor/WindowStrikeBuild.cs#L323)）、相机背景 alpha 为 0（[DesktopPrototypeSceneBuilder.cs:101](../../Assets/WindowStrike/Editor/DesktopPrototypeSceneBuilder.cs#L101)） |
| 窗口采集 | `EnumWindows` + `DWMWA_EXTENDED_FRAME_BOUNDS` + `DWMWA_CLOAKED`，排除自身进程、子窗口、工具窗口、不可激活窗口、点击穿透窗口和系统壳层（[WindowsDesktopWindowSource.cs:172](../../Assets/WindowStrike/Runtime/Desktop/WindowsDesktopWindowSource.cs#L172)） |
| 更新机制 | WinEvent hook 置 dirty + 10 Hz 采集 + 1 秒全量校正（[WindowsDesktopWindowSource.cs:101](../../Assets/WindowStrike/Runtime/Desktop/WindowsDesktopWindowSource.cs#L101)） |
| 隐私边界 | 只读窗口 ID、PID、样式、类名、几何；不读标题、文本、截图或文件内容 |

## 3. 风险清单

### W-01 [阻断] 透明合成链路尚未在 Win11 真机验证

- 位置：[WindowsOverlayWindowRuntime.cs:229](../../Assets/WindowStrike/Runtime/Desktop/WindowsOverlayWindowRuntime.cs#L229)（DWM frame + 置顶全屏）、[WindowsOverlayWindowRuntime.cs:263](../../Assets/WindowStrike/Runtime/Desktop/WindowsOverlayWindowRuntime.cs#L263)（`WS_EX_LAYERED`）。
- 风险：URP 的最终 blit 可能把 alpha 写成 1；`WS_EX_LAYERED` 与 DWM frame、D3D11 flip model 的组合在 Win11 上需要实机确认。失败表现为黑屏、不透明背景或闪烁，按 MVP 计划应直接暂停内容开发。
- 验证：WIN-01/02；启动后确认桌面实际透出；切换 100/150/200% 缩放、Alt+Tab、最小化后观察；检查 1 秒一次的样式刷新是否造成闪烁。
- 建议：若失败，先尝试去掉 `WS_EX_LAYERED`（点击穿透保留 `WS_EX_TRANSPARENT`），或确认 URP 是否保留 alpha；必要时改用 `UpdateLayeredWindow` 方案。

### W-02 [阻断] 浏览器 / Electron / UWP 文本输入检测覆盖不足

- 位置：[WindowsTextInputFocusDetector.cs:60](../../Assets/WindowStrike/Runtime/Desktop/WindowsTextInputFocusDetector.cs#L60)、[TextInputFocusRules.cs:29](../../Assets/WindowStrike/Core/Desktop/TextInputFocusRules.cs#L29)。
- 风险：当前只识别 `Edit`、`RichEdit*`、`Scintilla`、`WindowsForms10.EDIT`，并依赖 `GetGUIThreadInfo` 的 `CaretWindow`。Chromium/Electron/WPF/UWP 的编辑控件通常在子进程或自绘，拿不到 Win32 caret，类名也不匹配，因此点击浏览器输入框可能**不会**暂停。WIN-07B 明确要求测浏览器输入区。
- 验证：WIN-07B 分别测 Edge、Chrome、记事本、微信、VS Code；确认暂停是否发生、游戏是否隐藏。
- 建议：增加 UI Automation 兜底（`GetFocusedElement` + `ControlType.Edit` 或 `IsTextPatternAvailable`），仅在未暂停时以 10 Hz 轮询；或对已知浏览器/Electron 类名采用"前台即暂停"的保守策略。

### W-03 [高] 文本检测失败时，用户在其他应用的按键会驱动游戏

- 位置：[WindowsBackgroundGameplayInputRuntime.cs:70](../../Assets/WindowStrike/Runtime/Desktop/WindowsBackgroundGameplayInputRuntime.cs#L70)。
- 风险：后台动作输入直接轮询 `GetAsyncKeyState`，没有独立的"当前是否文本输入场景"判断，完全依赖 W-02 的暂停。W-02 一旦漏检，用户在浏览器搜索框输入 `A/D/W/S/J/K` 会移动角色或开枪。虽然不记录字符，但这是可用性与隐私边界问题。
- 验证：与 W-02 同一组用例，重点观察在浏览器地址栏/搜索框打字时角色是否移动。
- 建议：与 W-02 一起修；修好前，WIN-07B 不应判通过。

### W-04 [高] 暂停后的键盘恢复可能被前台锁拒绝，形成"自动重新暂停"

- 位置：[WindowsKeyboardControlModeRuntime.cs:166](../../Assets/WindowStrike/Runtime/Desktop/WindowsKeyboardControlModeRuntime.cs#L166)、[WindowsOverlayWindowRuntime.cs:286](../../Assets/WindowStrike/Runtime/Desktop/WindowsOverlayWindowRuntime.cs#L286)。
- 风险：因文本框聚焦暂停后，按 `Esc` 或 `Ctrl+Alt+R` 恢复时调用 `SetForegroundWindow`。后台进程通常会被 Windows 前台锁拒绝，焦点仍在文本框；0.5 秒后重新检测到文本输入，再次暂停。点击 CONTINUE 通常可以（用户点击本身会激活窗口），但纯键盘恢复可能表现为"按了没用"。
- 验证：WIN-08/09 在浏览器输入框触发暂停后，分别用 `Esc`、`Ctrl+Alt+R`、点击控件恢复。
- 建议：恢复时使用 `AttachThreadInput` / `AllowSetForegroundWindow`；若 `SetForegroundWindow` 失败，退化为保留恢复控件等待点击；或改为"前台窗口变化后才重新武装自动暂停"。

### W-05 [高] 顶边坐标 4px 误差需要现场标定

- 位置：[WindowsDesktopWindowSource.cs:285](../../Assets/WindowStrike/Runtime/Desktop/WindowsDesktopWindowSource.cs#L285)（扩展边框）、[WindowsDesktopWindowSource.cs:206](../../Assets/WindowStrike/Runtime/Desktop/WindowsDesktopWindowSource.cs#L206)（完全在屏内）。
- 风险：`DWMWA_EXTENDED_FRAME_BOUNDS` 在部分 Windows 版本会包含不可见的 resize border，平台顶边可能高于视觉上沿；验收要求误差 ≤4px。另外最大化窗口的历史 overhang 可能被"完全在屏内"规则直接丢弃。
- 验证：WIN-12 在 100/125/150/200% 缩放下用截图叠加或标尺测量；WIN-04 检查最大化窗口是否还能形成平台。
- 建议：若误差稳定，按 DPI 补偿；若最大化窗口被丢弃，可改为"裁剪可见区域"或在单屏时放宽完全在屏内限制（跨屏窗口仍忽略）。

### W-06 [中] 每秒强制重设窗口样式和位置，可能与其他系统行为冲突

- 位置：[WindowsOverlayWindowRuntime.cs:130](../../Assets/WindowStrike/Runtime/Desktop/WindowsOverlayWindowRuntime.cs#L130)、[WindowsOverlayWindowRuntime.cs:229](../../Assets/WindowStrike/Runtime/Desktop/WindowsOverlayWindowRuntime.cs#L229)。
- 风险：每秒重设 `WS_POPUP`、DWM frame 和 topmost 全屏。Win+D/最小化后会被强制重新显示；Unity 切换分辨率或全屏时可能与强制样式冲突；`SWP_FRAMECHANGED` 高频触发可能闪烁。
- 验证：WIN-04/13/15，观察最小化、锁屏、Alt+Tab、切换分辨率后的行为。
- 建议：只在状态变化时应用样式；去掉每秒 `SetWindowLong`；topmost 校正改为事件驱动或低频。

### W-07 [中] 点击穿透切换未触发 `SWP_FRAMECHANGED`，且未检查 `SetWindowLong` 失败

- 位置：[WindowsOverlayWindowRuntime.cs:263](../../Assets/WindowStrike/Runtime/Desktop/WindowsOverlayWindowRuntime.cs#L263)、[WindowsOverlayWindowRuntime.cs:365](../../Assets/WindowStrike/Runtime/Desktop/WindowsOverlayWindowRuntime.cs#L365)。
- 风险：`WS_EX_LAYERED` 首次生效和 `TRANSPARENT/NOACTIVATE` 切换在部分系统上需要 `SetWindowPos(...SWP_FRAMECHANGED)`；设置失败时静默，表现为鼠标穿透不生效或 CONTINUE 按钮点不到。
- 验证：WIN-07A/08；按 `F9` 反复切换，检查桌面点击与恢复按钮。
- 建议：设置扩展样式后补一次 `SetWindowPos(...SWP_NOMOVE|SWP_NOSIZE|SWP_NOZORDER|SWP_NOACTIVATE|SWP_FRAMECHANGED)`，并记录 `SetLastError`。

### W-08 [中] 后台输入每帧反射查找 Player，属性名变更会静默失效

- 位置：[WindowsBackgroundGameplayInputRuntime.cs:57](../../Assets/WindowStrike/Runtime/Desktop/WindowsBackgroundGameplayInputRuntime.cs#L57)、[WindowsBackgroundGameplayInputRuntime.cs:118](../../Assets/WindowStrike/Runtime/Desktop/WindowsBackgroundGameplayInputRuntime.cs#L118)。
- 风险：玩家未生成时每帧执行 `FindObjectsOfType<MonoBehaviour>()`；标题页、死亡和结算期间有持续开销。上游重命名 `PID` / `IsDead` / `MoveValue` / `JumpTrigger` / `FireTrigger` 后，输入会静默停止，没有明确报错。
- 建议：查找节流到 0.5 秒或按场景缓存；启动时校验一次属性名并 `LogError`。

### W-09 [低-中] 遮挡计算只考虑"合格窗口"，工具窗口/IME/浮层不遮挡

- 位置：[WindowsDesktopWindowSource.cs:124](../../Assets/WindowStrike/Runtime/Desktop/WindowsDesktopWindowSource.cs#L124)。
- 风险：`frontWindowBounds` 只收集通过资格过滤的窗口。被工具窗口、输入法候选或浮层覆盖的窗口顶边仍会被当作可见，固定敌人可能看起来悬空。
- 建议：先枚举所有可见顶层窗口的 bounds 作为遮挡集合，再做平台资格过滤（与 macOS 的 `frontWindowBounds` 逻辑对齐）。

### W-10 [低] 未过滤透明分层窗口的 alpha，可能出现"幽灵平台"

- 位置：[WindowsDesktopWindowSource.cs:172](../../Assets/WindowStrike/Runtime/Desktop/WindowsDesktopWindowSource.cs#L172)；对比 [MacOsDesktopWindowSource.cs:152](../../Assets/WindowStrike/Runtime/Desktop/MacOsDesktopWindowSource.cs#L152) 有 alpha 检查。
- 风险：某些应用用 `WS_EX_LAYERED` + alpha 0 做不可见浮层，Windows 端只看 visible/cloaked/style，可能把它当成平台。
- 建议：对分层窗口调用 `GetLayeredWindowAttributes`，alpha 接近 0 时跳过。

### W-11 [低] WinEvent hook 部分失败时缺少清晰日志

- 位置：[WindowsDesktopWindowSource.cs:98](../../Assets/WindowStrike/Runtime/Desktop/WindowsDesktopWindowSource.cs#L98)、[DesktopRuntime.cs:178](../../Assets/WindowStrike/Runtime/Desktop/DesktopRuntime.cs#L178)。
- 现状：只有 7 个 hook 全部失败时才会 Warning；部分失败会静默退化为 10 Hz 轮询，真机上难以判断延迟来源。
- 建议：启动时记录成功安装数量、dirty 事件计数和最近一次全量枚举耗时（不记录窗口标题）。

### W-12 [工程] CI 两个 artifact 需要首次跑通确认

- 位置：[build-desktop.yml:42](../../.github/workflows/build-desktop.yml#L42)、[build-desktop.yml:50](../../.github/workflows/build-desktop.yml#L50)。
- 说明：GameCI 会在 Ubuntu runner 上为 `StandaloneOSX` 和 `StandaloneWindows64` 准备对应 Build Support；但首次 tag 或手动 dispatch 仍需确认两个 artifact 都实际产出。若 `StandaloneOSX` 在 Linux 上失败，macOS 构建应改用 macOS runner。
- 验证：首次 tag 或手动 dispatch 后检查两个 artifact；同时验证 Core 测试 job 与 `build` 的依赖关系。

## 4. 真机执行建议

1. 用验收 commit 重新构建 Windows 包，把 commit 写入验收表。
2. 先跑 WIN-01/02；不通过则停止内容开发，按 MVP 暂停条件处理。
3. 再跑 WIN-07B/08/09，覆盖浏览器输入、`Esc` 恢复、`Ctrl+Alt+R` 恢复和 CONTINUE 点击。
4. 再跑 WIN-12/04，测量顶边误差并检查最大化窗口。
5. 最后完整执行 WIN-01 至 WIN-16，失败项附复现步骤、日志和截图。
6. 每次修改 Windows 代码后至少重跑受影响条目和 WIN-15/16。

## 5. 预审未覆盖

- 真实 GPU/驱动组合下的透明合成与 DWM 行为；
- Windows 11 新记事本、微信、浏览器等具体应用的控件树；
- 长时间运行的句柄、hook、GDI 对象泄漏；
- 锁屏/休眠/虚拟桌面/多显示器切换的系统级行为。

以上只能通过 [windows-validation.md](./windows-validation.md) 的真机条目确认。
