# ALLEY · Unity macOS 运行构建

[下载运行包（GitHub Release）](https://github.com/byby123byby/lux3d-asset-splitting/releases/tag/v0.1.0-unity-runtime)

这是本地 Unity 开发运行构建的归档，供伙伴下载试玩和核对当前交互。需要 macOS 12 或以上，支持 Intel 和 Apple Silicon，不需要安装 Unity 编辑器。

| 版本 | 内容 | 解压后体积 |
| --- | --- | --- |
| `ALLEY` | 保留本地 `ALLEY.app` 全部运行文件的完整构建。仍是开发快照，六房间主线尚在完善。 | 约 7.26 GB |
| `ALLEY-Lite` | 裁剪为 301 卧室及周边的轻量试玩。可查看开场动画、门口到达、开门和进入卧室。 | 约 345 MB |

轻量版不包含六个房间的完整场景。两个运行包均由 Unity 6000.3.21f1 构建。

## 下载和运行

1. 打开上方 Release 的 Assets。完整构建下载全部 `ALLEY-macOS.tar.gz.part-*`；轻量版下载全部 `ALLEY-Lite-macOS.tar.gz.part-*`。
2. 同时下载 `runtime-manifest.json` 和 `reassemble_unity_runtime.py`，放在分片所在的同一个文件夹。
3. 在该文件夹打开终端，按选择的版本运行：

   ```sh
   python3 reassemble_unity_runtime.py full
   # 或
   python3 reassemble_unity_runtime.py lite
   ```

4. 脚本会逐个检查分片大小与 SHA-256，并检查最终归档。然后解压所选版本：

   ```sh
   tar -xzf ALLEY-macOS.tar.gz
   # 或
   tar -xzf ALLEY-Lite-macOS.tar.gz
   ```

5. 打开解压后的 `ALLEY.app` 或 `ALLEY-Lite.app`。必须保留完整 `.app` 目录；不能只复制其中的可执行文件。

归档保留运行文件、库、数据、开场影片、符号链接和启动权限。分片每个最多 64 MiB。GitHub 自动提供的“Source code”压缩包不包含这些 Release 运行附件。

## 验证与协作边界

- 本次归档逐文件比对原始 `.app` 的内容哈希、权限和符号链接，并验证分片重组后的归档哈希。
- `app-inventory.json` 保存包内文件清单、原始大小与哈希；`runtime-manifest.json` 保存两版归档和分片的大小与哈希。
- `verification.txt` 与 `lite-qa.txt` 是构建时已经生成的检查记录，覆盖角色骨骼动画、开场结束、门口生成、关门碰撞、开门和进入卧室。本次上传没有重新完成一轮游戏试玩。
- 运行包可用于试玩；修改 Unity 场景、脚本和主线请使用 [Unity 源工程](../unity-project/README.md)，包含 `Assets`、`Packages`、`ProjectSettings`。自动 Source code 压缩包包含 Git 跟踪的工程文本，仍需按源工程说明还原 Release 大素材。
- 上一级目录的 Web/Blender 六房间结构实验基线与本目录 Unity 运行快照分别保留，不能把二者当作同一次完整游戏验收。

本次不上传 Unity 的 `Library`、`Temp`、本机账号信息或 `BurstDebugInformation_DoNotShip` 调试目录。
