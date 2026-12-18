import json
import math
import sys
from collections import deque
from pathlib import Path

HERE = Path(__file__).resolve().parent
STEP = 0.1
RADIUS = 0.2
REACH = 1.3


def blocked_cells(flat, x0, y0, width, height):
    cells = [bytearray(width) for _ in range(height)]
    for box in flat.get("colliders", []):
        angle = math.radians(box.get("rot", 0))
        cos, sin = math.cos(angle), math.sin(angle)
        half_w, half_h = box["w"] / 2 + RADIUS, box["h"] / 2 + RADIUS
        size = math.hypot(half_w, half_h)
        for j in range(max(0, int((box["y"] - size - y0) / STEP)), min(height, int((box["y"] + size - y0) / STEP) + 2)):
            for i in range(max(0, int((box["x"] - size - x0) / STEP)), min(width, int((box["x"] + size - x0) / STEP) + 2)):
                dx, dy = x0 + i * STEP - box["x"], y0 + j * STEP - box["y"]
                if abs(dx * cos + dy * sin) < half_w and abs(dy * cos - dx * sin) < half_h:
                    cells[j][i] = 1
    return cells


def check(flat):
    problems = []
    for key in ("id", "name", "price", "objects", "markers"):
        if key not in flat:
            problems.append(f'"{key}" is missing')
    markers = flat.get("markers", [])
    kinds = [m.get("kind") for m in markers]
    for kind in ("Spawn", "Exit"):
        if kind not in kinds:
            problems.append(f"there is no {kind} marker")
    if problems:
        return problems

    xs = [b["x"] for b in flat.get("colliders", [])] + [m["x"] for m in markers]
    ys = [b["y"] for b in flat.get("colliders", [])] + [m["y"] for m in markers]
    x0, y0 = min(xs) - 3, min(ys) - 3
    width, height = int((max(xs) + 3 - x0) / STEP) + 1, int((max(ys) + 3 - y0) / STEP) + 1
    cells = blocked_cells(flat, x0, y0, width, height)

    spawn = next(m for m in markers if m["kind"] == "Spawn")
    start = (round((spawn["x"] - x0) / STEP), round((spawn["y"] - y0) / STEP))
    if cells[start[1]][start[0]]:
        return ["the Spawn marker is inside a wall or furniture"]
    seen = {start}
    queue = deque([start])
    while queue:
        i, j = queue.popleft()
        if i in (0, width - 1) or j in (0, height - 1):
            return ["there is a hole in the walls, Zoey can walk out of the flat"]
        for cell in ((i + 1, j), (i - 1, j), (i, j + 1), (i, j - 1)):
            if cell not in seen and not cells[cell[1]][cell[0]]:
                seen.add(cell)
                queue.append(cell)

    points = [(x0 + i * STEP, y0 + j * STEP) for i, j in seen]
    for m in markers:
        if min(math.hypot(x - m["x"], y - m["y"]) for x, y in points) > REACH:
            problems.append(f'{m["kind"]} at {m["x"]}, {m["y"]} cannot be reached')
    return problems


def main():
    folders = [Path(a) for a in sys.argv[1:]] or sorted(f.parent for f in (HERE / "flats").glob("*/flat.json"))
    failed = False
    for folder in folders:
        try:
            problems = check(json.loads((folder / "flat.json").read_text(encoding="utf-8-sig")))
        except (OSError, ValueError, KeyError) as error:
            problems = [f"cannot be read: {error!r}"]
        failed |= bool(problems)
        print(f"{folder.name}: {'; '.join(problems) if problems else 'OK'}")
    sys.exit(1 if failed else 0)


if __name__ == "__main__":
    main()
