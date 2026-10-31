from pathlib import Path

import numpy as np
from PIL import Image
from scipy import ndimage


ROOT = Path(__file__).parent / "lux3d"

SHEETS = {
    "二层右侧_家具结构.png": (
        "二层右侧储物间",
        [
            "空金属木质储物架",
            "大型棕色旅行箱",
            "镀锌金属杂物桶",
            "红色铆钉门",
            "工业吊灯",
            "电气控制箱",
            "铁丝网护栏",
            "单个木质运输箱",
            "单个纸板收纳箱",
        ],
    ),
    "二层右侧_散件.png": (
        "二层右侧储物间",
        [
            "灰色复古行李箱",
            "黄色复古行李箱",
            "红色复古行李箱",
            "绿色复古行李箱",
            "米色帆布行李箱",
            "绿色捆扎睡袋卷",
            "绿色折叠毛毯",
            "灰色金属收纳箱",
            "绿色金属水壶",
        ],
    ),
    "一层左侧厨房_家具结构.png": (
        "一层左侧厨房",
        [
            "燃木炉",
            "弯头烟管",
            "空木质厨房操作台",
            "复古金属冰箱",
            "长方木餐桌",
            "单个圆木凳",
            "空木质壁挂置物架",
            "工业吊灯",
            "单个木质果蔬箱",
        ],
    ),
    "一层左侧厨房_小件.png": (
        "一层左侧厨房",
        [
            "绿色玻璃瓶",
            "玻璃腌渍罐",
            "搪瓷汤锅",
            "金属长柄奶锅",
            "铸铁煎锅",
            "金属汤勺",
            "木柄漏铲",
            "木质砧板",
            "陶盆绿植",
        ],
    ),
    "一层右侧起居室_家具结构.png": (
        "一层右侧起居室",
        [
            "空低矮床架",
            "单人床垫",
            "空木质布草柜",
            "搪瓷洗手池",
            "单个方木凳",
            "复古花纹地毯",
            "红色铆钉门",
            "工业吊灯",
            "铁丝网护栏",
        ],
    ),
    "一层右侧起居室_散件.png": (
        "一层右侧起居室",
        [
            "米色大靠垫",
            "米色小枕头",
            "绿色折叠毯",
            "米色折叠毛巾",
            "米色卷毛巾",
            "单个纸板收纳箱",
            "灰色金属收纳箱",
            "陶盆绿植",
            "绿色床边垫",
        ],
    ),
    "最下层外部_结构.png": (
        "最下层外部",
        [
            "工业蓄水池",
            "门禁滑动铁门",
            "门禁控制器",
            "铁丝网围栏",
            "弯臂街灯",
            "帆布遮棚",
            "红色户外控制柜",
            "圆形井盖",
            "矩形排水篦",
        ],
    ),
    "最下层外部_散件.png": (
        "最下层外部",
        [
            "单个木质运输箱",
            "陶盆绿植",
            "金属盆绿植",
            "混凝土藤蔓花槽",
            "透明玻璃瓶",
            "黑色直管模块",
            "红色直管模块",
            "黑色弯管模块",
            "笼罩吊灯",
        ],
    ),
}

STRIPS = {
    "一层左侧厨房_长柄锅具修正.png": (
        "一层左侧厨房",
        [
            ("金属长柄奶锅", (0, 0, 760, 724)),
            ("铸铁煎锅", (680, 0, 1550, 724)),
            ("金属汤勺", (1450, 0, 2172, 724)),
        ],
    ),
}


def square_crop(image: Image.Image, box: tuple[int, int, int, int]) -> Image.Image:
    cell = image.crop(box)
    pixels = np.asarray(cell, dtype=np.int16)
    border = np.concatenate(
        (pixels[0], pixels[-1], pixels[:, 0], pixels[:, -1]), axis=0
    )
    background = np.median(border, axis=0)
    foreground = np.linalg.norm(pixels - background, axis=2) > 18
    foreground = ndimage.binary_closing(foreground, iterations=2)
    labels, count = ndimage.label(foreground)

    if count:
        sizes = np.bincount(labels.ravel())
        sizes[0] = 0
        main_label = sizes.argmax()
        main = labels == main_label
        cleaned = pixels.copy()
        cleaned[foreground & (labels != main_label)] = background
        cell = Image.fromarray(cleaned.astype(np.uint8))
        y, x = np.where(main)
        padding = round(max(x.max() - x.min(), y.max() - y.min()) * 0.08)
        tight_box = (
            max(0, int(x.min()) - padding),
            max(0, int(y.min()) - padding),
            min(cell.width, int(x.max()) + padding + 1),
            min(cell.height, int(y.max()) + padding + 1),
        )
        crop = cell.crop(tight_box)
    else:
        crop = cell

    edge = max(crop.size)
    canvas = Image.new("RGB", (edge, edge), tuple(background.astype(np.uint8)))
    canvas.paste(crop, ((edge - crop.width) // 2, (edge - crop.height) // 2))
    return canvas.resize((768, 768), Image.Resampling.LANCZOS)


def main() -> None:
    sheets_dir = ROOT / "single-sheets"
    output_dir = ROOT / "single-crops"

    for filename, (category, names) in SHEETS.items():
        image = Image.open(sheets_dir / filename).convert("RGB")
        cell_width = image.width / 3
        cell_height = image.height / 3
        category_dir = output_dir / category
        category_dir.mkdir(parents=True, exist_ok=True)

        for index, name in enumerate(names):
            row, column = divmod(index, 3)
            inset_x = cell_width * 0.035
            inset_y = cell_height * 0.035
            box = (
                round(column * cell_width + inset_x),
                round(row * cell_height + inset_y),
                round((column + 1) * cell_width - inset_x),
                round((row + 1) * cell_height - inset_y),
            )
            square_crop(image, box).save(category_dir / f"{name}.png", quality=95)

    for filename, (category, items) in STRIPS.items():
        image = Image.open(sheets_dir / filename).convert("RGB")
        category_dir = output_dir / category
        for name, box in items:
            square_crop(image, box).save(category_dir / f"{name}.png", quality=95)


if __name__ == "__main__":
    main()
