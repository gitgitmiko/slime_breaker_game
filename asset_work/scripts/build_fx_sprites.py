"""Particle and ground-mark sprites from the Kenney Particle Pack (CC0, asset_work/fx_src).

Usage: python3 build_fx_sprites.py <texture_dir>
White RGB with the shape in alpha, 256 px; the flame sheet holds four frames (2 x 2) that flicker into each other.
"""
import os
import sys

import numpy as np
from PIL import Image, ImageDraw, ImageFilter

SRC = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "fx_src")
SPRITES = {
    "Shock": "circle_02", "Orb": "circle_05", "Star": "star_06", "Twinkle": "star_07", "Flash": "star_09", "Rune": "magic_02",
    "Sigil": "magic_03", "Fire": "fire_01", "Smoke": "smoke_07", "Scorch": "scorch_01", "Bolt": "spark_02", "Splat": "dirt_02",
    "Twirl": "twirl_02", "Scratch": "scratch_01",
}


def alpha_of(name, size=256):
    image = np.asarray(Image.open(os.path.join(SRC, name + ".png")).convert("RGBA").resize((size, size), Image.LANCZOS), np.float32) / 255
    return image[..., 3] * image[..., :3].max(axis=2)


def save(out, name, alpha):
    a = (np.clip(alpha, 0, 1) * 255 + 0.5).astype(np.uint8)
    white = np.full_like(a, 255)
    Image.fromarray(np.dstack((white, white, white, a)), "RGBA").save(os.path.join(out, f"TEX_FX_{name}.png"))


def main(out):
    for name, source in SPRITES.items():
        save(out, name, alpha_of(source))
    # Flames: the two tongues and their mirror images, filling their cells.
    sheet = np.zeros((256, 256), np.float32)
    for k, (source, flip) in enumerate((("flame_05", False), ("flame_06", False), ("flame_05", True), ("flame_06", True))):
        image = Image.fromarray((alpha_of(source) * 255).astype(np.uint8))
        image = image.crop((78, 20, 178, 206)).resize((100, 124), Image.LANCZOS)
        cell = np.asarray(image, np.float32) / 255
        sheet[k // 2 * 128 + 2:k // 2 * 128 + 126, k % 2 * 128 + 14:k % 2 * 128 + 114] = cell[:, ::-1] if flip else cell
    save(out, "Flames", sheet)
    # Warning lane: soft-edged strip with chevrons pointing up (+V = forward).
    lane = Image.new("L", (128, 512), 0)
    draw = ImageDraw.Draw(lane)
    draw.rounded_rectangle((8, 6, 119, 505), 20, fill=90, outline=255, width=6)
    for y in range(40, 512, 92):
        draw.line([(30, y + 34), (64, y), (98, y + 34)], fill=255, width=14, joint="curve")
    save(out, "Lane", np.asarray(lane.filter(ImageFilter.GaussianBlur(1.5)), np.float32) / 255)
    y, x = np.mgrid[-1:1:256j, -1:1:256j]
    r = np.hypot(x, y)
    save(out, "Disc", np.clip((1 - r) / 0.06, 0, 1) * (0.55 + 0.45 * r ** 2))
    print("FX_SPRITES_OK", len(SPRITES) + 3)


if __name__ == "__main__":
    main(sys.argv[1])
