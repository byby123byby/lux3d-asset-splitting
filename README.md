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
- `models/`：已生成并归一化的单件 GLB，按场景中文目录归档（见下表）。
- `tools/`：参考图裁切、LUX 3D 批处理与归档脚本。
- `docs/`：资产清单与协作说明。

## 已入库的场景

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

## GLB 存储方式

`*.glb` / `*.zip` 由 **Git LFS** 管理（见 `.gitattributes`）。首次克隆需先安装 LFS：

```bash
git lfs install
git clone https://github.com/byby123byby/lux3d-asset-splitting.git
```

只想要文件、不想装 LFS 时，可在 GitHub 网页上按文件逐个下载。

> LFS 免费额度为 1 GB 存储 / 1 GB 月流量。当前已用约 642 MB，新增批次前请留意余量；
> 原始下载包（含 PBR 贴图的 zip 与重复的裸 GLB，共约 3.6 GB）**不入库**。

## Release 下载

- [`v1.0.0-assets`](https://github.com/byby123byby/lux3d-asset-splitting/releases/tag/v1.0.0-assets)：二层右侧、一层与最下层，共 72 个 LUX 3D 单组件。
- [`v2.0.0-interactive-assets`](https://github.com/byby123byby/lux3d-asset-splitting/releases/tag/v2.0.0-interactive-assets)：新增房间中由主任务处理的 33 个交互/可动拆件。

新增房间的 65 张去重单组件参考图位于 `references/新增房间/`；玩法循环、结局分镜和交互卡片规范见 `docs/交互组件设计.md`。大体积 GLB 使用 Release 分片存放，不再占用 Git LFS 额度。

## 资产规格

- glTF 2.0，单文件内嵌贴图（2048²），保留 PBR 材质。
- 单位米，Z 轴向上为 Blender 原生；转 glTF 后为 Y 轴向上。
- 除「微恐废弃房间」为原始输出外，其余三批均已归一化：原点在底面中心，可直接落地摆放。
