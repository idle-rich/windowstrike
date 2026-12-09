---
id: provenance-windowstrike
domain: windowstrike
type: provenance
title: WindowStrike — 上游与第三方来源
created: 2026-12-09
updated: 2026-12-09
status: active
---

# WindowStrike — 上游与第三方来源

关联文档：

- [Third-Party Notices](../THIRD_PARTY_NOTICES.md)
- [素材与第三方来源规范](assets/README.md)
- [Contra-Unity 上游记录](../Assets/ThirdParty/ContraUnity/UPSTREAM.md)
- [开源准备检查表](plans/open-source-readiness.md)

## 1. 目的

记录代码和素材从哪里来、许可证是什么、当前构建范围是什么，避免出现“目录不在
`ThirdParty` 下就当作自有资产”的误判。本文是目录级基线；公开发布前需要补成
文件级清单。

## 2. 构建范围

| Scope | 含义 | 允许公开 |
| --- | --- | --- |
| `internal-reference` | 内部学习/原型，未完成许可证与素材权利审查 | 否 |
| `production-cleared` | 已完成许可证与素材权利审查 | 是 |
| `third-party-runtime` | 第三方运行依赖，按原许可证分发 | 视许可证 |

只要一项是 `internal-reference`，公开仓库和公开构建都必须排除它。

## 3. 当前上游基线

| 字段 | 值 |
| --- | --- |
| 上游仓库 | <https://github.com/RanZelong/Contra-Unity> |
| 固定提交 | `b8a4430c3ea007101971aaf4443c1366ccc33d4a` |
| 提交日期 | `2024-10-11T21:50:07+08:00` |
| 声明的许可证 | GPL-3.0；许可证副本在 `Assets/ThirdParty/ContraUnity/LICENSE` |
| 导入日期 | 2026-08-13 |
| 导入方式 | 完整 Unity 工程快照，保留原路径与 `.meta` GUID |
| 当前范围 | `internal-reference` |

上游 `Assets/**`、`Packages/**`、`ProjectSettings/**` 整体按快照导入。详细文件
映射和修改记录见
[UPSTREAM.md](../Assets/ThirdParty/ContraUnity/UPSTREAM.md)。

## 4. 目录级清单

| 路径 | 类型 | 许可证 | 当前 Scope | 公开前动作 |
| --- | --- | --- | --- | --- |
| `Assets/Data` | 上游代码 + 美术/音频 | 上游声明 GPL-3.0；第三方素材权利未清 | `internal-reference` | 替换/授权，或 clean-room 重写 |
| `Assets/Scenes` | 上游场景 | 同上 | `internal-reference` | 替换/重做 |
| `Assets/ThirdParty/ContraUnity` | 上游许可证与说明 | GPL-3.0 | `internal-reference` | 保留许可证/来源说明 |
| `Assets/Mirror` | 第三方网络库资产包 | Asset Store EULA + 组件 MIT | `internal-reference` / `third-party-runtime` | 优先移除；保留则核对 EULA |
| `Assets/Plugins/Sirenix` | Odin Inspector | 商业 Asset Store 许可证 | `internal-reference` | **必须移除或要求用户自备授权** |
| `Assets/Plugins/Demigiant` | DOTween | Demigiant DOTween 许可证 | `internal-reference` | 核对再分发条款 |
| `Assets/ParrelSync` | 编辑器多人测试工具 | MIT | `third-party-runtime` | 可移除，保留则加 Notice |
| `Assets/WindowStrike` | 本项目适配层 | 待定（取决于许可证决策） | `pending` | 许可证决策后标记 |
| `Assets/Plugins`（其他） | 第三方插件/二进制 | 待逐项核对 | `pending` | 补齐 Notice |
| `Packages` | Unity 包 | Unity Companion License / 包条款 | `third-party-runtime` | 按 Unity 条款分发 |
| `ProjectSettings` | 上游工程设置 | 跟随上游 | `internal-reference` | 公开前确认 |
| `Tests` | 本项目 Core 测试 | 待定 | `pending` | 许可证决策后标记 |
| `docs` | 本项目文档 | 待定 | `pending` | 许可证决策后标记 |

## 5. 已知上游修改

以下文件在导入后做过修改，仍属于 `internal-reference`：

- `Assets/Data/Script/Game/Player.cs`
- `Assets/Data/Script/Game/GameManager.cs`
- `Assets/Data/Script/UI/TitleUI.cs`
- `Assets/Data/Script/AI/FlyAmmoBox.cs`
- `ProjectSettings/ProjectVersion.txt`

完整修改摘要见
[UPSTREAM.md](../Assets/ThirdParty/ContraUnity/UPSTREAM.md)。

## 6. 文件级清单（待完成）

当前只做到目录级。公开发布前需要生成文件级 manifest，至少包含：

```text
path
source_repository
source_commit
source_path
license
build_scope
modified
```

建议输出 `provenance.json`，由脚本从 `git ls-files` 生成并人工校对。不要在没有
法务/素材审查的情况下把 `Assets/Data`、`Assets/Scenes` 标记为
`production-cleared`。

## 7. 公开发布门禁

- [ ] 公开树与公开构建不含任何 `internal-reference` 路径；
- [ ] 许可证决策已记录，根目录有 `LICENSE`；
- [ ] `THIRD_PARTY_NOTICES.md` 已覆盖所有第三方组件；
- [ ] Contra 素材已替换或取得明确授权；
- [ ] Sirenix、DOTween、Mirror 的再分发问题已处理；
- [ ] 文件级 provenance manifest 已生成并校对。

## 8. 维护规则

- 新增第三方代码或素材时，必须同时更新本文和 `THIRD_PARTY_NOTICES.md`；
- 修改上游文件时，在 [UPSTREAM.md](../Assets/ThirdParty/ContraUnity/UPSTREAM.md)
  记录源路径、修改摘要和日期；
- 构建脚本或 CI 若新增合规检查，应把 `internal-reference` 作为失败条件。
