# 马来西亚开场：外部配音、配乐与环境声提示稿

本阶段仅 opening_malaysia。角色设定已由用户批准。当前会话真实可用工具只有 OpenAI 内置 image_gen.imagegen 图像生成/编辑；没有专用文字转语音、配音、AI 作曲或录音级环境声生成工具。以下是交给外部工具或表演者的制作稿，**不是已经生成的音频**，没有程序合成代用品。

输出目录：Assets/CodexArt/Cutscenes/opening_malaysia/。不要从现有游戏、影视作品提取音频，不克隆真人或演员声音。选择外部服务后，由用户确认对应套餐允许公开游戏发布；此处尚未选定外部供应商，不声称已核查它们的授权。

## 配音统一设定

原创虚构人物 Auntie Mei，约五十岁的马来西亚华裔杂货店老板娘。嗓音温暖、有生活气，反应快，有一点凶但真心关心人。自然的马来西亚华语口音和语调，马来语夹杂流利，少量英语语气词。不要中国大陆/台湾播音腔，不用夸张喜剧口音，不用老人刻板沙哑腔。保持十一句同一个人、同一录音距离与音色。无背景音乐、无混响、无环境噪声。

英文总提示：
Original fictional Malaysian Chinese woman, about 50, an old neighbourhood sundry-shop owner. Warm, sharp-eyed, streetwise, quick and naturally conversational, scolding first and feeding you afterwards. Authentic Malaysian Mandarin prosody, fluent natural Malay code-switching, occasional English particles. No mainland or Taiwan announcer accent, no caricature, no celebrity imitation or voice cloning. Same voice throughout. Dry isolated dialogue, no music, no sound effects, no reverb. Follow the line-specific acting direction; preserve every Malay word.

每句单独 WAV：44.1 kHz、16-bit PCM、单声道，约 -16 LUFS，避免削波。修剪非表演需要的首尾空白，不裁呼吸和尾音。文件名 op_L01.wav 至 op_L11.wav，放 voice/。不会混合语言时，按语言片段拆开生成，以同一音色衔接，先保证马来语发音自然，由熟悉马来西亚华语与马来语的人试听。

## 逐句原文与表演

| 文件 | 配音原文（保留混合语言） | 表演 |
|---|---|---|
| voice/op_L01.wav | Aiyo, hujan lebat lagi. 这种天气还在外面走? | 自言自语转为看见年轻人，有一点不可思议，关心藏在责备里。 |
| voice/op_L02.wav | Eh, adik! Jangan pegang! 那种东西不要乱捡 lah! | 突然提高音量，隔着雨喊，先惊后急；不要声嘶力竭。 |
| voice/op_L03.wav | Alamak... 来不及了。 | 一口气泄掉，短停顿，知道事情已经发生。 |
| voice/op_L04.wav | 我们马来西亚 ah,什么人都有。Melayu, Cina, India, semua kawan. 相信的东西也都不一样。 | 像聊街坊，轻快亲切，semua kawan 带笑；描述自己的社区，不替族群下定义。 |
| voice/op_L05.wav | 有人看日子,有人看门牌。有些车牌 ah,harga lagi mahal daripada kereta! | 前半数家常，后半调侃车牌比车还贵，句尾带自然笑意。 |
| voice/op_L06.wav | 说真的,我也不是什么都信。Tapi 这颗骰子,不一样。 | 收起玩笑，压低一点声音，骰子不一样前轻停。 |
| voice/op_L07.wav | 它会吸运气。Tapi 你走到哪里,那里的人怕什么,它就放大什么。 | 明白事情严重，但不是恐怖片旁白；循循告诫，最后四字稍重。 |
| voice/op_L08.wav | 丢掉也没用。它自己会 balik。 | 干巴巴的熟练吐槽，不惊讶，balik 稍带无奈。 |
| voice/op_L09.wav | 灯笼夜市、霓虹赌场、山中古寺。Jalan terus,一直走到最后那口 loceng。 | 三地点各短停，最后像指路也是嘱托，钟字有分量。 |
| voice/op_L10.wav | Nah,拿着。Makan dulu 才走! | 忽然回到老板娘模式，热情又不许拒绝，把饭塞进手里。 |
| voice/op_L11.wav | Hati-hati ah. Semoga bernasib baik! | 真诚温柔，目送离开，祝福自然收尾，不要广告口吻。 |

字幕原文在 opening_malaysia/cutscene.json；字幕不烧进音频或图像。当前字幕时间仅为 **88 秒视觉预览的暂定时间**。收到真实录音后，读取每句时长，调整镜头/字幕范围，不能强行把长句挤进暂定槽位。不得因缩时省略原文。

## 专属配乐

目标文件：music/MUS_Cutscene_Opening.wav，44.1 kHz、16-bit PCM、立体声，约 -20 LUFS。原创电影感交响乐，不循环，无人声/歌词，有完整收束。参考任务书总览约85秒，但其 S01–S11 明确结束于88秒，因此 **本版采用88秒工作时长**；最终以配音校时后的时间轴为准重新导出/剪辑，不能只改文件元数据。不要用程序振荡器或旧的合成小样声称达到真实交响质感。

可直接使用的英文提示：
Original cinematic orchestral score for an animated fantasy game opening, 88 seconds, not looping, with a clear resolved ending fully faded by 1:28. Full symphony orchestra blended with Malaysian color: gentle gamelan-like metallic percussion, rebana frame drums, a warm gambus lute, with touches of guzheng and soft tabla reflecting a multicultural Malaysian street. 0:00 solo piano and rain-soft strings, lonely, D minor. 0:20 a shimmering sting as magic awakens, brief and below dialogue level. 0:26 warm, nostalgic, folk-like melody on gambus and strings. 0:38 a light playful accent, never cartoonish. 0:46 intimate lower strings leave space for the warning dialogue. 0:57 short playful pizzicato moment. 1:03 the journey theme builds with horns and timpani while keeping the speaking midrange open. 1:12 tender strings as food is offered. 1:20 full orchestra swells, hopeful and broad, then resolves softly by 1:28. Emotional, polished, high production value, recorded-orchestra realism. Instrumental, no vocals, no choir, no lyrics. Entirely original melody and arrangement, no imitation or quotation of existing works.

如工具支持旋律引导：使用 D 小调五声音列 D F G A C 的原创四小节动机，保存独立旋律参考或 MIDI，供后续三地区在获准后复用。不要自动继续生成其他地区音乐。

配乐验收：实际试听乐器质感、人声歌词有无、对白遮盖、20秒魔法点、57秒喜剧点、80秒抒情高潮与88秒收束；音频长度和时间轴一致后，才可在状态表勾选音乐完成。

## 原创环境声与魔法音效

这些也尚未生成。可使用外部声音生成工具、自己录制的素材或授权明确的原创音库；保存来源及授权。每份 WAV 44.1 kHz、16-bit PCM，可循环环境床需无缝循环，单次音效不循环。

| 文件 | 通道/建议长度 | 外部制作提示 | 使用位置 |
|---|---|---|---|
| sfx/AMB_Rain.wav | stereo / 20–30s seamless | Heavy tropical rain on an old covered shophouse street, soft roof rain and wet pavement, broad stereo, no voices/music/traffic, clean seamless loop. | S01–04、S07–08；回忆和地图段停止，送别前淡出。 |
| sfx/AMB_Eaves.wav | stereo / 12–20s seamless | Close irregular droplets from old tiled eaves into a shallow street puddle, natural tropical rain tail, no music or speech. | 店门口与雨停过渡；低于对白。 |
| sfx/SFX_Thunder_Distant.wav | stereo / 5–8s one-shot | One soft distant tropical thunder roll, far away, no explosive close crack, long clean decay, no rain bed or music. | S01 约2秒，可选，不压对白。 |
| sfx/AMB_Kopitiam.wav | stereo / 15–25s seamless | Warm Malaysian neighbourhood open-air breakfast cafe, distant indistinct friendly murmur, soft cup and saucer clinks, ceiling fan air, no intelligible words/music. | S05，避免可辨识人声。 |
| sfx/AMB_DawnBirds.wav | stereo / 15–25s seamless | Quiet tropical urban dawn after rain, a few small birds far away, gentle air, very sparse drops, no music, speech, traffic or harsh call. | S10–11。 |
| sfx/SFX_Die_Awaken.wav | stereo / 2–3s one-shot | Original soft luminous magical chime rising gently into a short warm shimmer, fantasy white die bonding with traveller, no voice, no harsh impact, clear tail. | S04 20秒；不是伤害爆炸。 |
| sfx/SFX_Die_Return.wav | stereo / 0.5–1s one-shot | One tiny warm magical pop with a delicate dry wood tick, comic die reappearing in an open palm, no voice/music, clean tail. | S08B 切入约60秒。 |

## 回填步骤与当前缺项

1. 把完成且试听过的文件放到上表对应目录，保持文件名。保留生成工具、提示词、授权和音频原件记录。
2. 测量真实时长、采样率、位深、声道、响度；校对白与镜头，必要时延长整段，重新匹配配乐长度。
3. 当前 cutscene.json 的 music、voice 为空字符串，ambience 为空数组，避免引用不存在文件。空字符串表示有意无声，**不是音频文件名**。外部音频到位后由 Claude 按同一 schema 填入相对路径。
4. 在实际听过每条配音、完整音乐与环境声之前，不勾选声音验收项。当前不存在 WAV 占位文件，也没有悄悄用旧游戏内音乐顶替。

