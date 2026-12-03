#!/usr/bin/env python3
"""Erzeugt das webkern-Logo: Zeichen (SVG und PNG) und Wortmarke (PNG) für helle und dunkle Flächen.

Aufruf aus dem Repo-Wurzelverzeichnis:  python werkzeuge/logo.py
Schreibt nach docs/bilder/:
  webkern-zeichen.svg / .png           Zeichen in der Grundfarbe (helle Flächen)
  webkern-zeichen-hell.svg / .png      Zeichen für dunkle Flächen
  webkern-logo.png / webkern-logo-hell.png   Zeichen mit Wortmarke „webkern“
  webkern-zeichen-ornament.png         großes, zurückhaltendes Zeichen für Titelfolien
Gestaltung (docs/design.md): zwei Schalen um einen gefüllten Kern, auf die Spitze gestellt – Schichten um einen gemeinsamen Kern.
Braucht resvg-py und Pillow; die Wortmarke setzt Calibri fett (bzw. das maßgleiche Carlito).
"""
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont

WURZEL = Path(__file__).resolve().parent.parent
ZIEL = WURZEL / 'docs/bilder'

KERN, LICHT, NEBEL, AKZENT_HELL = '#1d3c6e', '#2ec4b6', '#f5f7fb', '#12807a'


def zeichen_svg(schale: str, kern: str, groesse: int = 256, deckkraft: float = 1.0) -> str:
    """Drei Rauten im Raster 48×48: äußere und mittlere Schale als Linie, innen der gefüllte Kern."""
    return (f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 48 48" width="{groesse}" height="{groesse}">'
            f'<g opacity="{deckkraft}" stroke-linejoin="round">'
            f'<rect x="10" y="10" width="28" height="28" rx="4" transform="rotate(45 24 24)" fill="none" stroke="{schale}" stroke-width="3"/>'
            f'<rect x="15.5" y="15.5" width="17" height="17" rx="2.5" transform="rotate(45 24 24)" fill="none" stroke="{schale}" stroke-width="3" opacity=".7"/>'
            f'<rect x="20" y="20" width="8" height="8" rx="1.5" transform="rotate(45 24 24)" fill="{kern}"/>'
            f'</g></svg>')


def png(svg: str, groesse: int) -> Image.Image:
    import io
    import resvg_py
    daten = bytes(resvg_py.svg_to_bytes(svg_string=svg, width=groesse, height=groesse))
    return Image.open(io.BytesIO(daten)).convert('RGBA')


def schrift(groesse: int) -> ImageFont.FreeTypeFont:
    for datei in ['C:/Windows/Fonts/calibrib.ttf', '/usr/share/fonts/truetype/crosextra/Carlito-Bold.ttf', '/Library/Fonts/Calibri Bold.ttf']:
        if Path(datei).exists():
            return ImageFont.truetype(datei, groesse)
    raise SystemExit('Calibri oder Carlito fehlt')


def logo(schale: str, kern: str, wort: str, akzent: str) -> Image.Image:
    """Zeichen links, rechts „web“ in der Wortfarbe und „kern“ in der Akzentfarbe."""
    h = 256
    z = png(zeichen_svg(schale, kern, h), h)
    f = schrift(int(h * 0.62))
    b_web, b_kern = f.getlength('web'), f.getlength('kern')
    bild = Image.new('RGBA', (int(h * 1.12 + b_web + b_kern + 8), h), (0, 0, 0, 0))
    bild.alpha_composite(z, (0, 0))
    d = ImageDraw.Draw(bild)
    x, y = h * 1.12, h * 0.5
    d.text((x, y), 'web', font=f, fill=wort, anchor='lm')
    d.text((x + b_web, y), 'kern', font=f, fill=akzent, anchor='lm')
    return bild


def main() -> None:
    ZIEL.mkdir(parents=True, exist_ok=True)
    for name, schale, kern in (('webkern-zeichen', KERN, AKZENT_HELL), ('webkern-zeichen-hell', NEBEL, LICHT)):
        svg = zeichen_svg(schale, kern)
        (ZIEL / f'{name}.svg').write_text(svg + '\n', encoding='utf-8')
        png(svg, 512).save(ZIEL / f'{name}.png')
    logo(KERN, AKZENT_HELL, KERN, AKZENT_HELL).save(ZIEL / 'webkern-logo.png')
    logo(NEBEL, LICHT, NEBEL, LICHT).save(ZIEL / 'webkern-logo-hell.png')
    png(zeichen_svg('#2a4a80', '#1f5f7a', 1120, 0.55), 1120).save(ZIEL / 'webkern-zeichen-ornament.png')
    print(f'Logo nach {ZIEL}')


if __name__ == '__main__':
    main()
