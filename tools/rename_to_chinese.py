"""把四个 Lux3D 场景的拆分 GLB 以中文名归档到 lux3d-repo/models 下。"""
import json, os, shutil, struct, sys

SRC = "D:/Agent/2026-10-31-10-32-37"
DST = os.path.join(SRC, "lux3d-repo", "models")

SCENES = [
    dict(
        dirname="horror-scene",
        cn="微恐废弃房间",
        note="微恐游戏环境资产。GLB 为 Lux3D 原始输出（未做底面居中归一化），单位米。",
        layout=None,
        thumbs=None,
        items=[
            ("1", "破旧房间外壳", "assets/asset_1_glb.glb", "Abandoned Room Shell"),
            ("2", "锈蚀铁皮储物柜", "assets/asset_2_glb.glb", "Rusty Metal Locker"),
            ("3", "老旧木门", "assets/asset_3_glb.glb", "Old Wooden Door"),
            ("4", "破损木摇椅", "assets/asset_4_glb.glb", "Broken Rocking Chair"),
            ("5", "悬挂裸灯泡", "assets/asset_5_glb.glb", "Hanging Light Bulb"),
            ("6", "老式CRT电视", "assets/asset_6_glb.glb", "Retro CRT TV"),
            ("7", "诡异瓷娃娃", "assets/asset_7_glb.glb", "Creepy Porcelain Doll"),
            ("8", "破旧木箱", "assets/asset_8_glb.glb", "Old Wooden Crate"),
        ],
    ),
    dict(
        dirname="steam-workshop",
        cn="蒸汽朋克车间",
        note="蒸汽朋克工业车间。GLB 已归一化：单位米、原点在底面中心、真实尺寸，可直接按 layout.json 摆放。",
        layout="layout.json",
        thumbs="thumbs",
        items=[
            ("1", "车间房间外壳", "split/01_room_shell.glb", "Workshop Room Shell"),
            ("2", "重型工业压缩机", "split/02_compressor.glb", "Heavy Compressor Unit"),
            ("3", "工业木质工作台", "split/03_workbench.glb", "Industrial Workbench"),
            ("4", "墙面挂具组", "split/04_tool_cluster.glb", "Wall Tool Set"),
            ("5", "锥罩工业吊灯", "split/05_pendant_lamp.glb", "Pendant Lamp"),
            ("6", "圆木工凳", "split/06_stool.glb", "Round Wooden Stool"),
            ("7", "红色铆钉钢门", "split/07_steel_door.glb", "Riveted Red Steel Door"),
            ("8", "笼式壁灯", "split/08_wall_lantern.glb", "Caged Wall Lantern"),
            ("9", "工业钢丝网栏杆", "split/09_railing.glb", "Mesh Railing"),
            ("10", "工业电气控制箱", "split/10_control_box.glb", "Electrical Control Box"),
            ("11", "陶盆绿植", "split/11_potted_plant.glb", "Potted Plant"),
        ],
    ),
    dict(
        dirname="market-scene",
        cn="蒸汽朋克果蔬店",
        note="蒸汽朋克果蔬杂货店。GLB 已归一化：单位米、原点在底面中心、真实尺寸，可直接按 layout.json 摆放。",
        layout="layout.json",
        thumbs="thumbs",
        items=[
            ("1", "店铺房间外壳", "split/01_shop_shell.glb", "Shop Room Shell"),
            ("2", "工业排风扇", "split/02_exhaust_fan.glb", "Industrial Exhaust Fan"),
            ("3", "长条荧光灯管吊灯", "split/03_tube_light.glb", "Fluorescent Tube Strip Light"),
            ("4", "锥罩工业吊灯", "split/04_dome_pendant.glb", "Industrial Dome Pendant"),
            ("5", "红色玻璃门冷藏柜", "split/05_red_cooler.glb", "Red Glass-Door Cooler"),
            ("6", "果蔬陈列台", "split/06_produce_table.glb", "Produce Display Table"),
            ("7", "工业金属货架", "split/07_shelf_rack.glb", "Industrial Shelving Rack"),
            ("8", "木质果蔬箱堆", "split/08_crate_stack.glb", "Stacked Wooden Crates"),
            ("9", "墙面木隔板置物架", "split/09_wall_shelf.glb", "Wall Shelf with Baskets"),
            ("10", "壁挂电气控制箱", "split/10_control_box.glb", "Wall Electrical Control Box"),
            ("11", "工业钢管栏杆", "split/11_railing.glb", "Steel Pipe Railing"),
            ("12", "陶盆绿植", "split/12_potted_plant.glb", "Potted Plant"),
        ],
    ),
    dict(
        dirname="loft-scene",
        cn="工业阁楼卧室",
        note="工业阁楼卧室。GLB 已归一化：单位米、原点在底面中心、真实尺寸；房间内空 3.75×3.30×2.29（外壳包围盒更大）。",
        layout="layout.json",
        thumbs="thumbs",
        items=[
            ("1", "阁楼房间外壳", "split/01_loft_shell.glb", "Loft Room Shell"),
            ("2", "青绿铆接钢立柱", "split/02_steel_frame.glb", "Teal Riveted Steel Frame"),
            ("3", "红色蒸汽管道", "split/03_red_pipe.glb", "Red Steam Pipe"),
            ("4", "外廊钢平台", "split/04_deck_platform.glb", "Steel Deck Platform"),
            ("5", "黑色钢管栏杆", "split/05_pipe_railing.glb", "Steel Pipe Railing"),
            ("6", "木质双人床", "split/06_wooden_bed.glb", "Wooden Double Bed"),
            ("7", "木书桌与椅子", "split/07_desk_chair.glb", "Wooden Desk & Chair"),
            ("8", "锥罩工业工作灯", "split/08_cone_lamp.glb", "Industrial Cone Work Lamp"),
            ("9", "笼式吊灯", "split/09_cage_lantern.glb", "Caged Hanging Lantern"),
            ("10", "墙面瓶罐置物架", "split/10_bottle_shelf.glb", "Wall Bottle Shelf"),
            ("11", "木质抽屉柜", "split/11_drawer_chest.glb", "Wooden Drawer Chest"),
            ("12", "旧木箱堆", "split/12_trunk_stack.glb", "Stacked Wooden Trunks"),
            ("13", "多格木窗", "split/13_pane_window.glb", "Multi-Pane Wooden Window"),
            ("14", "陶盆龟背竹", "split/14_monstera_plant.glb", "Potted Monstera"),
            ("15", "花纹地毯", "split/15_patterned_rug.glb", "Patterned Area Rug"),
            ("16", "红色钢门", "split/16_red_door.glb", "Red Steel Door"),
        ],
    ),
]


def glb_stats(path):
    """读 GLB 头，返回 (三角面数, 网格数, 字节数, 贴图数)。"""
    with open(path, "rb") as f:
        b = f.read()
    n = len(b)
    try:
        magic, ver, _ = struct.unpack("<III", b[:12])
        jl, _jt = struct.unpack("<II", b[12:20])
        j = json.loads(b[20:20 + jl].decode("utf-8"))
        tris = 0
        for m in j.get("meshes", []):
            for p in m["primitives"]:
                if "indices" in p:
                    tris += j["accessors"][p["indices"]]["count"] // 3
        return tris, len(j.get("meshes", [])), n, len(j.get("images", []))
    except Exception:
        return None, None, n, None


def main():
    os.makedirs(DST, exist_ok=True)
    index = []
    missing = []
    total_bytes = 0
    total_files = 0

    for sc in SCENES:
        outdir = os.path.join(DST, sc["cn"])
        os.makedirs(outdir, exist_ok=True)
        thumbs_dir = os.path.join(outdir, "缩略图")
        if sc["thumbs"]:
            os.makedirs(thumbs_dir, exist_ok=True)

        rows = []
        for key, cn, rel, en in sc["items"]:
            src = os.path.join(SRC, sc["dirname"], rel.replace("/", os.sep))
            if not os.path.exists(src):
                missing.append(src)
                continue
            newname = f"{int(key):02d}_{cn}.glb"
            dst = os.path.join(outdir, newname)
            shutil.copy2(src, dst)
            tris, nmesh, size, nimg = glb_stats(dst)
            total_bytes += size
            total_files += 1

            # 缩略图（若有）
            thumb_src = os.path.join(SRC, sc["dirname"], sc["thumbs"], f"{key}.png") if sc["thumbs"] else None
            if thumb_src and os.path.exists(thumb_src):
                shutil.copy2(thumb_src, os.path.join(thumbs_dir, f"{int(key):02d}_{cn}.png"))

            rows.append(dict(key=key, cn=cn, en=en, file=newname,
                             size_mb=round(size / 1048576, 1),
                             tris=tris, meshes=nmesh, textures=nimg))

        # layout.json：把旧文件名换成中文名
        if sc["layout"]:
            lp = os.path.join(SRC, sc["dirname"], sc["layout"])
            if os.path.exists(lp):
                lay = json.load(open(lp, encoding="utf-8"))
                name_map = {it[2]: f"{int(it[0]):02d}_{it[1]}.glb" for it in sc["items"]}
                for inst in lay.get("instances", []):
                    inst["file"] = name_map.get(inst.get("file"), inst.get("file"))
                lay["note"] = ("每个 GLB 已是真实尺寸、原点在底面中心；按 position 摆放即可复现整体场景。"
                               "rotation_z_deg 为绕 Z 轴旋转角度。")
                with open(os.path.join(outdir, "layout.json"), "w", encoding="utf-8") as f:
                    json.dump(lay, f, ensure_ascii=False, indent=2)

        index.append(dict(scene=sc["cn"], source=sc["dirname"], note=sc["note"], assets=rows))
        print(f"[{sc['cn']}] {len(rows)} 件")

    meta = dict(
        generator="Lux3D OpenAPI (cn region, G1-Turbo)",
        unit="meter",
        up_axis="Y (glTF)",
        origin="底面中心",
        total_assets=total_files,
        total_size_mb=round(total_bytes / 1048576, 1),
        scenes=index,
    )
    with open(os.path.join(DST, "index.json"), "w", encoding="utf-8") as f:
        json.dump(meta, f, ensure_ascii=False, indent=2)

    print(f"\n合计 {total_files} 个 GLB，{total_bytes/1048576:.1f} MB")
    if missing:
        print("缺失：")
        for m in missing:
            print("  ", m)


if __name__ == "__main__":
    main()
