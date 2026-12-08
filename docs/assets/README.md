---
id: assets-windowstrike
domain: windowstrike
type: asset-policy
title: WindowStrike — 素材与第三方来源规范
created: 2026-08-13
updated: 2026-08-13
status: active
---

# WindowStrike — 素材与第三方来源规范

## 1. 目录分区

```text
Assets/ThirdParty/ContraUnity/InternalReferenceAssets/  # 内部参考，禁止公开构建
Assets/WindowStrike/Art/                                # 项目原创或已授权素材
Assets/WindowStrike/Audio/                              # 项目原创或已授权音频
```

当前为了保持上游场景和 Prefab 的 GUID 引用，完整快照仍保留在上游原路径：`Assets/Data`、`Assets/Scenes`、`Assets/Mirror`、`Assets/Plugins` 等。它们整体视为 `internal-reference`，不得因目录不在 `ThirdParty` 下而误判为自有资产。

不得用相同文件名覆盖第三方素材，也不得把第三方素材移动到原创目录后丢失来源。

## 2. 来源登记

每个迁入文件至少记录：

| 字段 | 要求 |
| --- | --- |
| source_repository | `https://github.com/RanZelong/Contra-Unity` |
| source_commit | 固定 40 位提交 SHA |
| source_path | 上游相对路径 |
| destination_path | 本仓库相对路径 |
| license | 上游声明及文件特有许可证 |
| imported_at | 日期 |
| modified | 是否修改及摘要 |
| build_scope | `internal-reference` 或 `production-cleared` |

建议维护 `Assets/ThirdParty/ContraUnity/UPSTREAM.md` 和机器可读 `provenance.json`。

## 3. 构建门禁

- 默认内部构建可以包含 `internal-reference`；
- 任何公开/外部分发构建必须拒绝包含 `internal-reference` 标签的资源；
- Logo、人物、敌人、BOSS、地图、音乐、音效不能因为代码仓声明 GPL 就自动标记为可发行；
- 原创替代素材必须保留创作文件、授权合同或来源证据。

## 4. 当前状态

2026-08-13 已完整导入 Contra-Unity 固定提交 `b8a4430c3ea007101971aaf4443c1366ccc33d4a` 的 Unity 工程资产、第一关、角色、动画、武器、敌人、BOSS、UI、声音和代码。完整来源记录见 `Assets/ThirdParty/ContraUnity/UPSTREAM.md`；全部保持 `internal-reference`，仅供本地内部学习。
