# 基于 Unity 与 Convai 的数字人交互实验

本项目是《虚拟现实与增强现实》课程实验工程，围绕 Unity 数字人交互演示展开。工程以 Yaoguang 人物模型为主体，集成表情控制、音频驱动口型同步、程序化动作、双摄像机视图、Convai 智能对话和本地回退交互，目标是完成一个“能看、能动、能说、能交流”的数字人演示场景。

## 项目概述

- 使用 Unity `2022.3.62f3c1` 与 Built-in Render Pipeline 构建数字人演示场景。
- 主场景为 `Assets/Scenes/CourseDesignScene.unity`，包含 `Main Camera`、`Face Camera`、`Directional Light`、`Course Runtime` 与 Convai 基础场景对象。
- 人物模型使用 Yaoguang FBX，结合材质、骨骼层级和 BlendShape 完成表情、口型与动作显示。
- 口型同步采用本地 C# 音频分析方案，不依赖 Salsa LipSync：通过 RMS 音量和频谱能量估计张口幅度与元音口型权重。
- Convai 响应音频会被绑定回本地口型系统，使 AI 回复时人物嘴部也能同步运动。

## 主要功能

### 表情与 BlendShape 控制

`YaoguangFaceController` 会缓存模型中的 `SkinnedMeshRenderer` 与 BlendShape 索引，`YaoguangExpressionController` 负责切换表情状态。工程支持自然、开心、生气、悲伤、惊讶、害羞等表情，并通过候选名称与模糊匹配适配中文、日文或简写 BlendShape 名称。

为避免表情、口型和眨眼互相覆盖，工程将权重分为三层：

- `expressionWeights`：表情权重。
- `lipWeights`：音频口型权重。
- `blinkWeights`：自动眨眼权重。

最终写入 BlendShape 时取三层权重的最大值，从而让角色在说话时仍能保持微笑、眨眼等面部状态。

### 音频驱动口型同步

`YaoguangLipSyncDriver` 支持三种输入模式：

- `OfflineClip`：使用本地离线音频 `Assets/Audio/yaoyunyin.wav` 或演示音频。
- `Microphone`：调用 Unity `Microphone` API 进行实时录音分析。
- `ExternalAudioSource`：接入 Convai 回复音频或其他外部 `AudioSource`。

脚本每帧读取音频采样与频谱数据，计算 RMS 强度，并根据低频、中频、高频能量估计 `A`、`I`、`U`、`E`、`O`、`N` 等口型权重。该方案适合课程演示和参数分析，优点是轻量、可控；不足是无法达到专业音素识别级别的精确口型。

### 程序化动作

`YaoguangProceduralActionController` 通过 Humanoid 骨骼或常见 MMD 骨骼名称查找身体节点，并用 `Quaternion.Slerp` 平滑插值实现动作。当前支持：

- 挥手 `Wave`
- 点头 `Nod`
- 鞠躬 `Bow`
- 自然待机 `Idle`

这些动作不依赖额外动画片段，适合课堂演示中的快速交互反馈。

### 摄像机视图与渲染质量

工程使用双摄像机展示数字人：

- `Main Camera`：默认全身运行视图。
- `Face Camera`：右上角脸部特写小窗口。

由于小视口截图放大会损失清晰度，`CourseCameraViewController` 提供 `Toggle View` 功能，可将主摄像机切换到脸部近景模式，便于观察表情和口型细节。

`CourseRenderQualityBootstrap` 会在运行时设置较高画质，包括最高 Quality Level、8x MSAA、全分辨率纹理、各向异性过滤、LOD Bias 和 60 FPS 目标帧率。

### Convai 智能交流

`ConvaiVoiceBridge` 负责连接 Convai 角色组件、本地口型系统和对话显示窗口。它会尝试调用 Convai 的听取语音接口，并将 Convai 回复使用的 `AudioSource` 绑定到 `YaoguangLipSyncDriver`，让智能回复也能驱动本地口型。

对话文本由 `YaoguangConversationLogUI` 显示，用户消息以“我：”开头，角色回复以“爻老板：”开头，并带有短时间去重逻辑，避免重复回调刷屏。

Convai 功能依赖网络连接、角色 ID 和 API 配置。离线或配置不可用时，仍可通过本地 UI、键盘、离线音频和麦克风模式验证表情、动作与口型功能。

## 运行方法

1. 使用 Unity `2022.3.62f3c1` 打开本项目。
2. 打开场景 `Assets/Scenes/CourseDesignScene.unity`。
3. 点击 Play 运行。
4. 如需重新生成演示场景，可在 Unity 菜单中选择 `Tools/Course Design/Build Demo Scene`。

## 操作方式

运行后，左侧 IMGUI 面板提供以下常用按钮：

- `Offline Voice`：播放离线语音并驱动口型。
- `Microphone` / `Stop Mic`：开始或停止麦克风口型同步。
- `Happy`、`Angry`、`Sad`、`Surprised`、`Shy`、`Neutral`：切换表情。
- `Wave`、`Nod`、`Bow`、`Stop Action`：控制程序化动作。
- `Toggle View`：切换全身视图与脸部近景。
- `Apply Voice Hook`：重新绑定 Convai 音频源。
- `Hold Convai Talk`：按住进行 Convai 语音输入。

键盘备用输入如下：

- `1` 开心，`2` 生气，`3` 悲伤，`4` 惊讶，`5` 害羞。
- `W` 挥手，`N` 点头，`B` 鞠躬，`S` 停止动作。
- `V` 切换全身与脸部近景。
- `T` 按住触发 Convai 语音输入。

Windows 语音命令也支持开心、生气、悲伤、惊讶、害羞、挥手、点头、鞠躬和停止等中文短语，语音识别不可用时可使用按钮或键盘回退。

## 关键脚本

| 脚本 | 作用 |
| --- | --- |
| `CourseDemoUI` | 绘制运行时控制面板，接入按钮交互 |
| `CourseCameraViewController` | 控制全身视图、脸部小窗和脸部近景切换 |
| `CourseRenderQualityBootstrap` | 统一 Game 视图渲染质量设置 |
| `YaoguangFaceController` | 缓存 BlendShape，并合成表情、口型、眨眼权重 |
| `YaoguangExpressionController` | 管理 Happy、Angry、Sad 等表情状态 |
| `YaoguangLipSyncDriver` | 分析离线音频、麦克风或外部音频并驱动口型 |
| `YaoguangProceduralActionController` | 实现挥手、点头、鞠躬和待机动作 |
| `YaoguangVoiceCommandController` | 提供 Windows 中文语音命令入口 |
| `ConvaiVoiceBridge` | 连接 Convai 对话、响应音频和本地口型系统 |
| `YaoguangConversationLogUI` | 显示用户与数字人的对话记录 |

## 实验结论

本工程完成了一个 Unity 数字人交互演示闭环：人物模型能够在场景中正确显示，表情、眨眼、口型和动作可以由 UI、键盘、麦克风和 Convai 事件触发；Convai 智能回复能够接入本地口型系统；双摄像机和近景切换能够辅助观察面部细节。

当前实现仍有改进空间：口型同步主要基于音量和频谱估计，音素区分不够精确；程序化动作适合演示，但细节不如手工动画；Convai 模式依赖网络、角色配置和 API 状态。因此项目保留了离线音频、麦克风、按钮和键盘等本地回退路径，保证在不同实验环境下都能验证核心数字人交互功能。

## 注意事项

- 不要将 Convai API Key、ElevenLabs Voice ID 或其他私密凭据提交到仓库。
- Game 视图建议使用 `1920x1080` 或更高分辨率，并将 Scale 设为 `1x`，避免截图被放大后显得模糊。
- 如果 Scene 视图看不到模型但 Game 视图正常，优先检查 Scene 视图右上角 `Layers` 是否隐藏了 `Default` Layer。
