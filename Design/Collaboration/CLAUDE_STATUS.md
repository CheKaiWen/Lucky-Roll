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
