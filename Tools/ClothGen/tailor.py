"""The tailor's kit of the clothes generator: paints (layers of the maps) and cuts (surfaces laid over the body). Sets are put together of these in sets.py."""
from cloth import *

# ================================================================== paints


def where(c, u=None, s=None, v=None):
    """Distance in metres to a line of the pattern: across (u), along from the lower edge (s; negative = from the upper one) or v."""
    if u is not None:
        d = np.abs(c.u - u)
        return (np.minimum(d, 1 - d) if c.closed else d) * c.du * c.u.shape[1]
    if v is not None:
        return np.abs(c.v - v) * c.L
    return np.abs(c.s - (s if s >= 0 else c.L + s))


def fabric(name, color, size=0.27, tone=0.8, weave=0.8, smooth=0.12, uneven=0.10, turn=0.0):
    def paint(c):
        image = lay(c, name, "col", size, turn)
        g = grey(image)
        g = np.clip(1 + tone * (g / g.mean() - 1), 0.35, 1.8)
        dye = 1 + uneven * fbm(c.P, 7, 4, 3.0) + 0.5 * uneven * fbm(c.P, 40, 3, 9.0)
        c.color = np.asarray(color, np.float32) * (g * dye)[..., None]
        n = lay(c, name, "nor", size, turn) * 2 - 1
        c.sx, c.sy = c.sx + weave * n[..., 0] / np.maximum(n[..., 2], 0.25), c.sy + weave * n[..., 1] / np.maximum(n[..., 2], 0.25)
        c.smooth = c.smooth * 0 + smooth
        c.metal = c.metal * 0
    return paint


def linen(color, **k):
    return fabric("rough_linen", color, **k)


def sack(color, **k):
    return fabric("hessian_380", color, **k)


def wool(color, **k):
    return fabric("caban", color, **{"smooth": 0.06, **k})


def twill(color, **k):
    return fabric("poly_wool_herringbone", color, **{"smooth": 0.08, **k})


def velvet(color, **k):
    return fabric("velour_velvet", color, **{"smooth": 0.22, "tone": 0.5, **k})


def leather(color, smooth=0.30, size=0.36, worn=0.5):
    base = fabric("brown_leather", color, size=size, tone=0.55, weave=0.7, smooth=smooth, uneven=0.10)

    def paint(c):
        base(c)
        # Creases, and the high places rubbed pale.
        crease = 1 - step(0.0, 0.16, np.abs(noise(c.P, 48, 17.0) + 0.3 * noise(c.P, 130, 4.0)))
        rub = step(0.2, 1.2, fbm(c.P, 16, 4, 28.0) + 0.3)
        c.h = c.h - 0.22 * MM * crease + 0.10 * MM * fbm(c.P, 70, 3, 6.0)
        c.color = mix(c.color, c.color * 0.62, crease * 0.6)
        c.color = mix(c.color, c.color * 1.28 + 0.03, rub * worn * 0.6)
        c.smooth = c.smooth + 0.10 * rub * worn - 0.10 * crease
    return paint


def fur(color, dark=0.35, size=0.30):
    def paint(c):
        g = grey(lay(c, "curly_teddy_natural", "col", size))
        lock = noise(c.P * (1, 1, 0.35), 95, 2.0) + 0.6 * noise(c.P * (1, 1, 0.22), 260, 8.0)
        lit = np.clip(0.55 + 0.9 * (g / g.mean() - 1) + 0.28 * lock, 0, 1)
        c.color = mix(np.asarray(color) * dark, np.asarray(color) * 1.18, lit) * (1 + 0.12 * fbm(c.P, 9, 3))[..., None]
        n = lay(c, "curly_teddy_natural", "nor", size) * 2 - 1
        c.sx, c.sy = c.sx + n[..., 0] / np.maximum(n[..., 2], 0.3), c.sy + n[..., 1] / np.maximum(n[..., 2], 0.3)
        c.h, c.smooth, c.occ = c.h + 1.3 * MM * lock, c.smooth * 0 + 0.05, c.occ * (0.55 + 0.45 * lit)
    return paint


def steel(polish=0.5, rust=0.35, tint=(1, 1, 1), hammer=1.0):
    def paint(c):
        dent = noise(c.P, 62, 5.0) + 0.5 * noise(c.P, 120, 15.0)
        scale = fbm(c.P, 120, 4, 8.0)
        pits = step(0.8, 1.7, noise(c.P, 420, 3.0) + 0.6 * noise(c.P, 150, 6.0))
        edge = 1 - step(0.0, 0.006, np.minimum(c.s, c.L - c.s))
        red = step(0.25, 1.15, 0.85 * fbm(c.P, 24, 4, 13.0) + 0.35 * scale + 0.4 * pits + rust - 0.6 * polish - 0.25 * edge)
        metal = mix(rgb(92, 90, 88), rgb(150, 147, 141), np.clip(polish + 0.25 * scale + 0.35 * edge, 0, 1)) * np.asarray(tint)
        scratch = step(0.75, 1.0, np.abs(noise(c.P * (1, 1, 0.06), 520, 4.0)))
        c.color = mix(metal * (1 + 0.10 * scratch[..., None]), scan_color(c, "rust_coarse_01", 0.5) * np.array([0.75, 0.6, 0.52]), red * 0.9)
        c.h = c.h + 0.22 * MM * hammer * dent - 0.12 * MM * pits + 0.05 * MM * red * scale
        c.metal, c.smooth = np.clip(0.95 * (1 - 0.9 * red), 0, 1), mix(0.38 + 0.26 * polish + 0.04 * scale - 0.08 * scratch, 0.16, red)
    return paint


def scan_color(c, name, size):
    return lay(c, name, "col", size)


def mail(size=8.0 * MM, tint=(1, 1, 1), rust=0.25):
    """Rows of linked rings, each row leaning the other way."""
    def paint(c):
        nx, ny = max(1, round(c.W / size)), max(1, round(c.L / (size * 0.72)))
        x, y = c.u * nx, c.v * ny
        best, dark = np.full(x.shape, -1.0), 0
        row = np.floor(y)
        for r in (-1, 0, 1):
            k = row + r
            fx = (x + 0.5 * (k % 2)) % 1 - 0.5
            fy = (y - k - 0.5) * 0.72
            d = np.hypot(fx, fy)
            wire = np.sqrt(np.clip(1 - ((d - 0.40) / 0.15) ** 2, 0, 1))
            lean = np.where(k % 2 == 0, fx, -fx) * 1.1
            best = np.maximum(best, np.where(wire > 0, wire + lean, -1.0))
        lit = np.clip(best, 0, 1.4) / 1.4
        hole = best < 0
        red = step(0.3, 1.2, fbm(c.P, 14, 4, 5.0) + rust)
        metal = mix(rgb(58, 57, 56), rgb(158, 155, 150), lit) * np.asarray(tint)
        c.color = mix(mix(metal, metal * np.array([0.72, 0.48, 0.34]), red * 0.8), rgb(24, 21, 19), hole * 0.9)
        c.h = c.h + 1.1 * MM * np.where(hole, 0, 0.4 + lit)
        c.metal, c.smooth, c.occ = np.where(hole, 0.0, 0.92 - 0.6 * red), np.where(hole, 0.05, 0.50 - 0.25 * red), c.occ * np.where(hole, 0.35, 0.55 + 0.45 * lit)
    return paint


def crumple(amount=0.8, freq=16, along=(1, 1, 0.22), shift=0.0, shade=0.17):
    """Soft folds of worn cloth: ridges of noise, stretched along the hang."""
    def paint(c):
        q = c.P * np.asarray(along)
        q = q + 0.012 * np.stack([noise(c.P, 9, 61.0 + shift), noise(c.P, 9, 71.0 + shift), noise(c.P, 9, 81.0 + shift)], -1)
        ridge = 1 - np.minimum(np.abs(noise(q, freq * 1.5, 31.0 + shift)) * 1.1, 1)
        fold = 0.45 * ridge ** 1.5 - 0.2 + 0.5 * fbm(q, freq * 0.9, 3, shift) + 0.10 * fbm(c.P, freq * 5, 2, shift)
        c.h = c.h + amount * MM * fold * 2.0
        c.color = c.color * (1 + shade * np.clip(fold - 0.1, -0.5, 0.6))[..., None]
    return paint


def quilt(pitch=0.045, depth=2.6, thread=(150, 135, 105), diamond=0.0):
    """Padding sewn through: channels along the garment, or lozenges of the given height."""
    def paint(c):
        n = max(2, round(c.W / pitch))
        x = c.u * n
        if diamond:
            y = c.s / diamond
            f = np.minimum(np.abs((x + y) % 1 - 0.5), np.abs((x - y) % 1 - 0.5))
            f = 0.5 - f
            near = np.minimum(np.minimum((x + y) % 1, 1 - (x + y) % 1), np.minimum((x - y) % 1, 1 - (x - y) % 1)) * c.W / n * 0.7
            run = c.s
        else:
            near = np.minimum(x % 1, 1 - x % 1) * c.W / n
            run = c.s
        puff = np.sqrt(np.clip(1 - (1 - np.clip(near / (pitch * 0.42), 0, 1)) ** 2, 0, 1))
        pucker = noise(np.stack([np.floor(x) * 3.7, run * 0, run], -1), 70, 4.0) * (1 - puff)
        c.h = c.h + depth * MM * puff + 0.5 * MM * pucker
        line = 1 - step(0.5 * MM, 1.3 * MM, near)
        dash = step(0.25, 0.4, np.abs((run / (6 * MM)) % 1 - 0.5) * 2) * line
        c.color = mix(c.color * (0.70 + 0.30 * puff)[..., None], rgb(*thread), dash * 0.8)
        c.occ = c.occ * (0.6 + 0.4 * puff)
    return paint


def seam(u=None, s=None, v=None, thread=(140, 124, 96), twin=4.0, height=0.7, pitch=5.0):
    """A felled seam with a run of stitches on each side."""
    def paint(c):
        d = where(c, u, s, v)
        run = c.s if u is not None else c.a
        c.h = c.h + height * MM * (1 - step(1.2 * twin * MM, 1.7 * twin * MM, d)) - 0.8 * MM * bump(d, 0, 0.9 * MM)
        line = 1 - step(0.45 * MM, 1.1 * MM, np.abs(d - twin * MM))
        dash = line * step(0.2, 0.45, np.abs((run / (pitch * MM)) % 1 - 0.5) * 2)
        c.h = c.h + 0.35 * MM * dash
        c.color = mix(c.color * (1 - 0.35 * bump(d, 0, 1.4 * MM))[..., None], rgb(*thread), dash * 0.85)
    return paint


def region(mask, *layers):
    """Other layers inside a mask: mask(c) -> 0..1. Their relief starts from the surface below."""
    def paint(c):
        m = np.clip(mask(c), 0, 1)
        if m.max() <= 0:
            return
        keep = {k: getattr(c, k) for k in ("h", "sx", "sy", "color", "metal", "smooth", "occ")}
        for k in ("h", "sx", "sy", "metal"):
            setattr(c, k, keep[k] * 0)
        for layer in layers:
            layer(c)
        for k, old in keep.items():
            new = getattr(c, k)
            setattr(c, k, mix(old, new + (gaussian_filter(old, 6) if k == "h" else 0), m))
    return paint


def raised(amount):
    def paint(c):
        c.h = c.h + amount * MM
    return paint


def band(s0, s1, soft=0.6):
    """Mask of a strip along: distances from the lower edge, negative from the upper."""
    def mask(c):
        a, b = (x if x >= 0 else c.L + x for x in (s0, s1 if s1 != 0 else -1e-9))
        return step(a - soft * MM, a + soft * MM, c.s) * (1 - step(b - soft * MM, b + soft * MM, c.s)) if s0 != 0 else 1 - step(b - soft * MM, b + soft * MM, c.s)
    return mask


def strip(u, width, soft=0.6):
    return lambda c: 1 - step(width / 2 - soft * MM, width / 2 + soft * MM, where(c, u=u))


def trim(width, *layers, low=True, high=False, thread=(140, 124, 96), lift=0.9):
    """A binding sewn over an edge."""
    def paint(c):
        for on, mask, line in ((low, band(0, width), width - 2.5 * MM), (high, band(-width, 0), -(width - 2.5 * MM))):
            if on:
                region(mask, *layers, raised(lift))(c)
                seam(s=line, thread=thread, twin=0.01, height=0)(c)
    return paint


def studs(points, radius=4.0, tint=(1, 1, 1), polish=0.5):
    """Domed nails at (u, v) places, or at every node of a grid: points = (across, along) pitch in metres."""
    def paint(c):
        if isinstance(points, tuple):
            nx, ny = max(1, round(c.W / points[0])), max(1, round(c.L / points[1]))
            x, y = (c.u * nx) % 1 - 0.5, (c.v * ny) % 1 - 0.5
            d = np.hypot(x * c.du * c.u.shape[1] / nx, y * c.dv * c.v.shape[0] / ny)
        else:
            d = np.full(c.u.shape, 1.0)
            for u, v in points:
                d = np.minimum(d, np.hypot((c.u - u) * c.du * c.u.shape[1], (c.v - v) * c.dv * c.v.shape[0]))
        r = radius * MM
        dome = np.sqrt(np.clip(1 - (d / r) ** 2, 0, 1))
        on = 1 - step(r * 0.92, r * 1.02, d)
        c.h = c.h * (1 - on) + on * (gaussian_filter(c.h, 4) + 0.5 * radius * MM * dome)
        ring = bump(d, r * 1.12, 0.8 * MM)
        c.color = mix(c.color * (1 - 0.45 * ring)[..., None], mix(rgb(84, 80, 76), rgb(168, 162, 152), np.clip(dome * polish * 1.6, 0, 1)) * np.asarray(tint), on)
        c.metal, c.smooth, c.sx, c.sy = mix(c.metal, 0.92, on), mix(c.smooth, 0.5, on), c.sx * (1 - on), c.sy * (1 - on)
    return paint


def winding(pitch=0.05, slant=1.0, color=None, lift=1.4, frayed=0.5, level=False):
    """A strip wound round and round, every turn over the edge of the one below. level: by height, for what closes in a pole (a hood)."""
    def paint(c):
        k = ((c.P[..., 2] + 0.25 * slant * c.P[..., 0] + 0.12 * c.P[..., 1]) / pitch if level else c.s / pitch - slant * c.u) + 0.10 * noise(c.P, 22, 5.0)
        place = k % 1
        fray = 0.03 * frayed * noise(c.P, 300, 2.0)
        edge, under = 1 - step(0.0, 0.05, place + fray), step(0.90, 1.0, place + fray)
        c.h = c.h + lift * MM * (1 - 0.8 * place) * step(0.0, 0.05, place + fray) + 0.35 * MM * noise(np.stack([k * 3, c.a * 30, k * 0], -1), 1.0)
        tone = 1 + 0.10 * np.sin(np.floor(k) * 2.4)
        c.color = c.color * tone[..., None] * (1 - 0.55 * np.clip(edge + under, 0, 1))[..., None]
        c.occ = c.occ * (1 - 0.5 * np.clip(edge + under, 0, 1))
    return paint


def grime(low=0.5, all_over=0.3, color=(62, 50, 38), height=0.35, soot=0.0):
    """Mud climbs from the ground, dirt settles in hollows, soot everywhere."""
    def paint(c):
        z = c.P[..., 2]
        mud = low * (1 - step(0.02, height, z + 0.10 * fbm(c.P, 9, 4, 2.0)))
        hollow = np.clip((gaussian_filter(c.h, 7) - c.h) / (0.9 * MM), 0, 1)
        spots = step(0.35, 1.3, fbm(c.P, 13, 5, 40.0))
        k = np.clip(mud * (0.6 + 0.5 * spots) + all_over * (0.55 * hollow + 0.55 * spots), 0, 0.92)
        c.color = mix(c.color, rgb(*color) * (1 + 0.2 * noise(c.P, 200))[..., None], k)
        c.metal, c.smooth = c.metal * (1 - 0.8 * k), mix(c.smooth, 0.06, k * 0.8)
        if soot:
            c.color = c.color * (1 - soot * np.clip(0.5 + 0.4 * fbm(c.P, 6, 4, 70.0), 0, 1))[..., None]
    return paint


def fade(amount=0.25, color=(170, 160, 140)):
    """Cloth bleached and rubbed where it stands out: shoulders, folds, hems."""
    def paint(c):
        ridge = np.clip((c.h - gaussian_filter(c.h, 9)) / (0.8 * MM), 0, 1)
        up = step(0.2, 1.2, fbm(c.P, 10, 4, 55.0) + 0.3) * 0.6
        c.color = mix(c.color, mix(c.color, rgb(*color), 0.5), amount * np.clip(ridge + up, 0, 1))
    return paint


def patchwork(u, v, w, h, *layers, thread=(170, 150, 110), turn=0.15):
    """A patch sewn on by hand."""
    def paint(c):
        x, y = (c.u - u) * c.W, (c.v - v) * c.L
        x, y = x * np.cos(turn) - y * np.sin(turn), x * np.sin(turn) + y * np.cos(turn)
        rough = 1.5 * MM * noise(c.P, 60, 9.0)
        d = np.maximum(np.abs(x) - w / 2, np.abs(y) - h / 2) + rough
        region(lambda c: 1 - step(-0.5 * MM, 0.5 * MM, d), *layers, raised(0.8))(c)
        run = np.where(np.abs(x) * h > np.abs(y) * w, y, x)
        cross = (np.abs((run / (9 * MM)) % 1 - 0.5) < 0.14) * (np.abs(d) < 3.6 * MM)
        c.color, c.h = mix(c.color, rgb(*thread), cross * 0.9), c.h + 0.5 * MM * cross
    return paint


def emblem(draw, u, v, size, color, metal=0.0, lift=0.9, worn=0.35, thread=True):
    """Embroidery (or a stamped plate): draw(x, y) is a signed distance in units of the size, y up."""
    def paint(c):
        x, y = (c.u - u) * c.du * c.u.shape[1] / size, (c.v - v) * c.L / size
        d = draw(x, y) * size + 0.4 * MM * noise(c.P, 210, 3.0)
        on = (1 - step(-0.7 * MM, 0.7 * MM, d)) * (1 - worn * step(0.1, 0.9, fbm(c.P, 45, 3, 12.0)))
        stitch = 0.5 + 0.5 * np.sin((c.a + c.s) / (4.0 * MM) * np.pi) if thread else 0.8
        c.color = mix(c.color * (1 - 0.3 * bump(d, 1.5 * MM, 1.5 * MM))[..., None], np.asarray(color) * np.asarray(0.72 + 0.4 * stitch)[..., None] if thread else np.asarray(color), on)
        c.h = c.h + lift * MM * on * (0.6 + 0.4 * stitch)
        c.metal, c.smooth = mix(c.metal, metal, on), mix(c.smooth, 0.42 if metal else 0.25, on)
    return paint


def lacing(u, v0, v1, gap=0.02, pitch=0.024, cord=(70, 52, 36), color=None):
    """Eyelets on both sides of an opening and a cord crossing it."""
    def paint(c):
        x, y = (c.u - u) * c.du * c.u.shape[1], (c.v - v0) * c.L
        inside = (c.v > v0) & (c.v < v1)
        slit = (np.abs(x) < 1.6 * MM + gap * 0.12) & inside
        c.color, c.h = mix(c.color, rgb(26, 20, 16), slit * 0.9), c.h - 1.6 * MM * slit
        k = (y / pitch) % 1
        for sign in (1, -1):
            d = np.abs(x - sign * (k - 0.5) * gap * 1.0) * 0.8
            on = (1 - step(1.1 * MM, 1.9 * MM, d)) * inside * (np.abs(x) < gap / 2)
            c.color, c.h = mix(c.color, rgb(*cord) * (0.8 + 0.4 * np.cos(d / (1.9 * MM)))[..., None], on), c.h + 1.5 * MM * on * np.cos(np.clip(d / (2 * MM), 0, 1.5))
        eye = np.hypot(np.abs(x) - gap / 2, (np.minimum(k, 1 - k)) * pitch)
        on = (1 - step(2.2 * MM, 2.8 * MM, eye)) * inside
        c.color, c.h = mix(c.color, rgb(34, 26, 20), on), c.h + 0.7 * MM * bump(eye, 2.6 * MM, 0.9 * MM) * inside
    return paint


# Drawings for the emblems: signed distances, negative inside.
def cross(x, y):
    arm = lambda a, b, w, l: np.maximum(np.abs(a) - w * (1 + 0.5 * np.abs(b)), np.abs(b) - l)
    return np.minimum(arm(x, y, 0.09, 0.5), arm(y - 0.12, x, 0.09, 0.34))


def ring_eye(x, y):
    lens = np.maximum(np.hypot(x, y - 0.42), np.hypot(x, y + 0.42)) - 0.62
    return np.minimum(np.maximum(lens, -(lens + 0.09)), np.hypot(x, y) - 0.12)


def swords(x, y):
    out = np.full(np.shape(x), 9.0)
    for sign in (1, -1):
        a, b = (x * sign + y) * 0.7071, (y - x * sign) * 0.7071
        blade = np.maximum(np.abs(b) - 0.045 * np.clip((0.55 - a) * 6, 0, 1), np.abs(a) - 0.52)
        guard = np.maximum(np.abs(a + 0.28) - 0.035, np.abs(b) - 0.14)
        out = np.minimum(out, np.minimum(blade, guard))
    return out


def flask(x, y):
    bulb = np.hypot(x, y + 0.16) - 0.30
    neck = np.maximum(np.abs(x) - 0.085, np.abs(y - 0.22) - 0.22)
    lip = np.maximum(np.abs(x) - 0.14, np.abs(y - 0.44) - 0.035)
    body = np.minimum(np.minimum(bulb, neck), lip)
    return np.maximum(body, -np.maximum(np.hypot(x, y + 0.16) - 0.22, y + 0.16))


def antlers(x, y):
    x = np.abs(x)
    out = np.hypot(x * 1.3, y + 0.30) - 0.13
    main = np.maximum(np.abs(np.hypot(x - 0.02, y - 0.28) - 0.36) - 0.035, -(x - 0.06))
    main = np.maximum(main, y - 0.42)
    for a, b in ((0.30, 0.02), (0.37, 0.20)):
        out = np.minimum(out, np.maximum(np.abs(x - a) - 0.03, np.abs(y - b - 0.13) - 0.13))
    return np.minimum(out, main)


# ================================================================== cuts
def over(sweep, s, t, ease):
    c, d, r = sweep.at(s, t)
    return c + d * (r + ease)[..., None]


def round_edge(v, share=0.16):
    """0 at the ends of a strip, 1 inside: the profile of a thick band."""
    return np.sqrt(np.clip(1 - (1 - np.clip(np.minimum(v, 1 - v) / share, 0, 1)) ** 2, 0, 1))


class Coat:
    """Everything over the trunk: shirt, jack, robe, tunic. hem = height of the lower edge, top = station at the neck (over the shoulders)."""
    def __init__(self, hem=0.80, top=1.572, ease=0.016, flare=0.05, pleats=9, pleat=0.010, waist=1.05, cinch=0.006, blouse=0.008, slit=None, sweep=TRUNK, dip=0.0, boxy=0.0, under=None):
        self.__dict__.update(locals())

    def ease_at(self, s, t):
        z = np.minimum(s, 1.6)
        fall = np.clip((self.waist - 0.03 - z) / 0.62, 0, 1.4) ** 1.15
        e = self.ease + self.flare * fall
        if self.pleats:
            wave = np.cos(self.pleats * t + 1.6 * noise(np.stack([np.sin(t), np.cos(t), z * 0.8], -1), 1.6, 3.0) + 0.6)
            e = e + 1.7 * self.pleat * (0.5 + 0.5 * wave) * step(self.waist, self.waist - 0.28, z)
        e = e + self.blouse * bump(z, self.waist + 0.075, 0.05) + 0.4 * self.blouse * bump(z, self.waist - 0.07, 0.04) - self.cinch * bump(z, self.waist, 0.035)
        e = e + self.boxy * bump(z, 1.22, 0.10)
        drape = noise(np.stack([np.sin(t) * 0.8, np.cos(t) * 0.8, z * 3.0], -1), 2.2, 8.0)
        e = e + 0.0035 * drape * (self.blouse > 0)
        # Worn over another one it stays over its folds.
        return e if self.under is None else np.maximum(e, self.under.ease_at(s, t) + 0.007 + 0.005 * step(1.0, 0.85, z))

    def patch(self, paint, nu=64, nv=44, **k):
        def place(u, v):
            t = TAU * u
            low = self.hem - self.dip * (0.5 + 0.5 * np.cos(t))
            s = low + (self.top - low) * v
            p = over(self.sweep, s, t, self.ease_at(s, t))
            if self.slit:
                # An opening in front (and behind when it has two): its edges part toward the hem.
                for at in self.slit:
                    d = (np.asarray(u) - at + 0.5) % 1 - 0.5
                    p[..., 0] += np.sign(d) * np.exp(-np.abs(d) * 28) * 0.045 * step(0.92, 0.5, s) * (1 if at == 0.5 else -1) * -1
            return p
        return Patch(place, nu, nv, paint, skirt=1.0, lining=self.hem < 0.72, **k)

    def on(self, s, t, lift=0.0):
        """A place on (or over) the coat."""
        return over(self.sweep, s, t, self.ease_at(s, t) + lift + 0.016 * step(self.waist, self.waist - 0.2, s) * (lift > 0))


def belt(coat, z=1.05, width=0.045, thick=0.005, paint=(), tilt=0.0, nu=56, **k):
    def place(u, v):
        t = TAU * u
        s = z + (v - 0.5) * width + tilt * np.sin(t)
        middle = over(coat.sweep, z + tilt * np.sin(t), t, coat.ease_at(z + tilt * np.sin(t), t))
        p = over(coat.sweep, s, t, coat.ease_at(s, t))
        flat = np.maximum(np.linalg.norm(middle[..., :2], axis=-1), np.linalg.norm(p[..., :2], axis=-1)) / np.linalg.norm(p[..., :2], axis=-1)
        p = p * np.stack([flat, flat, 1 + 0 * flat], -1)
        n = np.stack([np.sin(t), np.cos(t), 0 * t], -1)
        return p + n * (thick * round_edge(v))[..., None]
    return Patch(place, nu, 6, paint, rows=[0, 0.06, 0.2, 0.5, 0.8, 0.94, 1], smooth=8, **k)


def baldric(coat, shoulder=0.75, low=1.02, high=1.525, width=0.045, thick=0.006, paint=(), lift=0.0, nu=72, **k):
    """A strap over one shoulder (t of it: 0.25 left, 0.75 right) down to the other hip."""
    def place(u, v):
        t = TAU * u
        s = (low + high) / 2 + (high - low) / 2 * np.cos(t - TAU * shoulder) + (v - 0.5) * width
        return coat.on(s, t, lift + thick * round_edge(v))
    return Patch(place, nu, 5, paint, rows=[0, 0.08, 0.3, 0.7, 0.92, 1], follow=k.pop("follow", None), **k)


def lump(coat, z, t, size, paint, lift=0.0, square=0.45, turn=0.0, nu=14, nv=10, tilt=0.0, **k):
    """A thing hung on the coat: a pouch, a buckle, a vial. size = width, thickness, height."""
    t = TAU * t
    base = coat.on(np.array([[z]]), np.array([[t]]), 0)[0, 0]
    n = np.array([np.sin(t), np.cos(t), 0.0])
    side = np.array([np.cos(t), -np.sin(t), 0.0])
    up = np.array([0, 0, 1.0]) * np.cos(tilt) + n * np.sin(tilt)
    side, up = side * np.cos(turn) + up * np.sin(turn), up * np.cos(turn) - side * np.sin(turn)
    center = base + n * (size[1] / 2 * 0.85 + lift)
    power = lambda x: np.sign(x) * np.abs(x) ** square

    def place(u, v):
        a, b = TAU * u, np.pi * (v - 0.5)
        ring = np.cos(b) ** (square * 0.8)
        return center + side * (power(np.cos(a)) * ring * size[0] / 2)[..., None] + n * (power(np.sin(a)) * ring * size[1] / 2)[..., None] + up * (power(np.sin(b)) * size[2] / 2)[..., None]
    return Patch(place, nu, nv, paint, hem=(False, False), inward=center, skirt=1.0, **k)


def buckle(coat, z, t, width=0.05, height=0.055, paint=(), lift=0.004, **k):
    """A frame of round bar with a tongue."""
    at = TAU * t
    base = coat.on(np.array([[z]]), np.array([[at]]), 0)[0, 0]
    n, side, up = np.array([np.sin(at), np.cos(at), 0.0]), np.array([np.cos(at), -np.sin(at), 0.0]), np.array([0, 0, 1.0])
    center, bar = base + n * (lift + 0.002), 0.0036
    power = lambda x: np.sign(x) * np.abs(x) ** 0.45

    def frame(u, v):
        a, b = TAU * v, TAU * u
        x, y = power(np.cos(a)) * width / 2, power(np.sin(a)) * height / 2
        r = bar * np.cos(b)
        return center + side * (x + r * np.cos(a))[..., None] + up * (y + r * np.sin(a))[..., None] + n * (bar * np.sin(b))[..., None]
    return Patch(frame, 6, 24, paint, hem=(False, False), inward=None, skirt=1.0, density=0.6, **k)


def sleeve(x0=0.150, x1=0.742, ease=0.013, puff=0.0, cuff=0.006, folds=0.004, paint=(), nu=28, nv=34, **k):
    """An arm from the shoulder (v = 0) to the wrist."""
    def place(u, v):
        t, x = TAU * u, x0 + (x1 - x0) * v
        e = ease + (cuff - ease) * step(x1 - 0.16, x1 - 0.02, x) + puff * bump(x, 0.33, 0.11)
        ring = np.sin(x * 95 + 2.2 * noise(np.stack([np.sin(t), np.cos(t), x * 3], -1), 1.3, 4.0)) * (0.35 + bump(x, 0.478, 0.06) + 0.8 * bump(x, x1 - 0.06, 0.05))
        return over(ARM, x, t, np.maximum(e + folds * ring * (0.6 + 0.4 * np.cos(t)), 0.004))
    return Patch(place, nu, nv, paint, mirror=True, hem=(False, True), smooth=2, **{"density": 1.25, **k})


def arm_band(x0, x1, ease, paint, flare=0.0, nu=28, nv=8, edge=0.0, arc=None, bone=None, **k):
    """A bracer, a cuff, a strap round the arm or (arc = from, to of the turn) a plate on it."""
    def place(u, v):
        t = TAU * (u if arc is None else arc[0] + (arc[1] - arc[0]) * u)
        x = x0 + (x1 - x0) * v
        return over(ARM, x, t, ease + flare * (1 - v) ** 1.5 + edge * round_edge(v, 0.12))
    return Patch(place, nu, nv, paint, closed=arc is None, mirror=True, bone=bone, **{"density": 1.25, **k})


def spaulder(paint, lames=4, x0=0.135, x1=0.30, ease=0.024, step_=0.004, arc=(0.17, 0.83), nu=22, drop=0.02, bone="upperarm_l", **k):
    """Overlapping lames over the shoulder, each one under the one above."""
    out, wide = [], (x1 - x0) / lames
    for i in range(lames):
        a, b = x0 + wide * i, x0 + wide * (i + 1) + 0.010
        def place(u, v, a=a, b=b, i=i):
            t = TAU * (arc[0] + (arc[1] - arc[0]) * u)
            x = a + (b - a) * v + drop * (np.cos(TAU * (u - 0.5)) * 0.5 - 0.5) * -0.4
            crown = 0.004 * np.sin(np.pi * u) * (i == 0) - 0.42 * np.clip(0.205 - x, 0, 1)
            return over(ARM, x, t, ease + step_ * (lames - i) * 0.6 + crown + 0.004 * v + 0.003 * bump(v, 1.0, 0.14))
        out.append(Patch(place, nu, 4, paint, closed=False, mirror=True, lining=True, bone=bone, thick=2.2 * MM, **k))
    return out


def trousers(paint, ease=0.012, hem=0.14, calf=0.005, folds=0.004, top=1.03, seat=None, tuck=0.45, nu=28, nv=40, baggy=0.0):
    """Two legs and the seat over them."""
    def place(u, v):
        t, s = TAU * u, (1 - 0.935) + (0.935 - hem) * v
        z = 1 - s
        e = ease + (calf - ease) * step(tuck + 0.12, tuck, z) + baggy * bump(z, 0.68, 0.13)
        ring = np.sin(z * 78 + 2.4 * noise(np.stack([np.sin(t), np.cos(t), z * 3], -1), 1.3, 14.0)) * (0.3 + 1.0 * bump(z, 0.55, 0.07) + 0.7 * bump(z, 0.86, 0.06))
        p = over(LEG, s, t, np.maximum(e + folds * ring * step(tuck - 0.15, tuck + 0.1, z), 0.004))
        # The inseams meet in the middle instead of running through each other.
        p[..., 0] = np.where(p[..., 0] < 0.012, 0.0015 + 0.0105 * np.exp(np.minimum(p[..., 0] - 0.012, 0) / 0.0105), p[..., 0])
        return p

    def pelvis(u, v):
        t = TAU * u
        low = 0.862 + 0.022 * np.cos(2 * t + np.pi)
        s = low + (top - low) * v
        return over(TRUNK, s, t, ease * 0.75 + 0.004 - 0.003 * v)
    legs = Patch(place, nu, nv, paint, mirror=True, hem=(False, True))
    return [legs, Patch(pelvis, 52, 8, seat or paint, hem=(True, True), smooth=4)]


def boots(paint, top=0.36, ease=0.012, flare=0.006, toe=0.022, sole=(48, 38, 30), cuff=None, wrinkle=0.004, nu=26, nv=36, heel=True):
    """A shaft down to the ankle, the turn of the foot, the toe closed in a round; a welted sole."""
    end = TOE + toe + 0.012
    knots = np.concatenate([np.linspace(1 - top, 0.86, 14), np.linspace(0.88, TOE - 0.02, 15), TOE - 0.02 + (toe + 0.032) * np.sin(np.linspace(0.15, 1, 7) * np.pi / 2)])
    v_of = (knots - knots[0]) / (end - knots[0])

    def place(u, v):
        t, s = TAU * u, knots[0] + (end - knots[0]) * v
        z = 1 - s
        close = np.clip(1 - np.clip((s - (TOE - 0.012)) / (toe + 0.024), 0, 1) ** 2.6, 0, 1) ** 0.5
        c, d, r = LEG.at(np.minimum(s, TOE - 0.012), t)
        e = ease + flare * step(top - 0.12, top, z) - 0.004 * step(0.86, 0.98, s)
        e = e + wrinkle * np.sin(s * 170 + 1.5 * np.sin(t)) * bump(s, 0.86, 0.06) + 0.004 * bump(s, TOE - 0.05, 0.05)
        p = c + d * ((r + e) * (0.02 + 0.98 * close))[..., None]
        p[..., 1] -= np.maximum(s - (TOE - 0.012), 0)
        p[..., 2] = np.where(s > 0.86, p[..., 2] - 0.012 * (1 - close) * step(TOE - 0.05, end, s), p[..., 2])
        p[..., 2] = np.maximum(p[..., 2], 0.003 + 0 * s)
        return p
    out = [Patch(place, nu, nv, [*paint, under(sole)], mirror=True, hem=(True, False), rows=v_of, density=1.1, smooth=4)]
    foot = BODY.points("Feet", count=30000)
    foot = foot[(foot[:, 0] > 0) & (foot[:, 2] < 0.07), :2]
    outline = ConvexHull(foot)
    middle = (foot.min(0) + foot.max(0)) / 2

    def welt(u, v):
        a = TAU * u
        dirs = np.stack([np.sin(a), np.cos(a)], -1)
        eq = outline.equations
        slope = dirs.reshape(-1, 2) @ eq[:, :2].T
        r = np.where(slope > 1e-6, -(eq[:, 2] + eq[:, :2] @ middle) / np.maximum(slope, 1e-6), 9).min(-1).reshape(np.shape(a))
        back = heel * step(0.055, 0.075, middle[1] + dirs[..., 1] * r)
        profile = np.interp(v, [0, 0.2, 0.45, 0.8, 1], [-0.002, 0.011, 0.012, 0.012, 0.007])
        high = np.interp(v, [0, 0.2, 0.45, 0.8, 1], [0.017, 0.016, 0.012, -0.005, -0.007]) + back * np.interp(v, [0, 0.45, 1], [0.006, 0.003, 0.0])
        front = 1 + (toe + 0.012) * 0.75 * np.clip(-dirs[..., 1], 0, 1) / np.maximum(r, 0.02)
        r = r * front + profile
        return np.stack([middle[0] + dirs[..., 0] * r, middle[1] + dirs[..., 1] * r, high], -1)
    out.append(Patch(welt, 40, 4, [leather(rgb(*sole), worn=0.3), seam(v=0.16, twin=0.01, height=0, pitch=7), grime(0.9, 0.4)], mirror=True, hem=(False, False),
                     rows=[0, 0.2, 0.45, 0.8, 1], density=0.7, inward=(middle[0], middle[1], 0.0)))
    if cuff:
        width, lift, layers = cuff
        out.append(leg_band(top - width, top + 0.008, ease + flare + lift, layers, edge=0.003, flare=0.004))
    return out


def under(color):
    def paint(c):
        on = 1 - step(0.004, 0.009, c.P[..., 2])
        c.color, c.smooth = mix(c.color, rgb(*color) * (0.8 + 0.2 * noise(c.P, 90))[..., None], on), mix(c.smooth, 0.12, on)
    return paint


def leg_band(z0, z1, ease, paint, edge=0.0, flare=0.0, arc=None, nu=26, nv=6, bone=None, ridge=0.0, **k):
    """A band round the leg or a plate on its front (arc of the turn: 0.25 is the front)."""
    def place(u, v):
        t = TAU * (u if arc is None else arc[0] + (arc[1] - arc[0]) * u)
        z = z0 + (z1 - z0) * v
        crest = ridge * np.exp(-((u - 0.5) / 0.10) ** 2)
        return over(LEG, 1 - z, t, ease + edge * round_edge(v, 0.2) + flare * v + crest)
    return Patch(place, nu, nv, paint, closed=arc is None, mirror=True, bone=bone, **k)


def knee(paint, ease=0.018, z=0.555, half=0.065, arc=(0.02, 0.48), bone=None):
    """A cap over the knee."""
    def place(u, v):
        t = TAU * (arc[0] + (arc[1] - arc[0]) * u)
        x, y = (u - 0.5) * 2, (v - 0.5) * 2
        return over(LEG, 1 - (z + half * y * np.sqrt(np.clip(1 - 0.55 * x ** 2, 0.1, 1))), t, ease + 0.024 * np.sqrt(np.clip(1 - 0.6 * x ** 2 - 0.8 * y ** 2, 0, 1)) + 0.004 * np.exp(-(x / 0.12) ** 2))

    def weights(v):
        w = np.zeros((len(v), len(BODY.bones)))
        w[:, BODY.bone("calf_l")] = w[:, BODY.bone("thigh_l")] = 0.5
        return w
    return Patch(place, 16, 8, paint, closed=False, mirror=True, lining=True, weights=weights, thick=2.5 * MM)


def glove(paint, offset=0.0024, fingers=True):
    """A glove on the hand's own surface; without fingers it ends at the second joints."""
    def keep(v, w):
        tip = sum(w[:, BODY.bone(f"{f}_{j}_l")] for f in ("index", "middle", "ring", "pinky") for j in ("02", "03")) + w[:, BODY.bone("thumb_03_l")]
        return tip < 0.45
    return Shell("Hands", offset, paint, None if fingers else keep)


def mantle(paint, low=-0.10, high=1.03, ease=0.026, flare=0.02, sweep=SHOULDERS, points=0, nu=64, nv=14, pleat=0.004, **k):
    """A cape collar over the shoulders: elevations from the chest up to the neck."""
    def place(u, v):
        t = TAU * u
        jag = low + (0.10 * np.abs((u * points) % 1 - 0.5) * 2 if points else 0)
        e = jag + (high - jag) * v
        s = np.where(e > 0, CHEST + e * CONE, CHEST + e * CONE * 1.6)
        return over(sweep, s, t, ease * (1 - 0.45 * v ** 2) + 0.010 * step(0.0, 0.25, np.abs(np.sin(t))) + flare * (1 - v) ** 2 + pleat * np.cos(11 * t + 2 * noise(np.stack([np.sin(t), np.cos(t), v], -1), 1.5)) * (1 - v))
    return Patch(place, nu, nv, paint, lining=True, smooth=2, **k)


def collar(paint, high=1.588, low=1.495, ease=0.010, lean=0.012, open_=0.0, nu=36, nv=6):
    """A standing collar round the neck."""
    points = BODY.points("Head", count=60000)
    rows = []
    flat = np.stack([np.sin(THETA), np.cos(THETA)], 1)
    p = points[np.abs(points[:, 2] - 1.535) < 0.02]
    p = p[np.hypot(p[:, 0], p[:, 1] - 0.05) < 0.085]
    center = np.array([0, (p[:, 1].min() + p[:, 1].max()) / 2])
    r = gaussian_filter1d(hull_radius(p[:, :2], center, flat), 2, mode="wrap")

    def place(u, v):
        t = TAU * u
        z = low + (high - low) * v - 0.012 * (0.5 - 0.5 * np.cos(t)) * (1 - 0.4 * v)
        rad = np.interp((t / TAU * ANGLES) % ANGLES, np.arange(ANGLES + 1), np.append(r, r[0])) + ease + lean * v ** 1.5 + 0.018 * (1 - v) ** 2
        return np.stack([np.sin(t) * rad, center[1] - 0.10 * (z - 1.535) + np.cos(t) * rad, z], -1)
    return Patch(place, nu, nv, paint, lining=True, inward=(0, center[1], 1.53), thick=2.5 * MM, smooth=2)


def scarf(paint, rolls=3, low=1.485, thick=0.019, ease=0.012, seed=0.0):
    """Rolls of cloth round the neck."""
    out = []
    for i in range(rolls):
        def place(u, v, i=i):
            t, a = TAU * u, TAU * v
            r = 0.074 + ease + 0.012 * (rolls - i) + 0.004 * np.sin(3 * t + i * 2 + seed)
            z = low + 0.026 * i + 0.012 * np.sin(t + 1.9 * i + seed) - 0.030 * (0.5 - 0.5 * np.cos(t)) * (1 - 0.25 * i)
            w = thick * (0.8 + 0.25 * np.sin(2 * t + i + seed))
            return np.stack([np.sin(t) * (r + w * np.cos(a)), 0.048 + np.cos(t) * (r * 1.05 + w * np.cos(a)), z + w * 0.85 * np.sin(a)], -1)
        out.append(Patch(place, 34, 9, paint, hem=(False, False), smooth=3, inward=None))
    return out


def hood(paint, ease=0.012, peak=0.03, open_=1.05, crown=0.0, rim=0.008, nu=44, nv=24, tilt=0.12, drop=0.0):
    """A hood round the face: rings from the rim of the opening back to the nape."""
    f = np.array([0, -np.cos(tilt), -np.sin(tilt)])
    up = np.array([0, -np.sin(tilt), np.cos(tilt)])
    side = np.array([1.0, 0, 0])

    def place(u, v):
        t = TAU * u  # 0 = below the chin
        a0 = open_ + 0.12 * np.cos(t) - 0.06 * np.abs(np.sin(t))
        a = a0 + (np.pi - 0.03 - a0) * v
        d = f * np.cos(a)[..., None] + (side * np.sin(t)[..., None] - up * np.cos(t)[..., None]) * np.sin(a)[..., None]
        r = ray(NECK_HULL, SKULL, d)
        top = np.clip(-np.cos(t), 0, 1)
        e = ease + crown * top ** 2 * np.sin(a) + peak * np.exp(-((a - 2.15) / 0.45) ** 2) * top ** 3 + rim * (1 - np.clip(v / 0.10, 0, 1)) ** 2
        e = e + 0.004 * np.cos(5 * t + 3 * noise(d, 2.0)) * np.clip(v * 4, 0, 1)
        p = SKULL + d * (r + e)[..., None]
        p[..., 1] -= (0.018 + 0.010 * top) * (1 - np.clip(v / 0.25, 0, 1)) ** 2
        return p
    return Patch(place, nu, nv, paint, lining=True, hem=(True, False), smooth=3, inward=tuple(SKULL), thick=4 * MM)


def cap(paint, low=0.05, ease=0.010, tall=0.0, nu=40, nv=14, back=0.25, slouch=0.0, bone="Head", front=0.0, lining=True):
    """A cap on the skull: rings from the brim line up to the crown. low = elevation of the brim (radians), lower at the back."""
    def place(u, v):
        t = TAU * u
        e0 = low - back * (0.5 + 0.5 * np.cos(t)) + front * (0.5 - 0.5 * np.cos(t))
        e = e0 + (np.pi / 2 - 0.02 - e0) * v
        d = np.stack([np.sin(t) * np.cos(e), np.cos(t) * np.cos(e), np.sin(e)], -1)
        r = ray(SKULL_HULL, SKULL, d)
        p = SKULL + d * (r + ease + slouch * np.sin(np.pi * v) * (0.6 + 0.4 * np.sin(t * 2 + 1)))[..., None]
        p[..., 2] += tall * v ** 1.6
        return p
    return Patch(place, nu, nv, paint, lining=lining, hem=(True, False), bone=bone, inward=tuple(SKULL), thick=3 * MM)


def brim(paint, elevation=0.12, width=0.07, slope=-0.35, wave=0.01, ease=0.010, nu=48, nv=6, back=0.0, bone="Head", thick=3 * MM):
    """The brim of a hat or a kettle helm."""
    def place(u, v):
        t = TAU * u
        e = elevation - back * (0.5 + 0.5 * np.cos(t))
        d = np.stack([np.sin(t) * np.cos(e), np.cos(t) * np.cos(e), np.sin(e)], -1)
        base = SKULL + d * (ray(SKULL_HULL, SKULL, d) + ease)[..., None]
        out = np.stack([np.sin(t), np.cos(t), 0 * t], -1)
        w = width * v
        p = base + out * w[..., None]
        p[..., 2] += slope * w + wave * v * np.sin(3 * t + 0.7) - 0.25 * width * v ** 3 * np.sign(-slope)
        return p
    return Patch(place, nu, nv, paint, lining=True, bone=bone, inward=(0, 0.035, 0.9), thick=thick)


def mask(paint, ease=0.008, top=0.0, nu=26, nv=12, wide=1.35, chin=-1.05, nose=0.010):
    """Cloth over the nose and the mouth, tied behind."""
    def place(u, v):
        x = (u - 0.5) * 2
        t = np.pi + x * wide
        high, low = top - 0.10 * x ** 2, chin + 0.35 * x ** 2
        e = low + (high - low) * v
        d = np.stack([np.sin(t) * np.cos(e), np.cos(t) * np.cos(e), np.sin(e)], -1)
        return SKULL + d * (ray(NECK_HULL, SKULL, d) + ease + nose * np.exp(-(x / 0.14) ** 2) * v)[..., None]
    return Patch(place, nu, nv, paint, closed=False, lining=True, inward=tuple(SKULL), thick=2 * MM, smooth=3)


def cloak_weights(v):
    """Down the spine to the pelvis, the lower half swings with the thighs."""
    z = v[:, 2]
    w = np.zeros((len(v), len(BODY.bones)))
    chain = [("spine_03", 1.36), ("spine_02", 1.2), ("spine_01", 1.06), ("pelvis", 0.90)]
    at = np.interp(z, [c[1] for c in chain][::-1], [3, 2, 1, 0])
    for i, (name, _) in enumerate(chain):
        w[:, BODY.bone(name)] = np.clip(1 - np.abs(at - i), 0, 1)
    fall = step(0.92, 0.45, z) * 0.80
    side = 0.5 + 0.5 * np.clip(v[:, 0] / 0.2, -1, 1)
    w *= (1 - fall)[:, None]
    w[:, BODY.bone("thigh_l")] += fall * side
    w[:, BODY.bone("thigh_r")] += fall * (1 - side)
    # On the shoulders it goes with the collar bones a little.
    lift = 0.30 * step(0.08, 0.2, np.abs(v[:, 0])) * step(1.38, 1.46, z)
    w *= (1 - lift)[:, None]
    w[:, BODY.bone("clavicle_l")] += lift * (v[:, 0] > 0)
    w[:, BODY.bone("clavicle_r")] += lift * (v[:, 0] <= 0)
    return w


def cloak(paint, hem=0.34, ease=0.036, spread=0.36, depth=0.335, pleats=11, pleat=0.018, half=0.30, nu=72, nv=44, neck=1.0, ragged=0.0, **k):
    """The left half of a cloak off the shoulders (u from the middle of the back to the edge), the right one is its mirror: over them at the top, behind the arms below. half = share of the turn it covers to each side at the hem."""
    def place(u, v):
        x = u
        k = v ** 0.9
        high = np.clip(1 - k / 0.24, 0, 1)
        e = neck * high
        # At the neck it closes round to the front, below the shoulders its edges stay behind the arms.
        reach = 0.36 * step(0.0, 0.6, high) + (1 - step(0.0, 0.6, high)) * 0.205 + (half - 0.205) * step(0.35, 1.0, k)
        t = TAU * reach * x
        c, d, r = SHOULDERS.at(CHEST + e * CONE, t)
        top = c + d * (r + ease * (1 - 0.45 * high ** 2))[..., None]
        fall = np.clip((k - 0.24) / 0.76, 0, 1)
        z = CHEST - (CHEST - hem - ragged * (0.5 + 0.5 * noise(np.stack([x, x * 0, x * 0], -1), 9.0, 5.0))) * fall
        rx, ry = 0.225 + (spread - 0.225) * fall, 0.165 + (depth - 0.165) * fall
        wave = pleat * step(0, 0.5, fall) * np.cos(pleats * np.pi * x + 1.4 * noise(np.stack([x, fall * 0.6, 0 * x], -1), 2.0, 3.0))
        low = np.stack([np.sin(t) * (rx + wave), 0.035 + np.cos(t) * (ry + wave) + 0.02 * fall, z], -1)
        w = step(0.18, 0.34, k)[..., None]
        return top * (1 - w) + low * w
    return Patch(place, nu // 2, nv, paint, closed=False, mirror=True, lining=True, weights=cloak_weights, inward=(0, -0.05, 1.0), thick=4 * MM, **k)
