"""Generate small, seamless pixel-art floor textures for Dragon Hunt levels.

Uses only Python's standard library. Run from the Unity project root:
    python Tools/Art/generate_level_floors.py
"""

from __future__ import annotations

import math
import random
import struct
import zlib
from pathlib import Path


SIZE = 512
OUTPUT_DIR = Path("Assets/Art/Environment/Ground")
ROCK_OUTPUT_DIR = Path("Assets/Art/Environment/Props/MountainSummit")
MOTIF_DENSITY = (SIZE // 128) ** 2
FOREST_MAP_WIDTH = 1440  # 45 Unity units at 32 PPU
FOREST_MAP_HEIGHT = 320  # 10 Unity units at 32 PPU
SUMMIT_STONE_PALETTE = (
    (43, 51, 63),   # outline / deepest stone shadow
    (58, 68, 80),   # shadow facet
    (75, 86, 98),   # main slate
    (98, 109, 118), # mid facet
    (124, 132, 138),# light facet
)


def lattice_value(x: int, y: int, grid: int, seed: int) -> float:
    """Deterministic periodic value in [-1, 1]."""
    x %= grid
    y %= grid
    n = (x * 374761393 + y * 668265263 + seed * 1442695041) & 0xFFFFFFFF
    n = ((n ^ (n >> 13)) * 1274126177) & 0xFFFFFFFF
    n ^= n >> 16
    return (n / 0xFFFFFFFF) * 2.0 - 1.0


def value_noise(x: int, y: int, grid: int, seed: int) -> float:
    """Bilinearly interpolated periodic noise; the edges wrap by design."""
    cell = SIZE / grid
    gx, gy = x / cell, y / cell
    x0, y0 = math.floor(gx), math.floor(gy)
    tx, ty = gx - x0, gy - y0
    tx = tx * tx * (3.0 - 2.0 * tx)
    ty = ty * ty * (3.0 - 2.0 * ty)

    a = lattice_value(x0, y0, grid, seed)
    b = lattice_value(x0 + 1, y0, grid, seed)
    c = lattice_value(x0, y0 + 1, grid, seed)
    d = lattice_value(x0 + 1, y0 + 1, grid, seed)
    top = a + (b - a) * tx
    bottom = c + (d - c) * tx
    return top + (bottom - top) * ty


def blend_noise(x: int, y: int, seed: int) -> float:
    return (
        value_noise(x, y, 8, seed) * 0.52
        + value_noise(x, y, 16, seed + 1) * 0.28
        + value_noise(x, y, 32, seed + 2) * 0.14
        + value_noise(x, y, 64, seed + 3) * 0.06
    )


def put_wrapped(pixels, x: int, y: int, color) -> None:
    pixels[y % SIZE][x % SIZE] = color


def draw_points(pixels, x: int, y: int, points, color_map) -> None:
    for dx, dy, key in points:
        put_wrapped(pixels, x + dx, y + dy, color_map[key])


def forest_floor():
    colors = {
        "deep": (35, 64, 43),
        "dark": (43, 80, 49),
        "base": (53, 99, 57),
        "mid": (66, 116, 63),
        "light": (83, 134, 70),
        "sun": (105, 151, 78),
        "soil": (91, 73, 49),
        "soil_light": (119, 94, 57),
        "soil_dark": (65, 61, 43),
        "flower": (202, 188, 110),
    }

    pixels = []
    for y in range(SIZE):
        row = []
        for x in range(SIZE):
            n = blend_noise(x, y, 31)
            grain = value_noise(x, y, 64, 113)
            value = n + grain * 0.08
            if value < -0.34:
                key = "deep"
            elif value < -0.08:
                key = "dark"
            elif value < 0.2:
                key = "base"
            elif value < 0.43:
                key = "mid"
            elif value < 0.63:
                key = "light"
            else:
                key = "sun"
            row.append(colors[key])
        pixels.append(row)

    rng = random.Random(20261202)
    grass_shapes = [
        [(0, 1, "dark"), (1, 0, "light"), (1, 1, "mid"), (2, 1, "light"), (2, 2, "dark")],
        [(0, 2, "dark"), (1, 1, "mid"), (1, 2, "light"), (2, 0, "light"), (2, 2, "dark")],
        [(0, 1, "mid"), (1, 0, "light"), (1, 1, "dark"), (2, 1, "light"), (3, 2, "mid")],
    ]
    for _ in range(44 * MOTIF_DENSITY):
        draw_points(pixels, rng.randrange(SIZE), rng.randrange(SIZE),
                    rng.choice(grass_shapes), colors)

    dirt_shapes = [
        [(0, 0, "soil"), (1, 0, "soil_light"), (0, 1, "soil_dark")],
        [(0, 0, "soil_dark"), (1, 0, "soil"), (2, 0, "soil_light"), (1, 1, "soil")],
        [(0, 0, "soil"), (1, 1, "soil_light"), (2, 1, "soil_dark")],
    ]
    for _ in range(30 * MOTIF_DENSITY):
        draw_points(pixels, rng.randrange(SIZE), rng.randrange(SIZE),
                    rng.choice(dirt_shapes), colors)

    flower_shape = [(0, 1, "mid"), (1, 0, "light"), (1, 1, "flower"), (2, 1, "dark")]
    for _ in range(6 * MOTIF_DENSITY):
        draw_points(pixels, rng.randrange(SIZE), rng.randrange(SIZE), flower_shape, colors)
    return pixels


def mountain_floor():
    colors = {
        "deep": SUMMIT_STONE_PALETTE[0],
        "dark": SUMMIT_STONE_PALETTE[1],
        "base": SUMMIT_STONE_PALETTE[2],
        "mid": SUMMIT_STONE_PALETTE[3],
        "light": SUMMIT_STONE_PALETTE[4],
    }

    pixels = []
    for y in range(SIZE):
        row = []
        for x in range(SIZE):
            # Keep floor variation broad and calm so the combat arena stays readable.
            value = (
                value_noise(x, y, 4, 97) * 0.62
                + value_noise(x, y, 8, 98) * 0.28
                + value_noise(x, y, 16, 99) * 0.10
            )
            if value < -0.36:
                key = "deep"
            elif value < -0.09:
                key = "dark"
            elif value < 0.19:
                key = "base"
            elif value < 0.43:
                key = "mid"
            else:
                key = "light"
            row.append(colors[key])
        pixels.append(row)

    rng = random.Random(20261203)
    # Angular facets use the same five slate grays as the summit rock props.
    facet_shapes = [
        [(0, 0, "dark"), (1, 0, "mid"), (1, 1, "light"), (2, 1, "mid"), (2, 2, "dark")],
        [(0, 1, "mid"), (1, 0, "light"), (1, 1, "base"), (2, 1, "mid"), (3, 2, "dark")],
        [(0, 0, "base"), (1, 0, "mid"), (1, 1, "base"), (2, 1, "dark")],
        [(0, 0, "dark"), (1, 0, "base"), (1, 1, "mid"), (2, 1, "dark")],
    ]
    for _ in range(18 * MOTIF_DENSITY):
        draw_points(pixels, rng.randrange(SIZE), rng.randrange(SIZE),
                    rng.choice(facet_shapes), colors)

    # Jagged cracks are drawn as short wrapped paths, preserving seamless edges.
    for _ in range(5 * MOTIF_DENSITY):
        x, y = rng.randrange(SIZE), rng.randrange(SIZE)
        length = rng.randrange(5, 12)
        dx = rng.choice((-1, 0, 1))
        dy = rng.choice((-1, 0, 1)) or 1
        for step in range(length):
            put_wrapped(pixels, x + dx * step, y + dy * step, colors["deep"])
            if step % 3 == 1:
                put_wrapped(pixels, x + dx * step + 1, y + dy * step, colors["dark"])
            if rng.random() < 0.4:
                dx = max(-1, min(1, dx + rng.choice((-1, 0, 1))))
                dy = max(-1, min(1, dy + rng.choice((-1, 0, 1)))) or 1

    return pixels


def rect_noise(x: int, y: int, width: int, height: int, grid_x: int, grid_y: int, seed: int) -> float:
    cell_x, cell_y = width / grid_x, height / grid_y
    gx, gy = x / cell_x, y / cell_y
    x0, y0 = math.floor(gx), math.floor(gy)
    tx, ty = gx - x0, gy - y0
    tx = tx * tx * (3.0 - 2.0 * tx)
    ty = ty * ty * (3.0 - 2.0 * ty)
    a = lattice_value(x0, y0, max(grid_x, grid_y), seed)
    b = lattice_value(x0 + 1, y0, max(grid_x, grid_y), seed)
    c = lattice_value(x0, y0 + 1, max(grid_x, grid_y), seed)
    d = lattice_value(x0 + 1, y0 + 1, max(grid_x, grid_y), seed)
    return (a + (b - a) * tx) + ((c + (d - c) * tx) - (a + (b - a) * tx)) * ty


def fill_ellipse(pixels, width: int, height: int, cx: int, cy: int, rx: int, ry: int, color) -> None:
    for y in range(max(0, cy - ry), min(height, cy + ry + 1)):
        for x in range(max(0, cx - rx), min(width, cx + rx + 1)):
            dx, dy = (x - cx) / rx, (y - cy) / ry
            if dx * dx + dy * dy <= 1.0:
                pixels[y][x] = color


def forest_path_map():
    """A single Forest-level composition: horizontal dirt lane with dense wooded edges."""
    width, height = FOREST_MAP_WIDTH, FOREST_MAP_HEIGHT
    colors = {
        "grass_dark": (40, 75, 48),
        "grass_base": (52, 96, 57),
        "grass_light": (67, 113, 62),
        "grass_high": (79, 126, 68),
        "path_dark": (99, 69, 46),
        "path_base": (126, 87, 54),
        "path_mid": (145, 103, 62),
        "path_light": (163, 119, 71),
        "path_edge": (81, 77, 48),
        "stone": (109, 105, 86),
        "tree_shadow": (25, 53, 35),
        "tree_dark": (28, 67, 39),
        "tree_base": (38, 85, 46),
        "tree_mid": (48, 105, 53),
        "tree_light": (61, 121, 59),
        "tree_sun": (82, 139, 66),
        "trunk_dark": (77, 56, 39),
        "trunk": (111, 76, 46),
    }

    pixels = []
    for y in range(height):
        row = []
        for x in range(width):
            n = (
                rect_noise(x, y, width, height, 18, 5, 401) * 0.56
                + rect_noise(x, y, width, height, 36, 10, 402) * 0.29
                + rect_noise(x, y, width, height, 72, 20, 403) * 0.15
            )
            if n < -0.3:
                key = "grass_dark"
            elif n < 0.05:
                key = "grass_base"
            elif n < 0.43:
                key = "grass_light"
            else:
                key = "grass_high"
            row.append(colors[key])
        pixels.append(row)

    rng = random.Random(20261204)
    path_center = height // 2
    path_half_width = 79  # 4.94 Unity units wide at 32 PPU.

    # A gently winding, uneven-edged dirt path across the full Forest level.
    for x in range(width):
        center = int(path_center + 8 * math.sin(x / 173.0) + 4 * math.sin(x / 61.0 + 1.3))
        half = path_half_width + int(4 * math.sin(x / 137.0 + 0.7) + 2 * math.sin(x / 43.0))
        for y in range(height):
            distance = abs(y - center)
            if distance <= half:
                n = rect_noise(x, y, width, height, 44, 10, 511) * 0.5 + rect_noise(x, y, width, height, 88, 20, 512) * 0.5
                if n < -0.35:
                    pixels[y][x] = colors["path_dark"]
                elif n < 0.1:
                    pixels[y][x] = colors["path_base"]
                elif n < 0.5:
                    pixels[y][x] = colors["path_mid"]
                else:
                    pixels[y][x] = colors["path_light"]
            elif distance <= half + 8:
                pixels[y][x] = colors["path_edge"] if ((x + y) % 3) else colors["grass_base"]

    # Scattered dirt clumps and small stones keep the lane readable without obscuring combat.
    for _ in range(390):
        x = rng.randrange(width)
        center = int(path_center + 8 * math.sin(x / 173.0) + 4 * math.sin(x / 61.0 + 1.3))
        y = int(center + rng.randint(-path_half_width + 12, path_half_width - 12))
        color = colors[rng.choice(("path_dark", "path_mid", "path_light", "stone"))]
        for dx, dy in ((0, 0), (1, 0), (0, 1), (-1, 0)):
            if 0 <= x + dx < width and 0 <= y + dy < height:
                pixels[y + dy][x + dx] = color

    # Two overlapping rows of top-down tree crowns form dense forest borders.
    for upper in (True, False):
        x = -20
        while x < width + 30:
            cx = x + rng.randint(-14, 14)
            cy = rng.randint(20, 34) if upper else height - rng.randint(20, 34)
            rx, ry = rng.randint(38, 52), rng.randint(29, 39)

            fill_ellipse(pixels, width, height, cx + 3, cy + 5, rx + 3, ry + 2, colors["tree_shadow"])
            fill_ellipse(pixels, width, height, cx, cy, rx, ry, colors["tree_dark"])
            fill_ellipse(pixels, width, height, cx - 5, cy - 4, int(rx * 0.78), int(ry * 0.72), colors["tree_base"])
            fill_ellipse(pixels, width, height, cx + 8, cy + 2, int(rx * 0.46), int(ry * 0.45), colors["tree_mid"])

            # Pixel-cluster highlights vary by tree, avoiding a repeated circle stamp look.
            for _ in range(9):
                ox = rng.randint(-int(rx * 0.55), int(rx * 0.55))
                oy = rng.randint(-int(ry * 0.5), int(ry * 0.5))
                rr = rng.randint(3, 7)
                fill_ellipse(pixels, width, height, cx + ox, cy + oy, rr, max(2, rr - 1),
                             colors[rng.choice(("tree_base", "tree_mid", "tree_light"))])

            # Tiny exposed trunks point from the crowns toward the lane.
            trunk_y = cy + ry - 6 if upper else cy - ry + 4
            for dy in range(9):
                yy = trunk_y + dy if upper else trunk_y - dy
                if 0 <= yy < height:
                    pixels[yy][cx] = colors["trunk_dark"]
                    if cx + 1 < width:
                        pixels[yy][cx + 1] = colors["trunk"]

            x += rng.randint(58, 76)

    return pixels


def paint_poly(pixels, points, color):
    height, width = len(pixels), len(pixels[0])
    min_x = max(0, min(p[0] for p in points))
    max_x = min(width - 1, max(p[0] for p in points))
    min_y = max(0, min(p[1] for p in points))
    max_y = min(height - 1, max(p[1] for p in points))
    for y in range(min_y, max_y + 1):
        for x in range(min_x, max_x + 1):
            inside = False
            j = len(points) - 1
            for i, (xi, yi) in enumerate(points):
                xj, yj = points[j]
                if ((yi > y) != (yj > y)) and x < (xj - xi) * (y - yi) / ((yj - yi) or 1) + xi:
                    inside = not inside
                j = i
            if inside:
                pixels[y][x] = color


def paint_ellipse(pixels, cx, cy, rx, ry, color):
    height, width = len(pixels), len(pixels[0])
    for y in range(max(0, cy - ry), min(height, cy + ry + 1)):
        for x in range(max(0, cx - rx), min(width, cx + rx + 1)):
            dx, dy = (x - cx) / rx, (y - cy) / ry
            if dx * dx + dy * dy <= 1:
                pixels[y][x] = color


def summit_rock(kind):
    size = 64
    clear = (0, 0, 0, 0)
    colors = {
        "outline": (*SUMMIT_STONE_PALETTE[0], 255),
        "shadow": (*SUMMIT_STONE_PALETTE[0], 185),
        "dark": (*SUMMIT_STONE_PALETTE[1], 255),
        "base": (*SUMMIT_STONE_PALETTE[2], 255),
        "mid": (*SUMMIT_STONE_PALETTE[3], 255),
        "light": (*SUMMIT_STONE_PALETTE[4], 255),
        "pale": (*SUMMIT_STONE_PALETTE[4], 255),
    }
    pixels = [[clear for _ in range(size)] for _ in range(size)]
    paint_ellipse(pixels, 32, 46, 23, 7, colors["shadow"])

    if kind == "boulder":
        paint_poly(pixels, [(7,39),(10,29),(17,21),(27,15),(39,18),(49,24),(56,34),(53,42),(45,49),(31,52),(17,48),(10,44)], colors["outline"])
        paint_poly(pixels, [(11,38),(14,30),(20,24),(29,19),(38,21),(47,27),(52,35),(49,41),(41,46),(30,48),(19,45),(14,42)], colors["base"])
        paint_poly(pixels, [(17,31),(22,25),(29,21),(37,22),(33,29),(25,34)], colors["light"])
        paint_poly(pixels, [(33,30),(39,23),(46,28),(51,36),(46,41),(36,40)], colors["mid"])
        paint_poly(pixels, [(23,36),(31,31),(37,34),(34,43),(24,42)], colors["dark"])
    elif kind == "slab":
        paint_poly(pixels, [(8,40),(12,31),(19,24),(24,13),(34,9),(40,17),(49,22),(56,33),(53,43),(44,49),(29,51),(16,47)], colors["outline"])
        paint_poly(pixels, [(13,39),(16,32),(22,26),(27,17),(33,14),(38,22),(47,26),(52,35),(49,41),(41,45),(29,47),(18,44)], colors["base"])
        paint_poly(pixels, [(17,33),(23,27),(28,18),(33,15),(36,23),(29,30),(23,36)], colors["light"])
        paint_poly(pixels, [(36,24),(46,28),(51,36),(47,41),(38,41),(32,34)], colors["mid"])
        paint_poly(pixels, [(20,38),(28,33),(34,37),(32,44),(22,43)], colors["dark"])
    elif kind == "split":
        paint_poly(pixels, [(5,43),(9,34),(17,30),(20,21),(29,18),(35,25),(37,40),(32,49),(17,51),(8,48)], colors["outline"])
        paint_poly(pixels, [(9,42),(13,35),(20,32),(23,24),(28,22),(32,28),(33,40),(29,45),(18,47),(11,46)], colors["base"])
        paint_poly(pixels, [(14,35),(20,32),(23,25),(28,23),(29,30),(23,36),(17,39)], colors["light"])
        paint_poly(pixels, [(29,31),(35,24),(44,22),(53,29),(58,39),(53,48),(40,50),(32,44)], colors["outline"])
        paint_poly(pixels, [(34,31),(40,26),(45,26),(52,32),(55,39),(50,44),(41,46),(35,41)], colors["mid"])
        paint_poly(pixels, [(37,32),(41,28),(46,29),(43,35),(38,38)], colors["pale"])
    else:  # a low cluster of three stones
        paint_poly(pixels, [(5,43),(9,36),(19,35),(23,40),(22,48),(10,49)], colors["outline"])
        paint_poly(pixels, [(8,42),(12,38),(18,38),(20,43),(18,46),(11,46)], colors["mid"])
        paint_poly(pixels, [(18,42),(22,31),(32,25),(42,28),(49,36),(47,45),(38,50),(23,49)], colors["outline"])
        paint_poly(pixels, [(22,41),(25,33),(32,29),(40,31),(45,37),(43,43),(37,46),(25,45)], colors["base"])
        paint_poly(pixels, [(26,36),(31,31),(38,32),(35,37),(29,40)], colors["light"])
        paint_poly(pixels, [(39,42),(44,34),(52,33),(59,39),(58,47),(51,51),(43,49)], colors["outline"])
        paint_poly(pixels, [(44,42),(48,37),(53,37),(56,41),(54,46),(47,47)], colors["mid"])

    accent = {
        "boulder": [(18,29),(20,27),(26,24),(39,25),(45,30)],
        "slab": [(20,30),(24,26),(30,20),(43,29)],
        "split": [(16,34),(24,28),(42,30),(49,34)],
        "cluster": [(13,41),(29,34),(34,33),(50,40)],
    }
    for x, y in accent[kind]:
        pixels[y][x] = colors["pale"]
    return pixels


def write_png(path: Path, pixels) -> None:
    height = len(pixels)
    width = len(pixels[0])
    rgba = [
        [tuple(color) if len(color) == 4 else (*color, 255) for color in row]
        for row in pixels
    ]
    raw = b"".join(b"\x00" + bytes(channel for color in row for channel in color) for row in rgba)

    def chunk(kind: bytes, data: bytes) -> bytes:
        body = kind + data
        return struct.pack(">I", len(data)) + body + struct.pack(">I", zlib.crc32(body) & 0xFFFFFFFF)

    png = (
        b"\x89PNG\r\n\x1a\n"
        + chunk(b"IHDR", struct.pack(">2I5B", width, height, 8, 6, 0, 0, 0))
        + chunk(b"IDAT", zlib.compress(raw, 9))
        + chunk(b"IEND", b"")
    )
    path.write_bytes(png)


def main() -> None:
    OUTPUT_DIR.mkdir(parents=True, exist_ok=True)
    ROCK_OUTPUT_DIR.mkdir(parents=True, exist_ok=True)
    write_png(OUTPUT_DIR / "forest_ground_seamless_512.png", forest_floor())
    write_png(OUTPUT_DIR / "mountain_summit_seamless_512.png", mountain_floor())
    write_png(OUTPUT_DIR / "forest_path_map_1440x320.png", forest_path_map())
    for kind, filename in (
        ("boulder", "summit_rock_01_boulder.png"),
        ("slab", "summit_rock_02_slab.png"),
        ("split", "summit_rock_03_split.png"),
        ("cluster", "summit_rock_04_cluster.png"),
    ):
        write_png(ROCK_OUTPUT_DIR / filename, summit_rock(kind))
    (OUTPUT_DIR / "README.md").write_text(
        "# Dragon Hunt environment art\n\n"
        "Procedurally drawn in `Tools/Art/generate_level_floors.py`.\n"
        "- `forest_path_map_1440x320.png`: full Forest layout, dirt path across the center and dense trees along both sides; 45x10 world units at 32 PPU. Use as a non-tiled Sprite.\n"
        "- `forest_ground_seamless_512.png`: plain grass material variant; not the full Forest layout.\n"
        "- `mountain_summit_seamless_512.png`: DragonFight stone floor, seamless, 16x16 world units at 32 PPU.\n"
        "- `../Props/MountainSummit/summit_rock_*.png`: four transparent 2x2 world unit rock decorations.\n"
        "- MountainSummit floor and props share one limited palette of five slate-gray colors.\n\n"
        "Unity import for all PNGs: Texture Type Sprite (2D and UI), Sprite Mode Single, "
        "Pixels Per Unit 32, Filter Mode Point (no filter), Compression None.\n",
        encoding="utf-8",
    )
    print(f"Wrote level floor assets to {OUTPUT_DIR}")


if __name__ == "__main__":
    main()
