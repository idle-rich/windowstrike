---
id: licensing-windowstrike
domain: windowstrike
type: policy
title: WindowStrike — 许可证与素材边界
created: 2026-12-09
updated: 2026-12-09
status: active
---

# WindowStrike — 许可证与素材边界

关联文档：

- [LICENSE](../LICENSE)
- [Contra Asset License Notice](../LICENSE-ASSETS.md)
- [NOTICE](../NOTICE)
- [Third-Party Notices](../THIRD_PARTY_NOTICES.md)
- [上游与第三方来源](provenance.md)
- [开源准备检查表](plans/open-source-readiness.md)

## 1. 决策

2026-12-09：

- **源码采用 GPL-3.0**；当前代码是基于 `RanZelong/Contra-Unity`（GPL-3.0）的派生实现；
- **Contra 素材**依据 KONAMI DIGITAL ENTERTAINMENT CO., LTD. 授予王杨不劳的许可证使用，
  期限 2025-01-01 至 2029-12-31，包含开源分发；
- 公开仓库为 `idle-rich/windowstrike-open`，采用 clean 单根提交；
- 代码与素材采用**分离许可证**：GPL-3.0 只覆盖代码，不覆盖 Contra 素材。

## 2. 覆盖范围

| 内容 | 许可证/状态 | 说明 |
| --- | --- | --- |
| `Assets/WindowStrike` 原创适配层 | GPL-3.0 | 随项目代码分发 |
| `Assets/Data`、`Assets/Scenes` 中的上游派生代码 | GPL-3.0 | 保留上游版权与来源 |
| Contra 名称、角色、敌人、BOSS、地图、UI、音乐、音效 | **KONAMI 授权素材** | 不属于 GPL-3.0；见 `LICENSE-ASSETS.md` |
| `Assets/Mirror` | 组件 MIT；资产包受 Asset Store EULA | 公开树保留，需持续核对 EULA |
| `Assets/Plugins/Demigiant` | Demigiant DOTween 许可证 | 公开树保留，需保留 Notice |
| `Assets/Plugins/Sirenix` | 商业 Asset Store 许可证 | **已从公开树移除** |
| `Assets/ParrelSync` | MIT | **已从公开树移除** |
| `Packages/**` | Unity 包条款 | 由 Unity Package Manager 分发 |

GPL-3.0 只授予**代码**权利，不会自动授予 Contra 素材、商标、音乐或美术权利。
这些素材依据单独的 KONAMI 许可证分发。

## 3. 公开仓库状态

公开仓库：<https://github.com/idle-rich/windowstrike-open>

已完成：

- [x] 代码 GPL-3.0，根目录 `LICENSE`；
- [x] Contra 素材授权说明 `LICENSE-ASSETS.md`；
- [x] 第三方 notices 与目录级 provenance；
- [x] 移除 Odin Inspector 和 ParrelSync；
- [x] clean 单根提交，不带私有历史；
- [x] 隐私、安全、贡献、构建、平台支持文档。

仍需跟进：

- [ ] DOTween / Mirror 的再分发条款复核；
- [ ] 文件级 provenance manifest；
- [ ] Windows 11 真机验收；
- [ ] 公开发布构建的自动化与校验。

## 4. 贡献政策

- 代码贡献按 GPL-3.0 接收；
- 不接受版权不明、付费 Asset Store 或不兼容许可证的代码/素材；
- 新增 Contra 素材必须落在 KONAMI 授权范围内，并更新 `LICENSE-ASSETS.md`；
- 新增第三方依赖必须更新 `THIRD_PARTY_NOTICES.md`；
- 是否采用 DCO/CLA 另行决定。

## 5. 与 clean-room 的关系

如果未来希望代码改用 MIT/Apache-2.0，需要：

1. 对上游派生的 gameplay 代码做 clean-room 重写；
2. 替换全部上游素材；
3. 重新审查第三方依赖；
4. 更新 `LICENSE`、`NOTICE` 和本文。

在此之前，GPL-3.0 是代码的唯一合规许可证。
