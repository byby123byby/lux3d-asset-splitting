# ALLEY · Unity 六房间协作源工程

这是当前本地 Unity 工程的可编辑快照，包含 `Assets`、`Packages` 和 `ProjectSettings`。Unity 版本为 **6000.3.21f1**。默认构建场景是 `Assets/Scenes/MainBuilding.unity`；入口与玩法脚本在 `Assets/GameEntry/`，房间装配与构建工具在 `Assets/Editor/`。

六个房间为 101、102、201、202、301、302。这是开发中的协作基线，不能将文件齐全理解为六房间主线已经全部完成。

## 首次打开

1. 克隆仓库并切到 `six-room-game-baseline` 分支。
2. 从 [Unity 协作基线 Release](https://github.com/byby123byby/lux3d-asset-splitting/releases/tag/v0.1.0-unity-runtime) 下载全部 `ALLEY-UnityAssets.tar.gz.part-*`，放进同一个下载文件夹。
3. 在本目录运行以下命令，把最后的路径替换成分片所在文件夹：

   ```sh
   python3 restore_unity_assets.py /path/to/downloads
   ```

   脚本逐个校验分片和完整归档的 SHA-256，恢复并校验 377 个模型、贴图、影片和其他二进制素材。保留 Git 中配套的 `.meta` 文件，它们维持 Unity 素材引用。

4. 在 Unity Hub 选择 **Add project from disk**，添加本目录，使用 Unity **6000.3.21f1** 打开。首次导入需要时间，Packages 中的 Unity 官方依赖需要联网下载。
5. 打开 `Assets/Scenes/MainBuilding.unity`。试玩现有构建可直接下载 Release 中的 `ALLEY` 或 `ALLEY-Lite` 运行包；运行包无需 Unity 编辑器。

如果使用 GitHub 自动提供的 Source code 压缩包，也必须完成第 2–3 步，才能得到完整 Unity 工程。

## 协作修改

场景、脚本、材质、项目设置及所有 `.meta` 文件由 Git 跟踪，可在各自分支修改后提交 Pull Request。同一场景尽量由一人同时编辑；新增或移动素材时一并提交对应 `.meta` 文件。

模型、贴图等大素材采用仓库现有的 Release 管理方式，没有放进 Git 历史。修改这类素材后，需要更新 Release 素材包及 `source-assets-manifest.json`；当前还原脚本会恢复本次快照的素材，不能用于覆盖尚未备份的素材修改。

## 本次范围与核验

- 原始源工程 1,514 个文件：Git 跟踪 1,137 个文本文件，Release 保存 377 个二进制素材。
- `source-assets-manifest.json` 记录原始源工程每个文件的大小、SHA-256 和存储位置。
- 源素材归档逐文件校验，并实际还原后对照原始工程验证全部 1,514 个文件。此次未重新运行 Unity 编辑器导入或完成一轮游戏试玩。
- 不含 `Library`、`Temp`、`Logs`、`UserSettings`、编辑器缓存、调试构建符号和本机账号配置。
- 上一级目录另存 Web/Blender 结构实验基线；本目录是 Unity 工程。
