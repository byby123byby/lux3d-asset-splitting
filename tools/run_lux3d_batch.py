import base64
import json
import shutil
import struct
import subprocess
import time
import zipfile
from pathlib import Path


ROOT = Path(__file__).parent / "lux3d"
INPUT_ROOT = ROOT / "single-crops"
OUTPUT_ROOT = ROOT / "generated"
DOWNLOADS = Path.home() / "Downloads"
LOG_PATH = ROOT / "batch-progress.jsonl"

SKIP = {
    "二层右侧储物间": {
        "灰色复古行李箱",
        "黄色复古行李箱",
        "红色铆钉门",
        "工业吊灯",
        "电气控制箱",
        "铁丝网护栏",
    },
    "一层左侧厨房": {"单个圆木凳", "工业吊灯", "陶盆绿植"},
    "一层右侧起居室": {
        "红色铆钉门",
        "工业吊灯",
        "铁丝网护栏",
        "陶盆绿植",
        "单个纸板收纳箱",
        "灰色金属收纳箱",
    },
    "最下层外部": {"单个木质运输箱", "陶盆绿植"},
}

STANDARD_300K = {
    ("最下层外部", "工业蓄水池"),
    ("最下层外部", "门禁滑动铁门"),
    ("最下层外部", "铁丝网围栏"),
    ("最下层外部", "帆布遮棚"),
}

DEFERRED = {
    ("一层右侧起居室", "复古花纹地毯"),
    ("一层右侧起居室", "绿色床边垫"),
    ("一层左侧厨房", "搪瓷汤锅"),
    ("一层左侧厨房", "金属汤勺"),
    ("一层左侧厨房", "金属长柄奶锅"),
    ("一层左侧厨房", "长方木餐桌"),
}


def safari_js(code: str) -> str:
    script = (
        'tell application "Safari"\n'
        f"set jsCode to {json.dumps(code, ensure_ascii=False)}\n"
        "set luxTab to missing value\n"
        "repeat with w in windows\n"
        "repeat with t in tabs of w\n"
        'if (URL of t) contains "lux3d.aholo3d.cn" then\n'
        "set luxTab to t\n"
        "exit repeat\n"
        "end if\n"
        "end repeat\n"
        "if luxTab is not missing value then exit repeat\n"
        "end repeat\n"
        'if luxTab is missing value then error "LUX tab missing"\n'
        "do JavaScript jsCode in luxTab\n"
        "end tell\n"
    )
    result = subprocess.run(
        ["osascript", "-"], input=script, text=True, capture_output=True
    )
    if result.returncode:
        raise RuntimeError(result.stderr.strip() or result.stdout.strip())
    return result.stdout.strip()


def page_text() -> str:
    return safari_js("document.body.innerText")


def click_new_task() -> None:
    result = safari_js(
        "(()=>{const b=[...document.querySelectorAll('button')]"
        ".find(e=>e.innerText.trim()==='新建任务');"
        "if(!b)return 'missing';b.click();return 'ok'})()"
    )
    if result != "ok":
        raise RuntimeError("找不到“新建任务”按钮")
    time.sleep(1)


def upload_image(path: Path) -> None:
    encoded = base64.b64encode(path.read_bytes()).decode("ascii")
    filename = json.dumps(path.name, ensure_ascii=False)
    code = (
        "(()=>{"
        f"const s=atob('{encoded}');"
        "const a=new Uint8Array(s.length);"
        "for(let i=0;i<s.length;i++)a[i]=s.charCodeAt(i);"
        f"const f=new File([a],{filename},{{type:'image/png'}});"
        "const d=new DataTransfer();d.items.add(f);"
        "const el=[...document.querySelectorAll('input[type=file]')].find("
        "x=>x.accept.includes('.png')&&x.multiple);"
        "if(!el)return 'missing';"
        "el.files=d.files;el.dispatchEvent(new Event('change',{bubbles:true}));"
        "return 'ok'})()"
    )
    if safari_js(code) != "ok":
        raise RuntimeError("找不到图片上传输入框")

    deadline = time.time() + 30
    while time.time() < deadline:
        text = page_text()
        if "图片已上传完成" in text:
            return
        time.sleep(1)
    raise RuntimeError("图片上传超时")


def configure_and_generate(model: str, face_count: str) -> None:
    model_text = "标准版" if model == "standard" else "极速版"
    for label in (model_text, "网格模型", face_count):
        result = safari_js(
            "(()=>{const b=[...document.querySelectorAll('button')]"
            f".find(e=>e.innerText.includes('{label}'));"
            "if(!b)return 'missing';"
            "if(b.getAttribute('aria-pressed')!=='true'"
            "&&!b.className.includes('--selected'))b.click();return 'ok'})()"
        )
        if result != "ok":
            raise RuntimeError(f"无法设置生成参数：{label}")
        time.sleep(0.7)

    deadline = time.time() + 30
    while time.time() < deadline:
        result = safari_js(
            "(()=>{const b=[...document.querySelectorAll('button')]"
            ".find(e=>e.innerText.includes('生成 3D 模型'));"
            "if(!b)return 'missing';if(b.disabled)return 'disabled';"
            "b.click();return 'ok'})()"
        )
        if result == "ok":
            return
        time.sleep(1)
    raise RuntimeError(f"生成按钮不可用：{result}")


def wait_for_generation(name: str, timeout: int = 420) -> None:
    deadline = time.time() + timeout
    last_progress = ""
    while time.time() < deadline:
        text = page_text()
        if "已完成" in text and "导出模型" in text and "正在生成模型" not in text:
            print(f"READY\t{name}", flush=True)
            return
        progress = next(
            (line for line in text.splitlines() if line.endswith("%")), ""
        )
        if progress and progress != last_progress:
            print(f"PROGRESS\t{name}\t{progress}", flush=True)
            last_progress = progress
        if any(marker in text for marker in ("生成失败", "任务失败", "请重试")):
            raise RuntimeError("LUX 3D 返回生成失败")
        time.sleep(5)
    raise RuntimeError("生成超时")


def request_glb_export() -> float:
    result = safari_js(
        "(()=>{const b=[...document.querySelectorAll('button')]"
        ".find(e=>e.innerText.trim()==='导出模型');"
        "if(!b)return 'missing';b.click();return 'ok'})()"
    )
    if result != "ok":
        raise RuntimeError("找不到导出模型按钮")
    time.sleep(1)

    result = safari_js(
        "(()=>{const formats=['ZIP','GLB','PLY','OBJ','USDZ','FBX','STL','3MF'];"
        "for(const b of [...document.querySelectorAll('button')]){"
        "const t=b.innerText.trim();if(!formats.includes(t))continue;"
        "const wanted=t==='GLB';const selected=b.getAttribute('aria-pressed')==='true';"
        "if(wanted!==selected)b.click();}"
        "const e=document.querySelector('.lux3d-primary-action');"
        "if(!e||e.disabled)return 'blocked';e.click();return 'ok'})()"
    )
    if result != "ok":
        raise RuntimeError(f"无法提交 GLB 导出：{result}")
    return time.time()


def wait_for_download(started_at: float, timeout: int = 180) -> Path:
    deadline = time.time() + timeout
    while time.time() < deadline:
        candidates = [
            p
            for p in DOWNLOADS.iterdir()
            if p.is_file()
            and p.suffix.lower() in {".glb", ".zip"}
            and p.stat().st_mtime >= started_at - 1
        ]
        if candidates:
            newest = max(candidates, key=lambda p: p.stat().st_mtime)
            previous_size = -1
            for _ in range(4):
                size = newest.stat().st_size
                if size == previous_size and size > 0:
                    return newest
                previous_size = size
                time.sleep(1)
        time.sleep(2)
    raise RuntimeError("导出文件下载超时")


def extract_or_move(download: Path, output: Path) -> None:
    output.parent.mkdir(parents=True, exist_ok=True)
    if download.suffix.lower() == ".glb":
        shutil.move(download, output)
        return

    with zipfile.ZipFile(download) as archive:
        glbs = [name for name in archive.namelist() if name.lower().endswith(".glb")]
        if len(glbs) != 1:
            raise RuntimeError(f"压缩包内 GLB 数量异常：{len(glbs)}")
        with archive.open(glbs[0]) as source, output.open("wb") as target:
            shutil.copyfileobj(source, target)
    download_archive = ROOT / "downloads" / f"{output.stem}.zip"
    download_archive.parent.mkdir(parents=True, exist_ok=True)
    shutil.move(download, download_archive)


def validate_glb(path: Path) -> dict:
    with path.open("rb") as source:
        magic, version, declared_length = struct.unpack("<4sII", source.read(12))
        chunk_length, _ = struct.unpack("<II", source.read(8))
        data = json.loads(source.read(chunk_length).decode("utf-8").rstrip("\x00 "))
    if magic != b"glTF" or version != 2 or declared_length != path.stat().st_size:
        raise RuntimeError("GLB 文件头或长度无效")
    if len(data.get("meshes", [])) != 1:
        raise RuntimeError(f"预期单网格，实际 {len(data.get('meshes', []))} 个")
    if not data.get("materials") or not data.get("images"):
        raise RuntimeError("GLB 缺少材质或贴图")

    triangles = 0
    for mesh in data["meshes"]:
        for primitive in mesh.get("primitives", []):
            if "indices" in primitive:
                triangles += data["accessors"][primitive["indices"]]["count"] // 3
    return {
        "bytes": path.stat().st_size,
        "nodes": len(data.get("nodes", [])),
        "meshes": len(data.get("meshes", [])),
        "materials": len(data.get("materials", [])),
        "images": len(data.get("images", [])),
        "triangles": triangles,
    }


def jobs() -> list[tuple[str, str, Path]]:
    result = []
    for category_dir in sorted(INPUT_ROOT.iterdir()):
        if not category_dir.is_dir():
            continue
        category = category_dir.name
        for image in sorted(category_dir.glob("*.png")):
            if image.stem in SKIP.get(category, set()):
                continue
            if (category, image.stem) in DEFERRED:
                continue
            output = OUTPUT_ROOT / category / f"{image.stem}.glb"
            if output.exists():
                continue
            result.append((category, image.stem, image))
    return result


def main() -> None:
    pending = jobs()
    print(f"BATCH_START\t{len(pending)}", flush=True)
    for index, (category, name, image) in enumerate(pending, start=1):
        model = "standard" if (category, name) in STANDARD_300K else "turbo"
        face_count = "300K" if model == "standard" else "200K"
        print(
            f"START\t{index}/{len(pending)}\t{category}\t{name}\t{model}\t{face_count}",
            flush=True,
        )
        try:
            click_new_task()
            upload_image(image)
            configure_and_generate(model, face_count)
            wait_for_generation(name)
            started_at = request_glb_export()
            download = wait_for_download(started_at)
            output = OUTPUT_ROOT / category / f"{name}.glb"
            extract_or_move(download, output)
            validation = validate_glb(output)
            record = {
                "status": "done",
                "category": category,
                "name": name,
                "model": model,
                "face_count": face_count,
                "output": str(output),
                **validation,
            }
            with LOG_PATH.open("a", encoding="utf-8") as log:
                log.write(json.dumps(record, ensure_ascii=False) + "\n")
            print(
                f"DONE\t{index}/{len(pending)}\t{category}\t{name}\t"
                f"{validation['triangles']} tris",
                flush=True,
            )
        except RuntimeError as error:
            record = {
                "status": "error",
                "category": category,
                "name": name,
                "model": model,
                "face_count": face_count,
                "error": str(error),
            }
            with LOG_PATH.open("a", encoding="utf-8") as log:
                log.write(json.dumps(record, ensure_ascii=False) + "\n")
            print(
                f"ERROR\t{index}/{len(pending)}\t{category}\t{name}\t{error}",
                flush=True,
            )
    print("BATCH_COMPLETE", flush=True)


if __name__ == "__main__":
    main()
