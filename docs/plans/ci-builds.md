# macOS / Windows 构建与发布

> **当前发布方式：本机 self-hosted runner + 本地脚本。** GitHub Actions 的 job 在
> 本机 `windowstrike-macos` runner 上执行，直接调用已安装且已激活的 Unity CLI；
> 也可以直接用 `scripts/build-local.sh`。托管 runner 受组织预算限制，未启用。

runner 的安装、启停、移除、注册令牌轮换与安全模型见
[self-hosted runner 文档](../self-hosted-runner.md)。

## 结论

当前流程构建两个版本化试玩包：

- `WindowStrike-<version>-macOS.tar.gz`；
- `WindowStrike-<version>-Windows-x64.zip`。

`build-macos` 和 `build-windows` 都在本机 `windowstrike-macos` runner 上执行；
Windows 包由 Mac 交叉构建。打 `v*` 标签时，workflow 在本机完成构建、macOS
签名、打包、SHA-256 校验和 GitHub Release。发布身份只保存在受信任的构建机，
[签名配置](../building.md#macos-signing-and-updates)不包含私钥，也不包含 Apple 公证；macOS 的真机运行、透明窗口和权限行为仍必须在 Mac 上验收，Windows 原生
窗口、DPI、输入焦点仍必须在 Windows 11 真机验收。

## 上传前的打包检查

本地脚本和 Actions 共用 `scripts/build_player.py`。每个平台在 `/private/tmp` 下的独立目录
导入 Unity 工程，不恢复共享 Library。Windows 只收录运行时文件，排除 Burst 的
`DoNotShip` 目录和调试符号；macOS 清空 tar 的用户和组信息。
上传前逐个检查压缩包成员，包括 DLL 中的构建账户与工作区路径。检查失败时不上传。
运行 `python3 -I scripts/test_build_player.py` 可离线回归这些检查。

## 为什么不能只改 `BuildPlayerOptions.target`

Addressables 的本地路径使用 `EditorUserBuildSettings.activeBuildTarget`。仅向 `BuildPipeline.BuildPlayer` 传目标平台，不会可靠地切换 Addressables 的 Shader 编译平台。此前 macOS 包中出现 `StandaloneWindows64` Shader Bundle、Windows 包中出现 `StandaloneOSX` Bundle，正是由此产生，运行时表现为子弹和爆炸变成紫色方块。

现在有三层保护：

1. CI 和本地批处理必须传 `-buildTarget`；
2. 构建方法会确认活动平台与目标平台一致，否则立即失败；
3. 构建结束后检查包内 Addressables 目录和内置 Shader Bundle，发现串包就拒绝产出。

## 首次启用

在仓库 `Settings > Secrets and variables > Actions` 中配置：

- `UNITY_EMAIL`：Unity 账号邮箱；
- `UNITY_PASSWORD`：Unity ID 密码（Google/Apple 登录的账号需要先在 Unity ID 设置独立密码）；
- Unity Personal：只需 `UNITY_EMAIL` + `UNITY_PASSWORD`，GameCI 会在云端 runner 上在线领取 Personal 席位；
- Unity Pro/Plus：再加 `UNITY_SERIAL`；
- `UNITY_LICENSE`（`.ulf`）：只适合 self-hosted 固定机器或 Enterprise；GitHub 托管 runner 会因机器指纹不匹配而失败。

如果账号开启 2FA，命令行激活可能无法完成二次验证；此时需要临时关闭 2FA，或改用 Pro serial。Unity Personal/Pro 的激活方式按 GameCI 官方 Activation 文档执行。账号密钥只保存在 GitHub Actions Secrets 中，不能提交进仓库。

## 触发和下载

- 手动：GitHub 仓库 `Actions > Build and release desktop packages > Run workflow`；
  - `build_type=release`：默认，生成非 Development 构建；
  - `build_type=development`：生成带 Development 标记的测试包，文件名带 `-dev`，不会创建 Release；
  - `sign_macos=true`：手动构建时强制使用发布者钥匙串中的签名身份；默认 `false` 用临时签名试玩。产物名为 `windowstrike-macOS`；
  - macOS 和 Windows 是独立构建 job，macOS 在封包前完成签名，tag 未配置发布身份时使用临时签名；已配置但签名失败则停止。发布前复验压缩包内签名并在发布说明中注明签名类型；
- 自动：推送 `v*` 标签，例如 `v1.0.0`；
- pull request 和普通 main push 只运行 Core tests，不打包；
- 手动运行只生成 Actions Artifacts，保留 30 天；
- 标签运行还会创建同名的 GitHub Release，附带两个平台包和 `SHA256SUMS.txt`。

普通分支 push 不自动打包，避免反复消耗 Actions 额度。CI 传入 `-windowstrikeRelease` 生成非 Development 的发行构建；不带该参数的本地菜单构建仍保留 Development 标记，方便诊断。

## Core 测试闸门

工作流包含一个不依赖 Unity 许可证的 `Core tests` job：

- 项目：`Tests/WindowStrike.Core.Tests/WindowStrike.Core.Tests.csproj`；
- 直接编译 `WindowStrike.Core` 与 EditMode 测试源码，使用 NUnit 和 `dotnet test`；
- 在 pull request、main push、tag 和手动 dispatch 时运行；
- `build` job 依赖该 job，测试失败时不会产出安装包。

本地运行：

```bash
dotnet test Tests/WindowStrike.Core.Tests/WindowStrike.Core.Tests.csproj
```

Unity Test Runner 仍是 Editor 内的权威 EditMode 运行方式；这个 job 只覆盖不依赖引擎的 Core 规则。

## 本地批处理

macOS：

```bash
/Applications/Unity/Hub/Editor/2021.3.19f1/Unity.app/Contents/MacOS/Unity \
  -batchmode -nographics -quit \
  -projectPath /path/to/windowstrike \
  -buildTarget StandaloneOSX \
  -windowstrikeVersion 1.0.0 \
  -windowstrikeRelease \
  -executeMethod WindowStrike.EditorTools.WindowStrikeBuild.BuildMacPrototype
```

Windows x64：

```bash
/Applications/Unity/Hub/Editor/2021.3.19f1/Unity.app/Contents/MacOS/Unity \
  -batchmode -nographics -quit \
  -projectPath /path/to/windowstrike \
  -buildTarget StandaloneWindows64 \
  -windowstrikeVersion 1.0.0 \
  -windowstrikeRelease \
  -executeMethod WindowStrike.EditorTools.WindowStrikeBuild.BuildWindowsPrototype
```

本机 Unity 必须安装对应 Build Support。macOS 开发机可以交叉生成 Windows Player，但不能替代 Windows 11 真机验收。
