---
id: plan-windowstrike-mvp
domain: windowstrike
type: plan
title: WindowStrike — MVP 计划
created: 2026-08-13
updated: 2026-08-14
status: active
---

# WindowStrike — MVP 计划

关联文档：

- [PRD](../features/prd-windowstrike.md)
- [实施说明](../features/imp-windowstrike.md)
- [架构](../architecture/windowstrike.md)

## 阶段

| 阶段 | 目标 | 完成条件 |
| --- | --- | --- |
| R0 文档基线（完成） | 冻结 P0 规则、架构和权利边界 | 文档评审通过，本地 Git 初始化 |
| R0.5 Mac 模拟器（完成） | Unity工程、平台抽象、模拟窗口与纯规则测试 | Mac Editor 可拖动模拟窗口，核心规则测试通过 |
| R1A macOS Desktop PoC（完成） | 真实窗口枚举、透明置顶覆盖层、鼠标穿透 | 当前 Mac 上动态窗口可成为平台，桌面保持可操作 |
| R1B Windows Desktop PoC | Win32/DWM、窗口变化、后台动作输入 | Windows 三项开发门禁全部通过 |
| R2 Platform PoC（可玩基线完成） | 顶边碰撞、不跟随、安全高度、3 敌人上限 | 继续补 100 次窗口变换稳定性验收 |
| R3 Combat Slice（完成） | 玩家、移动敌人、固定敌人与补给 | 形成 2 分钟可玩循环 |
| R4 Complete Run（完成） | 半屏触发、30 秒、BOSS、死亡重开、结算 | 完整单局可重复运行 |
| R5 Internal Demo | 素材、音效、性能、真机验收 | 10 局稳定，只交付内部构建 |

## Mac 首轮任务

1. 建立 Unity 工程与 `Core / Runtime / Tests` 程序集；
2. 用统一契约隔离模拟窗口与未来 Win32 窗口；
3. 实现可拖动、缩放、关闭的模拟桌面窗口；
4. 完成平台注册、顶部安全距离和 3 敌人承载规则；
5. 建立 EditMode 测试；
6. Unity Editor 安装后导入并执行测试；
7. 接入占位角色，验证窗口移动时角色保持屏幕坐标并自动下落。

以上任务已完成，并追加了真实 CoreGraphics 窗口源、同一 Space 的原生透明覆盖层、默认鼠标穿透、`F8` 模拟器回退和 `F9` 穿透诊断开关。macOS 普通失焦、桌面点击和窗口操作不暂停；只有 Accessibility 确认焦点位于可编辑文本控件时才完整暂停战斗、隐藏全部游戏画面并只显示右侧小型继续控件。桌面战场期间 Dock 图标隐藏，动作层只处理 `W/A/S/D/J/K` 六键。窗口顶边按前后层级剔除遮挡区间，并在 Retina 环境统一映射桌面逻辑点与 Unity 渲染像素。尚待处理的是复杂透明窗口、多显示器和长期稳定性矩阵。

## Windows 首轮任务

1. 实现透明、置顶和鼠标穿透；
2. 枚举真实窗口并绘制顶边调试线；
3. WinEvent 更新同一套 Platform Registry；
4. 验证 Raw Input/手柄后台动作；
5. 完成三项开发门禁，给出继续/停止完整内容开发的结论。

## 暂停条件

任何一项发生时暂停内容开发：

- 透明覆盖层在主流 Windows/GPU 上不稳定；
- 真实窗口无法在 100ms 内可靠更新；
- 后台输入只能通过采集文本的高风险方式实现；
- Actor 无法避免被动态边缘携带、夹死或穿透抖动；
- 上游代码/素材范围无法被隔离和追踪。
