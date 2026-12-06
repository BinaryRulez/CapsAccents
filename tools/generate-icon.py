#!/usr/bin/env python3
"""Generates assets/CapsAccents.ico (the application icon: a white "É" on a blue rounded square).

The tray icon is drawn at runtime (see src/CapsAccents/UI/TrayIconRenderer.cs) so that it can follow
the light/dark taskbar theme; this file is only used for the .exe, the Start menu and "Installed apps".

Usage:  pip install pillow  &&  python tools/generate-icon.py [path/to/Bold.ttf]
"""
import os
import sys

from PIL import Image, ImageDraw, ImageFont

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT = os.path.join(ROOT, "assets", "CapsAccents.ico")
SIZES = [16, 20, 24, 32, 40, 48, 64, 128, 256]
BLUE = (37, 99, 235, 255)
FONT_CANDIDATES = [
    sys.argv[1] if len(sys.argv) > 1 else None,
    "C:/Windows/Fonts/segoeuib.ttf",
    "/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf",
]


def find_font() -> str:
    for path in FONT_CANDIDATES:
        if path and os.path.exists(path):
            return path
    raise SystemExit("No bold TrueType font found; pass one as the first argument.")


def render(size: int, font_path: str) -> Image.Image:
    scale = 8  # supersampling for smooth edges
    big = size * scale
    img = Image.new("RGBA", (big, big), (0, 0, 0, 0))
    draw = ImageDraw.Draw(img)
    draw.rounded_rectangle([0, 0, big - 1, big - 1], radius=int(big * 0.22), fill=BLUE)

    target_h = big * 0.80
    font = ImageFont.truetype(font_path, int(big))
    left, top, right, bottom = draw.textbbox((0, 0), "É", font=font)
    font = ImageFont.truetype(font_path, int(big * target_h / (bottom - top)))
    left, top, right, bottom = draw.textbbox((0, 0), "É", font=font)
    x = (big - (right - left)) / 2 - left
    y = (big - (bottom - top)) / 2 - top
    draw.text((x, y), "É", font=font, fill=(255, 255, 255, 255))
    return img.resize((size, size), Image.LANCZOS)


def main() -> None:
    font_path = find_font()
    images = [render(s, font_path) for s in SIZES]
    images[-1].save(OUT, format="ICO", sizes=[(s, s) for s in SIZES], append_images=images[:-1])
    print(f"Wrote {OUT} ({', '.join(map(str, SIZES))} px) using {font_path}")


if __name__ == "__main__":
    main()
