# 《幸运旅骰 Lucky Roll》过场动画制作任务书

> 致 ChatGPT Codex。这份文件就是完整任务,请从头读到尾再动手。
> 接收方:Codex。游戏接入:Claude。最终决定:用户。

---

## 0. 任务总览

为游戏制作 4 段过场动画,带配音、字幕和专属配乐。

| ID | 播放时机 | 地区 | 介绍人 | 配音语言 | 目标时长 |
|---|---|---|---|---|---|
| `opening_malaysia` | 按 START 之后 | 马来西亚 | 妇女 Auntie Mei | 华语 + 马来语,夹少量英语 | 约 85 秒 |
| `region_china` | 第一关之前 | 灯笼夜市 | 老人 陈伯 | 普通话 | 约 55 秒 |
| `region_vegas` | 第二关之前 | 霓虹赌场 | 青年 Danny | 美式英语 | 约 60 秒 |
| `region_japan` | 第三关之前 | 山中古寺 | 少女 Hana | 日语 | 约 70 秒 |

**画面规格的核心决定:** 这不是逐帧手绘动画,也不是像素画。做法是**高精度日系二次元手游 PV 风格的分层插画**:每个镜头由背景、中景、角色、前景等透明图层组成,由 Claude 在 Unity 里做视差推拉、飘动粒子、淡入淡出和简单口型。这样画面可以很精致,角色在各镜头保持一致,文件也够小,能跑在 WebGL 上。

### 必须按顺序执行,并在两个检查点停下

**第 1 步:盘点能力。** 先告诉用户你实际能用什么工具来做:图像、配音、音乐。不要假设。

**第 2 步:只做 5 张角色设定图(第 3 节)。然后停下,等用户确认。** 这是**检查点一**。角色没定下来之前,不要生成任何镜头。

**第 3 步:只做 `opening_malaysia` 的全部内容。然后停下,等用户和 Claude 确认。** 这是**检查点二**。Claude 会先把它接进游戏试看,再决定其余三段是否沿用同一做法。

**第 4 步:** 确认后再做 `region_china`、`region_vegas`、`region_japan`。

### 诚实规则

- 你如果没有真实的配音或音乐生成工具,**不要用程序合成来冒充**。之前的音乐是程序合成的,它做不到交响乐质感。
- 这种情况下:把本文件的配音稿和音乐 prompt 整理到 `Assets/CodexArt/Cutscenes/EXTERNAL_TOOL_PROMPTS.md`,告诉用户需要用哪类外部工具,由用户去生成,再把文件放回来。
- 需要临时占位时,文件名必须带 `_PLACEHOLDER`,并在状态文件中写明。
- 不要声称完成了实际没有完成或没有听过、看过的内容。

---

## 1. 交付规格

### 1.1 文件夹

全部放在 `Assets/CodexArt/Cutscenes/`。不要改动 `Assets/Scripts`、`Assets/Scenes`、`Assets/Resources`。

```text
Assets/CodexArt/Cutscenes/
  Characters/                 角色设定图
  opening_malaysia/
    images/                   s01_bg.png, s01_char.png, s01_fx.png ...
    voice/                    op_L01.wav ...
    music/                    MUS_Cutscene_Opening.wav
    sfx/                      环境声
    cutscene.json             时间轴(格式见第 8 节)
  region_china/   (结构同上)
  region_vegas/   (结构同上)
  region_japan/   (结构同上)
```

### 1.2 图像

- 背景 1920×1080 PNG,不透明。
- 图层 PNG,透明通道干净,边缘没有白边和杂色,主体周围留足够空白,方便移动。
- 为了做推拉,背景的重要内容放在中央 85% 以内,不要贴边。
- **图中不要有可读文字**:招牌、标语用无法辨认的图形代替。AI 写的字容易出错,所有文字由 Claude 在 Unity 中叠加。数字例外,见各镜头说明,生成后必须逐张核对数字是否正确。
- 角色特写需要额外两个变体用于简单口型:`_mouth_open`(张嘴)和 `_blink`(闭眼),其余像素完全一致。
- 不要放进 `Assets/Resources/Art/`。那里的导入器会把图片设成像素风的 Point 过滤。这批图用 Bilinear、不生成 Mipmap。

### 1.3 声音

- 配音:每句一个 WAV,44.1 kHz,16 位,单声道。去掉头尾空白,不要混入背景音乐。
- 音乐:44.1 kHz,16 位,立体声。**单次播放,不循环**,结尾要有收束,时长与该段动画一致。
- 环境声:可循环 WAV。
- 响度:配音约 -16 LUFS;音乐约 -20 LUFS,保证人声清楚。

### 1.4 字幕

字幕不做进画面。写进 `cutscene.json`,每句同时提供 `zh` 和 `en`,由 Claude 渲染。

配音稿表格里没有单独列出的字幕语言,直接用配音原文:中国段的 `zh` 就是普通话配音文本,赌场段的 `en` 就是英语配音文本。

---

## 2. 统一美术风格

下面的 STYLE BLOCK 要附加到**每一个**图像 prompt 的末尾。

```text
STYLE BLOCK:
Premium Japanese-style anime key visual, as used in the promotional cinematics of high-end mobile RPGs. Polished digital painting with clean confident line art, soft cel shading layered with painterly rendering, luminous rim light, atmospheric depth, rich cinematic color grading, delicate detail in hair, fabric and jewelry, expressive eyes. Composition reads like a film frame, 16:9. Mood: warm, slightly eerie, wonder rather than horror. High resolution, sharp focus on the subject.

NEGATIVE: no pixel art, no chibi proportions, no 3D render look, no photorealism, no readable text, no letters, no logos, no watermark, no signature, no real brands, no real people, no gore, no sexualized depiction, no extra fingers, no distorted hands, no duplicate characters.
```

**不要**在任何 prompt 里写具体游戏、公司或画师的名字,也不要模仿特定作品的角色和标志性设计。这是原创作品。

### 共用色彩

| 用途 | 色值 |
|---|---|
| 墨色暗部 | #171526 |
| 主角珊瑚红 | #E96854 |
| 灯笼琥珀 | #F6BA61 |
| 幸运金(骰子发光专用) | #FFD65C |
| 诅咒紫 | #B17BE8 |
| 象牙白 | #FFF1CD |

幸运金只用在骰子发光和关键强调上,让它成为全片的视觉线索。

---

## 3. 角色设定图(检查点一)

每位角色一张:正面全身、侧面全身、三个表情头像,纯浅灰背景。之后所有镜头都以这张图作为身份参考,服装、发色、配饰不能变。存到 `Characters/`。

### 3.1 主角(`CHAR_Hero`,无台词)

策划设定:不预设性别与名字,玩家自己代入。必须和游戏内红衣角色明显是同一人。参考 `Assets/CodexArt/Textures/Hero_China_Idle_v01.png`。

```text
Character design sheet of an original young adult traveller, age about 20, deliberately androgynous, slender build with normal adult proportions. Tousled voluminous dark plum hair with a single upward ahoge strand, warm amber eyes. Coral-red short jacket in a modern Chinese-inspired cut with gold frog-button closures, long cream scarf that trails in the wind, dark plum loose trousers, dark travel boots, small canvas satchel. A small golden square dice charm hangs at the waist. Carries a white six-sided die with soft gold inner glow in the right hand. Quiet, curious, determined expression. Front view, side view, three facial expressions (calm, startled, determined), plain light grey background.
```

### 3.2 马来西亚介绍人 Auntie Mei(`CHAR_AuntieMei`)

```text
Character design sheet of an original Malaysian Chinese woman, age about 50, owner of an old neighbourhood sundry shop. Warm, sharp-eyed and funny, the kind of auntie who scolds you and then feeds you. Short permed black hair with a few grey strands, reading glasses on a beaded chain, modest short-sleeved batik blouse in teal and ochre floral pattern, simple knee-length dark skirt, apron with a small coin pouch, jade bangle, comfortable sandals. Natural, dignified, not a caricature. Front view, side view, three facial expressions (scolding, serious, warm smile), plain light grey background.
```

### 3.3 中国介绍人 陈伯(`CHAR_ChenBo`)

```text
Character design sheet of an original elderly Chinese man, age about 75, a street storyteller at a lantern night market. Thin, upright, kindly and mischievous eyes, neat white hair and short white beard, deep wrinkles rendered with care and dignity. Wears a plain dark indigo traditional cotton jacket with cloth buttons, grey cloth shoes, holds a worn folding fan and a small clay teacup. Front view, side view, three facial expressions (storytelling smile, grave, knowing wink), plain light grey background.
```

### 3.4 拉斯维加斯介绍人 Danny(`CHAR_Danny`)

```text
Character design sheet of an original young American man, age about 25, a casino card dealer on his break. Lean, relaxed, charming, quick smirk. Short dark wavy hair, light stubble. Black dealer vest over a white shirt with sleeves rolled up, undone bow tie hanging loose, dark trousers, polished shoes. Rolls a single poker chip across his knuckles. Front view, side view, three facial expressions (easy grin, raised eyebrow, sincere), plain light grey background. The chip has no logo or text.
```

### 3.5 日本介绍人 Hana(`CHAR_Hana`)

她是寺院的帮工,不是巫女。巫女属于神社,这里的场景是佛教寺院。

```text
Character design sheet of an original Japanese young woman, age 18, who helps look after an old Buddhist mountain temple. Calm, gentle, a little melancholy, modest and fully covered. Long straight black hair tied low with a plain white cord. Wears a simple indigo samue work outfit under a plain dark grey haori, white tabi and straw sandals, simple wooden prayer beads around the wrist. Holds a small paper lantern. Not a shrine maiden, no red and white miko outfit. Front view, side view, three facial expressions (gentle, sorrowful, resolute), plain light grey background.
```

---

## 4. 开场动画 `opening_malaysia`

**剧情:** 雨夜,旅行者在马来西亚老街捡到神秘骰子,杂货店的 Auntie Mei 告诉你它的来历,送你上路。

**文化边界:** Auntie 讲的是自己街坊的日常,不代表任何族群的集体信仰。不要把数字迷信或赌博和马来社群、穆斯林联系在一起。不出现万字票、赌博场面。

### 4.1 配音稿

声音:50 岁左右的马来西亚华裔女性,嗓音有烟火气,语速快,语气又凶又暖。华语带马来西亚口音,马来语要自然地夹在句子里。不要用播音腔,不要用中国大陆或台湾口音。

| 句 | 配音文本 | 中文字幕 | English subtitle |
|---|---|---|---|
| L01 | Aiyo, hujan lebat lagi. 这种天气还在外面走? | 哎呀,又下大雨了。这种天气还在外面走? | Aiyo, pouring again. Who walks around in this weather? |
| L02 | Eh, adik! Jangan pegang! 那种东西不要乱捡 lah! | 喂,年轻人!别碰!那种东西不要乱捡啦! | Hey, kid! Don't touch it! You can't just pick that up! |
| L03 | Alamak... 来不及了。 | 糟了……来不及了。 | Alamak... too late. |
| L04 | 我们马来西亚 ah,什么人都有。Melayu, Cina, India, semua kawan. 相信的东西也都不一样。 | 我们马来西亚啊,什么人都有。马来人、华人、印度人,都是朋友,相信的东西也都不一样。 | Here in Malaysia, we have everyone. Malay, Chinese, Indian, all friends. And everyone believes something different. |
| L05 | 有人看日子,有人看门牌。有些车牌 ah,harga lagi mahal daripada kereta! | 有人看日子,有人看门牌。有些车牌啊,比车子还贵! | Some go by dates, some by house numbers. Some number plates cost more than the car! |
| L06 | 说真的,我也不是什么都信。Tapi 这颗骰子,不一样。 | 说真的,我也不是什么都信。但这颗骰子不一样。 | Honestly, I don't believe everything. But this die is different. |
| L07 | 它会吸运气。Tapi 你走到哪里,那里的人怕什么,它就放大什么。 | 它会吸运气。可是你走到哪里,那里的人怕什么,它就放大什么。 | It drinks up luck. But wherever you go, whatever people fear there, it makes that bigger. |
| L08 | 丢掉也没用。它自己会 balik。 | 丢掉也没用。它自己会回来。 | Throwing it away won't help. It comes back. |
| L09 | 灯笼夜市、霓虹赌场、山中古寺。Jalan terus,一直走到最后那口 loceng。 | 灯笼夜市、霓虹赌场、山中古寺。一直走,走到最后那口钟。 | The lantern market. The neon casino. The mountain temple. Keep walking, all the way to the last bell. |
| L10 | Nah,拿着。Makan dulu 才走! | 拿着。吃饱了才走! | Here, take this. Eat first, then go! |
| L11 | Hati-hati ah. Semoga bernasib baik! | 路上小心啊。祝你好运! | Take care, ah. Good luck! |

配音工具读不好混合语言时,按语言拆句分别生成再拼接。优先保证马来语发音正确。

### 4.2 分镜

时间是参考值。以实际配音时长为准,调整后写入 `cutscene.json`。

**S01 · 0:00–0:07 · 雨夜老街(无对白)** 镜头:缓慢横移。图层:bg + 雨 fx。

```text
Wide establishing shot of an old Malaysian shophouse street at night in heavy tropical rain. Two-storey pastel colonial-era shophouses with wooden louvered shutters and a covered five-foot walkway, old ceiling fans, potted plants, a parked motorcycle. Wet road mirrors warm yellow and teal shop light. A small lone traveller in a coral-red jacket and cream scarf walks in the distance. Melancholy, beautiful, lived-in. Shop signs are abstract shapes with no legible text.
```

**S02 · 0:07–0:13 · 杂货店门口(L01)** 镜头:轻微推近。图层:bg + char(含口型)。

```text
Medium shot of Auntie Mei standing in the doorway of her old sundry shop, one hand on her hip, the other shielding her eyes as she peers out at the rain. Behind her, cluttered shelves of tins, biscuit jars, hanging snack packets and a small warm lamp. Warm interior light against the cool blue rain.
```

**S03 · 0:13–0:20 · 水沟里的骰子(L02)** 镜头:从手推向骰子。图层:bg + 手 + 光 fx。

```text
Dramatic low-angle close-up of a street gutter in the rain. A white six-sided die lies among wet stones, glowing softly with gold light from within, raindrops frozen around it. The traveller's slender hand reaches down toward it, coral-red sleeve at the edge of frame. The gold glow is the only warm light in the shot.
```

**S04 · 0:20–0:26 · 骰子认主(L03)** 镜头:快速推近,金光闪动。图层:bg + char + 光 fx。

```text
Close-up of the traveller, startled amber eyes wide, holding the glowing die in an open palm. Gold light spirals up the arm and lifts the cream scarf and plum hair as if in a sudden wind. Rain drops hang suspended in the air around them. Behind, the street lights dim. Awe and a hint of dread.
```

**S05 · 0:26–0:38 · 街坊回忆(L04)** 暖色调,回忆质感。镜头:缓慢横移。图层:bg + fx 阳光尘埃。

```text
Warm sunny morning on the same Malaysian street, painted like a cherished memory with soft golden haze. A busy open-air coffee shop with marble tables. Malay, Chinese and Indian neighbours of different ages share breakfast and laugh together: a Malay woman in a baju kurung and tudung, an Indian uncle with a newspaper, a Chinese grandfather with a cup of kopi, children running past. Everyone is natural and dignified, none are stereotyped, no religious imagery. Warm, affectionate slice of life.
```

**S06 · 0:38–0:46 · 门牌和车牌(L05)** 拼贴式三联画。可以出现数字,生成后核对。

```text
Stylish triptych composition of three close-ups separated by thin gold lines, like a manga panel: left, a pair of hands circling a date on a paper wall calendar with a red pen; centre, an old enamel house number plate showing the number 88 on a shophouse wall; right, a polished car bumper with a plain black number plate showing 8888 and no other letters. Playful, warm, rich detail. The only characters in the image are those digits.
```

**S07 · 0:46–0:57 · 店里谈话(L06、L07)** 镜头:从 Auntie 推到骰子。图层:bg + Auntie + 主角背影。

```text
Inside the cluttered sundry shop at night, lit by one warm lamp. Auntie Mei leans over a worn wooden counter, glasses low on her nose, expression suddenly serious. On the counter sits the glowing die beside an old round biscuit tin. The traveller sits opposite, seen from behind over the shoulder, wrapped in the cream scarf and dripping with rain. Long shadows, intimate, a story being told.
```

**S08 · 0:57–1:03 · 丢不掉(L08)** 轻松喜剧节拍。两张图切换。

```text
Image A: Comic wide shot, the traveller winds up and hurls the die out of the shop door into the rainy street with a determined face, cream scarf flying.
Image B: Comic close-up immediately after, the traveller stares blankly down at their own open palm, where the glowing die is sitting again as if nothing happened. Auntie Mei behind them sips tea, unsurprised.
```

**S09 · 1:03–1:12 · 旅程地图(L09)** 镜头:沿地图移动。图层:地图 bg,三个地点逐一点亮。

```text
Top-down view of an old hand-drawn travel map spread on a wooden counter, lit by warm lamplight, with a glowing die resting on it. Painted vignettes appear on the map: a red lantern market street, a neon casino skyline in a desert, a misty mountain temple, and at the far edge a great old bronze bell wrapped in purple haze. A dotted gold path connects them. No written labels.
```

**S10 · 1:12–1:20 · 送别(L10、L11)** 雨停,黎明。图层:bg + 两人(Auntie 含口型)。

```text
Dawn after the rain on the shophouse street, pink and gold sky reflected in puddles. Auntie Mei presses a packet of nasi lemak wrapped in banana leaf and brown paper into the traveller's hands with a stern loving look. The traveller holds it, surprised and touched. Warm, tender, gently funny.
```

**S11 · 1:20–1:28 · 启程(无对白)** 镜头:缓慢拉远。Claude 会在这里叠加游戏标题和开场文案。画面中上方留空。

```text
Wide cinematic shot from behind, the traveller walks away down the long empty street toward the sunrise, satchel on the shoulder, cream scarf lifting in the breeze, die charm glinting gold at the waist. Rain-washed road reflects the whole sky. Generous empty sky in the upper half of the frame. Hopeful, the beginning of a journey.
```

Claude 叠加的文字(不要做进图里):「有人相信数字带来好运。你手中的骰子,让这些信念成了真。」

### 4.3 配乐

```text
Original cinematic orchestral score for an animated fantasy game opening, 85 seconds, not looping, with a clear ending. Full symphony orchestra blended with Malaysian color: gentle gamelan-like metallic percussion, rebana frame drums, a warm gambus lute, with touches of guzheng and soft tabla reflecting a multicultural Malaysian street. 0:00 solo piano and rain-soft strings, lonely, D minor. 0:20 a shimmering sting as magic awakens. 0:26 warm, nostalgic, folk-like melody on gambus and strings. 0:57 short playful pizzicato moment. 1:03 the journey theme builds with horns and timpani. 1:20 full orchestra swells, hopeful and broad, then resolves softly. Emotional, polished, high production value, recorded-orchestra realism. Instrumental, no vocals.
```

主题动机:如工具支持旋律引导,请用 D 小调五声音列 D F G A C 写一段四小节动机,并在四段配乐中反复出现,让全片有统一主题。

环境声:热带大雨、屋檐滴水、远处雷声;回忆段的咖啡店人声;清晨鸟鸣。

---

## 5. 中国关 `region_china`

**介绍人:** 陈伯,灯笼夜市的说书人。

**文化边界:** 第 L08 句是必须保留的表述。年兽是民间传说,不说成史实。

### 5.1 配音稿

声音:七十多岁的中国北方老人,普通话,声音略沙哑,不紧不慢,像在茶馆说书,有停顿和笑意。

| 句 | 配音文本(普通话) | English subtitle |
|---|---|---|
| L01 | 年轻人,坐。听老头子讲一段。 | Sit, young one. Let this old man tell you a story. |
| L02 | 在我们这儿,数字是有声音的。 | Here, numbers have a sound. |
| L03 | “八”,听着像“发”,发财的发。挑门牌、挑电话,好些人都爱带八的。 | Eight, "ba," sounds like "fa," to prosper. Many people choose it for addresses and phone numbers. |
| L04 | 二〇〇八年,北京奥运会开幕,就定在八月八日,晚上八点零八分。 | In 2008, the Beijing Olympics opened on August 8th, at 8:08 in the evening. |
| L05 | “四”呢,听着像“死”。有的楼,连四楼都不标。 | Four, "si," sounds like the word for death. Some buildings won't even label a fourth floor. |
| L06 | 还有更老的故事。传说每到除夕,有头年兽上岸害人。 | There's an older story. They say that every New Year's Eve, a beast called the Nian came ashore. |
| L07 | 它怕红色,怕火光,怕响声。人们就贴红纸,挂灯笼,放鞭炮。 | It feared red, firelight and loud noise. So people hung red paper and lanterns, and lit firecrackers. |
| L08 | 老一辈这么传。信不信,各人自便。 | That's what the old folks say. Believe it or not, as you like. |
| L09 | 可你手里那颗骰子,它信。在这儿,八和十八是福;四和十四要遭殃;过了二十,就炸手。 | But the die in your hand believes. Here, eight and eighteen bring fortune. Four and fourteen bring a curse. Go past twenty and it bursts in your hand. |
| L10 | 今夜,年兽又醒了。去吧。 | Tonight, the Nian wakes again. Go. |

### 5.2 分镜

**S01 · 0:00–0:07 · 灯笼夜市(L01)** 风格要和游戏中的夜市场景 `Assets/CodexArt/Textures/China_Arena_Backdrop_v01.png` 一致:灯笼、木摊、深紫石板。

```text
Wide shot of a bustling Chinese lantern night market at dusk, hundreds of glowing red and amber paper lanterns strung across a narrow stone street lined with wooden stalls and tiled roofs, steam rising from food stalls, cherry trees in pink bloom, deep purple sky. A small traveller in a coral-red jacket arrives at the end of the street. Enchanting and a little eerie.
```

**S02 · 0:07–0:14 · 说书摊(L02)** 图层:bg + 陈伯(含口型)。

```text
Medium shot of old Chen Bo seated at a small wooden tea table beside a lantern-lit stall, fan half open, gesturing to the empty stool opposite him, a clay teapot steaming between them. Warm lantern glow on his lined, kindly face.
```

**S03 · 0:14–0:24 · 数字八(L03、L04)** 拼贴。可以出现数字,生成后核对。

```text
Stylish composition: a large gold brush-painted numeral 8 floats like a glowing spirit above a dark night city. Below it, a stylized national stadium at night erupts with gold fireworks, seen from far away. No Olympic rings, no logos, no flags, no text besides the numeral 8.
```

**S04 · 0:24–0:30 · 数字四(L05)** 色调转冷。可以出现数字,生成后核对。

```text
Cold, eerie close-up of an old apartment lift panel in dim purple light. A column of worn round buttons shows the numbers 1, 2, 3, 5, 6, with an empty blank metal space where 4 should be. A single purple wisp of smoke curls from the gap. Quietly unsettling. The only characters are those digits.
```

**S05 · 0:30–0:40 · 年兽传说(L06)** 风格改为水墨红纸皮影感。图层:bg + 年兽剪影 + 海浪。

```text
Stylized ink and red-paper-cut illustration of an ancient folk legend. A huge horned lion-like beast rises from dark ink-wash ocean waves toward a small village with tiled roofs. The beast is a dramatic black silhouette with glowing pale eyes. Red paper-cut style clouds. Feels like a treasured old storybook.
```

**S06 · 0:40–0:48 · 驱赶年兽(L07、L08)** 同一风格。

```text
Stylized ink and red-paper-cut illustration, same storybook style. Villagers hang red paper and lanterns on their doors and light strings of firecrackers. Bright red sparks and golden fire burst across the night, and the great black beast recoils in the distance. Joyful and defiant.
```

**S07 · 0:48–0:57 · 警告(L09、L10)** 图层:bg + 主角 + 年兽眼睛 fx。

```text
Close-up of the traveller at the end of the lantern street, the glowing die rising from their palm, a gold reflection in determined amber eyes. Behind them the lanterns flicker and turn purple one by one. Deep in the shadows at the end of the street, two huge pale eyes slowly open.
```

### 5.3 配乐

```text
Original cinematic orchestral score blending a full symphony orchestra with traditional Chinese instruments, 55 seconds, not looping, with a clear ending. Erhu lead melody, pipa, guzheng glissandi, dizi bamboo flute, yangqin, large dagu drums and cymbals over lush strings. 0:00 warm and storytelling, like an old tale being told, pentatonic melody on erhu and dizi. 0:14 bright and celebratory, gold and triumphant. 0:24 sudden cold tremolo strings and low bowed erhu. 0:30 mythic, heavy dagu drums, low brass, ancient. 0:40 festive percussion rises, firecracker-like cymbals. 0:48 tense ostinato strings, ends on a single ominous drum hit. Grand, emotional, polished, recorded-orchestra realism. Instrumental, no vocals.
```

环境声:夜市人声、灯笼风声、茶水声、远处鞭炮。

---

## 6. 拉斯维加斯关 `region_vegas`

**介绍人:** Danny,赌场荷官,休息时间。

**文化边界:** 不出现真实赌场、酒店的名称和标志。不美化赌博,不出现现金堆和醉酒。Danny 的基调是“庄家才懂数学”,呼应游戏主题:什么时候停手,由你决定。

### 6.1 配音稿

声音:二十多岁的美国男性,语速快,松弛,带点玩世不恭的幽默,结尾转认真。

| 句 | Voice line (English) | 中文字幕 |
|---|---|---|
| L01 | Hey. You look lost. First time in Vegas? Walk with me, I'm on break. | 嘿,你看起来迷路了。第一次来拉斯维加斯?走走吧,我正好休息。 |
| L02 | Nineteen thirty-one. Nevada legalizes casino gambling. This town? Maybe five thousand people and a lot of dust. | 1931 年,内华达州让赌场合法化。那时这座城?大概五千人,外加一堆沙子。 |
| L03 | Now look at it. All of this, built on one idea: numbers have moods. | 再看看现在。这一切都建立在一个念头上:数字是有脾气的。 |
| L04 | Take two dice. Seven shows up more than anything else. Six ways out of thirty-six. That's not magic, that's math. | 拿两颗骰子。七出现得比谁都多,三十六种组合里占六种。这不是魔法,是数学。 |
| L05 | Back in the 1890s, a mechanic in San Francisco named Charles Fey built a machine with three reels. Three bells paid the most. Now everybody dreams of triple seven. | 1890 年代,旧金山有个叫查尔斯·费的技师造了一台三转轴机器,三个钟赔得最多。现在,人人都梦想三个七。 |
| L06 | Thirteen? Some towers go straight from twelve to fourteen. The button just isn't there. | 十三?有些大楼从十二楼直接跳到十四楼。按钮根本不存在。 |
| L07 | And twenty-one. One card too many at the blackjack table, and you bust. | 还有二十一。二十一点的牌桌上,多要一张牌,你就爆了。 |
| L08 | That die of yours plays by house rules now. Seven pays. Twenty-one pays big. Thirteen bites. Go over twenty-one, you're done. | 你那颗骰子现在得守这里的规矩。七有赏,二十一有大赏,十三咬人,超过二十一,你就完了。 |
| L09 | The King's on the top floor. One arm, no mercy. | 国王在顶楼。一条手臂,毫不留情。 |
| L10 | Do yourself a favor, friend. Know when to stop. | 帮自己个忙,朋友。要知道什么时候该停手。 |

### 6.2 分镜

**S01 · 0:00–0:06 · 沙漠黄昏的霓虹(无对白)**

```text
Breathtaking wide shot of an invented desert casino boulevard at dusk, a river of pink, cyan and gold neon towers rising from purple sand against a burning orange sunset. Original fictional buildings only, no real landmarks, no logos, no legible signs. A small traveller in a coral-red jacket stands on a pedestrian bridge above the traffic.
```

**S02 · 0:06–0:12 · Danny 登场(L01)** 图层:bg + Danny(含口型)。

```text
Medium shot of Danny leaning against a brick wall in a side alley behind a casino, cool blue shadow with pink neon spilling across his vest, loose bow tie, rolling a blank poker chip across his knuckles, easy grin aimed at the viewer. A steel service door stands ajar behind him.
```

**S03 · 0:12–0:20 · 1931 年的小镇(L02)** 褪色的老照片质感,仍是二次元绘画。

```text
Illustration in sepia, styled like a faded hand-coloured postcard from 1931: a small dusty desert railroad town with a few low wooden buildings, a dirt main street, a parked vintage car and telegraph poles, vast empty desert beyond. Lonely and quiet. No text.
```

**S04 · 0:20–0:26 · 新旧叠化(L03)** 同一视角,用于和 S03 叠化。

```text
Same street viewpoint as a 1931 desert town, transformed into the present day: a dazzling canyon of fictional neon towers and light, gold and pink reflections on the road, crowds as tiny silhouettes. Original buildings only, no logos, no legible signs.
```

**S05 · 0:26–0:36 · 骰子的数学(L04)** 可以出现骰子点数。生成后核对骰面正确,相对面之和为 7。

```text
Dramatic close-up of two white dice tumbling through the air over a dark green felt table, frozen mid-roll, gold light trails behind them. The upward faces show 3 and 4. Danny's hand has just released them, soft focus. Faint glowing lines of geometry in the air suggest calculation. No text, no money.
```

**S06 · 0:36–0:46 · 老虎机的历史(L05)** 老式机器和老工坊。

```text
Warm interior of a 1890s mechanic's workshop lit by a gas lamp. On a cluttered workbench stands a beautiful cast-iron three-reel mechanical slot machine with a side lever, its reels showing three small bells. Tools, springs and gears are scattered around. A mechanic's hands in rolled sleeves tighten a screw. No logos, no text.
```

**S07 · 0:46–0:50 · 消失的十三楼(L06)** 可以出现数字,生成后核对。

```text
Close-up of a brass elevator button panel in a luxurious hotel, softly lit. Round buttons show 10, 11, 12, 14, 15. Where 13 would be there is only smooth blank brass with a faint purple glow. Elegant and uncanny. The only characters are those digits.
```

**S08 · 0:50–0:53 · 二十一点(L07)** 牌面只画花色和点数,不要品牌。

```text
Top-down close-up of a green blackjack table with a dealer's hand placing a third card. The cards show a king, a seven and a six. Soft neon light, shallow depth of field. Tense. No chips with logos, no text apart from the card ranks.
```

**S09 · 0:53–1:00 · 规则与国王(L08、L09、L10)** 图层:bg + 主角 + Danny 背影 + 机器 fx。

```text
Low-angle shot inside a vast dark casino hall. The traveller stands with the glowing die in hand, Danny at their shoulder pointing upward. High above on a golden staircase looms a colossal one-armed slot machine, a towering silhouette with three reels blazing red and a huge lever raised like a fist. Neon pink rim light. Ominous and grand.
```

### 6.3 配乐

```text
Original cinematic score blending a big band with full symphony orchestra, 60 seconds, not looping, with a clear ending. Swinging brass section, muted trumpet, walking upright bass, brushed jazz drums, vintage electric piano and lush strings, with a showbiz sparkle. 0:00 slow sultry sunset, muted trumpet solo. 0:06 snappy finger-snap swing groove, cool and playful. 0:12 sepia solo upright piano, wistful old-time feel. 0:20 full band explodes, glittering and glamorous. 0:36 ragtime-inflected playful mechanical rhythm. 0:46 sudden uneasy dissonant strings. 0:53 brass and timpani darken into a heavy villain march, ending on a final stab. Stylish, polished, high production value, recorded-orchestra realism. Instrumental, no vocals.
```

环境声:远处的赌场电子音、人群低语、筹码声、夜风。

---

## 7. 日本关 `region_japan`

**介绍人:** Hana。

**文化边界:** 场景是佛教寺院和钟楼。鸟居只能出现在山路远景,不与寺院混在一起。不出现巫女。古钟的诅咒是本作虚构,现实的除夜钟是祈福和反省的传统,不要拍成恐怖仪式。

### 7.1 配音稿

声音:十八岁左右的日本少女,标准日语,声音轻柔清澈,安静而略带忧伤,不要卖萌。

| 句 | 配音文本(日本語) | 中文字幕 | English subtitle |
|---|---|---|---|
| L01 | 旅の方、こんな山奥までようこそ。 | 旅人,欢迎来到这深山之中。 | Traveller, welcome to these deep mountains. |
| L02 | 日本には、数字の読み方を気にする人がいます。 | 在日本,有些人很在意数字的读音。 | In Japan, some people mind how a number sounds. |
| L03 | 四は「し」。死を思わせる音。九は「く」。苦しみの「苦」です。 | 四读作“shi”,让人想到死。九读作“ku”,是苦的音。 | Four is "shi," which sounds like death. Nine is "ku," which sounds like suffering. |
| L04 | だから、四号室や九号室のない病院や宿もあるんです。 | 所以,有些医院和旅馆没有四号房和九号房。 | That's why some hospitals and inns have no room four or room nine. |
| L05 | 反対に、七は縁起のいい数字とされることが多くて。 | 相反地,七常被看作吉利的数字。 | Seven, on the other hand, is often seen as a lucky number. |
| L06 | 七福神。インドや中国から渡ってきた神さまも、日本の神さまも、ひとつの宝船に乗っています。 | 七福神。从印度、中国远渡而来的神明,和日本的神明,同乘一艘宝船。 | The Seven Lucky Gods. Deities from India, China and Japan, all aboard one treasure ship. |
| L07 | 大晦日の夜、多くのお寺では鐘を百八回つきます。 | 除夕之夜,许多寺院会敲钟一百零八下。 | On New Year's Eve, many temples ring their bells 108 times. |
| L08 | 人の煩悩は百八つあるといわれ、その音で、ひとつずつ取り除いていくのだそうです。 | 据说人有一百零八种烦恼,钟声会将它们一一除去。 | It's said people carry 108 worldly desires, and each toll clears one away. |
| L09 | でも、この山の鐘は……もう長いあいだ、誰にも鳴らせていません。 | 可是这座山的钟……已经很久没有人能敲响了。 | But the bell on this mountain... no one has been able to ring it for a long time. |
| L10 | 七は吉、四と九は凶。十四を超えれば、砕けます。 | 七是吉,四和九是凶。超过十四,就会碎裂。 | Seven is fortune. Four and nine are misfortune. Go past fourteen, and it shatters. |
| L11 | そのサイコロが、最後のひと突きになりますように。 | 愿那颗骰子,成为最后一击。 | May that die be the final toll. |

### 7.2 分镜

**S01 · 0:00–0:07 · 深山古寺(L01)** 这一镜可以在远景山路放一座小鸟居,寺院本身不要有。

```text
Vast misty Japanese mountains at dusk, cedar forests fading into layers of blue-grey fog, light snow falling. Far up the slope stands an old wooden Buddhist temple with a sweeping tiled roof and a small bell tower. A long worn stone stairway climbs toward it, with a small traveller in a coral-red jacket on the steps. Serene, lonely, immense.
```

**S02 · 0:07–0:14 · Hana 登场(L02)** 图层:bg + Hana(含口型)。

```text
Medium shot of Hana standing at the top of the temple stairs at dusk, holding a small paper lantern, snow settling on her dark haori, gazing gently toward the viewer. Old weathered wooden temple gate behind her, soft warm lantern light on her face against the cold blue evening. Modest, calm, melancholy.
```

**S03 · 0:14–0:26 · 四与九(L03、L04)** 可以出现数字,生成后核对。

```text
Quiet, slightly eerie view down a dim wooden corridor of an old Japanese inn. A row of sliding doors has small wooden room plates showing 1, 2, 3, 5, 6, 7, 8. The plates skip 4 and 9. Pale purple light leaks from under one door. Empty, still, hushed. The only characters are those digits.
```

**S04 · 0:26–0:40 · 七福神宝船(L05、L06)** 风格改为传统版画质感的绘卷。图层:bg + 船 + 海浪,用于缓慢移动。

```text
Lavish hanging-scroll illustration in the style of a traditional Japanese woodblock print: a great treasure ship with a gold sail sailing on stylized curling waves across a dawn sky, carrying seven jovial deities of good fortune with their treasures. Rich gold, vermilion and indigo. Respectful and celebratory. No written characters on the sail.
```

**S05 · 0:40–0:48 · 除夕钟声(L07)** 现实的传统,温暖、庄重。

```text
Peaceful New Year's Eve at a Japanese Buddhist temple. Snow falls softly as a small quiet crowd in winter coats waits in line. A monk in dark robes swings a hanging wooden beam toward a great bronze temple bell in an open wooden bell tower, warm lantern light glowing around it. Reverent, gentle, hopeful.
```

**S06 · 0:48–0:56 · 煩悩如烟(L08)** 同一口钟的特写,钟声波纹。

```text
Close-up of a great bronze temple bell at the moment of the strike, visible ripples of golden sound spreading through the falling snow. Small dark wisps of smoke rise and dissolve into light in the air around it. Sacred and beautiful, deep shadow and warm gold.
```

**S07 · 0:56–1:04 · 被诅咒的钟(L09、L10)** 虚构。冷色,紫色雾气。

```text
Night on the mountain. An ancient giant bronze bell hangs in a ruined bell tower, its surface cracked and wrapped in slowly coiling purple haze, cursed and silent. Snow hangs motionless in the air. Hana and the traveller stand small before it, Hana's lantern the only warm light. Awe and dread, no gore.
```

**S08 · 1:04–1:10 · 最后一击(L11)** 图层:bg + 主角 + 光 fx。

```text
Close-up of the traveller, snow on the cream scarf, raising the glowing die toward the great cursed bell. Gold light meets purple haze across the frame. Amber eyes calm and resolute. Hana's lantern glows softly in the background. The climax of the journey.
```

### 7.3 配乐

```text
Original cinematic orchestral score blending a full symphony orchestra with traditional Japanese instruments, 70 seconds, not looping, with a clear ending. Shakuhachi bamboo flute lead, koto, shamisen, taiko ensemble, deep bonsho temple bell tones and hushed female choir pads with no words, over delicate strings. 0:00 sparse, solitary shakuhachi in the mist, vast silence. 0:14 uneasy koto harmonics and low strings. 0:26 graceful and bright, gentle celebration on koto and strings. 0:40 reverent, slow, warm strings with a deep temple bell. 0:56 darkness rises, low taiko and tremolo strings. 1:04 full orchestra and taiko swell, ending on one enormous sustained bell toll fading to silence. Sacred, restrained, emotional, recorded-orchestra realism. Instrumental, no lyrics.
```

环境声:山风、细雪、远处鸟鸣、木鱼声、梵钟余音。

---

## 8. 时间轴格式 `cutscene.json`

每段动画一份。Claude 会按这个格式写播放器,字段名不要改。时间单位是秒。

```json
{
  "id": "opening_malaysia",
  "duration": 88.0,
  "music": "music/MUS_Cutscene_Opening.wav",
  "ambience": [
    { "file": "sfx/AMB_Rain.wav", "start": 0.0, "end": 72.0, "volume": 0.5 }
  ],
  "shots": [
    {
      "id": "s01",
      "start": 0.0,
      "end": 7.0,
      "fadeIn": 0.6,
      "fadeOut": 0.3,
      "layers": [
        {
          "file": "images/s01_bg.png",
          "order": 0,
          "fromPosition": [0.0, 0.0],
          "toPosition": [-0.04, 0.0],
          "fromScale": 1.08,
          "toScale": 1.04
        }
      ],
      "fx": ["rain"]
    }
  ],
  "lines": [
    {
      "id": "L01",
      "start": 7.4,
      "end": 11.2,
      "speaker": "auntie",
      "voice": "voice/op_L01.wav",
      "mouthLayer": "images/s02_char_mouth_open.png",
      "zh": "哎呀,又下大雨了。这种天气还在外面走?",
      "en": "Aiyo, pouring again. Who walks around in this weather?"
    }
  ]
}
```

- `fromPosition` 和 `toPosition` 用屏幕比例,0.1 表示移动屏幕宽度的 10%。前景移动幅度大,背景小,这样才有视差。
- `fx` 可用:`rain`、`snow`、`dust`、`sparks`、`lantern_glow`、`gold_glow`、`purple_haze`、`screen_shake`。Claude 用粒子在 Unity 里做,不需要你生成序列帧。
- 角色没有说话时,`mouthLayer` 留空。

---

## 9. 验收清单

完成每段后,在 `Design/Collaboration/CODEX_STATUS.md` 写明以下结果:

- [ ] 所有角色和第 3 节设定一致,主角和游戏内红衣角色明显是同一人。
- [ ] 图中没有乱码文字、标志或真实品牌。
- [ ] 数字、骰面和扑克牌逐张核对过。
- [ ] 手指数量正常,透明图层没有残边。
- [ ] 同一镜头的口型变体与原图对齐。
- [ ] 每句配音都有文件,时长与时间轴一致,发音听过并确认。
- [ ] 音乐不含人声歌词,结尾干净收束,时长与动画一致。
- [ ] `cutscene.json` 里引用的所有文件都存在,JSON 能被解析。
- [ ] 明确列出使用了哪些 AI 工具,包括图像、配音、音乐。游戏提交 itch.io 时必须申报。
- [ ] 没有修改 `Assets/Scripts`、`Assets/Scenes`、`Assets/Resources`、`ProjectSettings`。

---

## 10. 版权与合规

- 所有音乐、图像、配音都必须是原创生成,不提取、不模仿现有作品的旋律或角色。
- 配音不克隆任何真实人物的声音。
- 确认所用工具的授权条款允许用于公开发布的游戏,并把条款结论写进状态文件。

---

## 附:文化资料核查记录(Claude 提供,文案已按此撰写)

- 8 与“发”、8:08 开幕:[NPR](https://www.npr.org/transcripts/93374315)、[RNZ](https://www.rnz.co.nz/news/world/3287/olympic-flame-burns-in-beijing)
- 年兽为民间传说,版本多样:[USC 民俗档案](https://folklore.usc.edu/origin-of-chinese-new-year/)、[孔子学院](https://www.confuciusinstitute.ac.uk/the-legend-of-the-beast-nian-origins-of-chinese-new-year/)
- 内华达 1931 年赌博合法化、当时拉斯维加斯约五千人:[EBSCO](https://www.ebsco.com/research-starters/history/nevada-legalizes-gambling)、[内华达立法研究部门](https://www.leg.state.nv.us/Division/Research/Publications/PandPReport/11-GN.pdf)
- Charles Fey 与三转轴老虎机(各来源年份从 1895 到 1899 不等,所以文案写“1890 年代”):[加州历史保护办公室](https://ohp.parks.ca.gov/ListedResources/Detail/937)
- 跳过 13 楼:[Las Vegas Advisor](https://www.lasvegasadvisor.com/question/vegas-hotels-skip-floors/)、[Scripps News](https://www.scrippsnews.com/us-news/weird/why-don-t-hotels-have-a-13th-floor)
- 两颗骰子得 7 的组合为 6/36:数学计算。
- 日本的 4 与 9:[维基百科:日本迷信](https://en.wikipedia.org/wiki/Japanese_superstitions)
- 七福神的多元来源与宝船:[World History Encyclopedia](https://worldhistory.org/Shichifukujin)、[Honolulu Museum of Art](https://honolulumuseum.org/stories/2021/02/asian-art/the-treasure-ship-bringing-good-fortune-for-the-new-year/)
- 除夜之钟 108 下:[知恩院](https://www.chion-in.or.jp/en/?p=1510)、[日本国土交通省多语言解说](https://www.mlit.go.jp/tagengo-db/en/R3-00025.html)
- 马来西亚车牌竞标:[The Star](https://www.thestar.com.my/news/nation/2018/08/24/highest-bid-ever-rm1111111-for-malaysia-1-number-plate/)、[Carz](https://carz.com.my/2026/04/p1p-to-p9p-these-5-malaysian-number-plates-cost-more-than-most-luxury-supercars)
