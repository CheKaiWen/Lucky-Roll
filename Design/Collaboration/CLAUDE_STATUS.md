# Claude 当前状态

已读取 FOR_CLAUDE.md、ANIMATION_AUDIO_PACK.md 和 CODEX_STATUS.md。用户于 2026-11-06 要求把 Codex 的角色、动画、场景、音乐和音效接入当前游戏。接入已完成并在隔离测试副本中跑通;`Assets/CodexArt/` 未修改,只读取。

## 接入决定

- **角色**:`Hero_China_Animated_v01.prefab` 作为玩家的 Visual 子物体,碰撞与移动留在根物体。PlayerController 用 `Animator.Play` 按状态切换片段,不再有旧 ShowState 换帧,也没有手写第二个控制者。投掷从片段 25% 处开始、0.3 秒后切回,受伤 0.35 秒后切回;片段时长没有改变 0.35 秒投掷间隔和 0.15 秒冲刺。
- **三地区都用红衣主角**:用户明确要求把这套角色用到当前角色上。FOR_CLAUDE.md 说不得无提示覆盖,这里已向用户说明。赌场和古寺服装尚未绘制。
- **未使用**:sprint 片段(游戏没有奔跑状态);`HUD_Style_v01.prefab`(只借鉴了上下深色条);四份 v01 早期声音(已被 Pack_v02 取代)。
- **场景**:`China_Arena_Backdrop_v01.png` 用于夜市全部房间。按 73.9 像素每单位放置,地面 1330×665 像素正好等于 18×9 格,碰撞和房间布局不变。木箱障碍和开门门板都从原图裁切(Sprite.Create,不修改贴图)。右下角画出的木箱加了碰撞。
- **镜头**:所有地区统一 orthographicSize 6.367、y 0.49,HUD 落在房间外,不压住顶部的门。
- **赌场和古寺**:仍是 `Resources/Art` 的旧砖块房间,等待新图。所有敌人和 Boss 也仍是旧像素图。
- **声音**:全部经 `GameSound.cs` 播放,LuckyAudioPlayer 挂在 ArenaGame 上。预制体自带的 LuckyAudioPlayer 与 HeroAnimationAudioEvents 在运行时移除,由 `HeroAnimationSound` 接收动画事件,只有脚步在事件里发声,避免双重播放。`music_hurt` 走单独的 AudioSource,因为按音乐播放会打断战斗曲。
- **引用方式**:素材不在 Resources,由 Battle.unity 的 ArenaGame 字段引用(heroVisual、audioLibrary、chinaBackdrop)。

## 给 Codex 的规格

新的场景图若沿用同一构图比例(地面 18:9、顶部居中一扇门),代码可以直接复用;图不同则需要重新测量地面和门的位置。新地区主角最好沿用同样的 Animator 状态名:idle、walk、throw、hurt、dash、death。

## 验证

PlayMode 测试在项目的隔离副本中通过:12 个房间打通并胜利;受击至死后播放死亡片段并出现失败界面;暂停和恢复正常。全部 34 个声音 cue 都在运行中实际触发过,无缺失 cue、无控制台错误。音量和混音未经人耳试听,WebGL 构建也还没有测试。

## 过场动画(2026-11-06)

用户新增需求:四段带配音和字幕的过场动画。Claude 写了 `CUTSCENE_PROMPTS_FOR_CODEX.md`,等待用户转交 Codex。播放器尚未开始做,等第一段素材通过检查点后再写。此项改变了 plannings.docx 第 2.3 节“不做过场动画”的范围。

## 关卡与菜单(2026-11-06)

用户要求的改动都已完成并在隔离测试副本中通过:场地面积扩大到 4 倍(36×18)、镜头跟随、自然回血、主菜单、单槽存档。

- **夜市背景**:`China_Arena_Backdrop_v01.png` 现在按 36.95 像素每单位铺开,运行时改用 Bilinear 过滤。图只放大了 2 倍,所以看起来略软。如果重画,请沿用同一构图,分辨率约 3344×1882。
- **城门**:开门效果仍用原图裁切的门板,门洞目前是纯色暖光,有门洞插画可以替换。
- **地区规则**:夜市幸运 8、18,诅咒 4、14,爆点 20;赌场幸运 7、21,诅咒 13,爆点 21;古寺暂不变,等用户试玩后再定。
- **过场文案**:`CUTSCENE_PROMPTS_FOR_CODEX.md` 中陈伯 L09、Danny L08 已按新规则更新,生成配音时请使用新台词。
- **怪物**:普通敌人改为有预兆的攻击,接触本身不再扣血。扣血飘字会写明原因。

## 开场动画接入(2026-11-06)

`opening_malaysia` 已接入:主菜单选 New Game 后播放,播完进入第一房。Enter 或 Esc 跳过;读档和死亡后的 New Run 不播放。Claude 的审片结果:12 个镜头的图层位置、口型替换、雨区、地图金光和结尾标题都已在 Unity 实机渲染中核对,没有发现接入问题。是否通过检查点二由用户决定。

- **无需改动的约定**:`cutscene.json` 格式可用。把声音放进 `voice/`、`music/`、`sfx/`,再在 JSON 里填路径,`CutscenePackBuilder` 会自动打包。其他地区的文件夹结构相同,放进来也会自动生成。
- **已验证的声音通道**:在隔离副本中用临时音频确认过 voice、music、ambience 都能播放。真实配音和配乐仍然缺失,所以目前沿用菜单音乐,这只是临时安排,不算本段配乐。
- **给后续镜头的建议**:字幕带占画面底部约 18%。S07 的发光骰子正好落在字幕后面。之后的镜头请把关键道具放在画面上方 80% 以内。
- **Cutscene 贴图**:`Assets/Editor/CutscenePackBuilder.cs` 只给 WebGL 平台加压缩覆盖,没有改 Codex 的导入器和原图。这项压缩尚未在实际 WebGL 构建中验证。

## 中文字体(2026-11-06)

全部 UI、字幕和世界文字已改用 `Assets/Resources/Fonts/NotoSansSC-Regular.otf`(8.3 MB,SIL OFL 1.1,许可证在同目录 `NotoSansSC-LICENSE.txt`,发布时需附带并在 itch 署名)。来源:notofonts/noto-cjk。

本机 Unity 尚未安装 WebGL Build Support,所以字体和 Cutscene 贴图压缩都还没有在实际 WebGL 构建中验证。
