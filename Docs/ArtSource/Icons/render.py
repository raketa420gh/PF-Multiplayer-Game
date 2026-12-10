"""Renders the icon SVGs of this folder into the game: py render.py [name,name] [--sheet out.png].
Every <Class>/<Name>.svg becomes Assets/Game/Textures/Icons/Painted/<Name>.png (512 px) through headless Edge."""
import os, subprocess, sys, tempfile
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path

EDGE = r"C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe"
ROOT = Path(__file__).resolve().parent
OUT = ROOT.parents[2] / "Assets/Game/Textures/Icons/Painted"


def render(svg: Path) -> Path:
    png = OUT / (svg.stem + ".png")
    for _ in range(3):
        try:
            with tempfile.TemporaryDirectory(ignore_cleanup_errors=True) as profile:
                subprocess.run([EDGE, "--headless=new", "--disable-gpu", "--hide-scrollbars", "--default-background-color=00000000", f"--user-data-dir={profile}",
                                "--window-size=512,512", f"--screenshot={png}", svg.as_uri()], capture_output=True, timeout=60)
            break
        except subprocess.TimeoutExpired:
            pass
    return png


def sheet(pngs, path, columns=8, cell=150):
    from PIL import Image, ImageDraw
    rows = (len(pngs) + columns - 1) // columns
    image = Image.new("RGB", (columns * cell, rows * (cell + 14)), (30, 30, 30))
    draw = ImageDraw.Draw(image)
    for i, png in enumerate(pngs):
        x, y = i % columns * cell, i // columns * (cell + 14)
        image.paste(Image.open(png).convert("RGB").resize((cell - 6, cell - 6), Image.LANCZOS), (x + 3, y + 3))
        draw.text((x + 4, y + cell - 2), png.stem[:24], fill=(220, 220, 220))
    image.save(path)


if __name__ == "__main__":
    args = sys.argv[1:]
    out = args[args.index("--sheet") + 1] if "--sheet" in args else None
    names = [a for a in args if not a.startswith("--") and a != out]
    wanted = set(names[0].split(",")) if names else None
    svgs = sorted(p for p in ROOT.glob("*/*.svg") if wanted is None or p.stem in wanted or p.parent.name in wanted)
    with ThreadPoolExecutor(6) as pool:
        pngs = list(pool.map(render, svgs))
    missing = [p.name for p in pngs if not p.exists()]
    print(f"rendered {len(pngs) - len(missing)} of {len(svgs)}", "missing: " + ", ".join(missing) if missing else "")
    if out:
        sheet([p for p in pngs if p.exists()], out)
