---
id: upstream-assessment-contra-unity
domain: windowstrike
type: assessment
title: Contra-Unity — 内部参考上游评估
created: 2026-08-13
updated: 2026-08-13
status: reference-baseline
upstream_commit: b8a4430c3ea007101971aaf4443c1366ccc33d4a
---

# Contra-Unity — 内部参考上游评估

## 1. 基线

- 上游仓库：<https://github.com/RanZelong/Contra-Unity>
- 默认分支：`main`
- 固定提交：`b8a4430c3ea007101971aaf4443c1366ccc33d4a`
- 提交时间：2024-10-11 21:50:07 +0800
- 提交说明：`修复少量Bug，补充了README.md内容。`
- Unity：`2021.3.19f1c1`
- 许可证声明：GPL-3.0
- 评估用途：WindowStrike 公开项目的上游基线

升级上游或改用其他 fork 时，必须新建评估记录，不静默替换该提交。

## 2. 已有能力

| 能力 | 上游实现 | WindowStrike 结论 |
| --- | --- | --- |
| 第一关 | `Assets/Scenes/Main.unity` + Tilemap | 只参考敌人/BOSS节奏，不复用固定地图 |
| 玩家 | `Player.cs`、Rigidbody2D、多状态 Collider、Animator | 参考动作手感；移除 Mirror 与 Tilemap Layer 耦合 |
| 枪械 | `Gun.cs`、`Bullet.cs`、多种 Ammo/Prefab | 可用于内部原型，需登记来源 |
| 移动敌人 | `Enemy0AI.cs` 具有跑动、边缘检测与跳跃 | 作为 P0 移动敌人基础 |
| 固定炮台 | `Battery0AI.cs`、`Battery1AI.cs` | 映射为窗口平台延迟部署炮台 |
| 固定步兵 | `Enemy1AI.cs`、`Enemy2AI.cs` | 映射为窗口平台延迟部署的原地驻守士兵 |
| BOSS | `Boss.cs`、`BossGun.cs`、相关 Prefab/Animator | 参考第一关右侧 BOSS |
| 基础地面 | Player 的 Ground Layer 接触状态 | 改为屏幕底边全宽不可见碰撞体 |
| 相机 | `CamFollower.cs` 只向右滚动 | 不复用，WindowStrike 使用固定单屏相机 |
| 地图碰撞 | Ground/Bank TilemapCollider2D + CompositeCollider2D | 不复用到窗口平台 |
| 生成器 | Tile/Spawner + 与玩家横向距离判定 | 改为左右上角和窗口部署任务 |
| 双人/网络 | Mirror、本地双人、局域网/自定义联机 | P0 移除或隔离 |
| 资源 | 玩家、敌人、BOSS、地图、UI、音乐、音效 | 依据 KONAMI 授权使用（被授权方：王杨不劳，2025-01-01–2029-12-31，含开源分发）；见 `LICENSE-ASSETS.md` |

## 3. 重点代码路径

```text
Assets/Data/Script/Game/Player.cs
Assets/Data/Script/Game/Gun.cs
Assets/Data/Script/Game/Map.cs
Assets/Data/Script/Game/CamFollower.cs
Assets/Data/Script/AI/Enemy0AI.cs
Assets/Data/Script/AI/Enemy1AI.cs
Assets/Data/Script/AI/Enemy2AI.cs
Assets/Data/Script/AI/Battery0AI.cs
Assets/Data/Script/AI/Battery1AI.cs
Assets/Data/Script/AI/Boss.cs
Assets/Data/Script/AI/BossGun.cs
Assets/Data/Script/AI/EnemySpawner.cs
Assets/Data/Script/Bullet/
Assets/Data/Prefabs/Player/
Assets/Data/Prefabs/Enemy/
Assets/Data/Prefabs/MapObject/Battery0/
Assets/Data/Prefabs/MapObject/Battery1/
Assets/Data/Prefabs/MapObject/Boss/
Assets/Data/Texture/
Assets/Data/Sound/
```

## 4. 结构缺口

### 4.1 桌面集成

上游没有：

- 透明桌面覆盖窗口；
- Win32 顶层窗口枚举；
- DWM 物理边界；
- 实时窗口移动/缩放事件；
- 鼠标穿透和后台输入；
- 主屏/跨屏窗口过滤；
- 窗口顶边动态碰撞。

这些能力必须由 WindowStrike 独立实现。

### 4.2 游戏结构

上游的玩家、AI 和物理大量依赖：

- Mirror 的 `NetworkBehaviour` / `NetworkServer` / `NetworkAnimator`；
- 静态 `Player.P1/P2`；
- Tilemap 的 Ground/Bank/WaterGround Layer；
- 横向滚动相机和固定场景坐标；
- DOTween 延迟任务；
- GameManager/NetPlayer/SoundManager 全局单例。

本项目按产品决策完整导入上游 `Assets`、`Packages` 与 `ProjectSettings` 作为可运行基线，保留原始 `.meta` GUID，确保角色、动画、Prefab、第一关、敌人和 BOSS 引用完整。WindowStrike 自有实现仍放在 `Assets/WindowStrike`，后续逐步隔离网络与地图耦合，不在上游目录内混入无来源的新资源。

### 4.3 玩法差异

WindowStrike 需要新增：

- 固定的全宽底边基础地面；
- 玩家在底边和窗口顶边跑跳；
- 移动敌人从左右上角跳入并落到底边地面；
- 每窗口最多承接 3 个移动敌人；
- 顶部空间不足自动跌落；
- 固定敌人 20 秒内部署并与平台解绑；
- 半屏高度触发 30 秒生存；
- 一条命、整局重开和结算页面。

## 5. 许可与素材

上游根目录提供 GPL-3.0 `LICENSE`，但需要区分两类权利：

1. **代码许可证**：复制、修改和分发上游代码时必须遵守 GPL-3.0。内部私有学习可以继续验证；一旦对外提供构建或代码，需要重新确认对应源码和许可证义务。
2. **游戏素材与品牌权利**：上游包含明显源自《魂斗罗》的人物、敌人、BOSS、Logo、地图、音乐和音效。仓库的 GPL 声明不能证明上传者拥有这些第三方素材的再许可权。

执行门禁：

- 本地私有原型可在最小范围使用上游代码与素材；
- 每个复制文件必须记录上游提交、原路径、目标路径和修改摘要；
- 禁止上传公开仓库、公开 Release、商店或对外下载链接；
- 公开演示视频使用上游音画前也应先确认风险；
- 对外产品必须替换为原创或取得明确授权的名称、人物、敌人、BOSS、美术、音乐与音效；
- 闭源商业发布前需要去除 GPL 派生实现或采用符合目标许可证的独立实现，并进行正式法律评估。

本记录不是法律意见。

## 6. 二次开发结论

采用“完整上游基线 + 隔离的桌面适配层”；公开仓库使用 clean 单根提交，代码 GPL-3.0，Contra 素材按 KONAMI 授权使用（被授权方：王杨不劳，2025-01-01–2029-12-31）。

实施顺序：

1. 原样跑通上游 Title/Main、Player/Gun/Bullet、Enemy、Battery 与 Boss；
2. 建立 `DesktopPrototype` 场景，复用上游角色、动画、武器和敌人 Prefab；
3. 把 Ground/Bank 查询替换为 WindowStrike 的屏幕底边与窗口顶边；
4. 单机化 Player 与敌人逻辑，隔离 Mirror 生命周期；
5. 接入移动窗口、敌人承载上限、固定敌人部署、30 秒生存和 BOSS；
6. Windows 阶段再接真实 HWND、透明覆盖层和后台输入。

上游快照整体通过本文件和 `Assets/ThirdParty/ContraUnity/UPSTREAM.md` 登记；对上游文件的每一处修改仍需单独记录。
