# Two pictures of the same street, with a line of light between them, a round handle on it, and the mouse.
import math
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

GOLD, WHITE, DARK = (255, 162, 0), (255, 250, 240), (10, 10, 18)
MOUSE = ((0, 0), (0, -16.2), (3.75, -12.75), (6.35, -18.7), (9.05, -17.5), (6.5, -11.75), (11.6, -11.55))


def flat(a):
    """How the game's own picture looks beside it: the light as it is, little color, and a haze over everything."""
    a = np.where(a <= 0.0031308, a * 12.92, 1.055 * np.power(np.clip(a, 1e-9, None), 1 / 2.4) - 0.055)
    grey = (a @ np.array([0.2126, 0.7152, 0.0722]))[..., None]
    a = np.clip(grey + (a - grey) * 0.45, 0, 1) * 0.8 + 0.1
    return Image.fromarray((np.clip(a, 0, 1) * 255 + 0.5).astype(np.uint8))


def together(before, after, top=0.426, bottom=0.338, hold=0.8):
    """The first one to the left of a line, the other to the right. The line goes from a place at the top to one at the bottom."""
    n, k = after.width, 2
    big = lambda mode, color: Image.new(mode, (n * k, n * k), color)
    at = lambda y: (top + (bottom - top) * y) * n * k
    m = big('L', 0)
    ImageDraw.Draw(m).polygon([(0, 0), (at(0), 0), (at(1), n * k), (0, n * k)], fill=255)
    out = after.copy()
    out.paste(before, (0, 0), m.resize((n, n), Image.LANCZOS))

    u = n * k / 1024
    X, Y, R = at(hold), hold * n * k, 40 * u
    def line(d, color, wide): d.line([(at(-0.02), -0.02 * n * k), (at(1.02), 1.02 * n * k)], fill=color, width=round(wide * u))
    # The light around it. It is added, as light is.
    g = big('L', 0)
    d = ImageDraw.Draw(g)
    line(d, 255, 11)
    d.ellipse([X - R, Y - R, X + R, Y + R], fill=255)
    g = g.resize((n, n), Image.LANCZOS)
    a = np.asarray(out, np.float32)
    for wide, much in ((0.006, 0.75), (0.02, 0.6), (0.06, 0.55)):
        s = np.asarray(g.filter(ImageFilter.GaussianBlur(n * wide)), np.float32)[..., None] / 255
        a = 255 - (255 - a) * (1 - np.clip(s * much, 0, 1) * np.array(GOLD, np.float32) / 255)
    out = Image.fromarray(np.clip(a + 0.5, 0, 255).astype(np.uint8)).convert('RGBA')

    top_ = big('RGBA', (0, 0, 0, 0))
    d = ImageDraw.Draw(top_)
    line(d, GOLD, 13)
    line(d, WHITE, 5)
    d.ellipse([X - R, Y - R, X + R, Y + R], fill=GOLD)
    q = R - 6 * u
    d.ellipse([X - q, Y - q, X + q, Y + q], fill=WHITE)
    for s in (-1, 1): d.polygon([(X + s * R * 0.62, Y), (X + s * R * 0.2, Y - R * 0.36), (X + s * R * 0.2, Y + R * 0.36)], fill=DARK)
    tip, z = (X + R * 0.6, Y + R * 0.6), 8.8 * u
    shape = [(tip[0] + x * z, tip[1] - y * z) for x, y in MOUSE]
    d.line(shape + shape[:2], fill=DARK, width=round(17 * u), joint='curve')
    for x, y in shape: d.ellipse([x - 8.5 * u, y - 8.5 * u, x + 8.5 * u, y + 8.5 * u], fill=DARK)
    d.polygon(shape, fill=(250, 250, 250))
    out.alpha_composite(top_.resize((n, n), Image.LANCZOS))
    return out.convert('RGB')
