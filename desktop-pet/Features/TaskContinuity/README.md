# 待续事项 / Unfinished tasks

在「设置 → 主动陪伴」开启陪伴、前台应用观察和需要的场景，再到「设置 → 待续事项」开启提醒。浏览器、编辑器等多用途应用需要在「主动陪伴」允许读取窗口标题，桌宠才能识别具体页面或项目。可单独使用这项功能，无需开启屏幕理解。

1. 在目标应用停留片刻，再打开桌宠聊天。可以自然地说“这两篇论文还没比较完”，也可以明确说“下次提醒我继续比较这两篇论文”。桌宠根据刚才的场景，保存你提到的具体事项。
2. 之后回到同一场景、暂停输入时，桌宠可以询问是否继续。桌宠遵守已有的应用排除、全屏安静、提醒间隔和聊天优先设置。使用 Ollama 时需要当前所选模型已加载。
3. 在收到提醒的对话中回复“下次再提”，本次访问就会安静下来，下次回到该场景可以再问。「别再提醒」会持续关闭这一项的提醒。「已经完成了」会将其标为完成。在「设置 → 待续事项」可逐项恢复提醒或删除记录。

「从屏幕理解中记住明确的个人待办」是独立开关，默认关闭。要使用它，同时开启「屏幕理解 → 窗口文字」。桌宠只在原有读屏中发现“我的待办”等个人清单下明确标为未完成的一项、核对到实际文字且确实发言时，才保存改述。示例文章、无法读到文字的截图和静默观察都会跳过。无需为此额外截屏。

事项按聊天服务和角色隔离，跨重启保留。可识别的游戏按应用匹配，多用途应用按应用与具体窗口标题匹配。支持的编辑器标题含工作区时，可以在同一工作区的文件之间续接。返回时发送给所选模型的是单项简述，使用 API 可能产生费用。

本模块在独立的本地 SQLite 数据库中保存加密的事项简述、应用、场景指纹、提醒状态和时间。窗口标题仅用于本地计算场景指纹，截图及窗口原文不写入事项库。已显示的提醒沿用现有聊天记录与共享记忆设置。“删除事项”仅移除所选的待续记录；聊天和共享记忆分别在各自的界面管理。

## English

Enable Proactive companion, foreground app observation, and the relevant contexts in Settings. Then turn on reminders under **Settings → Unfinished tasks**. For browsers and editors, also allow **Window titles** in Proactive companion so the pet can recognize the page or workspace. Screen understanding is optional.

1. Spend a moment in the relevant app, then open pet chat. Say “I still need to compare these two papers” or “Next time, remind me to compare these two papers.” The pet links a concrete unfinished task to the recent scene.
2. When you return and pause typing, the pet can ask if you want to continue. App exclusions, full-screen quiet, and foreground chat priority still apply. With Ollama, the selected model must already be loaded.
3. Reply “Next time” in the conversation where the reminder appeared to defer it until a later visit. “Don’t remind me again” mutes that task across restarts. “Done” marks it complete. **Settings → Unfinished tasks** lets you resume reminders for an item or delete it.

**Remember explicit to-dos from my on-screen task lists** is a separate opt-in that also requires **Screen understanding → Visible text**. During an existing analysis, the pet can save a paraphrased open item from a personal list such as **My tasks** after verifying its visible row and showing a remark. Examples, image-only captures, and silent observations are skipped. This adds no extra captures or model calls.

Tasks are scoped to the selected chat service and pet character. Recognized games match by app. Other apps match by window context, including the workspace in supported editor title formats. For a reminder the pet sends the relevant task summary to the selected model. API charges may apply.

The independent local SQLite store holds encrypted task summaries, application names, scene fingerprints, reminder state, and times. The feature derives scene fingerprints locally and does not save raw window titles or screenshots in its task store. Displayed reminders follow the existing chat and shared-memory settings. Deleting a task removes that reminder record. Chat history and shared memories have their own controls.

## 开发 / Development

The feature extends the existing companion observation and presentation pipeline. Its chat adapter, scene matching, storage, and settings live in this directory. Build with `-p:EnableTaskContinuity=false` to omit it. Its isolated diagnostics are `--task-continuity-test` and `--task-continuity-ui-test`.
