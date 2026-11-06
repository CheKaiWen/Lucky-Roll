# 《幸运旅骰》宣传片 PV 源码

全片的画面、配乐和音效都由这个文件夹里的 Python 代码生成，没有用任何外部素材或 AI 生成图。只用到 numpy、scipy 和 Windows 自带的 GDI、Media Foundation。字幕字体是项目里的 Noto Sans SC（SIL OFL）。

成片在 `Assets/PV/LuckyRoll_PV.mp4`。它不进游戏：没有场景引用，也不在 `Resources` 里，所以不会打进构建。

## 重新生成

```bash
python render.py bake
```

```bash
python render.py score
```

```bash
python render.py film ../../Assets/PV/LuckyRoll_PV.mp4
```

`PV_SCALE` 控制分辨率：1 是 1920×1080，0.5 是 960×540，改分镜时用 0.5 快得多。`PV_CACHE` 指定绘景缓存目录，默认是 `_cache_<scale>`（已被 git 忽略）。

只想看几帧：

```bash
python render.py still 20 45.5 90
```

## 文件

| 文件 | 内容 |
|---|---|
| `core.py` | 噪声、多边形光栅化、水粉笔触引擎（`painterly`）、球体堆叠体积渲染 |
| `paint.py` | 天空、积云、山丘、树、草、棕榈、马来高脚屋 |
| `kit.py` | 绘景缓存、多层摄影机合成、纸纹和颗粒 |
| `chars.py` | 主角（行走、侧脸特写）、骰子、手 |
| `scenes_a.py` | 序章：夏日天空、村庄、雨后的路 |
| `scenes_b.py` | 七个地区 |
| `scenes_c.py` | 骰子特写、举手、恐惧巨影、主角、云海日出、片头字 |
| `lettering.py` | 字幕和标题手写字效果 |
| `music.py` | 原创配乐和环境音合成 |
| `mf_encoder.py` | 直接调用 Windows 编码器写 H.264 + AAC 的 MP4 |
| `render.py` | 时间轴、文案、转场和主流程 |

## 改文案和时间轴

文案都在 `render.py` 顶部的 `LINES` 和 `LANDS`。分镜时长在 `SHOTS`，单位是小节，每小节正好 2.5 秒（96 BPM），画面切点和音乐对齐。改了 `LINES` 或 `LANDS` 后要重新跑 `python render.py bake text`。
