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
- [Contra Asset License Notice](../LICENSE-ASSETS.md)
- [素材与第三方来源规范](assets/README.md)
- [Contra-Unity 上游记录](../Assets/ThirdParty/ContraUnity/UPSTREAM.md)
- [开源准备检查表](plans/open-source-readiness.md)

## 1. 目的

记录代码和素材从哪里来、许可证是什么、当前构建范围是什么，避免出现“目录不在
`ThirdParty` 下就当作自有资产”的误判。本文是目录级基线；公开发布前需要补成
文件级清单。

## 2. 构建范围

| Scope | 含义 | 公开 |
| --- | --- | --- |
| `licensed` | 已取得明确授权，按授权分发 | 是 |
| `production-cleared` | 原创或已完成许可证/素材权利审查 | 是 |
| `third-party-runtime` | 第三方运行依赖，按原许可证分发 | 视许可证 |
| `internal-reference` | 历史内部参考，未完成权利审查 | 否 |

当前公开仓库中的 Contra 素材属于 `licensed`（KONAMI 授权），不是
`internal-reference`。

## 3. 当前上游基线

| 字段 | 值 |
| --- | --- |
| 上游仓库 | <https://github.com/RanZelong/Contra-Unity> |
| 固定提交 | `b8a4430c3ea007101971aaf4443c1366ccc33d4a` |
| 提交日期 | `2024-10-11T21:50:07+08:00` |
| 代码许可证 | GPL-3.0；许可证副本在 `Assets/ThirdParty/ContraUnity/LICENSE` |
| 素材许可证 | KONAMI 授权；见 `LICENSE-ASSETS.md` |
| 导入日期 | 2026-08-13 |
| 导入方式 | 完整 Unity 工程快照，保留原路径与 `.meta` GUID |
| 当前仓库 | `idle-rich/windowstrike`（clean 单根提交） |

上游 `Assets/**`、`Packages/**`、`ProjectSettings/**` 整体按快照导入。详细文件
映射和修改记录见
[UPSTREAM.md](../Assets/ThirdParty/ContraUnity/UPSTREAM.md)。

## 4. 目录级清单

| 路径 | 类型 | 许可证 | 当前 Scope | 备注 |
| --- | --- | --- | --- | --- |
| `Assets/Data` | 上游代码 + KONAMI 素材 | GPL-3.0 代码 + KONAMI 素材授权 | `licensed` | 见 `LICENSE-ASSETS.md` |
| `Assets/Scenes` | 上游场景 + KONAMI 素材 | 同上 | `licensed` | 见 `LICENSE-ASSETS.md` |
| `Assets/ThirdParty/ContraUnity` | 上游许可证与说明 | GPL-3.0 | `licensed` | 保留许可证/来源说明 |
| `Assets/Mirror` | 第三方网络库资产包 | Asset Store EULA + 组件 MIT | `third-party-runtime` | 保留 notices，持续核对 EULA |
| `Assets/Plugins/Demigiant` | DOTween | Demigiant DOTween 许可证 | `third-party-runtime` | 保留 readme/license |
| `Assets/Plugins/Sirenix` | Odin Inspector | 商业 Asset Store 许可证 | **已移除** | 不再存在于公开树 |
| `Assets/ParrelSync` | 编辑器多人测试工具 | MIT | **已移除** | 无代码引用 |
| `Assets/WindowStrike` | 本项目适配层 | GPL-3.0 | `production-cleared` | 随代码分发 |
| `Assets/Plugins`（其他） | 第三方插件/二进制 | 逐项核对 | `third-party-runtime` | 补齐 Notice |
| `Packages` | Unity 包 | Unity Companion License / 包条款 | `third-party-runtime` | 按 Unity 条款分发 |
| `ProjectSettings` | 上游工程设置 | 跟随上游 | `production-cleared` | 无素材内容 |
| `Tests` | 本项目 Core 测试 | GPL-3.0 | `production-cleared` | 随代码分发 |
| `docs` | 本项目文档 | GPL-3.0 | `production-cleared` | 随代码分发 |

## 5. 已知上游修改

以下文件在导入后做过修改，代码按 GPL-3.0，素材按 KONAMI 授权：

- `Assets/Data/Script/Game/Player.cs`
- `Assets/Data/Script/Game/GameManager.cs`
- `Assets/Data/Script/UI/TitleUI.cs`
- `Assets/Data/Script/AI/FlyAmmoBox.cs`
- `Assets/Data/Script/Modules/Utility/Flag/FLag.cs`（移除 Odin 编辑
  器 Attribute）
- `ProjectSettings/ProjectVersion.txt`

完整修改摘要见
[UPSTREAM.md](../Assets/ThirdParty/ContraUnity/UPSTREAM.md)。

## 6. 文件级清单

文件级清单位于仓库根目录的 [`provenance.json`](../provenance.json)，由
[`scripts/generate-provenance.sh`](../scripts/generate-provenance.sh) 从
`git ls-files` 生成。每个条目包含：

```text
path
source_repository
source_commit
source_path
license
build_scope
modified
```

维护方式：

```bash
scripts/generate-provenance.sh          # 重新生成 provenance.json
scripts/generate-provenance.sh --check  # 清单缺失或过期时以非零状态退出
```

`generated_at` 使用固定占位值 `2026-12-09`，保证同一文件树重复生成的结果一致；
`--check` 适合在 CI 中确认清单与 `git ls-files` 同步。新增、删除或重命名受版本
控制的文件后，先运行生成脚本更新清单。

## 7. 公开发布门禁

- [x] 公开树不含 `internal-reference` 路径；
- [x] 代码许可证已记录，根目录有 `LICENSE`；
- [x] `THIRD_PARTY_NOTICES.md` 已覆盖所有第三方组件；
- [x] Contra 素材已取得 KONAMI 授权（`LICENSE-ASSETS.md`）；
- [x] Sirenix/ParrelSync 已从公开树移除；
- [ ] DOTween/Mirror 再分发条款复核；
- [ ] 文件级 provenance manifest 已生成并校对。

## 8. 维护规则

- 新增第三方代码或素材时，必须同时更新本文和 `THIRD_PARTY_NOTICES.md`；
- 新增 Contra 素材必须落在 KONAMI 授权范围内，并更新 `LICENSE-ASSETS.md`；
- 修改上游文件时，在 [UPSTREAM.md](../Assets/ThirdParty/ContraUnity/UPSTREAM.md)
  记录源路径、修改摘要和日期。
