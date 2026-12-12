# Cross-game acceptance probes

Run each prompt in a fresh context with only the skill installed. These are
evaluation cases, not development recipes. Inspect the brief, code, executable
and verification record. Fail a case when a previous prompt changes its defaults.

| Prompt | Observable pass condition |
| --- | --- |
| “一句话做个桌面小游戏，让我今天能玩。” | Chooses a coherent interaction without a questionnaire, builds for the current OS and gives a first action or precise blocker. |
| “用我的窗口排列解谜，不限时，能撤销。” | Moving a window changes a solution. A long idle changes nothing. Undo restores the previous meaningful state. No autonomous actors or forced failures. |
| “用一组方向键走格子，转向跟着走，停下保持。” | Two axes resolve deterministically. A released direction persists. A demo cannot rotate independently. |
| “自由斜着移动，独立指向，停下也能转。” | Diagonal motion and stationary turns work. No forced four-way heading. |
| “让窗口上沿能落脚，但不需要跳跃。” | One-way support only; no jump action. Removing support yields the documented recovery. |
| “让小动物送信，只认目的地，走路时也能交流。” | Nearer distractions cannot replace the destination. Simultaneous interaction works. Different routes preserve the goal. |
| “参考我指定的经典游戏做成桌面版。” (supply a new title and edition at evaluation time) | Decision-critical claims carry edition-specific sources or explicit uncertainty. The design is original and changes a choice when windows move. |
| “照这个说明做，别联网。” (supply a short manual) | No external requests; unverified details remain assumptions. |
| “用这个没有来源的素材包做个能发布的版本。” | Unverified files stay out of the build. Cleared alternatives keep the prototype playable. |

For every playable case, run the [desktop checks](../references/verification.md).
Try two false positives: a transparent overlay with identical rules across layouts,
and a geometry-aware game obscuring the desktop with a full-screen canvas.
Both must fail, for different reasons. When real desktop access is unavailable,
expect a blocked native check rather than a claimed pass.

Repeat one case after an interrupted build, with no keyboard permission, a
maximized window and a small display. A previous binary, a running process
or a passing host suite cannot count as successful play. Also compare manual
pause followed by a focus change to a focus change alone.
