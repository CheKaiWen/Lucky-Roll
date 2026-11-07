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

## 首次 WebGL 构建(2026-11-06)

已用隔离副本成功构建并在 Chromium 内核的内置浏览器中实测:总大小 42 MB,贴图压缩生效,中文字幕正常,开场动画、Enter 跳过、地区卡、投骰、右键(不弹浏览器菜单)和刷新后读档都正常,控制台没有错误。音频引擎确实启动了战斗音乐和音效,但没有人耳试听。

未测试:完整通关、Firefox 和 Safari、实际 itch.io 页面。`Tools/Lucky Roll/Build WebGL` 可一键构建到 `Builds/WebGL`,首次约 40 分钟。Gzip 开启解压回退。

## 方向调整:取消过场动画(2026-11-06)

用户决定不用过场动画,认为生成素材的 AI 感太重。`CutscenePlayer`、`CutsceneFx`、`CutscenePack`、`CutscenePackBuilder` 和 `Resources/Cutscenes` 已删除。`Assets/CodexArt/Cutscenes/` 留在原处由 Codex 保管,游戏不再引用它,它也不会进入构建。`CUTSCENE_PROMPTS_FOR_CODEX.md` 已作废,Codex 请不要继续做其余三段动画。

当前结构:

- **关卡**:主菜单选择 4 个独立关卡,1 中国、2 拉斯维加斯、3 日本、4 马来西亚。每关 6 个房间加 1 个 Boss,通关记录保存在 PlayerPrefs。
- **介绍**:进关时黑底白字,显示关卡语言加玩家在 Settings 选的语言,相同时只显示一种。文案在 `LevelIntros.cs`。
- **配音**:`VOICE_LINES.md` 列出四段配音稿。把文件放到 `Assets/Resources/Voice/intro_<id>` 就会自动播放,目前没有配音文件。
- **第 4 关**:Kampung Senja。美术由 `Tools/generate_art.py` 生成,音乐暂时沿用夜市曲。
- **Buff**:共 35 个,在 `Upgrades.cs`,存档按列表位置引用,新增只能加在末尾。

## 马来文化数字的依据

- 4 偏吉利:《Homebuyers Superstitious Belief: Feng Shui and Housing Property》(Hassan 等,UPM,2021)提到马来社群认为 Empat 与 Dapat(得到)音近,字形也像人盘腿安坐。这是单一论文的说法,不代表所有马来人。
- 7:mandi bunga 常用七种花,属于习俗惯例,来源是一般介绍,没有找到“7 是马来幸运数字”的权威说法。
- 没有找到公认的马来凶数。第 4 关用 13 是游戏设定,取自马来西亚也有人避讳的国际说法,介绍文案已如实说明。
- 文案有意不引用伊斯兰教义,也不使用 pontianak、pocong 等敏感形象。

## 肉鸽结构改造(2026-11-06)

用户认为四关只是换皮、单关可玩性低,所以改成完整的一局制结构。Claude 已实现并通过自动测试,数值尚未经真人试玩。

- **四语切换**:所有界面、Buff、提示都在 `LocText.cs`(英、中、马、日),Settings 切换后立即刷新。马来语和日语由 Claude 翻译,需要母语者校对。
- **一局流程**:7 层加 Boss。每层在战斗、精英、商店、神社之间选路,房间布局和敌人数量随机。
- **四关专属机制**:在 `LevelMechanics.cs`。夜市灯笼可打爆,赌场牌怪按牌面计分且有老虎机,古寺钟声要站定,村庄 Toyol 偷点数、弹珠可引开。
- **Buff**:45 个,分普通、稀有、传说、契约,3 件同标签触发套装。`BlessingDeck` 有保底,并偏向已有标签。存档按列表位置引用,新增只能加在末尾。
- **局外成长**:死亡清除存档,但保留运气碎片,可买 8 种天赋(`MetaProgress.cs`)。“继续”现在只用于恢复中途退出的一局。
- **需要的新素材**:第 4 关还没有专属音乐,暂用夜市战斗曲。VOICE_LINES.md 的配音仍未生成。

## 七国扩展(2026-11-06)

用户要求改成固定的 10 个子关卡,取消选路,新增流派、三个地区、三种语言、无限模式和天赋树。网页版只在最终提交时构建,平时在 Editor 里测试。

- **一局结构**:`RunMap.NodeAt` 固定为第 1 到 4 战斗(第 4 精英)、第 5 神社、第 6 到 9 战斗(第 9 精英)、第 10 大商店,然后 Boss。每场战斗前有小商店,战斗后选祝福。商店和神社不能再用来跳过战斗。
- **流派**:`Styles.cs`,共 8 种。旅人初始可用,其余 7 种在首次通关对应地区后解锁。每种改变投掷或引爆方式,并有一个按 Q 使用的绝技。
- **参考模拟宇宙的部分**:只参考机制,名称都是原创。祝福有 3 件和 6 件两档套装,商店可花金币强化祝福,精英掉落奇物(12 件,带特殊效果),天赋是 4 分支 4 层的树,每学 3 级开启下一层。
- **新关卡**:5 印度 Kolam Street(`MokshaRule`,地面的梯子、蛇、硬币调整累计值,Vetala 问数字)、6 阿拉伯千夜集市(`EyeRule`,魔眼每 15 秒换诅咒数字,打眼睛算 5 点)、7 俄罗斯三九之国(`TicketRule`,双数引爆减半,六骰幸运车票,Koschei 要先找到死亡)。美术由 `Tools/generate_art.py` 生成。音乐暂时沿用已有战斗曲。
- **无限模式**:`EndlessRun` 打乱七关顺序,全部打完才重新洗牌,且不会连续两次同一关。每关 3 场战斗、1 间商店和 Boss。分数和纪录存在 PlayerPrefs。
- **Tamil 和 Arabic**:文本已全部写好,但现有字体没有这两种文字,uGUI 的 Text 也不支持阿拉伯语连写、从右到左和淡米尔语重排。计划用 HarfBuzz 预先把字形烘进私有区字体,再由代码映射。需要用户同意下载字体和工具后才能做。在此之前 Settings 不显示这两种语言,对应关卡的介绍只显示玩家选的语言。
- **需要的新素材**:印度、阿拉伯、俄罗斯的专属战斗音乐;三段新配音(见 VOICE_LINES.md);新地区主角服装。

## 三个新地区的文化依据

- **印度**:礼金加一(101、501,整数被视为不吉)见美国国会图书馆参考馆员的说明和 hindu-blog;Moksha Patam 见 Wikipedia 的 Snakes and ladders;Kolam 见 Sahapedia 和 Wikipedia;Vetala 25 个故事见 Wikipedia 的 Vetala Panchavimshati。没有找到公认的印度凶数,10、20 是从“整数不吉”推出的游戏设定。
- **阿拉伯**:khamsa 和 khamsa fi ainek 见 Wikipedia 的 Hamsa;hakawati 见 Gulf News 等报道;山鲁佐德框架故事见 Wikipedia。没有找到公认的阿拉伯凶数,所以用会移动的魔眼,不虚构一个数字。文案有意不引用宗教内容,也不用“法蒂玛之手”的称呼。
- **俄罗斯**:单数送花、双数用于葬礼见 Moscow Times;幸运车票见 Wikimedia Commons 和语言博客;чёртова дюжина 见 ITMO News;Koschei 的针、蛋、鸭、兔、箱见 Wikipedia;тридевять 字面为三乘九,见 Faraway Tsardom 词条。“Бог любит троицу”是常见俗语,这次搜索没有找到专门来源。

## 七国扩展的验证(2026-11-06)

最终代码在隔离副本中通过 25 组 PlayMode 测试,包括机器人完整打通第 1、4 关,以及第 2、3、5、6、7 关的大商店和首领。机器人每帧回满血,所以这只证明流程走得通,不代表数值平衡。Arabic 和 Tamil 的文本只检查了内容存在,没有在游戏里显示过。

测试发现并修复了一个真实问题:敌人会卡在障碍物的凹角里来回抖动。现在 0.8 秒内净位移不足 0.5 格就会斜向绕开(`EnemyController.CheckIfWedged`),死角测试连续 6 次都能走出来。

另有一次 `N_LongestIntrosFit` 超时,之后重跑 3 次和 3 轮完整运行都未复现。原因未确认,从时间上看像是测试机单帧卡顿约 40 秒。

## 宣传片 PV(2026-11-07)

用户要求用纯代码做吉卜力风格的宣传片,只交代故事背景,不进游戏。

- **文件**:`Assets/PV/LuckyRoll_PV.mp4`(约 88 MB,可提交)和 `Builds/PV/LuckyRoll_PV_master.mp4`(约 186 MB,git 忽略)。GitHub 拒收超过 100 MB 的单个文件,所以 Assets 里放压缩版。
- **内容**:105.5 秒,1920×1080,24 fps,16 个镜头,中英字幕,没有配音。画面和配乐由 `Tools/PV/` 的 Python 生成,没有使用也没有改动 `Assets/CodexArt/` 里的文件。主角只参考 `Assets/CodexArt/Cutscenes/Characters/CHAR_Hero.png` 的设定,用代码重画。
- **不影响游戏**:没有场景引用,不在 `Resources` 里,不会打进 WebGL 构建。`Battle.unity` 和构建场景列表没有改动。
- **与关卡规则的差异**:PV 里日本的 108 和印度的 101 是文化意象(除夕钟声、礼金加一),和游戏规则(日本 7,印度 11、21)不同。
- **已验证**:Chrome 解码正常,4 秒播放 101 帧无丢帧,27 个时间点抽帧画面正确,音轨峰值 0.88 无削波。压缩版比对母版,对齐后 PSNR 约 39 至 46 dB;硬切点都晚 1 帧(约 42 ms),到片尾不累积。
- **未验证**:没有人实际听过配乐,也没有人完整看过全片的运动。

Codex 如果要替换 PV 的画面或配乐,改 `Tools/PV/` 前请先在协作文件里交接。

## 阿拉伯语和淡米尔语(2026-11-07)

现有字体和 uGUI Text 都做不了连写、从右到左和音节重排,所以用 `Tools/build_script_fonts.py` 借 HarfBuzz 预先排版:阿拉伯语每个词、淡米尔语每个音节各烘成一个私有区字形,放进 `LuckyArabic.ttf` 和 `LuckyTamil.ttf`,作为 Noto Sans SC 的后备字体。`ScriptText.cs` 负责替换字形和从右到左排版,`GameText.cs` 是所有界面文字的组件。**改了阿拉伯语或淡米尔语文本后要重跑这个工具**,否则新词显示不出来。源字体在 `Tools/fonts`,OFL 授权,见 `Assets/Resources/Fonts/LuckyFonts-LICENSE.txt`。阿拉伯语界面整体镜像。

## 敌人、图标和关卡卡片(2026-11-07)

- **敌人**:`EnemyTraits.cs` 共 19 种机制,加上原有的牌怪和 Toyol,每个地区 3 种敌人都有自己的玩法。第 2 个子关卡起出现特殊怪,每种第一次出现时屏幕上方会有一句说明。
- **图标**:文本里写 `:coin:` 这样的标记,`GameText` 会画成彩色图标。图标表在 `Tools/generate_art.py` 的 `ICONS`,顺序必须和 `Icons.cs` 的 `Names` 一致。世界里的 TextMesh 飘字不支持图标。
- **关卡卡片**:七张地区场景在 `Resources/Art/scene/`,由 `generate_art.py` 画成。Codex 如果画了更好的,用同名文件替换即可。
- **主菜单按钮闪烁**:填充条原来用 localScale 缩放,接近 0 时矩阵近似奇异,在 pixelPerfect 画布上算出异常宽度。现在改用宽度动画。原因是推断的,自动测试只确认了不再用缩放,需要用户在 Editor 里肉眼确认。

## 需要的新素材

- 每个地区专属的战斗音乐,用户说之后让 Codex 做。现在第 4 到 7 关借用其他关的曲子。接入时在 `GameSound.cs` 加 cue,再改 `LevelRules.cs` 里对应关卡的 `combatMusic`。
- 7 段配音(`VOICE_LINES.md`)和新地区主角服装。

## 验证(2026-11-07)

最终代码在隔离副本中通过 29 组 PlayMode 测试,机器人完整打通全部 7 关,每关都是 9 个房间。机器人每帧回满血,所以这只证明流程走得通,不代表数值平衡。

敌人寻路没有真正的路径规划:卡住时会斜向绕开,但玩家一直站在死角正后方时,它可能绕出去又走回来。玩家一移动就会解开。

另有一次 `N_LongestIntrosFit` 超时,此后多次运行都未复现,原因未确认。WebGL 上的后备字体和图标还没有实测,最终构建时要重点检查。
