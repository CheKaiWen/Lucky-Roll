# 角色动画与声音第二批交付

## 角色动作

沿用用户选定的红衣骰子旅行者。新增六张四列两行透明图集，共四十八帧：idle、walk、sprint、throw、hurt、death。默认动画采样为每秒十二帧，预览提供六帧每秒对照；游戏运行帧率不受限制。

待机、行走与奔跑循环。投掷、受伤与死亡为单次动作，死亡末帧停留。额外 dash 动画选择奔跑图集中的四张关键帧，属于复用片段，不将它计为新增绘制帧。

源图保存在 `Assets/CodexArt/Animations/Hero_China_v01/Atlases`。Unity 工具使用 Texture2D 读取图集，为新动画库创建独立 Sprite 子资产；不手写 meta，不改已有 Resources/Art 的切片。每帧根据非透明下缘设置脚底基准，减轻生成图上下留白差异造成的抖动。原始 PNG 不进行程序重绘或姿势变形。

Unity 生成：动画库、七个 .anim、一个 Animator Controller 和 `Hero_China_Animated_v01.prefab`。原先静态方向稿与预制体保留。

## Animator 接口

| 参数 | 类型 | 含义 |
|---|---|---|
| Speed | float | 大于 0.1 进入行走 |
| Sprint | bool | 切换奔跑 |
| Throw | trigger | 投掷动作 |
| Hurt | trigger | 受伤动作 |
| Die | trigger | 死亡动作 |
| Dash | trigger | 复用冲刺关键帧 |

预制体只负责视觉和声音，不含移动、生命、攻击判定或碰撞。将它作为玩家 Visual 子物体接入时，现有逻辑仍负责生成骰子和控制伤害。ThrowDice 动画事件仅播放声音，不创建第二颗骰子。死亡后停止发送新的战斗动画触发。

投掷源片段长约 0.667 秒，当前玩法投掷间隔为约 0.35 秒；接入时允许动作重触发或在恢复段打断，不能以动画长度强行降低攻击频率。Dash 片段源长约 0.333 秒，不能据此延长现有 0.15 秒的物理冲刺或无敌时间。

## 音乐

全部为项目新写的程序合成音乐，没有提取第三方音频。

| 文件 | 用途 | 节奏 | 结构 |
|---|---|---:|---|
| MUS_Combat_NightMarket | 夜市战斗 | 120 BPM | 16 小节循环 |
| MUS_Combat_NeonCasino | 赌场战斗 | 132 BPM | 16 小节循环 |
| MUS_Combat_MountainTemple | 古寺战斗 | 104 BPM | 16 小节循环 |
| MUS_Boss_LuckyNumber | Boss 战斗 | 140 BPM | 16 小节循环 |
| MUS_Menu_TravellersCharm | 菜单与休息 | 90 BPM | 8 小节循环 |
| MUS_Death_FadingFortune | 死亡与失败 | 自由收尾 | 5 秒单次 |
| MUS_Victory_LastToll | 胜利 | 简短乐句 | 4.2 秒单次 |
| MUS_Hurt_Accent | 受伤音乐提示 | 短促强调 | 0.45 秒单次 |

受伤主要使用音效，短音乐提示作为可选层，不必每次受伤都中断背景音乐。声音目前是合成器音色，需要通过实际游玩试听确定最终音量与音色偏好。

## 音效

四十五份音效覆盖：投骰三种、骰子命中三种、打空两种、冲刺三种、石地脚步三种、木地脚步三种、玩家受伤两种、玩家死亡、金币三种、升级、UI 点击三种、悬停、返回、拒绝、敌人受击两种、敌人死亡两种、普通爆炸两种、幸运爆炸、幸运就绪、诅咒、爆点、清房、开门、Boss 预告、敌人出生预告与古钟。

音频在 `Assets/CodexArt/Audio/Pack_v02`。WAV 为 44.1 kHz、16 位、单声道。音乐与音效索引由 LuckyAudioLibrary_v02 保存。

LuckyAudioPlayer 提供同类声音变体、不连续选择相同变体、同音效最短间隔、十二个声音通道与重要度保护。背景音乐用两路 AudioSource 做短交叉淡化。没有修改项目全局 AudioSettings、AudioListener 音量或现有混音器。

## 动画声音事件

- 行走第 0、4 帧：Footstep。
- 奔跑第 0、2、4、6 帧：Footstep。
- 投掷第 3 帧：ThrowDice。
- 冲刺第 0 帧：Dashed。
- 受伤第 0 帧：Injured。
- 死亡第 0 帧：Died，播放死亡音效与短曲。

这些是可交付动画的默认事件。若 Claude 的战斗代码也播放同一音效，应保留一个触发来源，避免双重声音。预览六角色同时演示时关闭自动声音事件，声音通过按钮单独试听，避免六种动作同时发声。

## Unity 中查看

使用 `Tools > Lucky Roll Art > Open Animation and Audio Preview`。动画在编辑模式中即可连播；按 Play 后声音按钮可交互，顶部可选择 12 fps、6 fps 和左右翻转。来源动画资产保持 12 fps，预览切换不覆盖源文件。

Unity 渲染二十四帧检查画面，导出两秒、十二帧每秒的 GIF。GIF 只是方便审阅的压缩预览，不替代原始 PNG、Sprite 或 .anim。

## 调研参考

查看了 [Power Up Audio 的官方项目作品页](https://powerupaudio.com/)及 [Hades 官方原声页面](https://supergiantgames.bandcamp.com/album/hades-original-soundtrack)。本次把移动反馈、攻击反馈、奖励确认、界面反馈和关卡音乐分别制作，具体音色、音符、优先级和限流参数属于本项目自己的设计；未使用这些游戏的录音或旋律。

## 协作边界

本轮只新增与维护 Assets/CodexArt 及 Design 内的自有文件。Battle 的 PlayerController、Art、Hud、ArenaGame、Resources/Art 由 Claude 继续维护。新动画预制体与声音库已经具备接入接口，但不宣称正式 Battle 已自动完成换皮和音频绑定。
