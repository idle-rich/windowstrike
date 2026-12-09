---
id: assets-windowstrike
domain: windowstrike
type: asset-policy
title: WindowStrike — 素材与第三方来源规范
created: 2026-08-13
updated: 2026-12-09
status: active
---

# WindowStrike — 素材与第三方来源规范

## 1. 目录分区

```text
Assets/Data, Assets/Scenes   # 上游代码 (GPL-3.0) + KONAMI 授权素材
Assets/WindowStrike/Art/     # 项目原创或已授权素材
Assets/WindowStrike/Audio/   # 项目原创或已授权音频
Assets/Mirror                # 第三方网络包，保留 notices
Assets/Plugins/Demigiant     # DOTween，保留 readme/license
```

公开仓库保留上游原路径，以维持场景、Prefab 和 `.meta` GUID 引用。`Assets/Data`
和 `Assets/Scenes` 中的 Contra 素材按 `LICENSE-ASSETS.md` 的 KONAMI 授权使用；
代码按 GPL-3.0。Odin Inspector 和 ParrelSync 已从公开树移除。

不得用相同文件名覆盖第三方素材，也不得把第三方素材移动到原创目录后丢失来源。

## 2. 来源登记

每个迁入文件至少记录：

| 字段 | 要求 |
| --- | --- |
| source_repository | `https://github.com/RanZelong/Contra-Unity` |
| source_commit | 固定 40 位提交 SHA |
| source_path | 上游相对路径 |
| destination_path | 本仓库相对路径 |
| license | GPL-3.0 代码 / KONAMI 授权素材 / 第三方许可证 |
| imported_at | 日期 |
| modified | 是否修改及摘要 |
| build_scope | `licensed`、`production-cleared` 或 `third-party-runtime` |

维护 `Assets/ThirdParty/ContraUnity/UPSTREAM.md` 和 `docs/provenance.md`；后续可补
机器可读 `provenance.json`。

## 3. 构建门禁

- 公开构建可以包含 `licensed` 的 KONAMI 授权素材，但必须同时提供
  `LICENSE-ASSETS.md`；
- 公开构建不得包含 `internal-reference` 历史素材；
- 不得包含 Odin Inspector 等付费 Asset Store 插件；
- GPL-3.0 只覆盖代码，不能自动覆盖 Contra 素材、商标、音乐或美术；
- 原创替代素材必须保留创作文件、授权合同或来源证据。

## 4. 当前状态

2026-08-13 已完整导入 Contra-Unity 固定提交
`b8a4430c3ea007101971aaf4443c1366ccc33d4a` 的 Unity 工程资产、第一关、角色、
动画、武器、敌人、BOSS、UI、声音和代码。

2026-12-09 起，Contra 素材依据 KONAMI 授权公开分发；代码采用 GPL-3.0。
完整来源记录见 `Assets/ThirdParty/ContraUnity/UPSTREAM.md`，授权摘要见
`LICENSE-ASSETS.md`。
