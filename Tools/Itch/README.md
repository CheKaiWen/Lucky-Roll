# itch.io 素材工具

这个文件夹做上架 itch.io 用的素材。成品都在 `Builds/Itch/`（已被 git 忽略）。

| 文件 | 用途 |
|---|---|
| `make_cover.py` | 画封面。`cover.png` 是 1260×1000，加 `--wide` 输出 1920×1080，用作片尾和视频封面 |
| `make_trailer.py` | 用实机素材剪宣传片，分镜写在 `script()` 里 |
| `trailer_audio.py` | 宣传片的音效和混音工具 |
| `VideoCapture.cs.txt` | 录实机素材的测试脚本。后缀是 `.txt`，所以不会被 Unity 编译 |
| `zip_build.py` | 把 WebGL 构建打包成 itch.io 能用的 zip |

## 重画封面

```bash
python -I -X utf8 Tools/Itch/make_cover.py Builds/Itch/cover.png
```

```bash
python -I -X utf8 Tools/Itch/make_cover.py Builds/Itch/cover_wide.png --wide
```

## 重录素材

录制不碰开着的 Unity 工程，要在一份隔离副本里跑。全部 17 条素材约 110 GB，录完约 20 分钟。

1. 把 `Assets`（可以不要 `Assets/PV`）、`Packages`、`ProjectSettings` 复制到临时文件夹。第一次导入约 15 分钟。
2. 在副本里加三个 asmdef，让测试能引用游戏代码：
   - `Assets/Scripts/LuckyNumber.Game.asmdef`：`{ "name": "LuckyNumber.Game", "references": ["Unity.InputSystem", "UnityEngine.UI", "LuckyRoll.ArtAssets"], "autoReferenced": true }`
   - `Assets/CodexArt/Runtime/LuckyRoll.ArtAssets.asmdef`：`{ "name": "LuckyRoll.ArtAssets", "references": ["Unity.InputSystem", "UnityEngine.UI"], "autoReferenced": true }`
   - `Assets/SmokeTests/SmokeTests.asmdef`：`{ "name": "SmokeTests", "references": ["LuckyNumber.Game", "LuckyRoll.ArtAssets", "Unity.InputSystem", "UnityEngine.TestRunner", "UnityEditor.TestRunner"], "overrideReferences": true, "precompiledReferences": ["nunit.framework.dll"], "autoReferenced": false, "defineConstraints": ["UNITY_INCLUDE_TESTS"] }`
3. 在副本的 `LuckyAudioPlayer.PlayCue` 第一行之后加 `Debug.Log("SMOKE cue "+id);`。录制器靠这行知道每个音效在哪一帧响。
4. 把 `VideoCapture.cs.txt` 复制成副本里的 `Assets/SmokeTests/VideoCapture.cs`，再把里面的 `Out` 改成你的素材文件夹。
5. 运行。环境变量 `TAKES` 可以只录指定的素材，用逗号分隔：

```bash
"D:/Unity Hub/6000.6.6f1/Editor/Unity.exe" -batchmode -projectPath <副本> -runTests -testPlatform PlayMode -testFilter VideoCapture -testResults out.xml -logFile out.log
```

**素材不是人打的。** 录制器用真实的键鼠输入驱动真实游戏，但为了拍摄做了这些调整：主角每帧回满血，大招每 5 秒充满，Boss 血量改成 2800，让战斗打够 20 秒，临近结束再压低血量拍击杀，科谢伊的不死机制也关掉了。这些只存在于录制副本，不影响游戏。

## 重剪宣传片

```bash
python -I -X utf8 Tools/Itch/make_trailer.py <素材文件夹> Builds/Itch/LuckyRoll-gameplay.mp4
```

加 `--still` 输出接触印样，不渲染视频。加 `--audio` 只输出音轨。

音乐来自各地区的 Boss 曲。这些曲子全程同一响度，所以铺垫和爆发都在混音里做。按小节切镜头时用的是 manifest 里的真实小节长度，因为俄罗斯是 3/4，马来西亚是 6/8，印度是 7/8。

`mf_encoder.py` 在 `Tools/PV/`，用 Windows 自带的 Media Foundation 编码，不需要 ffmpeg。
