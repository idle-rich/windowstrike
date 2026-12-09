# WindowStrike

WindowStrike 是一个仅供内部学习与原型验证的桌面动作游戏。真实应用窗口的顶部边缘会成为单向平台，玩家使用 Contra-Unity 的角色、武器和敌人系统，在屏幕底边与桌面窗口之间战斗。

> 当前仓库采用“完整 Contra-Unity 工程基线 + WindowStrike 桌面适配层”。macOS 开发构建已经可以在当前桌面 Space 中透明、无边框、置顶运行，并将真实窗口几何接入战场；Windows 的 Win32/DWM 适配器和 x64 交叉构建已经完成，Windows 11 真机验收尚未执行。

## 当前可开发基线

- Unity 版本标识：`2021.3.19f1`；
- `WindowStrike.Core`：不依赖 UnityEngine/Win32 的窗口快照、平台注册和支撑规则；
- `Assets/Data`、`Assets/Scenes`：Contra-Unity 第一关完整游戏资产与玩法代码；
- `WindowStrike.Runtime`：macOS Player 使用 CoreGraphics，Windows Player 使用 User32/DWM 读取真实窗口几何并配置原生透明覆盖层；Editor 和诊断模式使用模拟窗口；
- `WindowStrike.Tests.EditMode`：像素矩形、窗口裁剪、窗口修订、平台注册、安全高度和 3 敌人上限测试；
- `Assets/ThirdParty/ContraUnity`：上游许可证、固定提交、README 与画面样例；

启动应用后会显示三个纯单人模式：困难模式 1 条命、经典模式 3 条命、作弊模式无限命；可用 `W/S` + `J` 或鼠标点击选择，随后建立本地单人 Host 并进入桌面战场，不再暴露原版多人入口。玩家使用原版 Bill、武器、动画、移动敌人、固定炮台、驻守步兵、Boss、像素贴图、音效和 UI。macOS 构建默认读取主显示器内的真实普通窗口，只使用窗口 ID、进程 ID、层级、透明度和矩形，不读取标题、文本、截图或文件内容。

默认键位：`A/D` 移动，`W/S` 瞄准，`J` 射击，`K` 跳跃，死亡弹窗中可按 `R` 重开。`Esc` 在任何时候手动暂停或恢复，不依赖 macOS“辅助功能”权限；暂停会冻结玩家、敌人、子弹、动画、刷新计时和音效，同时隐藏全部游戏画面，只在屏幕右侧保留小型 **CONTINUE GAME** 悬浮控件，不修改玩家无敌状态。按住鼠标拖动或缩放其他应用窗口时战斗继续运行，玩家仍可同时使用动作键；授权后，其他应用中的输入框、编辑区等可编辑文本控件获得焦点时也会自动进入相同暂停状态。点击继续控件、再次按 `Esc`，或在 macOS 按 `Control+Option+R`、Windows 按 `Control+Alt+R`，会恢复游戏画面、运行状态与键盘焦点。输入适配器只读取动作键、暂停键和恢复组合键，不记录键历史或文本，`J/K` 同时使用 Unity 按下事件兜底，避免快速点按丢失。死亡/结算弹窗会自动关闭鼠标穿透并恢复点击。`F8` 可切换真实桌面与模拟器，`F9` 可手动切换鼠标穿透。模拟器模式中可按 `P` 新增窗口，也可拖动和缩放窗口。

macOS 首次启动会显示 **INPUT PAUSE OPTIONS**：可以打开“系统设置 → 隐私与安全性 → 辅助功能”启用输入框自动暂停，也可以点击 **PLAY WITH ESC** 直接进入游戏，仅用 `Esc` 手动暂停。程序只读取当前焦点控件的类型和可编辑状态，不读取文本、选区或键盘内容。开发构建会为应用写入稳定的本地 designated requirement，避免每次 Unity 重打包都生成新的辅助功能身份；从旧试玩包升级到这套签名时，需要把系统设置中的 WindowStrike 开关关闭再打开一次。正式分发仍应改用稳定的 Apple Developer ID 签名。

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

- 仓库当前为私有，正在按开源项目结构整理，尚未公开。
- 代码采用 GPL-3.0（见 [LICENSE](LICENSE)）；上游代码来源和修改记录见 [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md) 与 [docs/provenance.md](docs/provenance.md)。
- Contra 名称、角色、画面、音乐等素材为 `internal-reference`，不属于代码许可证范围，不得进入公开或商业构建。
- 公开版发布前必须替换或取得授权全部参考素材，并完成 [docs/licensing.md](docs/licensing.md) 中的公开发布门禁。

## 目标平台

- P0：Windows 11 x64、主显示器、单人模式。
- 当前可测试：macOS 主显示器、当前 Space、单人模式；真实窗口以 10 Hz 刷新。
- 当前 Windows 产物：`Builds/Windows/WindowStrike.exe`，Development x86_64，完整目录 126MB；也已打包为 `Builds/WindowStrike-Windows-x64-dev.zip`（约 48MB）。解压后运行 `Windows/WindowStrike.exe`，不需要安装 Unity。
- 尚未完成：Windows 11 真机透明/DPI/焦点/稳定性验收、macOS 复杂透明窗口的像素级遮挡、多显示器和跨屏窗口。
