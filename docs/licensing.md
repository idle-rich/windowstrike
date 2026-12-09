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
- [NOTICE](../NOTICE)
- [Third-Party Notices](../THIRD_PARTY_NOTICES.md)
- [上游与第三方来源](provenance.md)
- [开源准备检查表](plans/open-source-readiness.md)

## 1. 决策

2026-12-09：项目代码采用 **GPL-3.0**。原因是当前代码是基于
`RanZelong/Contra-Unity`（GPL-3.0）的派生实现；在不做 clean-room 重写的前提下，
公开分发必须遵守 GPL-3.0。

仓库当前仍为私有，按开源项目结构整理；本决策不代表已经公开发布。

## 2. 覆盖范围

| 内容 | 许可证/状态 | 说明 |
| --- | --- | --- |
| `Assets/WindowStrike` 原创适配层 | GPL-3.0 | 随项目代码分发 |
| `Assets/Data`、`Assets/Scenes` 中的上游派生代码 | GPL-3.0 | 保留上游版权与来源 |
| Contra 名称、角色、敌人、BOSS、地图、UI、音乐、音效 | **不属于代码许可证** | 第三方权利未清，`internal-reference` |
| `Assets/Mirror` | 组件 MIT；资产包受 Asset Store EULA | 公开前优先移除或核对 EULA |
| `Assets/Plugins/Sirenix` | 商业 Asset Store 许可证 | **不可再分发**，公开前移除 |
| `Assets/Plugins/Demigiant` | Demigiant DOTween 许可证 | 公开前核对再分发条款 |
| `Assets/ParrelSync` | MIT | 保留则附 Notice |
| `Packages/**` | Unity 包条款 | 由 Unity Package Manager 分发 |

GPL-3.0 只授予**代码**权利，不会自动授予 Contra 素材、商标、音乐或美术的公开
分发权。素材问题必须单独解决。

## 3. 公开版发布门禁

在把仓库或构建公开之前，必须全部满足：

- [ ] 移除或替换所有 `internal-reference` 素材；
- [ ] 移除 Sirenix Odin Inspector；
- [ ] 解决 DOTween 再分发问题；
- [ ] 移除 Mirror 或核对 Asset Store EULA；
- [ ] 保留 `LICENSE`、`NOTICE`、`THIRD_PARTY_NOTICES.md`；
- [ ] 完成文件级 provenance manifest；
- [ ] 确认构建产物不含未授权素材；
- [ ] 记录公开历史策略（完整历史或干净根提交）。

## 4. 贡献政策

- 代码贡献按 GPL-3.0 接收；
- 不接受版权不明、付费 Asset Store 或不兼容许可证的代码/素材；
- 贡献者需确认其提交可以在 GPL-3.0 下分发；
- 是否采用 DCO/CLA 在公开发布前另行决定。

## 5. 与 clean-room 的关系

如果未来希望改用 MIT/Apache-2.0，需要：

1. 对上游派生的 gameplay 代码做 clean-room 重写；
2. 替换全部上游素材；
3. 重新审查第三方依赖；
4. 更新 `LICENSE`、`NOTICE` 和本文。

在此之前，GPL-3.0 是代码的唯一合规许可证。
