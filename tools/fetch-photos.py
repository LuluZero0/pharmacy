"""Refresh attributed Pexels photographs. Requires Pillow and internet access."""
from __future__ import annotations

import html
import io
import json
import urllib.request
from pathlib import Path

from PIL import Image, ImageFilter, ImageOps

ROOT = Path(__file__).resolve().parents[1]
OUT = ROOT / "sources/Pharmacy.Web/wwwroot/images/photos"
LICENSE = "https://www.pexels.com/license/"

# Each URL identifies the source photograph. Images are illustrative.
PHOTOS = {
    "paracetamol": ("close-up-photo-of-pills-3652092", "Suzy Hazelwood"),
    "thermometer": ("thermometers-on-white-surface-3873176", "Polina Tankilevitch"),
    "vitamin-c": ("vitamin-pills-arranged-in-sun-shape-on-white-background-29056186", "Afterave Essentials"),
    "bandage": ("comprehensive-first-aid-supplies-kit-on-white-31852747", "Marta Branco"),
    "plaster": ("close-up-view-of-band-aids-on-blue-surface-7722865", "Tara Winstead"),
    "blood-pressure": ("essential-tools-for-managing-heart-health-condition-32210639", "Marta Branco"),
    "hand-cream": ("woman-squeezing-gel-from-a-tube-onto-her-hand-6662591", "saravut vanset"),
    "vitamin-d": ("vitamin-d-supplement-bottle-on-minimalist-background-29062090", "Pouya"),
    "ibuprofen": ("a-close-up-shot-of-pills-13105348", "Etatics Inc."),
    "wipes": ("comprehensive-first-aid-kit-with-medical-supplies-31837694", "Marta Branco"),
    "hand-gel": ("bottle-of-hand-sanitizer-on-table-4492092", "Artem Podrez"),
    "oximeter": ("pulse-oximeter-on-a-person-s-finger-6285400", "Gustavo Fring"),
    "nurofen": ("blue-gel-pills-on-a-white-surface-4058101", "Castorly Stock"),
    "pharmacy-interior": ("pharmacist-in-front-of-shelves-with-medicines-14797855", "World Sikh Organization of Canada"),
}


def download(slug: str) -> Image.Image:
    photo_id = slug.rsplit("-", 1)[1]
    url = f"https://images.pexels.com/photos/{photo_id}/pexels-photo-{photo_id}.jpeg?auto=compress&cs=tinysrgb&w=1800"
    request = urllib.request.Request(url, headers={"User-Agent": "Mozilla/5.0"})
    with urllib.request.urlopen(request, timeout=60) as response:
        return ImageOps.exif_transpose(Image.open(io.BytesIO(response.read()))).convert("RGB")


def landscape(image: Image.Image) -> Image.Image:
    size = (1000, 620)
    if image.width >= image.height:
        return ImageOps.fit(image, size, method=Image.Resampling.LANCZOS)
    # Preserve the whole subject in portrait photographs and soften the side fill.
    background = ImageOps.fit(image, size, method=Image.Resampling.LANCZOS).filter(ImageFilter.GaussianBlur(65))
    foreground = ImageOps.contain(image, size, method=Image.Resampling.LANCZOS)
    mask = Image.new("L", foreground.size, 255)
    pixels = mask.load()
    for x in range(foreground.width):
        opacity = min(255, int(min(x, foreground.width - x - 1) * 255 / 28))
        for y in range(foreground.height):
            pixels[x, y] = opacity
    background.paste(foreground, ((size[0] - foreground.width) // 2, 0), mask)
    return background


def main() -> None:
    OUT.mkdir(parents=True, exist_ok=True)
    credits = []
    for key, (slug, author) in PHOTOS.items():
        image = download(slug)
        if key == "pharmacy-interior":
            image = ImageOps.fit(image, (1400, 800), method=Image.Resampling.LANCZOS)
        else:
            image = landscape(image)
        image.save(OUT / f"{key}.webp", "WEBP", quality=86, method=6)
        credits.append({"key": key, "author": author, "source": f"https://www.pexels.com/photo/{slug}/", "license": LICENSE})
    (OUT / "credits.json").write_text(json.dumps(credits, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    items = "\n".join(
        f'<li><a href="{html.escape(c["source"])}">{html.escape(c["key"])}</a> — {html.escape(c["author"])}, '
        f'<a href="{LICENSE}">Pexels License</a>. Размер изменён, формат WebP.</li>'
        for c in credits
    )
    page = f"""<!doctype html>
<html lang="ru"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1">
<title>Источники фотографий · Аптека Лист</title><link rel="stylesheet" href="/css/site.css"></head>
<body><main class="shell credits-page"><a class="back-link" href="/">← В каталог</a>
<h1 class="page-title">Источники фотографий</h1>
<p>Фотографии иллюстрируют тип товара. Упаковка и внешний вид могут отличаться.</p>
<ul>{items}</ul></main></body></html>
"""
    (OUT / "credits.html").write_text(page, encoding="utf-8")


if __name__ == "__main__":
    main()
