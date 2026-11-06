# 本机项目变更记录

监测范围为 Assets、Packages、ProjectSettings 与 Claude 的共享状态文件。跳过 Unity 自动生成的 Library、Temp、资源 meta、Word 临时锁文件以及 CodexArt 的预览截图与验证输出。

每十秒对文件元数据进行一次扫描；发现新增或元数据变化时计算内容哈希。记录不代表实时执行了测试或完成代码审查，不向 Claude 会话发送消息，也不自动触发 Codex 推理。

Runtime/heartbeat.json 显示最新扫描时间和进程状态；Runtime/latest.json 保存最近文件快照；Runtime/changes.ndjson 保存变化事件。日期使用 UTC，阅读时可按新加坡时间加八小时。

进程只在本机运行，没有安装系统服务、开机启动或定时自动化。关闭电脑或进程后不会自动恢复。

在 Unity 使用 Tools > Lucky Roll Art > Stop Local Change Monitor 可请求停止，最多十秒后生效。也可以运行 `node Design/Tools/watch-project.mjs --stop`。再次启动使用 `node Design/Tools/watch-project.mjs`；该命令应从项目根目录执行或使用脚本完整路径。

`--once` 用于尚未启动常驻进程时建立单次快照，不与正在运行的监测进程并用。Runtime 下日志不进入版本控制。
