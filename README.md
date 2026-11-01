# LUX 3D 单组件资产协作仓库

本仓库用于协作拆分并生成工业果蔬店等场景的 3D 资产。

## 约定

- 一张参考图只包含一个可独立摆放的组件。
- 相同组件只生成一次，场景内重复实例复用同一个模型。
- 最终模型使用 LUX 3D 生成，格式为 GLB，保留 PBR 材质。
- 文件按场景分类，文件名使用明确的中文组件名：`序号_中文组件名.glb`。
- 不提交临时下载文件、批处理日志或账号信息。

## 目录

- `references/`：已裁好的单组件参考图。
- `models/`：模型索引与场景布局元数据；GLB 从 Releases 下载。
- `tools/`：参考图裁切、LUX 3D 批处理与归档脚本。
- `docs/`：资产清单与协作说明。
- [`prototypes/交互卡片原型/`](prototypes/交互卡片原型/)：交互卡片、八格背包和收音机音频的浏览器原型。下载整个仓库后，打开该目录下的 `完整卡片展示.html`；保留图片、音频与脚本目录。
- [`projects/lux3d-six-rooms/`](projects/lux3d-six-rooms/)：六个房间（101、102、201、202、301、302）的可行走游戏中间版本，包含离线预览、Blender 装配文件、GLB 和路线/碰撞核验记录。该项目明确标注了尚未完成的视觉与性能工作，不代表最终交付。

## 历史场景模型

| 场景 | 目录 | 件数 | 体积 |
|---|---|---|---|
| 微恐废弃房间 | `models/微恐废弃房间/` | 8 | 105 MB |
| 蒸汽朋克车间 | `models/蒸汽朋克车间/` | 11 | 151 MB |
| 蒸汽朋克果蔬店 | `models/蒸汽朋克果蔬店/` | 12 | 174 MB |
| 工业阁楼卧室 | `models/工业阁楼卧室/` | 16 | 211 MB |

合计 **47 个 GLB / 641 MB**，完整清单见 [`docs/资产清单.md`](docs/资产清单.md)，
机读索引见 [`models/index.json`](models/index.json)。

每个场景目录下若有 `layout.json`，即表示该批次已做归一化（单位米、原点在底面中心、
真实尺寸），按其中的 `position_gltf` + `rotation_y_deg` 摆放即可复现整体场景。

## 大文件存储方式

GLB 和 ZIP 统一存放在 **GitHub Releases**，主分支只保留参考图、模型清单、SHA-256、布局元数据和重组说明。克隆仓库不需要安装 Git LFS。

分片包的使用方法：下载同一压缩包的全部 `.part-*` 文件及对应的 `reassemble_*.py`，在同一目录执行重组脚本。脚本会自动校验 SHA-256。

## Release 下载

- [`v0.9.0-legacy-models`](https://github.com/byby123byby/lux3d-asset-splitting/releases/tag/v0.9.0-legacy-models)：原 Git LFS 中的 47 个历史场景模型。
- [`v1.0.0-assets`](https://github.com/byby123byby/lux3d-asset-splitting/releases/tag/v1.0.0-assets)：二层右侧、一层与最下层，共 72 个 LUX 3D 单组件。
- [`v2.0.0-interactive-assets`](https://github.com/byby123byby/lux3d-asset-splitting/releases/tag/v2.0.0-interactive-assets)：新增房间中由主任务处理的 33 个交互/可动拆件。
- [`v2.1.0-collaborator-assets`](https://github.com/byby123byby/lux3d-asset-splitting/releases/tag/v2.1.0-collaborator-assets)：协作者生成并通过验证的 32 个单组件。

新增房间的 65 张去重单组件参考图位于 `references/新增房间/`；玩法循环、结局分镜和交互卡片规范见 `docs/交互组件设计.md`。大体积 GLB 使用 Release 分片存放，不再占用 Git LFS 额度。

阁楼卧室与医疗室的 17 张颜色/结构修正参考图位于 [`references/重点房间修正版/`](references/重点房间修正版/)。

## 资产规格

- glTF 2.0，单文件内嵌贴图（2048²），保留 PBR 材质。
- 单位米，Z 轴向上为 Blender 原生；转 glTF 后为 Y 轴向上。
- 除「微恐废弃房间」为原始输出外，其余三批均已归一化：原点在底面中心，可直接落地摆放。

## Unity 游戏源工程与运行包

ALLEY 的可编辑 Unity 六房间工程见 [源工程与协作说明](projects/lux3d-six-rooms/unity-project/README.md)。场景、脚本、材质和 `.meta` 文件通过 Git 协作，大素材按说明从 Release 还原。

macOS 完整构建及 301 卧室轻量版见 [运行说明](projects/lux3d-six-rooms/unity-runtime/README.md)，大文件存放于 [Unity 协作基线 Release](https://github.com/byby123byby/lux3d-asset-splitting/releases/tag/v0.1.0-unity-runtime)。
