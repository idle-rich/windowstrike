---
id: architecture-windowstrike
domain: windowstrike
type: architecture
title: WindowStrike — Unity/Win32 架构说明
created: 2026-08-13
updated: 2026-12-12
status: approved-for-prototype
---

# WindowStrike — Unity/Win32 架构说明

关联文档：

- [PRD](../features/prd-windowstrike.md)
- [实施说明](../features/imp-windowstrike.md)
- [Contra-Unity 上游评估](./upstream-assessment.md)
- [素材与权利边界](../assets/README.md)
- [MVP 计划](../plans/mvp-plan.md)
- [Windows 与 macOS 功能对齐方案](./windows-alignment.md)
- [Windows 11 真机验收表](../plans/windows-validation.md)

## 1. 架构定位

WindowStrike 使用 Unity 承载 2D 战斗、动画和物理，以 Win32/DWM 桥接真实桌面窗口。架构必须保证操作系统窗口是只读输入：平台几何随真实窗口变化，但游戏不控制第三方窗口。

优先级：

1. 不影响用户真实窗口和桌面数据；
2. 窗口坐标与碰撞准确、无夹死和携带；
3. 覆盖层、输入和系统生命周期稳定；
4. 玩法状态确定、死亡可完整重置；
5. 上游代码与素材来源可追踪；
6. 美术表现和内容数量。

## 2. 技术栈

| 能力 | 技术选择 |
| --- | --- |
| 游戏引擎 | Unity `2021.3.19f1` |
| 语言 | C#；必要时使用极小 Win32 native bridge |
| 2D 物理 | Unity Physics2D + 自定义 support 判定 |
| 输入 | Unity Input System + macOS / Windows 动作键采样 |
| 窗口枚举 | User32 `EnumWindows` |
| 可见边界 | DWM `DwmGetWindowAttribute(DWMWA_EXTENDED_FRAME_BOUNDS)` |
| 变更监听 | `SetWinEventHook` + 周期性全量校正 |
| 覆盖层 | Unity Player HWND + Win32 扩展样式 + DWM 透明合成 |
| 动画 | Animator；内部原型参考上游 spritesheet/Animator |
| 状态 | 派生的 `GameSessionState` + 独立的游戏时间计时器 |
| 测试 | Unity Test Framework、Windows 真机场景矩阵 |
| 日志 | 本地结构化日志，不含标题、内容和字符输入 |

当前版本仍使用 Mirror 本地 Host、Addressables 和 DOTween。第 4 节为目标目录结构，实际分层和依赖见[架构概览](../architecture.md)。

## 3. 总体结构

```mermaid
flowchart LR
    OS["Windows User32 / DWM"] --> Bridge["Desktop Bridge"]
    Bridge --> Queue["Native Event Queue"]
    Queue --> Windows["Desktop Window Service"]
    Windows --> Registry["Window Platform Registry"]
    Registry --> Physics["Support / Physics Adapter"]
    Physics --> Actors["Player + Mobile Enemies"]
    Registry --> Deploy["Fixed Enemy Deployment"]
    Deploy --> Fixed["Persistent Fixed Enemies"]
    Flow["Game Session State"] --> Actors
    Flow --> Deploy
    Flow --> Boss["Boss Controller"]
    Flow --> UI["Defeat / Result UI"]
    Input["Input Router"] --> Flow
    Input --> Actors
    Upstream["Contra-Unity Reference"] -.adapt.-> Actors
    Upstream -.adapt.-> Fixed
    Upstream -.adapt.-> Boss
```

依赖方向：

```text
UI / Gameplay -> Game Contracts
Desktop Win32 -> Desktop Contracts
Platforms -> Desktop Contracts + Game Contracts
Gameplay -X-> HWND / WinEvent callback
Desktop -X-> Player / Enemy concrete classes
ThirdParty ContraUnity -X-> Desktop Bridge
```

## 4. 目标工程结构

```text
Assets/WindowStrike/
├── Desktop/
│   ├── Contracts/
│   ├── Win32/
│   └── Runtime/
├── Platforms/
│   ├── WindowPlatformRegistry.cs
│   ├── WindowPlatformView.cs
│   ├── SupportResolver.cs
│   └── PlatformOccupancy.cs
├── Gameplay/
│   ├── Player/
│   ├── Enemies/Mobile/
│   ├── Enemies/Fixed/
│   ├── Boss/
│   ├── Combat/
│   └── Terrain/
├── Flow/
│   ├── GameSession.cs
│   ├── GameSessionState.cs
│   └── SessionResetter.cs
├── Input/
├── Rendering/
├── UI/
└── Tests/

Assets/ThirdParty/ContraUnity/
├── LICENSE
├── UPSTREAM.md
├── Code/
└── InternalReferenceAssets/
```

`Assets/ThirdParty/ContraUnity` 不得包含没有登记到 `UPSTREAM.md` 的文件。内部参考素材与生产素材必须使用不同目录和构建标签。

## 5. 核心模型

### 5.1 桌面窗口

```text
DesktopWindowSnapshot
├── window_id: i64
├── process_id: i32
├── physical_bounds: PixelRect
├── z_order: i32
├── visibility: Visible | Hidden | Minimized | Cloaked
└── revision: i64
```

不保存标题、窗口内容或缩略图。`window_id` 只用于当前会话，不序列化。

### 5.2 平台

```text
WindowPlatform
├── platform_id
├── source_window_id
├── top_left / top_right
├── mobile_enemy_occupancy: 0..3
├── stable_since
├── deployment_state
└── revision
```

平台不持有 Actor transform，Actor 也不成为平台子对象。

### 5.3 游戏状态

`GameManager` 在单例初始化时注册 `IDesktopSession`。输入、刷新和结算通过 `DesktopGameplaySession` 访问当前角色。角色可能晚于场景创建，死亡后也可能暂时被禁用。禁用时仍可重试，销毁后访问返回空；旧会话销毁不得清掉新会话。

`WindowStrikeModeRules.ResolveState` 根据是否死亡、备用生命、结算标记和控制权计算 `GameSessionState`，不再存第二份胜负标记：

| 状态 | 条件 |
| --- | --- |
| WaitingForPlayer | 尚无角色，或存活但暂时没有控制权且尚未结算 |
| Playing | 存活、可控且未结算 |
| Respawning | 死亡，尚可自动复活 |
| Defeat | 死亡，有限生命已耗尽 |
| Victory | 存活且已收到通关结算 |

暂停、窗口监听和 Boss 计时与状态分开。暂停不改变胜负；只有处于 Playing 且未暂停时才接收后台动作和调度新敌人。

## 6. Desktop Bridge

### 6.1 窗口筛选

候选必须满足：

- 属于普通可见顶层窗口；
- 非本进程 HWND 和非本进程 PID；
- 非隐藏、最小化或 DWM cloaked；
- 非桌面壳层、任务栏、输入法、Tooltip、菜单等系统窗口；
- DWM 可见 bounds 宽高达到最小平台阈值；
- bounds 完全位于主显示器物理像素边界内。

过滤以样式、类和进程元数据完成，但日志不记录标题。

### 6.2 事件模型

监听：

- `EVENT_OBJECT_SHOW`；
- `EVENT_OBJECT_HIDE`；
- `EVENT_OBJECT_DESTROY`；
- `EVENT_OBJECT_LOCATIONCHANGE`；
- 前台切换和最小化变化仅用于触发重新读取。

WinEvent callback 可能来自系统线程，必须快速返回。回调仅写入：

```text
NativeWindowEvent { hwnd, event_type, sequence }
```

Unity 主线程读取事件后再次通过系统 API 获取可信状态，不能直接信任回调时的旧 bounds。

### 6.3 坐标

- 进程启用 Per-Monitor DPI Awareness V2；
- DWM bounds 使用物理屏幕像素；
- 主屏左上为 `(0, 0)`，Unity 转换层负责 y 轴翻转；
- 逻辑永远保留物理像素，只有 Render/Physics Adapter 转为世界单位；
- P0 不裁切跨屏窗口，直接忽略。

## 7. 透明覆盖层

覆盖层目标：

- 全主屏、无边框、置顶；
- 背景透明，只绘制游戏角色、地形装饰、子弹和 UI；
- Playing/Surviving/BossBattle 时启用鼠标穿透；
- Defeat/Result/Pause 时关闭鼠标穿透；
- 不出现在窗口平台枚举结果；
- 异常退出时由进程销毁 HWND，后台输入注册随之释放。

需要在 PoC 中验证不同 GPU、DPI、全屏优化和 DWM 设置。若 Unity Player 透明方案无法稳定工作，停止完整玩法开发并先更换宿主窗口方案。

## 8. 动态平台与物理

### 8.1 顶边表示

每个 WindowPlatform 只产生一条 top edge：

- 视觉可有厚度；
- 碰撞几何没有侧面和底面；
- 从下向上穿透；
- 从上向下跨越顶边时建立 support。

不直接使用会携带刚体的平台速度。窗口 bounds 变化后更新 edge，但不对 Actor 施加位移或速度。

### 8.2 Support Resolver

每个物理周期执行：

1. 移除已消失或 revision 过期的平台；
2. 对当前 support 重新验证水平覆盖和顶部高度；
3. 检查屏幕顶部剩余空间；
4. 对移动敌人检查 occupancy；
5. 只有 Actor 从上方接近且竖直速度向下时建立新 support；
6. 失效时释放 occupancy 并恢复重力。

玩家不占 occupancy。移动敌人在建立 support 时原子递增，离开、死亡或重置时递减。

### 8.3 顶部空间规则

```text
remaining_headroom = platform_top_physical_y - screen_top_physical_y
safe = remaining_headroom >= actor_standing_height_px
```

不安全时 Actor 对该平台临时穿透。使用 standing height，而不是当前动画 Collider 高度。

### 8.4 屏幕底边地面

基础地面不来自窗口系统，由 `ScreenFloorController` 创建一条全宽不可见碰撞边。其世界坐标与主相机视口底边重合，横向略超出视口以消除 DPI 和像素取整缝隙。

基础地面不移动、不消失，不计入窗口平台 occupancy。场景不生成草地、岩石、水面、岛屿或分段 Tilemap。

## 9. 敌人架构

### 9.1 移动敌人

`MobileEnemySpawner` 在左上/右上屏幕外生成 Actor，并提供抛物线初速度。敌人后续通过 `SupportResolver` 与屏幕底边/窗口交互。

移动敌人不得直接依赖 WindowPlatform GameObject；只通过地形查询接口读取 support。

### 9.2 固定敌人

```text
WindowPlatform Stable
  -> FixedEnemyDeployment scheduled <= 20s
  -> type limit check
  -> warning
  -> instantiate at current platform point
  -> reparent to PersistentEnemyRoot
  -> detach source window relation
```

部署完成后，不再读取 source window。`PersistentEnemyRoot` 使用屏幕空间到世界空间的稳定映射，窗口变化不会修改固定敌人 transform。

P0 固定敌人类型为 Battery0、Battery1、Enemy1、Enemy2；后两者是不会移动的第一关驻守步兵。每种同屏最多 2 个。

固定敌人部署不再直接使用平台中心点。`FixedEnemyPlacementRules` 在物理屏幕像素坐标中计算窗口顶边合法区间，将每个存活固定敌人左右 1/4 屏宽作为禁区，再按剩余区间长度随机选点。窗口小于 1/4 屏宽时最多承载一个固定敌人的部署来源；无合法区间时拒绝重叠生成。

### 9.3 飞行补给

`DesktopFlyingAmmoBoxRuntime` 只在 Boss 未出现且玩家存活时调度上游 `FlyAmmoBox` Prefab。运行时调用 `IDesktopPickupCarrier.InitializeRandomDrop()`，具体类型由载具自行选择，避免 `WindowStrike.Runtime` 反向依赖上游 `Assembly-CSharp`；命中、Ammo Prefab 掉落与 Player 换枪仍由上游逻辑完成。Boss、Defeat 和 Retry 是飞行器生命周期的清理边界。

## 10. 玩家与基础地面

玩家状态至少包括：

```text
Airborne
Grounded
Dead
```

- `Grounded` 可来自 ScreenFloor 或 WindowPlatform；
- ScreenFloor 始终存在并覆盖整个可视宽度；
- 重复死亡回调不重复扣减备用生命。

应用入口仍复用上游 `Title` 场景完成 Addressables、声音和 Mirror 初始化。`TitleUI` 只显示 WindowStrike 的三个本地单人模式，并把选择写入进程内的 `WindowStrikeRunSettings`；`Player` 据此初始化备用生命，`DesktopRoundFlowRuntime` 只在有限生命耗尽后显示失败弹窗。原版本地双人、Host 与 Client 页面均不再进入用户流程。

上游的 P1/P2 注册留在游戏程序集内，桌面运行时只依赖 `IDesktopPlayer`。

## 11. 单局状态与重试

- 首次到达上半屏后开始计时，离开上半屏不取消。死亡清掉 Boss 和计时器；暂停时游戏时钟停止。
- 自动复活与 Retry 都清除旧移动、跳跃缓冲和动作触发。Retry 另行取消死亡回调，并按当前模式重置备用生命和出生位置。
- `DesktopRoundFlowRuntime` 只在 Defeat 时执行 Retry。挂在同一场景节点且实现 `IDesktopRoundReset` 的组件各自清理上一轮状态；新增组件不需要修改弹窗。
- Victory 的 Play Again 通过原会话回到 Title，沿用模式并创建新角色。旧版结算画面和射击键退出逻辑不参与桌面结算。

## 12. 输入架构

`DesktopBackgroundGameplayInputRuntimeBase` 统一原生输入与 Unity 兜底、角色切换及暂停时的按键释放。Windows 使用 `GetAsyncKeyState`，macOS 使用 `CGEventSourceKeyState`。战斗采样仅限 WASD、J、K，暂停期间不查询战斗键，不读取字符或保存输入历史。

`ActionPressState` 将按住状态与帧内短按合并为一次动作。失去控制权后，持续按住的动作键须先松开才能再次触发。Unity Input System 回调也检查暂停；恢复快捷键中的 R 不触发重试。

## 13. 上游适配层

上游不是运行时远程依赖，而是固定提交的内部代码/行为来源。适配原则：

- 保留上游原始许可证和文件来源；
- 原文件先进入 ThirdParty，不直接复制到自有命名空间伪装原创；
- 通过 Adapter 或受控 fork 去除 Mirror、Tilemap 和横向镜头耦合；
- 素材只进入 InternalReferenceAssets 构建组；
- 原创替代素材不得覆盖原文件，应使用新资源 ID；
- 对外发布前必须能构建一个完全不包含 InternalReferenceAssets 的包。

## 14. 线程模型

| 执行上下文 | 职责 | 约束 |
| --- | --- | --- |
| Unity 主线程 | 状态机、GameObject、Physics2D、渲染、UI | 唯一 Unity 对象写入者 |
| WinEvent callback | 接收原生窗口事件并入队 | 不调用 Unity API，不阻塞 |
| 输入消息路径 | 平台适配器采样固定动作键 | 不记录字符，不修改游戏状态 |

窗口 API 查询默认在主线程按预算执行。若全量枚举造成卡顿，再迁移到专用 worker，但快照应用仍在主线程。

## 15. 错误与恢复

| 故障 | 行为 |
| --- | --- |
| 单个窗口查询失败 | 移除/忽略该平台，不影响其他窗口 |
| 高频窗口事件溢出 | 丢弃细粒度事件并触发一次全量同步 |
| WinEvent hook 失败 | 显示原型错误，停止战斗，不假装实时更新 |
| 覆盖层透明失败 | 停止进入完整开发门禁 |
| 背景输入失败 | 提示使用手柄或暂停窗口操作，记录为未通过 |
| Collider 更新异常 | Actor 失去窗口 support 并安全下落 |
| 应用失焦 | 暂停时间与音频、隐藏画面，只保留恢复控件；不检查输入框 |
| 左键按住时失焦 | 松手后区分点击与窗口移动、缩放。只在确认拖动窗口时请求切回游戏；切回失败则暂停 |
| 锁屏/休眠 | 暂停计时，恢复后全量同步窗口 |
| 显示模式/DPI变化 | P0 暂停并要求重开本局，避免错误坐标 |
| 上游素材缺失 | 使用内部占位，不绕过来源门禁 |

## 16. 测试边界

### 16.1 纯逻辑测试

- 窗口筛选；
- 像素坐标转换；
- support、headroom 和 occupancy；
- 固定敌人类型上限和部署时限；
- 生命模式、状态转换和输入边沿。

Unity 编辑器额外运行 `Assets/WindowStrike/Tests/Runtime`，验证延迟绑定、换人、死亡后重试、旧会话解绑以及已销毁对象的判空。

### 16.2 Windows 集成

- 普通窗口生命周期；
- DWM bounds 与 DPI；
- WinEvent hook 创建/销毁；
- 透明、置顶、鼠标穿透切换；
- Win32 后台动作键与长按恢复；
- Alt+Tab、锁屏、虚拟桌面和异常退出。

### 16.3 玩法验收

- 全宽底边地面；
- 动态窗口搭路；
- 第 4 个敌人跌落；
- 移动敌人落到底边；
- 固定敌人平台解绑；
- 30 秒、BOSS、死亡重开和结算。

## 17. 发布边界

- 本仓库不配置公开 remote；
- P0 只生成带 `INTERNAL LEARNING BUILD` 标记的本地构建；
- 不创建公开 GitHub Release；
- 不把上游内部参考素材上传到分发服务；
- 任何外部演示、分发或商业化前必须完成代码许可证和第三方素材权利审查；
- 计划闭源商业发布时，应使用原创实现和原创/已授权素材建立干净发行分支，不能假设 GPL 上游可直接闭源分发。
