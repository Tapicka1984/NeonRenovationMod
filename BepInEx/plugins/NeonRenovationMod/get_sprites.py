import json
import math
import sys
from pathlib import Path

try:
    import UnityPy
    from PIL import Image
except ImportError:
    sys.exit("UnityPy is not installed. Run: python -m pip install UnityPy")

HERE = Path(__file__).resolve().parent
FLATS = HERE / "flats"
SPRITES = HERE / "sprites"
WHITE = "GameSprites/Basic/White.png"
images = {}
KIND = {"floor": 0, "object": 1, "overlay": 2}


def find_game_data(arguments):
    starts = [Path(arguments[0])] if arguments else [HERE, *HERE.parents]
    for folder in starts:
        for candidate in [folder, *folder.glob("*_Data")]:
            if (candidate / "resources.assets").is_file():
                return candidate
    sys.exit('Game not found. Run: python get_sprites.py "path to the Third Crisis Neon Nights folder"')


def load_flats():
    flats = {}
    for file in sorted(FLATS.glob("*/flat.json")):
        try:
            flats[file.parent] = json.loads(file.read_text(encoding="utf-8-sig"))
        except ValueError as error:
            print(f"Skipped {file.parent.name}: {error}")
    return flats


def find_picture(folder, name):
    return next((path for path in (folder / name, SPRITES / name) if path.is_file()), None)


def save_sprite(sprite, target):
    image = sprite.image.convert("RGBA")
    rect = sprite.m_Rect
    size = (max(1, round(rect.width)), max(1, round(rect.height)))
    if image.size != size:
        data = sprite.m_RD
        atlas = sprite.m_SpriteAtlas
        if atlas and atlas.path_id:
            key = sprite.m_RenderDataKey
            data = next(v for k, v in atlas.read().m_RenderDataMap if k == key)
        offset = data.textureRectOffset
        canvas = Image.new("RGBA", size)
        canvas.paste(image, (round(offset.x), size[1] - round(offset.y) - image.height))
        image = canvas
    target.parent.mkdir(parents=True, exist_ok=True)
    image.save(target)


def get_sprites(flats, arguments):
    white = SPRITES / WHITE
    white.parent.mkdir(parents=True, exist_ok=True)
    Image.new("RGBA", (100, 100), "white").save(white)

    wanted = {}
    for folder, flat in flats.items():
        for o in flat.get("objects", []):
            if not find_picture(folder, o["sprite"]):
                wanted[Path(o["sprite"]).stem] = (o["sprite"], (o.get("rw", 0), o.get("rh", 0)))
    total = len(wanted)
    if not wanted:
        print("All sprites are ready.")
        return True

    data = find_game_data(arguments)
    print(f"Game data: {data}")

    broken = []
    files = [data / "resources.assets", *sorted(data.glob("sharedassets*.assets"))]
    for file in files:
        if not wanted:
            break
        for obj in UnityPy.load(str(file)).objects:
            if obj.type.name != "Sprite":
                continue
            name = obj.peek_name()
            if name not in wanted:
                continue
            target, size = wanted[name]
            sprite = obj.read()
            rect = sprite.m_Rect
            if size[0] and (abs(rect.width - size[0]) > 1 or abs(rect.height - size[1]) > 1):
                continue
            del wanted[name]
            try:
                save_sprite(sprite, SPRITES / target)
            except Exception as error:
                broken.append(f"{name} ({error})")
        print(f"{total - len(wanted)}/{total} sprites")

    if wanted or broken:
        print("Missing: " + ", ".join(sorted(wanted) + broken))
        return False
    return True


def draw_plan(folder, flat, scale=40, limit=1600):
    objects = flat.get("objects", [])
    order = []
    for index, o in enumerate(objects):
        kind = KIND.get(o.get("kind"), 1)
        layer = o.get("order", 0) if kind != 1 else -int(o.get("sortY", 0) * 100 - o.get("sortOffset", 0))
        order.append((kind, layer, index))
    shapes = []
    for key in sorted(order):
        o = objects[key[2]]
        path = find_picture(folder, o["sprite"])
        if not path:
            continue
        if path not in images:
            images[path] = Image.open(path).convert("RGBA")
        image = images[path]
        ppu = o.get("ppu", 100)
        sx, sy = o.get("sx", 1), o.get("sy", 1)
        width, height = image.width / ppu * abs(sx), image.height / ppu * abs(sy)
        flip_x = o.get("flipX", False) != (sx < 0)
        flip_y = o.get("flipY", False) != (sy < 0)
        px, py = o.get("pivotX", 0.5), o.get("pivotY", 0.5)
        dx = (0.5 - (1 - px if flip_x else px)) * width
        dy = (0.5 - (1 - py if flip_y else py)) * height
        angle = math.radians(o.get("rot", 0))
        x = o["x"] + dx * math.cos(angle) - dy * math.sin(angle)
        y = o["y"] + dx * math.sin(angle) + dy * math.cos(angle)
        shapes.append((o, image, x, y, width, height, flip_x, flip_y))
    visible = [s for s in shapes if sum(s[0].get(c, 1) for c in "rgb") > 0.05 and s[0].get("a", 1) > 0.1]
    if not visible:
        return
    left = min(s[2] - s[4] / 2 for s in visible) - 0.6
    right = max(s[2] + s[4] / 2 for s in visible) + 0.6
    bottom = min(s[3] - s[5] / 2 for s in visible) - 0.6
    top = max(s[3] + s[5] / 2 for s in visible) + 0.6
    scale = min(scale, limit / max(right - left, top - bottom))
    plan = Image.new("RGBA", (int((right - left) * scale), int((top - bottom) * scale)), (0, 0, 0, 255))
    for o, image, x, y, width, height, flip_x, flip_y in shapes:
        part = image.resize((max(1, round(width * scale)), max(1, round(height * scale))), Image.BILINEAR)
        if flip_x:
            part = part.transpose(Image.FLIP_LEFT_RIGHT)
        if flip_y:
            part = part.transpose(Image.FLIP_TOP_BOTTOM)
        color = [o.get(c, 1) for c in "rgba"]
        if color != [1, 1, 1, 1]:
            part = Image.merge("RGBA", [band.point(lambda v, c=c: min(255, int(v * c))) for band, c in zip(part.split(), color)])
        if abs(o.get("rot", 0)) > 0.1:
            part = part.rotate(o["rot"], expand=True, resample=Image.BILINEAR)
        corner = (round((x - left) * scale - part.width / 2), round((top - y) * scale - part.height / 2))
        box = (max(0, corner[0]), max(0, corner[1]), min(plan.width, corner[0] + part.width), min(plan.height, corner[1] + part.height))
        if box[2] <= box[0] or box[3] <= box[1]:
            continue
        part = part.crop((box[0] - corner[0], box[1] - corner[1], box[2] - corner[0], box[3] - corner[1]))
        plan.alpha_composite(part, (box[0], box[1]))
    plan.convert("RGB").save(folder / "plan.jpg", quality=88)


def main():
    arguments = [a for a in sys.argv[1:] if not a.startswith("--")]
    flats = load_flats()
    if not flats:
        sys.exit("There are no flats in the flats folder.")
    complete = get_sprites(flats, arguments)
    for folder, flat in flats.items():
        if "--plans" in sys.argv or not (folder / "plan.jpg").is_file():
            draw_plan(folder, flat)
            print(f"Picture of {flat.get('name', folder.name)} is ready.")
    if not complete:
        sys.exit(1)
    print("Done. You can start the game.")


if __name__ == "__main__":
    main()
