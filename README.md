# WindowStrike

![WindowStrike preview](docs/screenshots/windowstrike-preview.svg)

## Overview

WindowStrike is an experimental desktop-native, single-screen action game. The top edge of each real application window becomes a one-way platform, so the player fights from the bottom edge of the screen and across the windows that are actually open on the desktop. This repository combines the complete Contra-Unity gameplay baseline with a WindowStrike desktop adaptation layer. macOS is the primary development target; Windows 11 support is a preview.

## Features

- **Real windows as platforms.** Only the top edge of each desktop window is solid. A transparent, borderless, always-on-top overlay renders the game over the live desktop, and window geometry refreshes at 10 Hz on macOS.
- **Single-player modes.** Hard (1 life), Classic (3 lives) and Cheat (unlimited lives), selected from the start menu.
- **Desktop-aware spawn rules.** Moving enemies drop in from the upper sides, with at most 3 per window. New windows receive a fixed turret or infantry within 20 seconds. Weapon crates can drop before the boss.
- **Boss encounter.** Reach the upper half of the screen and survive for 30 seconds.
- **Pause and resume.** `F10` quits when focused. `Esc` pauses during native play; on macOS, editable text fields can also trigger focus-aware auto-pause. `Control+Option+R` (macOS) or `Control+Alt+R` (Windows) resumes. Death and summary dialogs restore mouse input.
- **Diagnostics.** `F8` switches between the real desktop and the simulator, `F9` toggles mouse passthrough, and `P` adds a simulated window.
- **Tests.** Core logic tests run without Unity, plus Unity EditMode tests.

## Download

Prebuilt macOS and Windows packages are published on the GitHub Releases page:

<https://github.com/idle-rich/windowstrike/releases>

macOS builds are ad-hoc signed, and Windows builds are preview-only; see [Known limitations](#known-limitations).

## Build from source

Requirements: Unity `2021.3.19f1`, the .NET 8 SDK for the Core tests, and Unity **Windows Build Support** for the Windows player.

Core tests, no Unity license required:

```bash
dotnet test Tests/WindowStrike.Core.Tests/WindowStrike.Core.Tests.csproj \
  --configuration Release
```

Local release builds:

```bash
./scripts/build-local.sh --version 1.0.0
./scripts/build-local.sh --version 1.0.0 --release
```

See [docs/building.md](docs/building.md) for editor menu entries, batch commands and CI details.

## License

Source code is licensed under **GPL-3.0**; see [LICENSE](LICENSE). Contra-related assets (names, characters, art, audio and levels) are used under a separate KONAMI license and are **not** GPL-3.0; see [LICENSE-ASSETS.md](LICENSE-ASSETS.md). Third-party components keep their own licenses; see [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md). The linked files are the authoritative notices.

## Known limitations

- **macOS signing.** Release builds are ad-hoc signed and not notarized. First launch may require right-click → Open, or System Settings → Privacy & Security → Open Anyway. A stable Apple Developer ID signature is still to be set up for distribution.
- **Windows 11 validation pending.** Windows builds and the Win32/DWM adapter exist, but real-machine validation of transparency, DPI scaling, focus behavior and stability has not been completed. Treat Windows as a preview.
- **Multi-monitor is out of scope.** The game targets the main display and the current Space. Multi-monitor setups and windows spanning displays are not supported.
- **Occlusion.** Pixel-perfect occlusion of complex transparent windows on macOS is not implemented.

## 中文说明

WindowStrike 是一个桌面原生的单屏动作游戏：真实应用窗口的顶部边缘会成为单向平台，玩家在屏幕底边与桌面窗口之间战斗。角色、敌人、武器和关卡素材依据 KONAMI 授权使用，源码采用 GPL-3.0。

> 当前仓库采用“完整 Contra-Unity 工程基线 + WindowStrike 桌面适配层”。macOS 开发构建已经可以在当前桌面 Space 中透明、无边框、置顶运行，并将真实窗口几何接入战场；Windows 的 Win32/DWM 适配器和 x64 交叉构建已经完成，Windows 11 真机验收尚未执行。

## 当前可开发基线

- Unity 版本标识：`2021.3.19f1`；
- `WindowStrike.Core`：不依赖 UnityEngine/Win32 的窗口快照、平台注册和支撑规则；
- `Assets/Data`、`Assets/Scenes`：Contra-Unity 第一关完整游戏资产与玩法代码；
- `WindowStrike.Runtime`：macOS Player 使用 CoreGraphics，Windows Player 使用 User32/DWM 读取真实窗口几何并配置原生透明覆盖层；Editor 和诊断模式使用模拟窗口；
- `WindowStrike.Tests.EditMode`：像素矩形、窗口裁剪、窗口修订、平台注册、安全高度和 3 敌人上限测试；
- `Assets/ThirdParty/ContraUnity`：上游许可证、固定提交与来源说明；

启动应用后会显示三个纯单人模式：困难模式 1 条命、经典模式 3 条命、作弊模式无限命；用 `W/S` 或方向键选择、`J` 或回车开始，也可直接点击整行，随后建立本地单人 Host 并进入桌面战场，不再暴露原版多人入口。玩家使用原版 Bill、武器、动画、移动敌人、固定炮台、驻守步兵、Boss、像素贴图、音效和 UI。macOS 构建默认读取主显示器内的真实普通窗口，只使用窗口 ID、进程 ID、层级、透明度和矩形，不读取标题、文本、截图或文件内容。

默认键位：`A/D` 移动，`W/S` 瞄准，`J` 射击，`K` 跳跃，左上角显示模式和包含当前角色的剩余生命，自动复活不补满生命、不触发高处计时。死亡弹窗可按 `R` 或回车重试，通关后按回车再玩一局。前台按 `F10` 退出。桌面战斗中，`Esc` 手动暂停或恢复，不依赖 macOS“辅助功能”权限；暂停会冻结玩家、敌人、子弹、动画、刷新计时和音效，同时隐藏全部游戏画面，只在屏幕右侧保留小型 **CONTINUE [ESC]** 悬浮控件，不修改玩家无敌状态。按住鼠标拖动或缩放其他应用窗口时战斗继续运行，玩家仍可同时使用动作键；授权后，其他应用中的输入框、编辑区等可编辑文本控件获得焦点时也会自动进入相同暂停状态。点击继续控件、再次按 `Esc`，或在 macOS 按 `Control+Option+R`、Windows 按 `Control+Alt+R`，会恢复游戏画面、运行状态与键盘焦点。输入适配器只读取动作键、暂停键和恢复组合键，不记录键历史或文本，`J/K` 同时使用 Unity 按下事件兜底，避免快速点按丢失。死亡/结算弹窗会自动关闭鼠标穿透并恢复点击。`F8` 可切换真实桌面与模拟器，`F9` 可手动切换鼠标穿透。模拟器模式中按 `P` 或点 **+ Add window** 新增窗口，拖动标题栏移动，在工具栏调整宽高，点 `X` 关闭。切回真实桌面后再按 `F8` 会保留模拟窗口布局。

macOS 启动直接显示模式选择。用 `W/S` 或方向键选择、`J` 或回车开始，也可直接点击模式。默认可用 `Esc` 暂停。需要输入框自动暂停时，在菜单按 `O` 或点击 **AUTO PAUSE SETTINGS**，在系统设置的“隐私与安全性 → 辅助功能”中启用。程序只读取当前焦点控件的类型和可编辑状态，不读取文本、选区或键盘内容。开发构建会为应用写入稳定的本地 designated requirement，避免每次 Unity 重打包都生成新的辅助功能身份；从旧试玩包升级到这套签名时，需要把系统设置中的 WindowStrike 开关关闭再打开一次。正式分发仍应改用稳定的 Apple Developer ID 签名。

当前桌面单局规则已经接入：屏幕底边是全宽不可见地面、窗口只有顶边可站立、角色不随窗口移动、移动敌人从两侧上方坠入、每个窗口最多承接 3 个移动敌人、新窗口 20 秒内在顶边随机位置出现原版固定炮台或驻守步兵，任意两个固定敌人横向间距大于 1/4 屏宽；Boss 出现前还会随机飞过可击落的原版武器箱，掉落机枪、火球、激光、霰弹或步枪补给。到达上半屏并存活 30 秒后出现原版 Boss；有限命模式耗尽全部生命后可选择 Retry/Exit。

macOS 窗口几何使用桌面逻辑点，Unity 在 Retina 屏幕上使用更高分辨率的渲染像素。运行时会统一换算两套坐标后再生成顶边碰撞和固定敌人，避免窗口视觉位置与实际落点产生 2 倍偏差。

## 文档

- [产品需求](docs/features/prd-windowstrike.md)
- [实施说明](docs/features/imp-windowstrike.md)
- [架构说明](docs/architecture/windowstrike.md)
- [Contra-Unity 上游评估](docs/architecture/upstream-assessment.md)
- [素材与权利边界](docs/assets/README.md)
- [MVP 计划](docs/plans/mvp-plan.md)
- [Windows 与 macOS 功能对齐方案](docs/architecture/windows-alignment.md)
- [Windows 11 真机验收表](docs/plans/windows-validation.md)
- [Windows 11 真机验收前代码预审](docs/plans/windows-preflight-review.md)
- [隐私说明](PRIVACY.md)
- [安全策略](SECURITY.md)
- [开源准备检查表](docs/plans/open-source-readiness.md)
- [素材授权说明](LICENSE-ASSETS.md)
- [许可证与素材边界](docs/licensing.md)
- [构建说明](docs/building.md)
- [平台支持](docs/platform-support.md)
- [常见问题](docs/faq.md)
- [架构概览](docs/architecture.md)
- [贡献指南](CONTRIBUTING.md)
- [行为准则](CODE_OF_CONDUCT.md)
- [变更记录](CHANGELOG.md)
- [支持](SUPPORT.md)
- [macOS / Windows 自动构建](docs/plans/ci-builds.md)

## 使用边界

- 代码采用 GPL-3.0（见 [LICENSE](LICENSE)）；上游代码来源和修改记录见 [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md) 与 [docs/provenance.md](docs/provenance.md)。
- Contra 名称、角色、画面、音乐等素材依据 KONAMI 授权使用（见 [LICENSE-ASSETS.md](LICENSE-ASSETS.md)），不属于 GPL-3.0；在本项目内按授权分发，单独复用需自行取得 KONAMI 许可。
- 第三方插件与 Unity 包按各自许可证分发，见 [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md)。

## 目标平台

- 首选：macOS 主显示器、当前 Space、单人模式；真实窗口以 10 Hz 刷新。
- Windows 11 x64：preview，构建可用，但真机透明/DPI/焦点/稳定性验收尚未完成。
- 尚未完成：macOS 复杂透明窗口的像素级遮挡、多显示器和跨屏窗口。
- 发布包见 GitHub Releases。
