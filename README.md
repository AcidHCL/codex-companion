# Codex Companion · 蓝色大肥鱼 1.51.0

**简体中文** | [English](README.en.md)

让 AI 角色住在 Windows 桌面上：换皮肤、走动、和窗口互动，陪你聊天，也能在工作完成时提醒你。

Codex Companion 将桌宠动画、**Ollama / API 聊天**、**Codex 任务看板**和**本地语音**放在一起。连接功能可以按需启用；不连接 Codex 或模型，也能使用桌宠与本地动画。

当前应用界面仍显示 **AI Pet**，启动文件为 `DesktopPet.exe`。

| 功能 | 已支持 |
| --- | --- |
| 角色与动画 | 9 个角色均有 48 FPS 待机、工作与生气动画，可单独换回旧版生气或使用整套经典动画。DeepSeek 另有 24 FPS 重绘版 |
| 桌面互动 | 拖拽、行走、下落与落地、窗口支撑、跳跃和攀爬 |
| 角色养成 | 每位角色都有独立存档、专属小游戏和可切换昼夜的房间。可以邀请另一位角色来喝茶、玩耍或听故事 |
| 对话与识图 | Ollama 或 OpenAI 兼容 API、模型切换、流式回答、图片拖入或粘贴 |
| 记录与记忆 | 本地会话历史、切换对话、跨对话共享记忆、可选联网搜索与网页阅读 |
| 语音 | 本地语音输入、9 角色独立选声音、音色工坊生成 / 试听 / 命名保存、音色库切换 / 重命名 / 删除、流式播放与模型加载控制 |
| 工作看板 | Codex 额度和任务、可选消息读取，Codex / Dot / 全部筛选 |
| 设置与模型 | 独立设置页，桌宠互动与声音集中管理；与聊天双向同步选模、手动加载 / 卸载、显存分色 |
| 中英文切换 | 界面、内置提示词和跟随软件语言的语音同步切换；设置页提供一键重启 |

**当前仓库提供源码与资源，需要自行构建，不包含现成的 EXE / DLL、Python 环境或模型权重。**

**设置入口：** 右键桌宠点击“设置”，或从工作看板、角色换装及托盘打开。左侧“桌宠与互动”管理显示、行走、行为、音乐与表演；“模型与语音”管理聊天/语音模型、显存、角色声音和音色工坊。换装页专注角色选择与资源导入，看板专注 Codex 工作进展。原有偏好与音色继续保留；模型状态只在对应设置页可见时刷新。

**表演入口：** 在“桌宠与互动 → 表演与情绪”选择“唱 Let Me Go”“保持 Q 弹 · 邦友的酒”或其他表情舞蹈，统一播放、停止。“音乐与唱歌”仅控制音乐开关与音量。

## 角色养成与串门

右键桌宠，选 **养成 → 开启养成**。也可以从 **设置 → 角色养成** 进入。养成默认关闭，基本玩法离线可用。

**试试让小 DeepSeek 招待 GPT。** 在左上角选择 DeepSeek，打开 **房间**，选 GPT，点 **茶会**。两人会走到一起碰杯，还会聊起布丁和炒米茶。聊完可以选 **一起玩** 或 **讲故事**，点 **送客** 就能换一位朋友。

![小 DeepSeek 吃饭，随后邀请 GPT 来鲸湾小食堂喝茶](docs/previews/deepseek-gpt-tea.png)

| 想做什么 | 怎么玩 |
| --- | --- |
| 攒金币、买东西 | 出场角色每工作 5 分钟获得 10 金币和 1 点熟练度。没连接 Codex 也能点 **一起专注 25 分钟**。在 **商店** 买餐点、送心愿礼物，到 **装备** 选用玩具、寝具和工具 |
| 看生活动画 | **房间** 里能预览用餐、喝水、小睡、玩耍、工作和收礼。预览不消耗物品，也不计工时。切换 **夜景**，看看收藏架上已经摆了什么 |
| 玩专属小游戏 | 在 **互动** 帮 DeepSeek 凑饭团、替 Claude 找错字，或陪 Qwen 下棋。新存档可免费试玩，专长 3 级开放随机题与通关奖励 |
| 在聊天里照料 | 发送 `/养成` 查看示例。试着说“给你买饭”，核对角色、价格和余额后点 **确认**。模型表达和免费托管可分别开启 |

每位角色的金币、背包、好感和进度独立保存。查看其他房间不会切换桌面角色。串门免费，只有房主记录互动次数。双人台词使用本地剧本，无需调用模型。

[九间房预览](desktop-pet/Features/PetGrowth/rooms.png) · [双人互动](desktop-pet/Features/PetGrowth/visits.png) · [物品图鉴](desktop-pet/Features/PetGrowth/catalog.zh-CN.png) · [解锁条件与存档说明](desktop-pet/Features/PetGrowth/README.md)

## 更新日志

- **1.51.0 · 房间与串门**　新增九间主题房间、六种生活动画和三种双人互动。支持读取第 1–3 版养成存档，各角色下次保存时升级至第 4 版。若打算回退，请先用旧版按角色备份。
- **1.50.0 · 专属小游戏**　九位角色各有一种玩法，随专长和好感解锁摆件、称号和专属称呼。
- **1.47–1.49 · 角色养成**　加入独立存档、工作收入、日常需求、商店、装备、心愿和收藏，支持聊天照料与可选托管。

- **1.46.1 · 生气表情。** 快速连点三次，九个角色会各自生气约 3.5 秒，然后恢复待机或工作。在「场景动画」里选择当前角色的「仅生气用旧版」，点击「使用选中动画包」，即可保留 48 FPS 待机与工作，只换回原来的生气表情。
- **1.46.0 · 待机与工作。** 九个角色各有两个新的透明动画。DeepSeek 敲笔记本键盘，Claude 比对卡片，Qwen 用扇尖指棋。选择角色后会按空闲或工作状态自动播放。在「场景动画」中选择同角色的「经典动画」即可回档。
- **1.45.0 · 九个角色都有自己的动作和台词。** 七个新增动画角色会按各自的人设工作、移动和回应点击。Claude 比对卡片，Kimi 转动棱镜，两人的工作动画均保留头部动作。
- **1.44.0 · 待续事项。** 开启提醒后，回到相关场景时桌宠可以问你要不要继续未完成的事。你可以回复“下次再提”“别再提醒”或“已经完成了”。

- **1.43.0 · 鼠标互动也能接着聊**　连接模型并开启「LLM 行为模式」后，桌宠回应点击、拎起或落地时，当前对话会保存一句经过和它的原话。开启自动共享记忆后，模型也可以记住有趣的互动。
- **1.42.1 · 主动陪伴触发修复**　屏幕理解可读取控件较多的窗口。聊天框留在后台时，桌宠可以继续陪伴。若读屏失败，恰好到期的应用切换或休息提醒仍可根据应用活动触发。可在「设置 → 主动陪伴 → 最近陪伴记录」查看跳过原因。
- **1.42.0 · 自动共享记忆**　当前模型可以从新对话和已展示的陪伴发言中挑选值得记住的偏好或片段，供同一服务的其他对话使用。
- **1.41.0 · 接着陪伴发言聊**　桌宠实际展示的发言和简短事件概述会保存到当前对话，关闭朗读时也可以接着聊。
- **1.40.0 · 界面精简**：相关操作就近分组，减少重复说明，详细帮助按需展开；中英文同步。后续界面修改遵循 [UI 设计原则](DESIGN.md)。
- **1.39.0 · 全局模型选择**：主动陪伴、屏幕理解及定时摘要也跟随当前 Ollama / API 模型，沿用原设置，语音独立；切换时取消旧请求。
- **1.38.0 · API 聊天**：支持 OpenAI 官方及兼容 API，连接设置、模型切换、流式回答、图片和工具调用；密钥本机加密，与 Ollama 分别保存配置。
- **1.35–1.37.1 · 主动陪伴**：增加工作、游戏与日常场景陪伴、按需窗口文字/截图理解和近期触发记录，模块可独立关闭。
- **1.34.0 · Ollama 运行活动检测**：设置页结合 Ollama 进程的 GPU 活动与桌宠自身请求，提示“疑似外部推理”，不作确切任务归因。
- **1.33.0 · 模型自动卸载**：聊天与语音模型可分别设置空闲 1 / 5 / 10 / 30 / 60 分钟后卸载，或永不自动卸载。
- **1.32.0 · 任务结果播报**：定时任务完成后播报结果，长结果可由已加载的 LLM 生成摘要。

## 使用 OpenAI 或兼容 API

1. 打开 **设置 → 模型与语音 → 模型连接**，选择 **OpenAI 兼容 API**。
2. OpenAI 官方基础地址填 `https://api.openai.com/v1`，输入自己的 API Key。点击 **读取模型列表** 选择支持聊天的模型，也可手动填写模型 ID。
3. 按所选模型实际能力启用 **图片输入** 与 **工具调用**，点击 **保存并应用**。聊天窗口与设置页的模型选择同步，原有人设、朗读和动作逻辑继续使用。

其他服务需提供兼容的 Chat Completions 接口，填写服务商给出的基础地址，不要追加 `/chat/completions`。此入口不支持 Anthropic Messages 等其他原生协议。保存配置不会发起推理；实际聊天按 API 服务商规则计费，模型列表读取成功也不代表有所有模型的调用权限。

密钥按当前 Windows 用户加密保存，不写入普通设置；完整服务地址变化后不复用密钥。对话与共享记忆按服务隔离，切换不会把旧 Ollama 历史自动发给 API。API 模型无需本地下载或加载，原 Ollama 地址、模型、自动卸载偏好和驻留模型保持不变。

当前连接统一用于聊天、图片、桌宠行为、主动陪伴、屏幕理解和定时任务摘要；语音模型独立。主动功能沿用原开关、场景、间隔和排除规则，API 模式按服务商规则计费，Ollama 模式后台仅使用当前已加载模型，不改用其他已加载模型。

要把窗口文字或截图发给远程 API，需开启 **屏幕理解 → 允许向远程服务发送窗口内容**。截图还需要支持图片的模型并启用图片输入。切换服务或模型会取消旧请求。窗口原文、截图和定时任务摘要不会写入对话历史或共享记忆。

## 语言切换与一键重启

1. 右键桌宠，点击 **设置 → 桌宠与互动**，找到 **Language / 语言**。
2. 选择 **简体中文** 或 **English**。选择会自动保存，当前界面继续使用原语言，直到重启。
3. 点击语言选择框旁的 **重启桌宠 / Restart AI Pet**。程序会保存设置、正常退出并重新启动，自动返回设置页，应用所选语言。

仅选择语言不会中断聊天或丢弃音色工坊草稿；点击重启会停止正在进行的生成与播放。重启前请先保存需要保留的新音色。已有设置、聊天记录、Codex 配对和已保存音色会保留，Ollama 的模型设置不会改变。

界面、桌宠提示、角色人设、动作规划、联网与记忆提示词，以及新的语音工坊示例都会使用所选语言。默认回答语言随设置变化，也可以在聊天中明确要求其他语言。已有聊天记录、自定义音色名字、参考音频和自己填写的提示词不会被翻译。

DeepSeek 与 GPT 的默认音色保持原音色，朗读语言默认跟随软件。在 **模型与语音 → 语音生成方式 → 朗读语言** 可改为手动指定语言；自定义音色原有的语言设置继续保留。麦克风仍自动识别实际说出的语言；歌曲录音不会翻译或重新生成。

## 角色预览

九款角色皮肤共用你选择的 Ollama 或 API 聊天模型。每位角色都有自己的台词和基础状态动画，DeepSeek 还可以唱歌和跳舞。下图展示七位角色各自的工作动作。

![七位角色的工作动画，包括 Claude 比对卡片和 Kimi 转动棱镜](docs/previews/ensemble-working.webp)

<table>
  <tr>
    <td align="center"><img src="docs/previews/skins/deepseek.png" width="180" alt="DeepSeek 角色皮肤"><br><strong>DeepSeek</strong></td>
    <td align="center"><img src="docs/previews/skins/gemini.png" width="180" alt="Gemini 角色皮肤"><br><strong>Gemini</strong></td>
    <td align="center"><img src="docs/previews/skins/claude.png" width="180" alt="Claude 角色皮肤"><br><strong>Claude</strong></td>
  </tr>
  <tr>
    <td align="center"><img src="docs/previews/skins/gpt.png" width="180" alt="GPT 角色皮肤"><br><strong>GPT</strong></td>
    <td align="center"><img src="docs/previews/skins/grok.png" width="180" alt="Grok 角色皮肤"><br><strong>Grok</strong></td>
    <td align="center"><img src="docs/previews/skins/glm.png" width="180" alt="GLM 角色皮肤"><br><strong>GLM</strong></td>
  </tr>
  <tr>
    <td align="center"><img src="docs/previews/skins/kimi.png" width="180" alt="Kimi 角色皮肤"><br><strong>Kimi</strong></td>
    <td align="center"><img src="docs/previews/skins/minimax.png" width="180" alt="MiniMax 角色皮肤"><br><strong>MiniMax</strong></td>
    <td align="center"><img src="docs/previews/skins/qwen.png" width="180" alt="Qwen 角色皮肤"><br><strong>Qwen</strong></td>
  </tr>
</table>

## DeepSeek 动画预览

精选六个**旧版动画**，以无声 GIF 循环展示，**不是 24 FPS 重绘版**。预览使用浅色背景，保留原动作与帧时长；GIF 的统一循环仅用于 README 展示，不改变软件中生气等一次性动作的播放规则。唱歌预览不含声音，软件中的音乐由独立开关控制。

<table>
  <tr>
    <td align="center"><img src="docs/previews/classic/idle.gif" width="180" alt="DeepSeek 旧版待机动画"><br><strong>待机</strong></td>
    <td align="center"><img src="docs/previews/classic/working.gif" width="180" alt="DeepSeek 旧版工作动画"><br><strong>工作</strong></td>
    <td align="center"><img src="docs/previews/classic/walk-right.gif" width="180" alt="DeepSeek 旧版向右行走动画"><br><strong>行走</strong></td>
  </tr>
  <tr>
    <td align="center"><img src="docs/previews/classic/drag.gif" width="180" alt="DeepSeek 旧版被拎起挣扎动画"><br><strong>被拎起</strong></td>
    <td align="center"><img src="docs/previews/classic/angry.gif" width="180" alt="DeepSeek 旧版生气动画"><br><strong>生气</strong></td>
    <td align="center"><img src="docs/previews/classic/sing.gif" width="180" alt="DeepSeek 旧版唱歌动画，无声音"><br><strong>唱歌</strong></td>
  </tr>
</table>

软件内还有落地、开心、受惊、害羞、跳跃、攀爬及其它表演。可手动选择表情与表演；启用 LLM 行为模式后，也可让模型根据对话选择已安装动作。实际移动仍由桌面物理状态控制，拖拽、下落等被动状态不能由模型覆盖。

新增 **“保持 Q 弹 · 邦友的酒”**，新旧两套动画均可使用。在“表演与情绪”列表选择，或聊天中说“播放邦友的酒”。使用原 GIF 的 122 帧逐帧去背景，保留 12.5 FPS 与原动作，统一为 512×512 透明画布；首次完整播放后循环末尾的连续转身段，配套音乐结束即恢复待机 / 工作。原 GIF 开场的一次硬切保留，循环段避开它。原有动画和 Let Me Go 保持原样。

## GPT 小白龙

**GPT** 有 17 个动作。待机、敲键盘工作和生气默认使用 48 FPS 透明视频。其余三种表情、行走、拖拽、下落、落地、跳跃、攀爬和翻上窗沿沿用经典帧动画，窗沿接触点按 GPT 素材校准。经典包保留全部 120 张透明 PNG。唱歌、敲碗和独立舞蹈目前仅 DeepSeek 提供。左右行走的前后腿交替仍有改进空间。

以下八段 GIF 展示 GPT 经典包，保留原帧时长。桌面上的跳跃和攀爬位移由软件根据窗口位置计算。

<table>
  <tr>
    <td align="center"><img src="docs/previews/gpt/idle.gif" width="160" alt="GPT 小龙娘待机动画"><br><strong>待机</strong></td>
    <td align="center"><img src="docs/previews/gpt/working.gif" width="160" alt="GPT 小龙娘工作动画"><br><strong>工作</strong></td>
    <td align="center"><img src="docs/previews/gpt/walk-right.gif" width="160" alt="GPT 小龙娘向右行走动画"><br><strong>行走</strong></td>
    <td align="center"><img src="docs/previews/gpt/drag.gif" width="160" alt="GPT 小龙娘被拎起挣扎动画"><br><strong>被拎起</strong></td>
  </tr>
  <tr>
    <td align="center"><img src="docs/previews/gpt/happy.gif" width="160" alt="GPT 小龙娘开心表情动画"><br><strong>开心</strong></td>
    <td align="center"><img src="docs/previews/gpt/angry.gif" width="160" alt="GPT 小龙娘生气表情动画"><br><strong>生气</strong></td>
    <td align="center"><img src="docs/previews/gpt/jump-right.gif" width="160" alt="GPT 小龙娘向右跳跃动作动画"><br><strong>跳跃</strong></td>
    <td align="center"><img src="docs/previews/gpt/climb-right.gif" width="160" alt="GPT 小龙娘向右攀爬动作动画"><br><strong>攀爬</strong></td>
  </tr>
</table>

预览导出方式与帧数见 [预览资源说明](docs/previews/README.md)。

聊天、动作规划和点击回应采用用户提供的“小白龙”同人人设：自信能干、爱财、嘴硬心软，有财宝和 Token 的俏皮玩笑。角色不会要求实际付款，不冒充官方，也不改变你选择的 Ollama 后端。声音在“设置 → 模型与语音”按角色分别配置：DeepSeek 默认 Let Me Go 音色，GPT 默认 GPT 龙娘固定音色；已有自定义选择或明确关闭的设置继续保留。

形象原案署名 **ZipZipPipe**，为非官方拟人；来源与原作条件参见 [AI 萌化图鉴](https://selinlee.github.io/ai-moe-atlas/zh/characters/zipzippipe-chatgpt/)。新增动画依据用户提供的小版立绘生成，性格采用本项目的创作版本，不表示统一官方设定。

## 快速开始

### 环境要求

- **Windows 11 x64**、**.NET 10 SDK**。
- **Microsoft Edge WebView2 Runtime**：用于动画、视频和 Live2D。
- 可选的聊天与语音环境见下文；基本桌宠不需要先安装它们。

项目目标为 `net10.0-windows10.0.22000.0`。首次还原开发依赖需要联网；日常桌宠渲染和已安装的语音模型可离线运行。

### 构建与启动

在源码根目录打开 PowerShell：

```powershell
dotnet --version
.\desktop-pet\build.ps1 -Release
.\desktop-pet\launch.ps1
```

构建输出在 `desktop-pet/dist/`。保留完整输出目录及 `assets/`，不要只移动生成的 EXE。普通构建需要本机 .NET 10 Desktop Runtime。

需要自带 .NET 运行库时，运行 `.\desktop-pet\build.ps1 -Release -SelfContained`。脚本会自动保留已有输出目录的自包含模式，并检查运行库与启动配置是否匹配。直接使用 `dotnet build` 时请使用新的输出目录，避免覆盖自包含发布目录。

<details>
<summary>直接使用 dotnet 构建，或自行发布包含运行时的程序目录</summary>

```powershell
dotnet restore .\desktop-pet\DesktopPet.csproj
dotnet build .\desktop-pet\DesktopPet.csproj -c Release --output .\desktop-pet\dist
.\desktop-pet\dist\DesktopPet.exe
```

如需自行发布包含 .NET 运行时的版本：

```powershell
dotnet publish .\desktop-pet\DesktopPet.csproj -c Release -r win-x64 --self-contained true --output .\artifacts\app
```

仓库没有附带这些命令的编译输出。WebView2、Python 和模型仍需另行准备。

</details>

### 基本操作

- **右键人物**：展开对话、设置、看板和更多图标。
- **左键人物**：单击开心，连续第二次惊讶，第三次起生气；停止点击满 3 秒后重新计数。双击也计入互动，聊天从右键“对话”图标打开。
- **角色换装**：选择皮肤；**设置 → 桌宠与互动**：调整大小与置顶、启停行走和窗口互动、控制音乐及表演。
- **场景动画**：预览动作、切换新旧版动画或导入自定义包。
- **系统托盘**：显示、隐藏或退出桌宠。

九个角色都能在离线时用自己的表情和气泡回应点击。启用“LLM 行为模式”并连接 Ollama 或 API 后，点击次数和已播放表情会合并通知模型，后台反应最多每 10 秒一次，用户聊天优先。普通聊天模型可以说话，支持工具的模型还可选择表情。实际显示的回复可在当前对话中找到。按住并移动才触发拖拽；点击不会打断手动演出或物理动作。

详细说明：[首次使用](首次使用.txt) · [场景动画](desktop-pet/动画说明.txt) · [Live2D](desktop-pet/Live2D说明.txt)

## 可选：Ollama 聊天

先启动 Ollama，并自行安装适合硬件的模型。在聊天连接设置中测试并保存服务根地址，默认是 `http://127.0.0.1:11434`；程序会自动读取该服务已安装的模型列表，供你选择和切换。

支持图片的模型可接收拖入、选取或粘贴的图片。模型支持范围与实际效果由所选模型决定，角色皮肤不会改变底层模型。当前连接设置不提供 API Key 或登录认证。

聊天面板支持流式回复、停止、新对话、历史会话和共享记忆。记录保存在本机，重新打开会话可以继续聊天；模型使用有限上下文，完整记录与每次发送的上下文并不等长。启用“联网”可搜索实时资料或读取公开网页链接，并显示来源。

在 **聊天 → 记忆** 中可以关闭默认开启的 **自动记住值得保留的事**，也可以编辑或删除已保存的条目。自动记忆只处理新发生的互动。Ollama 模式使用已加载的模型，API 模式可能产生额外调用。

“聊天模型”预加载与卸载按钮只控制当前选中的模型，不删除权重，也不修改 Ollama 全局设置。语音模型有独立控制，不会为了播报自动卸载聊天模型。

### 模型与显存设置

打开 **“设置 → 模型与语音”**，可从下拉框选择当前 Ollama 服务已安装的 LLM，**与聊天面板即时双向同步**，并保留当前对话和草稿。选中模型不会自动预加载；可点击“加载 LLM”，或在下一次发送消息时按需加载。语音模型有独立的加载 / 卸载按钮，需要开启同页上方的语音总开关，并为当前角色保存有效声音模型。

显存区域按已加载模型用不同颜色显示名称与占用量，另列语音模型、其他 / 未归属占用和空闲显存。模型颜色随刷新和列表排序保持一致。远程 Ollama 的占用单独列示，不计入本机分色；多张本机显卡采用汇总值，不假定模型在每张卡上的分配。

页面显示实际加载状态、语音后端、每个模型可提供的显存数据，以及本机显卡已用 / 总显存和利用率。只有页面可见时每 **5 秒**查询一次，也可手动刷新；查看状态不会加载模型。未提供的数字显示“未提供”，连接或查询失败会显示原因。

语音分色使用 PyTorch **已保留**量，已分配显存和缓存已包含在内，不会重复相加；Ollama 使用服务报告的模型显存。本机总量来自 NVIDIA 驱动，包含其他软件。采样时间和统计范围不同，数字无法对齐时会明确提示差异。驱动查询为可选功能，没有 NVIDIA 查询工具时仍可操作模型。

卸载释放驻留模型，不删除文件，也不更改 Ollama 全局设置或自动保留时长。**其他软件共用同一 Ollama 模型时也会受到卸载影响**，下次请求可能重新加载。

## 可选：本地声音与语音输入

| 功能 | 实现 | 运行资源 |
| --- | --- | --- |
| 角色语音播报 | faster-qwen3-tts + Qwen3-TTS 1.7B Base / CustomVoice / VoiceDesign | Python 3.12、兼容的 NVIDIA GPU/驱动；加载检查至少 7 GiB 空闲显存 |
| 语音输入 | faster-whisper-small，多语言识别，CPU int8 | Python 3.12、CPU；不占用聊天模型显存 |

两项可单独安装。先准备 Python 3.12，再在源码根目录运行所需脚本：

```powershell
$python = (Get-Command python -ErrorAction Stop).Source

# 语音环境与原有 Base 音色
.\desktop-pet\voice-service\setup-fast.ps1 -PythonExe $python -WorkspaceRoot (Get-Location).Path -DownloadModel

# 麦克风语音输入
.\desktop-pet\asr-service\setup.ps1 -PythonExe $python -WorkspaceRoot (Get-Location).Path -DownloadModel
```

安装脚本下载公开依赖与权重，环境保存在 `.tools/`。TTS 默认使用 `faster` 后端。Base 使用 `desktop-pet/voice-service/reference.wav`；CustomVoice 和 VoiceDesign 无需参考音频。详见 [便携语音说明](便携语音说明.txt)。
已有语音环境可直接下载新增模型（在源码根目录运行）：

```powershell
& .\.tools\deepseek-voice-fast-venv\Scripts\python.exe .\desktop-pet\voice-service\download_model.py --model voice-design
& .\.tools\deepseek-voice-fast-venv\Scripts\python.exe .\desktop-pet\voice-service\download_model.py --model custom-voice
# --model all 下载 Base、VoiceDesign、CustomVoice；默认仍只下载 Base。
```

下载只获取并校验文件，不加载 GPU 模型。声音模型权重、Python 环境和下载记录不随源码仓库分发。

设置 **“模型与语音 → 语音生成方式”** 可分别为 9 个角色选择生成方式，点击“应用生成方式”保存：

| 生成方式 | 角色配置 |
| --- | --- |
| 不启用此角色语音 | 关闭该角色的文字朗读 |
| 使用已保存音色（Base） | 在下方列表选用 Let Me Go、GPT 龙娘固定音色或自己命名保存的声音 |
| 使用预置说话人（CustomVoice） | 9 种固定说话人，可填写语气要求，无需参考音频 |
| 按文字即时生成（VoiceDesign） | 按文字描述音色，无需参考音频；跨句 / 多次生成的声音可能有差异 |

### 使用现成音色：先让桌宠说话

先按上面的安装步骤准备 **Base** 模型，然后：

1. 打开 **设置 → 模型与语音**，开启顶部的 **桌宠语音播报**，调好语音音量。
2. 在 **语音生成方式 → 编辑角色** 中选择要配置的角色。
3. 在 **已保存音色** 列表选中名字，点击 **使用所选音色**。这会自动保存为“使用已保存音色（Base）”；DeepSeek 可选 Let Me Go，GPT 可选 GPT 龙娘固定音色。
4. 切换桌宠到该角色，点击页面顶部的 **试听**，或打开聊天发送一条消息。首次播报需要加载模型，也可以先点 **预加载语音**。

“编辑角色”只决定正在修改谁的声音，不会自动换皮肤。顶部试听、加载和卸载针对**当前桌宠角色**；唱歌配乐的开关与语音朗读开关相互独立。

### 音色工坊：用提示词制作自己的声音

工坊需要 **VoiceDesign + Base**：VoiceDesign 生成试听，Base 在保存后复用这段声音。无需自己提供参考音频。完成上面的 VoiceDesign 下载后：

1. 选择要配置的角色，找到下方 **音色工坊**，填写音色名称，例如“白龙 · 优雅御姐”。
2. 填写声音特点、试听台词与语言。提示词可以写：

   > 青年女性声线，清亮通透，有温润的中低音支撑。普通话清晰自然，语速稍从容，优雅自信，带一点克制的傲娇和笑意。自然说话，不要尖细夹音或夸张戏剧腔。

   试听台词示例：

   > 你好，今天也交给本小姐吧。事情一件件做就好，忙完了也别忘记休息。

3. 点击 **生成试听**，完成后点击工坊里的 **试听**。可以重复听同一段音频；不满意就修改声音描述并重新生成。
4. 满意后点击 **固定并保存使用**。音色会以填写的名字出现在 **已保存音色** 中，并立即用于所选角色。
5. 以后直接选择该名字使用即可，**不需要每次重新输入提示词**。名字可以稍后修改，改名不需要重新生成音频。

名称为 1–60 字，声音描述最多 600 字，试听台词最多 100 字；建议用 20–80 字的自然短句，生成的参考音频需为 1–30 秒。修改描述或台词后须重新生成才能固定；关闭设置窗口会丢弃未保存的候选。生成可取消，试听可停止。固定的是音色，新台词仍会有自然的语调变化。

### 切换、改名和删除

**已保存音色：** 独立列表直接显示音色名称，保护标记、保存时间等放在第二行。选中名字，点击“使用所选音色”即可启用。同一角色可保留多个命名音色，随时选择使用、重命名或删除；旧音色自动补充角色与保存日期作为显示名称。重命名保留音频及引用 ID。Let Me Go 和 GPT 龙娘固定音色分别是 DeepSeek / GPT 的内置默认音色，不可删除或重命名。删除正在使用的自定义音色时，相关角色先切回各自默认，再将音色移出列表；本机 `voices/.trash-<引用 ID>` 保留恢复副本，不删除语音模型权重。

- **切换**：选中名字 → 使用所选音色。
- **改名**：选中自定义音色 → 修改名称输入框 → 重命名。
- **删除**：选中自定义音色 → 删除 → 确认。标有“已保护”的默认音色不能删除。

自定义声音保存在本机 `%LOCALAPPDATA%\AIPet\voices`，角色设置只保存引用 ID，升级保留。换电脑需同时迁移角色设置和该目录；个人音色、模型权重与运行环境不随源码分发。工坊工作期间临时暂停普通语音并释放旧语音模型，不修改 Ollama 设置或卸载 LLM。

未配置时 **DeepSeek 默认 Let Me Go，GPT 默认 GPT 龙娘固定音色，其余角色默认关闭语音**。已有明确保存的自定义选择或关闭状态保持不变。编辑对象不会切换桌宠皮肤或 Ollama 模型，保存不会自动加载。总播报开关与音量共用，角色声音配置各自独立；预加载、卸载及试听针对当前桌宠角色。修改当前声音会停止旧播报，下一次朗读使用新配置，Ollama 设置保持不变。

设置页可开关播报、试听、停止、预加载与卸载语音。启用后，打开聊天会预热并保留语音模型，离开聊天后恢复空闲释放；手动卸载优先。流式播放会保留模型自然的句间停顿，首次加载和硬件负载仍会影响开口时间。

未接入 LLM 行为控制时，已配置声音角色的点击回应也会朗读。新的一条点击回应、预设提示或模型回答会立即停止旧播报，开始准备新的声音；同一回答内的句子仍连续播放，被打断的内容不会之后补读。

点击麦克风开始录音，再点一次结束；转写先进入输入框，检查后才发送。最长录音 60 秒，可取消。朗读与场景歌曲的声音开关独立，语音输入也可单独使用。

## 可选：Codex 工作看板

按 [首次连接说明](Codex首次连接.txt)，在自己的 Codex 本地任务中完成配对。连接要求同一电脑、同一 Windows 用户与会话中的官方 Codex App。

默认读取额度和任务列表，**消息正文需单独开启**。看板支持 Codex / Dot / 全部筛选；主桌宠的任务提醒目前只关注 Codex。账户额度不按任务来源拆分。

此功能使用 Codex App 内部接口，App 更新可能影响兼容性。身份或签名验证失败时程序不会连接；换电脑或 Windows 用户应重新配对。

## 项目结构与开发

```text
desktop-pet/
├─ DesktopPet.csproj    # WPF 桌面程序
├─ *.cs                # 界面、任务、聊天、动画、声音与本地数据
├─ assets/             # 角色、场景动画与浏览器运行资源
├─ Features/PetGrowth/ # 可独立关闭的养成、房间与角色互动
├─ live2d-web/          # Live2D Web 源码
├─ scene-web/           # 场景渲染相关测试与说明
├─ voice-service/       # 本地角色语音服务
├─ asr-service/         # 本地语音识别
├─ build.ps1
└─ launch.ps1
```

普通 C# 构建直接使用 `assets/` 中的浏览器运行资源，不要求 Node。修改 Live2D Web 源码时按 [前端构建说明](desktop-pet/live2d-web/README.md) 重建，保留 Cubism Framework/Core 的原版许可与独立文件。

配置模板使用相对路径，运行时从程序目录向上查找 `.tools/`，不依赖开发者机器目录。

## 数据与隐私

- 养成存档单独保存在本机。开启 **模型表达** 后，当前模型可收到角色设定、需求、偏好、心愿和近期养成事件。远程服务可能收费。余额、库存与交易由本机处理。
- 个人数据位于当前用户的 `%LOCALAPPDATA%\AIPet`；聊天正文、图片和配对材料使用 Windows 当前用户加密。仓库不包含个人数据。
- 默认 Ollama 请求发往本机；配置其它电脑时，消息与图片会发往该地址。开启联网搜索时，搜索词会发往搜索服务，网页正文交给所选模型。
- 语音录音只在主动操作时开始，本地识别不上传录音；确认发送后的文字遵循当前聊天与联网设置。
- 不要提交 `.tools/`、构建输出、缓存、日志、数据库、安装后的本机路径配置或连接记录。

## 许可与素材

项目本身**尚未声明统一开源许可证，授权范围待维护者明确**。第三方代码、运行库与模型分别遵守各自许可，请保留其 LICENSE、NOTICE、THIRD-PARTY 和作者信息。

人物、歌曲、参考人声及示例模型的权利独立于程序代码；软件或模型许可不自动授予这些素材的分发权利。Let Me Go 来源标注也不是录音分发授权，发布者应自行确认使用范围。
