---
id: plan-open-source-readiness
domain: windowstrike
type: plan
title: WindowStrike — 开源准备检查表
created: 2026-12-09
updated: 2026-12-09
status: active
---

# WindowStrike — 开源准备检查表

关联文档：

- [README](../../README.md)
- [素材与第三方来源规范](../assets/README.md)
- [Contra-Unity 上游评估](../architecture/upstream-assessment.md)
- [架构说明](../architecture/windowstrike.md)
- [CI 构建与发布](../plans/ci-builds.md)

## 1. 目的与判定

本文用于判断 WindowStrike 是否已经具备公开开源的条件。检查项分四级：

- **P0 阻断**：未完成不得公开仓库或发布公开构建；
- **P1 必须**：公开首版应具备的文档和社区文件；
- **P2 推荐**：影响长期可维护性和贡献体验；
- **P3 运营**：发布节奏、社区运营和后续治理。

完成标准不是“代码能跑”，而是：**一个外部开发者能合法获取、理解、构建、测试并安全运行这个项目。**

## 2. 当前结论

当前状态：**私有仓库不适合直接 public；已准备 clean 公开仓库 `idle-rich/windowstrike-open`**。

已完成：

1. 代码许可证选定 GPL-3.0；
2. Contra 素材取得 KONAMI 授权（被授权方：王杨不劳，2025-01-01–2029-12-31，含开源分发），见 `LICENSE-ASSETS.md`；
3. Odin Inspector 和 ParrelSync 已从公开树移除；
4. 根目录 `LICENSE`、`LICENSE-ASSETS.md`、`NOTICE`、`THIRD_PARTY_NOTICES.md` 已建立；
5. 公开仓库采用 clean 单根提交，不带私有历史；
6. 隐私、安全、构建、平台支持、贡献文档已建立。

仍需跟进：

- DOTween/Mirror 再分发条款复核；
- 文件级 provenance manifest；
- Windows 11 真机验收；
- Mirror 反射耦合的架构清理。

## 3. P0：开源前置门禁

### 3.1 许可证与上游代码

- [x] **LEGAL-01 确定代码许可证**
  - 2026-12-09 选定 GPL-3.0；见 [docs/licensing.md](../licensing.md)、`LICENSE`、`NOTICE`；
  - 保留上游派生代码：按 GPL-3.0 公开发布，保留版权、来源和许可证；
  - 使用 MIT/Apache-2.0：必须 clean-room 重写上游派生代码，不能直接复制；
  - 完成标准：根目录 `LICENSE` 与决策记录一致。
- [ ] **LEGAL-02 完成上游来源清单**
  - 对 `RanZelong/Contra-Unity` 固定提交 `b8a4430c3ea007101971aaf4443c1366ccc33d4a` 建立文件级清单；
  - 记录 source repository、commit、source path、destination path、license、修改摘要；
  - 完成标准：`docs/provenance.md` + 可选 `provenance.json`。
- [x] **LEGAL-03 第三方许可证登记**
  - 登记 Mirror、BouncyCastle、Mono.Cecil、SimpleWeb、Telepathy、KCP 等 `Assets/Mirror` 依赖的许可证；
  - 完成标准：根目录 `THIRD_PARTY_NOTICES.md`。
  - 2026-12-09：已建立基线，新增依赖时需同步更新。- [ ] **LEGAL-04 决定是否保留 Mirror**
  - 单人原型不需要 Mirror；保留则必须登记许可证和网络代码边界，移除则同步清理 372 个文件与 asmdef 引用；
  - 完成标准：`WindowStrike.Runtime.asmdef` 不再无条件引用 Mirror。

### 3.2 素材与商标

- [x] **ASSET-01 确认素材授权或替换**
  - 2026-12-09：Contra 素材取得 KONAMI 授权（被授权方：王杨不劳，2025-01-01–2029-12-31，含开源分发）；
  - 见 [LICENSE-ASSETS.md](../../LICENSE-ASSETS.md)。
- [x] **ASSET-02 确认 Contra 名称/文案的授权使用**
  - 名称、Logo、角色名依据 KONAMI 授权使用；单独复用需自行取得许可。
- [x] **ASSET-03 公开素材方案**
  - 上游素材按 KONAMI 授权；其余第三方素材按各自许可证；见 `THIRD_PARTY_NOTICES.md`。
- [x] **ASSET-04 商标与名称**
  - Contra/KONAMI 名称与标识在授权范围内使用；WindowStrike 为原创项目名。

### 3.3 仓库与安全

- [x] **REPO-01 检查 secret 与个人信息**
  - 不得提交 `.ulf`、token、密码、私钥、证书、`.env`、个人路径；
  - 建议核验：`git ls-files | grep -Ei '\.ulf$|secret|token|credential|\.env$'`；
  - 完成标准：仓库与历史均无敏感信息。
- [x] **REPO-02 决定历史策略**
  - 公开仓库 `idle-rich/windowstrike-open` 使用 clean 单根提交，不带私有历史；
  - 来源说明见 `docs/provenance.md`。
- [x] **REPO-03 清理本地/生成文件**
  - `.DS_Store`、`Temp/`、`Logs/`、`Builds/`、`Library/` 不应进入公开树；
  - 完成标准：`.gitignore` 覆盖，`git status` 干净。
- [x] **SEC-01 编写隐私说明**
  - 说明只读窗口 ID/进程/层级/透明度/矩形，不读标题、文本、截图、文件内容；
  - 说明 macOS Accessibility 权限用途和 Windows 全局按键范围；
  - 完成标准：根目录 `PRIVACY.md`。
- [x] **SEC-02 编写安全策略**
  - 漏洞报告渠道、支持版本、响应预期；
  - 完成标准：根目录 `SECURITY.md`。

### 3.4 平台与支持边界

- [x] **PLAT-01 写清支持矩阵**
  - macOS 已验证；Windows 11 真机验收未完成；多显示器/跨屏不在 P0；
  - 完成标准：README + `docs/platform-support.md`。
- [x] **PLAT-02 写清已知限制**
  - 浏览器/Electron 文本输入检测、macOS 签名/公证、Windows DPI/透明合成、Accessibility 权限；
  - 完成标准：README 的 Known limitations 章节。
- [ ] **PLAT-03 决定发布签名策略**
  - ad-hoc 临时签名 vs Apple Developer ID 公证；Windows 是否签名；
  - 完成标准：`docs/release.md` 说明，发布说明与实际一致。

## 4. P1：公开文档与社区文件

### 4.1 根目录文档

- [ ] **DOC-01 重写 README**
  - 一句话定位、Demo GIF/视频、功能、下载、从源码构建、架构图、隐私、限制、License、Credits；
  - 完成标准：外部读者 5 分钟内知道“是什么、怎么跑、能不能用”。
- [x] **DOC-02 增加构建文档**
  - Unity 2021.3.19f1、依赖、本地构建、Core 测试、CI 构建、Unity license 说明；
  - 完成标准：`docs/building.md`。
- [x] **DOC-03 增加公开架构文档**
  - 分层、桌面窗口采集、平台适配、输入/暂停、测试边界；
  - 完成标准：`docs/architecture.md`，与代码一致。
- [x] **DOC-04 增加平台支持文档**
  - macOS/Windows 功能矩阵、已知缺陷、验收状态；
  - 完成标准：`docs/platform-support.md`。
- [x] **DOC-05 增加 FAQ 与隐私文档**
  - 权限、数据读取、签名、无法启动、多显示器、窗口兼容性；
  - 完成标准：`docs/faq.md` + `PRIVACY.md`。
- [ ] **DOC-06 文档与代码对齐**
  - 已对齐 `GameSessionState`、桌面输入和重试路径；继续核对目标工程结构与实际目录；
  - 完成标准：文档描述与 `Assets/WindowStrike` 实际结构一致。

### 4.2 社区文件

- [x] **COMM-01 贡献指南**
  - Unity 版本、构建/测试步骤、代码风格、素材政策、隐私/安全 review；
  - 完成标准：`CONTRIBUTING.md`。
- [x] **COMM-02 行为准则**
  - 完成标准：`CODE_OF_CONDUCT.md`。
- [x] **COMM-03 Issue/PR 模板**
  - bug、feature、platform、privacy/security 分类；
  - 完成标准：`.github/ISSUE_TEMPLATE/` 与 `.github/pull_request_template.md`。
- [x] **COMM-04 支持与变更记录**
  - 完成标准：`SUPPORT.md`、`CHANGELOG.md`。
- [ ] **COMM-05 演示素材**
  - 真实截图/GIF/短视频；不得包含账号、聊天、文件名、浏览记录或内部参考素材；
  - 完成标准：README 与 `docs/screenshots/` 可展示。

### 4.3 文档结构与语言

- [ ] **DOC-07 拆分内部设计与公开文档**
  - PRD、实施说明、MVP 计划归档到 `docs/design/`；公开文档独立成篇；
  - 完成标准：普通读者不需要读内部决策文档。
- [ ] **DOC-08 英文优先或中英双语**
  - 当前 README/docs 为中文内部风格；公开首版建议英文主文档 + 中文镜像；
  - 完成标准：README 至少提供英文版。
- [x] **DOC-09 fork/CI 说明**
  - fork 没有 `UNITY_*` secrets；说明 Core tests 不需要 Unity license，Unity 构建需自备许可证或本地构建；
  - 完成标准：`docs/building.md` / `CONTRIBUTING.md` 覆盖。

## 5. P2：架构与代码优化

### 5.1 解耦上游

- [ ] **ARCH-01 移除 Mirror**
  - `WindowStrike.Runtime.asmdef` 与 5 个 Simulation 文件仍引用 Mirror；
  - 完成标准：单人构建不依赖 Mirror，网络代码隔离或删除。
- [ ] **ARCH-02 移除未用依赖与资产**
  - Addressables、Cinemachine、Tilemap、第一关地图等非 P0 内容；
  - 完成标准：公开构建只包含运行所需资产。
- [x] **ARCH-03 去掉字符串反射**
  - 5 处 `Contra.Player` 反射改为显式适配器/接口；
  - 完成标准：输入和流程代码不再依赖字符串类型名。

### 5.2 平台与运行时

- [x] **ARCH-04 合并平台重复代码**
  - macOS/Windows overlay、keyboard control、background input 抽 base + key adapter；
  - 完成标准：新增平台只需实现平台适配部分。
- [ ] **ARCH-05 配置化参数**
  - 10Hz 采集、3 敌人上限、20 秒部署、30 秒生存等改为 ScriptableObject/Config；
  - 完成标准：核心规则可调，不重新编译。
- [x] **ARCH-06 实现状态机**
  - 以 `GameSessionState` 派生单局状态并测试转换；暂停、Boss 计时独立于结算状态；
  - 完成标准：状态转换可单测，文档一致。
- [ ] **ARCH-07 健壮性**
  - `DesktopRuntime` 单次异常永久降级模拟器；overlay 每秒强制重设；文本输入检测覆盖不足；
  - 完成标准：重试/退避/诊断/已知限制说明。

### 5.3 测试与构建

- [ ] **TEST-01 扩充测试**
  - 已覆盖局内状态、动作按键、平台规则和本地重试/重开；待补原生暂停与恢复；
  - 完成标准：关键路径有 EditMode/PlayMode 覆盖。
- [ ] **TEST-02 CI 覆盖**
  - 当前只跑 Core tests；可增加 tag/nightly 的 Unity EditMode/PlayMode；
  - 完成标准：PR 测试 + 发布构建分离，成本可控。
- [ ] **BUILD-01 构建可复现**
  - 锁定 Unity 版本、包锁、CI license 说明、本地构建脚本；
  - 完成标准：新机器按文档可构建。
- [ ] **BUILD-02 发布流程**
  - 语义化版本、CHANGELOG、校验和、签名策略、Release notes 模板；
  - 完成标准：`docs/release.md` + 实际 Release 一致。
- [ ] **BUILD-03 仓库卫生**
  - `.editorconfig`、analyzer、生成文件忽略、必要时 LFS；
  - 完成标准：fresh clone 无多余文件，构建产物不入库。

## 6. P3：发布与社区运营

- [ ] **OPS-01 Roadmap 与 good first issues**
- [ ] **OPS-02 Discussions / issue 分类 / 标签**
- [ ] **OPS-03 分支保护与 PR 必需检查**
- [ ] **OPS-04 发布节奏与支持版本策略**
- [ ] **OPS-05 安全/隐私问题处理流程**
- [ ] **OPS-06 贡献者署名与 DCO/CLA 决策**

## 7. 最终 Go / No-Go

公开仓库前必须全部满足：

- [ ] P0 全部完成；
- [ ] 公开树不含任何 `internal-reference` 素材或未授权内容；
- [ ] 根目录存在 `LICENSE`、`NOTICE`、`THIRD_PARTY_NOTICES.md`；
- [ ] README、构建文档、平台支持、隐私、安全、贡献指南齐全；
- [ ] 仓库与历史无 secret/PII；
- [ ] Core tests 通过，构建文档在干净机器上可执行；
- [ ] Windows/macOS 支持状态表述诚实；
- [ ] Release 流程和签名策略与实际产物一致。

只要 P0 有一项未完成，建议保持私有。

## 8. 核验命令

```bash
# 公开树中的 Contra/上游残留
git ls-files | grep -Ei 'contra|魂斗罗' || true
grep -rn "Contra" Assets/WindowStrike --include='*.cs' | head

# Mirror 耦合
grep -rn "Mirror" Assets/WindowStrike --include='*.asmdef' --include='*.cs'

# secret/PII 粗查
git ls-files | grep -Ei '\.ulf$|secret|token|credential|\.env$' || true

# 根目录许可证与社区文件
ls LICENSE NOTICE THIRD_PARTY_NOTICES.md CONTRIBUTING.md SECURITY.md PRIVACY.md

# Core tests
dotnet test Tests/WindowStrike.Core.Tests/WindowStrike.Core.Tests.csproj --configuration Release

# 发布产物
gh release view v1.0.0 -R idle-rich/windowstrike-open
```

## 9. 建议顺序

```text
1. LEGAL / ASSET / SEC 门禁：决定许可证，完成素材替换与来源清单
2. ARCH-01/03：移除 Mirror、替换反射绑定
3. DOC-01~06 + COMM-01~05：公开 README、文档、社区文件
4. TEST/BUILD：补测试、构建与发布文档
5. OPS：分支保护、Roadmap、公开发布
```

## 10. 待决策记录

| 决策 | 选项 | 建议 |
| --- | --- | --- |
| 代码许可证 | GPL-3.0（2026-12-09 已决定） | 见 [docs/licensing.md](../licensing.md) |
| Contra 素材 | KONAMI 授权（被授权方：王杨不劳，2025-01-01–2029-12-31，含开源分发） | 见 LICENSE-ASSETS.md |
| 仓库历史 | 私有整理阶段；公开历史策略待发布前决定 | 当前保留原仓库，不立即公开 |
| 平台范围 | macOS first；Windows preview | 暂无 Windows 11 真机，先 macOS |
| 签名策略 | ad-hoc / Developer ID 公证 | 内部 ad-hoc；公开发布再评估公证 |
| Unity 版本 | 锁定 2021.3.19f1 / 升级 | 先锁定，升级另立计划 |
