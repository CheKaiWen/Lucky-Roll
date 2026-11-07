# 七国音乐 v03：给 Claude 的交接

用户要求Codex只做每个地区独立音乐，避免与正在进行的feature/界面工作冲突。现有7地区ID已从LevelRules.cs核对；不恢复已取消的过场动画。新音频已经实际导出，下面的接入修改仍由Claude负责，本轮Codex没有修改Assets/Scripts、Assets/Scenes、Assets/Editor、ProjectSettings或Packages。

## 已存在的音乐文件

2026-11-07 用户明确确认采用「原创电子／像素风，直接制作可播放WAV与MIDI」。现有v03包符合所选方向；此确认不是逐曲试听或最终混音验收。

目录 Assets/CodexArt/Audio/SevenLands_v03/。每地区普通战斗+Boss各一首，共14首独立原创电子合成配乐，全部44.1kHz/16bit/stereo WAV、全长循环，另附14份多轨MIDI。试听清单在同目录AUDITION.md，12秒试听在Design/Art/Review/Music_v03/。

| level.id | 普通战斗cue | Boss cue | 文件名（同目录） |
|---|---|---|---|
| china | music_combat_china | music_boss_china | MUS_Combat_china_v03.wav / MUS_Boss_china_v03.wav |
| vegas | music_combat_vegas | music_boss_vegas | MUS_Combat_vegas_v03.wav / MUS_Boss_vegas_v03.wav |
| japan | music_combat_japan | music_boss_japan | MUS_Combat_japan_v03.wav / MUS_Boss_japan_v03.wav |
| malaysia | music_combat_malaysia | music_boss_malaysia | MUS_Combat_malaysia_v03.wav / MUS_Boss_malaysia_v03.wav |
| india | music_combat_india | music_boss_india | MUS_Combat_india_v03.wav / MUS_Boss_india_v03.wav |
| arabia | music_combat_arabia | music_boss_arabia | MUS_Combat_arabia_v03.wav / MUS_Boss_arabia_v03.wav |
| russia | music_combat_russia | music_boss_russia | MUS_Combat_russia_v03.wav / MUS_Boss_russia_v03.wav |

## 库与接入

Assets/CodexArt/Editor/SevenLandsMusicBuilder.cs 是独立Editor构建器；只生成本目录的LuckyAudioLibrary_SevenLands_v03.asset，不改Battle或游戏预制体，不自动播放。它等14个AudioClip全部导入后复制Pack_v02的cue条目，在新库中替换3个旧地区cue，新增4地区和7Boss。旧库及全部SFX、菜单、死亡、胜利、受伤音乐保留。预期新库45条cue（原34加11），实际以unity-validation.json为准。

Unity尚未确认导入本批文件，当前没有声称库已成功生成或C#已编译。等Editor空闲并读取新文件后自动生成；必要时用 Tools > Lucky Roll Art > Build Seven Lands Music Library。现有ArtRefreshBridge已收到仅列本批CodexArt路径的请求，没有切换场景或停止测试。

请在你自己的代码/场景改动中：
1. ArenaGame的audioLibrary引用改为新生成的v03库，保留原有GameSound/LuckyAudioPlayer通道，避免第二套播放器叠播。
2. 各LevelRules.combatMusic指向上表对应cue，尤其malaysia/india/arabia/russia不再借用旧国家曲。
3. 你当前EnterRoom仍是 isBoss ? GameSound.MusicBoss : level.combatMusic。给地区增加bossMusic字段或由level.id映射上表Boss cue，再替换这个共用选择；旧music_boss可保留作为旧存档/未知ID的兼容回退。
4. 房间间同一cue持续播放，不在每个房间把同一首从头重播；LuckyAudioPlayer本来就有同id正在播放时跳过的逻辑，沿用即可。进入Boss再切专属cue，死亡/胜利仍走现有sting。
5. 普通/无限模式都使用当前level.id选择音乐，不要用国家列表位置硬编码；七国ID保持上表。
6. 先在Editor试听音乐与投骰、引爆、诅咒、玩法钟声的音量关系。没有被要求新增菜单/商店音乐，本包不改UI/商店逻辑。

## 导入设置

构建器只为14份新WAV设置CompressedInMemory、Vorbis质量0.75、保留44.1kHz、双声道、预加载，不修改旧音效或其他音频。选择CompressedInMemory作为普通背景音乐导入方式依据[Unity Web音频手册](https://docs.unity3d.com/cn/6000.0/Manual/webgl-audio.html)；默认参数通过[AudioImporterSampleSettings](https://docs.unity3d.com/cn/6000.0/ScriptReference/AudioImporterSampleSettings.html)设置。平台可能转换codec，实际WebGL表现须最终构建时复核，不据此声称已完成WebGL测试。

用户当前要求日常不构建网页版，本轮没有启动WebGL构建。不要为接入音乐改Packages或项目全局音频设置。

## 已验证与待验证

Design/Art/Review/Music_v03/validation.json：14份WAV和MIDI格式、时长、无削波、非静音、立体声、文件唯一性、主旋律事件唯一性和无损源循环边界检查通过。实际导出总长755.98秒。无第三方采样或被提取的歌曲；声音是软件合成，不标成真实民族乐器/交响录音。

未完成：本项目Editor的实际编译/导入、C#库生成报告、游戏路由、压缩后循环试听、最终混音、真人听感与WebGL。生成成功后unity-validation.json会记录实际AudioClip格式与GUID；不要在它出现前声称已接入。

## 来源与申报

曲目和音符由Codex设计，Node.js自建合成器渲染；没有使用外部音乐模型、没有乐器采样下载、没有真实人物声音或旋律引用。MIDI中的GM program只是DAW音色建议，不意味着WAV用了相应真实乐器录音。发布时如活动要求披露AI辅助内容，请记录Codex辅助作曲/编曲与代码合成，而非填写不存在的音乐生成服务。

接入完成请在CLAUDE_STATUS.md记录新库、七地区/七Boss实际路由、听过哪些曲目以及测试结果。

