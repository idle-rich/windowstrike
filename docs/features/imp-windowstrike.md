---
id: imp-windowstrike
domain: windowstrike
type: implementation
title: WindowStrike — Unity/Win32 实施说明
created: 2026-08-13
updated: 2026-08-14
prd_id: prd-windowstrike
architecture_id: architecture-windowstrike
status: approved-for-prototype
---

# WindowStrike — Unity/Win32 实施说明

关联文档：

- [PRD](./prd-windowstrike.md)
- [架构](../architecture/windowstrike.md)
- [Contra-Unity 上游评估](../architecture/upstream-assessment.md)
- [素材规范](../assets/README.md)
- [MVP 计划](../plans/mvp-plan.md)
- [Windows 与 macOS 功能对齐方案](../architecture/windows-alignment.md)
- [Windows 11 真机验收表](../plans/windows-validation.md)

## 1. 实施边界

P0 先验证真实桌面窗口是否能形成稳定、有趣的平台，不先开发完整美术、联网和多关卡。

- 新建独立私有 Git 仓库，不直接在上游仓库主分支开发；
- P0 完整导入 Contra-Unity 固定提交作为 Unity `2021.3.19f1` 可运行基线，保留其原路径和 `.meta` GUID；
- 上游来源、固定提交、许可证与逐项修改记录在 `Assets/ThirdParty/ContraUnity/UPSTREAM.md`；
- WindowStrike 自有代码进入 `Assets/WindowStrike/`，避免来源混杂；
- Mac 可玩基线暂时保留上游 Mirror host 流程，以保证人物、敌人、武器、Boss 与 UI 行为一致；`TitleUI` 将上游单双人入口替换为困难 1 命、经典 3 命、作弊无限命三个本地单人模式，P0 产品不暴露双人入口；
- 内部原型允许使用上游素材，但不得生成公开 Release。

### 1.1 Mac-first 开发边界

当前主开发机为 macOS，Windows 真机在后续阶段接入。为避免等待 Windows 环境，工程从第一天就分成“跨平台领域/玩法”和“平台适配”两部分：

```text
macOS Player
  -> MacOsDesktopWindowSource (CoreGraphics)
  -> WindowPlatformRegistry
  -> SupportRules / Gameplay / Flow

Unity Editor / diagnostic fallback
  -> SimulatedDesktopWindowSource
  -> WindowPlatformRegistry
  -> SupportRules / Gameplay / Flow

Windows Player
  -> Win32DesktopWindowSource
  -> 同一个 WindowPlatformRegistry
  -> 同一套 SupportRules / Gameplay / Flow
```

Mac 阶段允许完成：

- Unity 工程、程序集边界和测试工程；
- 可拖动、缩放、关闭的模拟桌面窗口；
- 窗口快照、平台生命周期、顶部安全距离和 3 个移动敌人承载上限；
- 全宽底边地面、玩家、敌人、固定炮台、驻守步兵、30 秒生存、BOSS、死亡重开和结算；
- Contra-Unity 代码的单机化与素材来源隔离。
- CoreGraphics 真实窗口几何、透明无边框同 Space 覆盖层和鼠标穿透原型。

Mac 阶段不得声称完成：

- Windows 透明置顶覆盖层；
- 真实 `HWND` 枚举与 DWM 边界；
- Windows 鼠标穿透、WinEvent hook、Raw Input 后台动作；
- Windows DPI、显卡、锁屏、虚拟桌面和异常退出验收。

截至 2026-08-29，当前 Mac 开发机已经完成真实窗口动态枚举、100ms 轮询、主显示器裁剪、前后层级遮挡裁剪、Retina 桌面点到 Unity 渲染像素映射、透明置顶覆盖层与默认鼠标穿透。透明守护会定期重申 `NSWindow` 和 Unity `CAMetalLayer` 的透明状态，避免异步重建背景层时整局停留在黑色背景。运行时只读取窗口 ID、进程 ID、层级、透明度和矩形；不读取标题、文本、截图或文件内容。普通桌面点击、按钮操作以及窗口拖动/缩放均保持战斗运行；获得 macOS Accessibility 授权后，只有其他应用中获得焦点的控件被标识为可编辑文本控件时，才自动暂停全局游戏时间和音效、隐藏全部游戏 Renderer、Canvas 与 IMGUI 面板，并只保留右侧小型 `CONTINUE GAME` 控件。该判断只读取控件 role/subrole 和属性是否可写，不读取用户输入或控件文本。无论是否授权，用户都可以在任意应用中按 `Esc` 手动进入或退出相同的暂停状态。首次启动若尚未获得权限，标题场景显示可选的 `INPUT PAUSE OPTIONS`：用户可打开系统设置启用自动暂停，也可选择 `PLAY WITH ESC` 直接进入战场。开发构建对嵌套 Unity 代码重新签名，并为外层应用写入稳定的本地 designated requirement；从旧临时签名升级时需将辅助功能中的 WindowStrike 开关关闭再打开一次，后续同一开发身份重打包可继续匹配。点击继续控件、再次按 `Esc` 或在任意应用中按 `Control+Option+R` 会恢复完整画面、运行状态与键盘焦点。桌面战场运行期间应用切换为 AppKit accessory activation policy，从 Dock 隐藏图标；返回标题场景时恢复。输入适配器只读取 `W/A/S/D/J/K` 六个动作键、`Esc` 和这一恢复组合键，不记录键历史或文本；`J/K` 使用焦点内按下事件兜底，死亡/结算弹窗会暂时关闭穿透并将焦点交还游戏。

Windows 端现已实现 `EnumWindows` + DWM frame bounds、cloaked/最小化/样式过滤、7 类 WinEvent 标脏与 1 秒全量校正、Unity HWND 透明置顶和鼠标穿透、六动作键后台状态、普通桌面操作与拖动期间继续战斗、检测到系统文本 caret 或标准编辑控件后暂停隐藏、右侧恢复控件与 `Control+Alt+R`。macOS 与 Windows 共用同一个画面隐藏服务和 Overlay 抽象。Unity Windows Mono Build Support 已安装，`StandaloneWindows64` Development Build 交叉构建成功；Windows 11 浏览器自绘输入框等场景仍以真机验收为准。

领域代码不得使用条件编译隐藏行为差异。平台差异只能存在于 `IDesktopWindowSource`、`IOverlayHost` 和 `IBackgroundInput` 的实现中。

## 2. 建议工程结构

```text
windowstrike/
├── Assets/
│   ├── ThirdParty/
│   │   └── ContraUnity/           # 经登记的 GPL 上游代码/内部素材
│   ├── WindowStrike/
│   │   ├── Core/                  # 无 UnityEngine 的窗口快照和领域规则
│   │   ├── Runtime/
│   │   │   ├── Desktop/           # Win32 与模拟窗口适配器
│   │   │   └── Simulation/        # macOS/Editor 模拟桌面
│   │   ├── Platforms/             # 顶边平台与承载规则
│   │   ├── Gameplay/              # 玩家、敌人、武器、BOSS
│   │   ├── Flow/                  # 单局状态机、重开、结算
│   │   ├── Input/                 # Raw Input / Input System 动作
│   │   ├── Rendering/             # 透明覆盖层与平台描边
│   │   ├── UI/                    # 失败、结算、设置
│   │   ├── Tests/
│   │   │   ├── EditMode/
│   │   │   └── PlayMode/
│   │   └── WindowStrike.asmdef
│   └── Scenes/
│       ├── DesktopPoc.unity
│       └── Main.unity
├── Packages/
├── ProjectSettings/
├── docs/
└── scripts/
```

首个提交只建立 `WindowStrike.Core`、`WindowStrike.Runtime` 和 EditMode 测试。`Core` 设置 `noEngineReferences: true`，确保平台规则可以在不依赖 Unity 场景、物理组件和 Win32 类型的情况下测试。

## 3. 原型分层

### 3.1 Desktop Bridge

职责：

- 获得 Unity Player 的 HWND；
- 枚举主屏普通顶层窗口；
- 获取 DWM 可见边界；
- 过滤本进程、隐藏、最小化、cloaked、tool window 和跨屏窗口；
- 订阅窗口显示、隐藏、销毁和位置变化事件；
- 输出不包含标题和内容的 `DesktopWindowSnapshot`；
- 配置透明、置顶和鼠标穿透样式；
- 注册游戏活动期间的后台动作输入。

WinEvent 回调不得访问 Unity API，只把 POD 事件写入线程安全队列。

跨平台契约：

```csharp
public interface IDesktopWindowSource
{
    IReadOnlyList<DesktopWindowSnapshot> Capture();
}
```

实现矩阵：

| 实现 | 使用环境 | 目的 |
| --- | --- | --- |
| `SimulatedDesktopWindowSource` | macOS、Unity Editor、自动测试 | 人工创建/移动/缩放/关闭窗口快照 |
| `Win32DesktopWindowSource` | Windows Player | 枚举和监听真实顶层窗口 |

模拟实现与 Win32 实现必须产生相同的物理像素坐标语义：屏幕左上为原点、Y 向下、矩形右下边界为开区间。

### 3.2 Platform Registry

```csharp
public readonly record struct DesktopWindowSnapshot(
    long WindowId,
    int ProcessId,
    PixelRect Bounds,
    bool IsVisible,
    long Revision);

public sealed class WindowPlatformState
{
    public long WindowId;
    public PixelRect Bounds;
    public int MobileEnemyOccupancy;
    public double FirstStableAt;
    public double? FixedEnemyDeadline;
}
```

要求：

- `WindowId` 只在本次进程会话内有效；
- 同一帧合并多个位置变化，只应用最后一个 bounds；
- Collider 与窗口对象池化；
- 窗口消失后释放 Collider 和 pending deployment；
- 已生成固定敌人不在 Platform Registry 中持有父子关系。

### 3.3 Gameplay

从上游优先参考：

- `Player.cs` 的移动、瞄准、跳跃和多碰撞体切换；
- `Gun.cs`、`Bullet.cs`、各武器数据；
- `Enemy0AI.cs` 的移动、边缘检测和跳跃；
- `Battery0AI.cs`、`Battery1AI.cs` 的固定炮台，以及 `Enemy1AI.cs`、`Enemy2AI.cs` 的驻守步兵；
- `Boss.cs`、`BossGun.cs` 的第一关 BOSS；
- 玩家、敌人、子弹、BOSS 的 Animator 与内部素材。

P0 必须改造：

- 将 Mirror 限制为本机单人 host；只有在 Windows 覆盖层验证稳定后，再评估是否进行不影响玩法的单机化；
- 固定地面 Layer 查询改为 `TerrainContactService`；
- 敌人出生点从 Tilemap Spawner 改为屏幕角落生成器；
- 固定炮台和驻守步兵从 Tilemap 位置改为窗口平台部署任务；
- 镜头从只向右滚动改为固定主屏相机；
- Map/Tilemap 清空且不承载窗口平台；基础地面使用屏幕底边全宽不可见碰撞体。

## 4. P0 PoC 实施顺序

### 4.1 R0：透明覆盖层

1. 创建无边框主屏 Unity Player；
2. 获得 HWND；
3. 设置透明合成、置顶、工具窗口样式；
4. 战斗模式启用鼠标穿透；
5. UI 模式关闭鼠标穿透；
6. 确认 Alt+Tab、锁屏、退出后样式恢复且无残留窗口。

退出条件：桌面和其他应用窗口清晰可见，Unity Sprite 正常绘制，鼠标能操作下方真实窗口。

### 4.2 R1：窗口几何

1. `EnumWindows` 获取候选窗口；
2. `DwmGetWindowAttribute(DWMWA_EXTENDED_FRAME_BOUNDS)` 获取可见边界；
3. 统一物理像素和主屏坐标；
4. 过滤 Unity 自身 HWND/进程；
5. 过滤不完全位于主屏的跨屏窗口；
6. `SetWinEventHook` 接收变化，1 秒全量校正一次。

退出条件：窗口矩形调试线与真实窗口边缘误差不超过 4px。

### 4.3 R2：动态顶边平台

1. 每个有效窗口创建一条水平单向碰撞边；
2. 只允许从上方落下时获得 support；
3. 移动窗口只更新边，不修改 Actor transform；
4. 移除脚下平台后 Actor 在下一 FixedUpdate 下落；
5. 实现顶部安全距离；
6. 实现每平台 3 个移动敌人的承载上限。

退出条件：拖动、缩放、最小化、关闭窗口 100 次无夹死、托举、水平推移或残留碰撞。

### 4.4 R3：基础战场与玩家

1. 在屏幕底边创建略宽于视口的连续不可见碰撞体；
2. 清空草地、岩石、水面和岛屿 Tilemap；
3. 接入单机 Player、Gun、Bullet；
4. 整个屏幕底边允许跑跳；
5. 接入困难 1 命、经典 3 命、作弊无限命三种生命策略，并在有限生命耗尽时显示失败 UI。

### 4.5 R4：敌人

1. 移动敌人从左右上角跳入；
2. 接入平台 support 和承载判定；
3. 没有窗口落点时最终落到底边基础地面；
4. 新平台稳定 500ms 后安排固定敌人部署；
5. 部署时间默认 2～8 秒，且必须不晚于 20 秒；
6. 每类固定敌人同屏最多 2 个；
7. 固定敌人部署后转移到 `PersistentEnemyRoot`。

### 4.6 R5：单局闭环

1. 监听玩家脚底归一化高度；
2. 首次达到 0.5 时启动单调 30 秒计时；
3. 死亡清零并完整重置；
4. 成功后从右侧实例化 BOSS；
5. BOSS 被击败后清理战斗并显示结算；
6. “再玩一局”重新读取窗口，“退出”清理 hook 后结束。

## 5. 窗口事件与更新策略

```text
WinEvent callback
  -> NativeEventQueue
  -> DesktopEventPump.Update()
  -> 按 HWND 合并为最后状态
  -> DesktopWindowService 重新读取可信 bounds
  -> WindowPlatformRegistry.Apply(snapshot)
  -> FixedUpdate 中进行 support 判定
```

默认参数：

- WinEvent 合并窗口：33ms；
- Collider 更新上限：30Hz；
- 全量窗口校正：1s；
- 新窗口稳定判定：500ms；
- 主游戏物理：60Hz 或 Unity 固定时间步长 0.02s，二者在性能测试后选择；
- bounds 变化小于 1 物理像素时忽略。

不得在 WinEvent 回调内调用 `DwmGetWindowAttribute`、创建 GameObject 或修改 Collider。

## 6. Support 判定

玩家和移动敌人共享以下顺序：

```text
候选平台存在且 actor 正在向下/保持接触
  -> 平台顶部空间是否 >= actor standing height
  -> 若为移动敌人，该平台 occupancy 是否 < 3
  -> actor 脚底是否从平台上方跨越顶边
  -> 建立 support
```

失去 support 时：

- 不修改 actor 的 x/y；
- 只切换 grounded 状态并恢复重力；
- 记录 `ignoredUntilBelowPlatform`，避免被拒绝承接的敌人在同一顶边抖动；
- 固定敌人不使用 support 系统。

窗口移动到 Actor 内部时不做分离解算，因为窗口主体没有 Collider。

## 7. 固定敌人部署

```csharp
public sealed class FixedEnemyDeployment
{
    public long SourceWindowId;
    public FixedEnemyKind Kind;
    public double Deadline;
    public bool Spawned;
}
```

规则：

- 平台稳定后，在 Battery0、Battery1、Enemy1、Enemy2 中选择未达到上限的下一类型；
- 同类达到 2 个时不创建该类任务；
- Deadline 不晚于平台稳定后的 20 秒；
- 部署前 2 秒显示警告；
- 平台消失则取消未完成任务；
- 生成瞬间保存屏幕坐标并从平台解绑；
- 用现存固定敌人的屏幕 X 坐标切割窗口顶边可用区间，按区间长度随机取点，并保证横向间距严格大于 1/4 屏宽；
- 宽度小于 1/4 屏宽的平台最多部署 1 个固定敌人；若当前没有合法点则不强行重叠生成；
- 已生成炮台或驻守步兵只在被击毁或整局重置时销毁。

### 7.1 飞行武器补给

- `DesktopFlyingAmmoBoxRuntime` 在 Boss 出现前随机调度原版 `FlyAmmoBox`；
- 通过适配层随机设置 `Gun.Type`，候选为 Machine、Fireball、Laser、Shotgun、Rifle；
- 原版 `FlyAmmoBox.cs` 负责受击、实例化 Ammo Prefab 和抛出掉落物，Player 原版 Ammo Trigger 负责换枪；
- 掉落与销毁由 Mirror Server 执行；Retry、玩家死亡和 Boss 出现都会停止飞行器刷新并清理在途实例。

## 8. 输入

优先顺序：

1. Unity Input System 处理前台与手柄；
2. Win32 Raw Input 使用 `RIDEV_INPUTSINK` 在游戏失焦时接收动作键；
3. 不安装低级键盘记录 hook，不保存字符序列；
4. 仅当游戏状态为 Playing/Surviving/BossBattle 时把 Raw Input 映射为动作；
5. Defeat/Result 时停用后台战斗动作并开放鼠标点击 UI；
6. 退出时注销设备和窗口消息处理。

需要单独验证在用户向普通窗口输入文字时，动作键不会造成不可理解的游戏误操作。若无法兼顾，P0 内测把手柄设为窗口拖动时的推荐输入。

## 9. 状态重置

`GameSession.Reset()` 必须执行：

1. 停止生成器和所有延迟任务；
2. 清除移动敌人、固定敌人、BOSS、子弹、补给和特效；
3. 清零 30 秒计时、高度触发器和统计；
4. 保留或重建屏幕底边全宽基础地面；
5. 重新同步真实窗口快照；
6. 清空平台 occupancy 与忽略列表；
7. 创建新玩家；
8. 恢复 Playing 状态。

真实窗口只读取，不写入。

## 10. 测试计划

### 10.1 EditMode

- 屏幕底边碰撞宽度与世界坐标映射；
- 屏幕像素到 Unity 世界坐标映射；
- 顶部安全距离；
- 平台 occupancy 0～4；
- 高度阈值和 30 秒单调计时；
- 每类固定敌人上限；
- Death/Restart/Victory 状态转换；
- 过期 WinEvent 和重复窗口快照丢弃。

### 10.2 PlayMode

- 从下方穿过、从上方落地；
- 移动平台不携带 Actor；
- 平台消失导致下落；
- 第 4 个移动敌人穿过；
- 玩家与敌人可在整条屏幕底边获得支撑；
- 固定敌人生成后平台消失仍保留；
- 重开清理全部战斗对象。

### 10.3 Windows 真机

- 记事本、资源管理器、浏览器、微信等普通窗口；
- 最大化、还原、最小化、关闭、快速拖动和连续缩放；
- 100%、125%、150%、200% DPI；
- 1080p、2K、4K 主屏；
- Alt+Tab、锁屏/解锁、虚拟桌面切换；
- Unity 异常退出后无置顶透明窗口和后台输入残留；
- 10 局资源稳定性。

## 11. 日志

允许记录：

- 会话 ID；
- 匿名化 platform ID；
- 数值 bounds、事件类型和 revision；
- 游戏状态、Actor 数量、Collider 数量；
- API 错误码与耗时。

禁止记录：

- 窗口标题；
- 应用文本或截图；
- 键盘字符；
- 文件路径和用户文档内容。

## 12. 阶段完成定义

### R0：文档基线

- PRD、架构、实施说明、上游评估和素材门禁完成；
- 本地 Git 仓库初始化，无远程地址。

### R0.5：Mac 工程与模拟器

- Unity 工程可被兼容的 2021.3 LTS Editor 打开；
- `WindowStrike.Core` 不引用 UnityEngine 和 Win32；
- 模拟窗口可创建、移动、缩放和关闭；
- 平台新增、更新、移除、安全高度和承载上限具有 EditMode 测试；
- Windows 适配器只保留契约和后续实现位置，不阻塞 Mac 编译。

### R1：Desktop PoC

- macOS：透明、置顶、鼠标穿透和真实窗口 bounds 已在当前开发机通过；
- macOS：轮询更新、可见顶边裁剪和六动作键失焦输入已验证，仍需长期稳定性与复杂透明窗口验收；
- Windows：Win32/DWM、WinEvent、透明覆盖层、鼠标穿透和后台动作输入已实现并通过 x64 交叉构建；DPI、透明效果、输入焦点和稳定性等待 Windows 11 真机验收。

### R2：Platform PoC

- 动态顶边平台；
- Actor 不跟随；
- 安全距离和 3 敌人上限通过。

### R3：Combat Slice

- 玩家全宽底边移动；
- 一个移动敌人；
- 一个固定敌人。

### R4：Complete Run

- 高度触发、30 秒、BOSS、死亡重开和结算闭环。

### R5：Internal Demo

- 素材来源完整；
- 真机和稳定性验收通过；
- 只生成内部构建，不创建公开 Release。

## 13. 当前首批实现任务

本轮开始实施：

1. 创建 Unity `2021.3.19f1` 项目标识与最小 Packages；
2. 建立 `WindowStrike.Core`、`WindowStrike.Runtime`、`WindowStrike.Tests.EditMode`；
3. 实现 `PixelRect`、`DesktopWindowSnapshot`、`IDesktopWindowSource`；
4. 实现可变模拟窗口源；
5. 实现 `WindowPlatformRegistry` 与每平台 3 个移动敌人的占用租约；
6. 实现顶部安全距离和单向落地的纯规则；
7. 添加 Mac/Editor IMGUI 模拟窗口调试入口；
8. 添加 EditMode 测试；
9. Unity Editor 可用后执行导入、编译和测试，并提交生成的 `.meta` 与 `packages-lock.json`。
