# Optional features / 可选功能模块

桌宠的主动陪伴按层组织，由 `OptionalPetFeatures` 注册生命周期和设置页。
功能代码、独立设置、诊断和平台适配保留在各自目录。聊天组件负责将已显示的发言和一句事件概述写入当前对话，供用户继续追问。

| 模块 | 范围 | 运行时默认 | 构建开关 |
| --- | --- | --- | --- |
| [PetGrowth](PetGrowth/README.md) | 独立角色存档、商店与收藏、小游戏、生活动画、角色房间、串门、聊天照料和可选托管 | 关闭，可单独运行 | `EnablePetGrowth` |
| [WorkCompanion](WorkCompanion/README.md) | 第一层：前台应用、可选标题、活跃时长、场景开关和回应优先级 | 关闭 | `EnableWorkCompanion` |
| [ScreenUnderstanding](ScreenUnderstanding/README.md) | 第二层：按需读取当前窗口文字/截图，以及独立的应用分类记忆 | 关闭，需要第一层开启 | `EnableScreenUnderstanding` |
| [TaskContinuity](TaskContinuity/README.md) | 第三层：记住未完成的事项，回到同一场景时询问是否继续，保存推迟或静音的选择 | 关闭，需要第一层开启；从屏幕识别待办另行开启 | `EnableTaskContinuity` |

1.51.0 在「养成 → 房间」加入九间昼夜房间、六种生活动画预览和双人串门。1.50.0 的小游戏和成长奖励仍在「养成 → 互动」。这些功能均在本机运行。兼容第 1–3 版存档和备份，按角色在下次保存时升级到第 4 版。

第一层的观察器本身不读取正文或截图。第二层通过 `IWorkContextExtension` 扩展它，
复用稳定窗口、输入暂停、排除应用、全屏安静、模型调度和过期结果检查。
原始窗口内容只在第二层流转，不加入 `WorkObservation`、聊天历史或共享记忆库。
第二层仅允许把经过校验的应用身份与分类写入自己的记忆文件，不是通用长期工作记忆。

各模块默认参与构建，运行时由各自设置控制。构建时可以排除：

```powershell
dotnet build -p:EnableScreenUnderstanding=false
dotnet build -p:EnableTaskContinuity=false
dotnet build -p:EnableWorkCompanion=false
dotnet build -p:EnablePetGrowth=false
```

屏幕理解和待续事项可分别排除。关闭第一层会移除依赖它的两个模块。角色养成与这三层互相独立。
相同参数适用于 `dotnet publish`。排除的模块不会加载其设置或记忆文件；本机已有数据不会被自动删除。
诊断入口、模块约束和合成测试见各目录说明。

The optional modules are composed through `OptionalPetFeatures`. Pet care runs independently
of all three companion layers. You can omit it with `-p:EnablePetGrowth=false`.
In 1.51.0, **Care → Room** adds nine rooms with day and night lighting, six daily animation previews and visits between pets. The games and rewards introduced in 1.50.0 remain under **Care → Play**. These features run locally. Versions 1–3 of care saves and backups are supported. Each pet upgrades to version 4 on its next save.

Layer one owns lightweight
foreground/activity observations and reaction scheduling; it does not capture content itself.
Layer two adds opt-in current-window text/images and a separate, bounded app-category store through
`IWorkContextExtension`. After a bubble appears, the current pet chat saves the remark and a brief account of
what happened for follow-up. Layer three stores unfinished tasks in its own local database and can
ask about a task on a later visit. Each feature is opt-in. Disabling the layer-one build flag excludes all three.
