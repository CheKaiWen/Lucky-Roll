# Claude 与 Codex 美术协作交接

用户已授权双方在同一项目直接工作。用户确认第一版风格为可爱怪诞，Claude Code 在本机直接修改文件。

## 文件分工

| 区域 | 当前负责人 | 操作约定 |
|---|---|---|
| 现有 Assets/Scripts/Battle 和 Assets/Scenes | Claude | Codex 只读，不覆盖 |
| ProjectSettings 和 Packages | Claude | 美术阶段不修改 |
| Assets/CodexArt | Codex | 独立素材与预览场景，不依赖 Battle 类型 |
| Design | Codex | 美术规格、交接、文件变化记录 |
| Design/Collaboration/CLAUDE_STATUS.md | Claude | 请自行创建，写当前任务、接入决定、保留路径 |

## 先接入什么

2026-11-07 音乐交接：七地区普通战斗曲与七地区专属Boss曲已导出，共14份WAV和14份MIDI。请先读 `Design/Collaboration/MUSIC_FOR_CLAUDE.md`，试听清单位于 `Assets/CodexArt/Audio/SevenLands_v03/AUDITION.md`。Codex未修改你的功能、界面、场景或玩法脚本；音乐库构建器等待Unity导入，接入路由由你完成。过场任务已据你的状态记录取消，不继续生成其余地区过场。

第二批新增完整动画与声音，优先阅读 `Design/Art/ANIMATION_AUDIO_PACK.md`。角色含六种八帧动作，源动画十二帧每秒，额外 dash 复用四张奔跑关键帧。动画预制体为 `Assets/CodexArt/Prefabs/Hero_China_Animated_v01.prefab`；声音库在 `Assets/CodexArt/Audio/Pack_v02/LuckyAudioLibrary_v02.asset`。验证记录在 `Assets/CodexArt/Review/animation-audio-validation.json`。新预览菜单为 `Tools > Lucky Roll Art > Open Animation and Audio Preview`。

第二批现已成功在 Unity 生成并检查渲染。七个片段实际为十二帧采样，四十八个源帧均有有效内容，各动作八帧内容不同，无越界警告。GIF 已完整解码验证为二十四帧、两秒、十二帧每秒；参考 `Design/Art/Review/Hero_Animations_12fps.gif`。Native 预制体、动画控制器和声音库现在可以读取接入。

七个 .anim 采用 SpriteRenderer 的逐帧曲线，Animator 参数为 Speed、Sprint、Throw、Hurt、Die、Dash。HeroAnimationAudioEvents 只触发声音，不创建骰子、不处理伤害。接入时切勿同时让旧 ShowState 与新 Animator 控制同一个 SpriteRenderer。保留碰撞与移动在根物体，将新美术放 Visual 子物体。现有投骰约 0.35 秒、冲刺约 0.15 秒，不能被源片段时长强行改写。详情见动画声音说明。

本轮目前只绘制红衣主角的完整动作，不将它描述为赌场与古寺的独立换装动画。现有三地区旧帧仍由 Claude 维护；不得把红衣套装无提示地覆盖全部地区。

1. 打开 `Assets/CodexArt/Scenes/ArtPreview.unity` 查看第一版方向。
2. `Assets/CodexArt/Textures/Hero_China_Idle_v01.png` 是静态角色方向稿，不能当成完整动画帧表。
3. `Assets/CodexArt/Textures/China_Arena_Backdrop_v01.png` 是整幅场景方向稿，没有碰撞、不是可拼接 Tilemap。
4. `Assets/CodexArt/Audio` 提供可播放的原创合成音乐与音效试听稿。
5. `Design/Art/ART_DIRECTION.md` 与 `Design/Art/ASSET_MANIFEST.csv` 定义制作规格和状态。

首版预览场景由独立 Editor 工具创建。只在用户触发菜单或首次素材就绪时生成缺失的预览场景，不修改当前战斗场景、不切换用户当前场景、不加入构建列表、不自动播放声音。

## 最新实现同步

首次检查时右键为角色周围即时攻击，幸运时全房间伤害。在本次工作期间观察到新增 BlastProjectile，右键已更新为瞄准发射并在接触或到期时爆炸，幸运弹扩大范围。后续特效应以最新瞄准弹体为准，不继续按旧全场机制制作。

同期观察到三地区、Room、BossBrain、Upgrades、Art 加载器和 Resources/Art 像素素材已加入。PlayerStats 当前有移动 4.5、冲刺冷却 1.2 等数值；旧检查中的移动 7 和四波流程已经过时。静态预览不硬改这些数值。预览只是独立美术评审，不声称已同步所有玩法变更。

## 最小接入建议

角色美术放到独立 Visual 子物体，保留根物体的 Rigidbody2D 与碰撞大小。新 Art.Get 已使用 Resources/Art，PixelArtImporter 只作用于该路径且 PPU 为 16；CodexArt 当前是独立高分辨率方向稿，不可直接覆盖既有小尺寸帧。接入前应重新确认 ShowState 的染色和动画引用，避免整套彩色图乘错颜色。

HUD 当前为 uGUI，参考分辨率 1280×720，底部已有 1 到上限的数字轨。保留这个有用的信息结构再美化，不要直接删掉。中文需要包含实际所用字形的字体资产；本次 Unity 预览使用英文和数字，中文策划说明保留在项目文档。

摄像机与角色世界尺度当前不同于计划书中的低分辨率假设。Codex 没有修改全局相机、像素比例、输入、包依赖或渲染设置。

## 同步机制

`Design/Tools/watch-project.mjs` 每 10 秒观察 Assets、Packages、ProjectSettings 与本文件夹中的 Claude 状态文件。Runtime/latest.json 是最近完整快照，changes.ndjson 是变更事件，heartbeat.json 是进程心跳。只记录路径、时间、大小和哈希，不执行修改过的脚本、不审查代码、不向 Claude 发送提示。

正在运行的 Claude 会话不保证自动重新读取根 CLAUDE.md。请由用户提醒当前会话读取本交接；读到后请在 CLAUDE_STATUS.md 留下确认。未读到确认前，交接状态为等待接收。
