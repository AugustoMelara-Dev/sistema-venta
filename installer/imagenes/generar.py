"""Pasa la marca de Sistema de Venta (marca/icono.svg y marca/lockup.svg) al programa y al instalador.

Genera:
  ../../Proyecto Sistema de Venta/icono.ico   icono del programa y del instalador (16 a 256 px)
  asistente-*.bmp                             panel grande del asistente (bienvenida y final)
  asistente-chico-*.bmp                       icono chico de las demás páginas

Los SVG de la marca son solo cuadrados (estilo pixel), así que se leen aquí sin otra librería.
Uso (con Pillow):  python generar.py
"""
import re
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont

AQUI = Path(__file__).resolve().parent
RAIZ = AQUI.parent.parent
MARCA = RAIZ / "marca"
ICONO = RAIZ / "Proyecto Sistema de Venta" / "icono.ico"

FONDO = "#0B0B0D"
PUNTO = "#18181B"
SUAVE = "#A1A1AA"

# Se dibuja más grande y se achica: así los bordes quedan suaves.
LUPA = 8

# En el lockup, "sistema" termina antes de x=252, el guion va de 252 a 264 y "venta" empieza en 276.
CORTE_SISTEMA, INICIO_VENTA = 252, 276


def _cuadros(svg):
    """Lista de (x, y, ancho, alto, rx, relleno, borde, ancho_borde) en coordenadas del viewBox."""
    texto = (MARCA / svg).read_text(encoding="utf-8")
    vista = [float(v) for v in re.search(r'viewBox="([^"]+)"', texto).group(1).split()]
    cuadros = []
    for g in re.finditer(r'<g transform="translate\(([-\d.]+)[ ,]([-\d.]+)\)(?: scale\(([-\d.]+)\))?">(.*?)</g>', texto, re.S):
        tx, ty, k = float(g.group(1)), float(g.group(2)), float(g.group(3) or 1)
        for r in re.finditer(r"<rect ([^>]*)/>", g.group(4)):
            a = dict(re.findall(r'([\w-]+)="([^"]*)"', r.group(1)))
            cuadros.append((tx + float(a["x"]) * k, ty + float(a["y"]) * k, float(a["width"]) * k, float(a["height"]) * k,
                            float(a.get("rx", 0)) * k, a["fill"], a.get("stroke"), float(a.get("stroke-width", 0)) * k,
                            (g.group(1), g.group(2))))
    return vista, cuadros


def _dibujar(d, cuadros, escala, dx=0.0, dy=0.0):
    for x, y, w, h, rx, relleno, borde, ancho, _ in cuadros:
        caja = ((x + dx) * escala, (y + dy) * escala, (x + dx + w) * escala, (y + dy + h) * escala)
        if rx:
            d.rounded_rectangle(caja, radius=rx * escala, fill=relleno, outline=borde, width=round(ancho * escala) if borde else 0)
        else:
            d.rectangle(caja, fill=relleno)


def icono_cuadrado(lado):
    vista, cuadros = _cuadros("icono.svg")
    g = lado * LUPA
    im = Image.new("RGBA", (g, g), (0, 0, 0, 0))
    _dibujar(ImageDraw.Draw(im), cuadros, g / vista[2])
    return im.resize((lado, lado), Image.LANCZOS)


def palabra(desde, hasta):
    """Una parte del nombre del lockup (en unidades del grupo de letras), recortada a su ancho."""
    _, cuadros = _cuadros("lockup.svg")
    letras = [c for c in cuadros if c[8] == ("124", "27")]
    ox, oy = 124, 27
    elegidas = [c for c in letras if desde <= c[0] - ox < hasta]
    x0 = min(c[0] for c in elegidas)
    ancho = max(c[0] + c[2] for c in elegidas) - x0
    alto = max(c[1] + c[3] for c in letras) - oy
    return elegidas, x0, oy, ancho, alto


def icono():
    tamanos = [256, 64, 48, 40, 32, 24, 20, 16]
    imagenes = [icono_cuadrado(t) for t in tamanos]
    imagenes[0].save(ICONO, format="ICO", sizes=[(t, t) for t in tamanos], append_images=imagenes[1:])


def asistente(ancho, alto):
    """Panel de la izquierda en la bienvenida y al terminar: fondo de la marca, icono y nombre."""
    ga, gh = ancho * LUPA, alto * LUPA
    e = ga / 164
    im = Image.new("RGB", (ga, gh), FONDO)
    d = ImageDraw.Draw(im)
    # Una retícula de puntos muy tenue, como la pantalla de la marca.
    paso = 12 * e
    y = paso / 2
    while y < gh:
        x = paso / 2
        while x < ga:
            d.rectangle((x, y, x + 1.6 * e, y + 1.6 * e), fill=PUNTO)
            x += paso
        y += paso
    lado = round(88 * e)
    tile = _icono_grande(lado)
    cx = ga / 2
    im.paste(tile, (round(cx - lado / 2), round(52 * e)), tile)
    # "sistema" y "venta", una debajo de la otra, en las letras de la marca.
    arriba = 176 * e
    for desde, hasta in ((0, CORTE_SISTEMA), (INICIO_VENTA, 10_000)):
        elegidas, x0, oy, w, h = palabra(desde, hasta)
        k = 118 * e / palabra(0, CORTE_SISTEMA)[3]
        _dibujar(d, elegidas, k, dx=-x0 + (cx / k - w / 2), dy=-oy + arriba / k)
        arriba += (h + 12) * k
    fuente = ImageFont.truetype("C:/Windows/Fonts/segoeui.ttf", round(10.5 * e))
    for texto, yy in (("Punto de venta gratis", 262), ("para tiendas de Honduras", 277)):
        d.text((cx - d.textlength(texto, font=fuente) / 2, yy * e), texto, font=fuente, fill=SUAVE)
    return im.resize((ancho, alto), Image.LANCZOS)


def _icono_grande(lado):
    """El icono ya en la escala grande (sin achicar): se achica junto con todo el panel."""
    vista, cuadros = _cuadros("icono.svg")
    im = Image.new("RGBA", (lado, lado), (0, 0, 0, 0))
    _dibujar(ImageDraw.Draw(im), cuadros, lado / vista[2])
    return im


def asistente_chico(ancho, alto):
    im = Image.new("RGB", (ancho, alto), "#FFFFFF")
    lado = round(min(ancho, alto) * 0.9)
    tile = icono_cuadrado(lado)
    im.paste(tile, ((ancho - lado) // 2, (alto - lado) // 2), tile)
    return im


# Tamaños que Inno Setup elige según la escala de Windows (100 % a 250 %).
GRANDES = [(164, 314), (192, 386), (246, 459), (273, 556), (328, 604), (355, 700), (410, 797)]
CHICOS = [(55, 55), (64, 68), (83, 80), (92, 97), (110, 106), (119, 123), (138, 140)]

if __name__ == "__main__":
    icono()
    for i, (a, h) in enumerate(GRANDES):
        asistente(a, h).save(AQUI / f"asistente-{100 + 25 * i}.bmp")
    for i, (a, h) in enumerate(CHICOS):
        asistente_chico(a, h).save(AQUI / f"asistente-chico-{100 + 25 * i}.bmp")
    print("listo:", ICONO.name, len(GRANDES) + len(CHICOS), "imagenes")
