"""The sets: garment name -> its patches. Two for every class, and the cloaks. Garments that are worn together keep to common layers, so pieces of
different sets fit each other: sleeve ends 6 mm over the skin, cuffs 14; trousers under the knee 5, boots 12; skirts of coats 24+; mantles and hoods over them."""
from tailor import *

SETS = {}


def clothes(f):
    SETS[f.__name__] = f
    return f


BRASS, IRON, BRONZE = (1.0, 0.80, 0.48), (0.80, 0.79, 0.78), (0.86, 0.66, 0.46)


def metal_bits(tint=IRON):
    return [steel(0.55, 0.05, tint, 0.4)]


@clothes
def Company():
    """The disbanded company: a brigandine of the regiment's faded red over a padded skirt, plate on the shoulders, thighs and shins."""
    red, pad = rgb(88, 34, 29), rgb(112, 98, 76)
    hide = [leather(rgb(62, 42, 28)), grime(0.2, 0.3)]
    plate = [steel(0.5, 0.18), trim(0.006, steel(0.8, 0.0), low=True, high=True, lift=0.5, thread=(120, 118, 112)), grime(0.35, 0.3)]
    jack = Coat(hem=0.70, top=1.548, ease=0.022, flare=0.045, pleats=0, blouse=0.004, cinch=0.004, boxy=0.012, slit=(0.5,))
    vest = Coat(under=jack, hem=0.92, top=1.548, ease=0.029, flare=0.040, pleats=0, blouse=0.0, cinch=0.0, boxy=0.018)
    quilted = [linen(pad, tone=0.9), quilt(0.042, 2.8), crumple(0.4, 12), trim(0.022, leather(rgb(70, 48, 32))), grime(0.35, 0.35)]
    chest = [jack.patch(quilted, nv=40),
             vest.patch([velvet(red), crumple(0.35, 10), seam(u=0.25), seam(u=0.75), seam(u=0.5, twin=5), studs((0.040, 0.052), 3.6, BRASS, 0.7), trim(0.016, leather(rgb(66, 44, 30)), high=True), fade(0.35), grime(0.1, 0.35)], nv=26, density=1.15),
             sleeve(ease=0.017, puff=0.006, paint=[linen(pad, tone=0.9), quilt(0.040, 2.6), crumple(0.5, 14, (0.25, 1, 1)), trim(0.03, leather(rgb(70, 48, 32)), low=False, high=True), grime(0.1, 0.35)]),
             collar([linen(pad), quilt(0.03, 2.2), trim(0.010, leather(rgb(70, 48, 32)), low=False, high=True), grime(0, 0.3)], ease=0.013),
             belt(vest, 1.035, 0.050, 0.006, [*hide, seam(s=0.006, twin=0.01, height=0), seam(s=-0.006, twin=0.01, height=0)]),
             buckle(vest, 1.035, 0.5, 0.052, 0.062, metal_bits(BRASS), 0.010),
             *spaulder(plate, 5, 0.128, 0.318, 0.030)]
    hands = [glove([leather(rgb(74, 52, 35)), seam(v=0.5, twin=2), grime(0, 0.4)]),
             arm_band(0.585, 0.762, 0.0165, [steel(0.5, 0.2), studs([(x, y) for x in (0.12, 0.88) for y in (0.1, 0.5, 0.9)], 3.5), trim(0.007, steel(0.85, 0.0), high=True, lift=0.8, thread=(110, 108, 104)), grime(0, 0.35)], flare=0.020, nv=10),
             arm_band(0.768, 0.835, 0.012, [steel(0.55, 0.18), seam(s=0.022, twin=0.01, height=1.2, thread=(60, 58, 56)), seam(s=0.044, twin=0.01, height=1.2, thread=(60, 58, 56)), grime(0, 0.3)], arc=(0.27, 0.80), bone="hand_l", lining=True)]
    legs = [*trousers([wool(rgb(66, 58, 50)), crumple(0.7, 13), seam(u=0.5, twin=3), grime(0.5, 0.35)]),
            leg_band(0.60, 0.80, 0.016, [*plate, studs([(0.05, 0.1), (0.95, 0.1), (0.05, 0.9), (0.95, 0.9)], 4)], arc=(0.02, 0.56), nv=9, ridge=0.006, bone="thigh_l", lining=True),
            knee(plate),
            leg_band(0.615, 0.635, 0.0135, hide, edge=0.003), leg_band(0.745, 0.765, 0.0145, hide, edge=0.003)]
    feet = [*boots([leather(rgb(58, 40, 28)), seam(u=0.5, twin=2.5), grime(0.8, 0.35)], top=0.40),
            leg_band(0.13, 0.475, 0.0245, [*plate, seam(u=0.5, twin=0.01, height=0.6, thread=(120, 118, 112))], arc=(-0.02, 0.52), nv=14, ridge=0.007, bone="calf_l", lining=True),
            leg_band(0.20, 0.222, 0.018, hide, edge=0.003), leg_band(0.375, 0.397, 0.020, hide, edge=0.003)]
    head = [cap([steel(0.5, 0.2), seam(u=0.25, twin=6, height=1.0, thread=(70, 68, 66)), seam(u=0.75, twin=6, height=1.0, thread=(70, 68, 66)), studs([(x / 14, 0.10) for x in range(14)], 3.6), grime(0, 0.3)], low=0.22, ease=0.017, back=0.12, tall=0.012),
            brim([steel(0.55, 0.22), trim(0.007, steel(0.9, 0), low=False, high=True, lift=1.2, thread=(120, 118, 112)), grime(0, 0.35)], 0.22, 0.062, -0.50, 0.003, 0.017, back=0.12),
            cap([linen(pad), quilt(0.03, 1.8), grime(0, 0.4)], low=-0.10, ease=0.007, back=0.65, nv=8),
            *chin_strap(hide)]
    return {"CompanyHead": head, "CompanyChest": chest, "CompanyHands": hands, "CompanyLegs": legs, "CompanyFeet": feet}


def chin_strap(paint, ease=0.006, width=0.016, elevation=0.15):
    """From temple to temple under the chin."""
    def place(u, v):
        a = np.pi * u
        side, down = np.cos(a), np.sin(a)
        d = unit(np.stack([side, -0.32 * down ** 0.7 - 0.10, elevation * np.abs(side) - 1.0 * down], -1))
        p = SKULL + d * (np.minimum(ray(SKULL_HULL, SKULL, d), 0.2) + ease)[..., None]
        p[..., 1] += (v - 0.5) * width
        return p
    return [Patch(place, 30, 2, paint, closed=False, lining=True, bone="Head", inward=tuple(SKULL), thick=2 * MM)]


@clothes
def Hewer():
    """The hewer: bare forearms' leather, a sleeveless hide jerkin laced over a coarse shirt, one shoulder guarded, a war belt."""
    shirt, hide = rgb(142, 128, 104), rgb(84, 57, 38)
    dark = [leather(rgb(48, 33, 24)), grime(0.2, 0.3)]
    under_ = Coat(hem=0.76, ease=0.018, flare=0.045, pleats=11, pleat=0.012, blouse=0.004)
    jerkin = Coat(under=under_, hem=0.84, top=1.548, ease=0.026, flare=0.050, pleats=0, blouse=0.006, cinch=0.006, slit=(0.5,))
    chest = [under_.patch([sack(shirt), crumple(0.9, 12), trim(0.012, sack(shirt * 0.85)), grime(0.4, 0.45)], nv=40),
             jerkin.patch([leather(hide), crumple(0.5, 9), seam(u=0.25), seam(u=0.75), seam(u=0.0), lacing(0.5, 0.38, 0.93, 0.030, 0.030), trim(0.018, leather(rgb(56, 38, 27)), high=True), studs([(0.5 + k * 0.065, 0.05) for k in (-3, -2, -1, 1, 2, 3)], 4.5), grime(0.1, 0.35)], nv=32, density=1.1),
             sleeve(ease=0.016, puff=0.014, x1=0.735, folds=0.006, paint=[sack(shirt), crumple(1.0, 14, (0.25, 1, 1)), seam(u=0.0), patchwork(0.45, 0.55, 0.075, 0.09, wool(rgb(92, 70, 50))), grime(0.1, 0.5)]),
             collar([sack(shirt * 0.95), crumple(0.6, 20), grime(0, 0.4)], ease=0.009, high=1.566),
             *spaulder_right([leather(rgb(66, 42, 27), 0.36), trim(0.010, leather(rgb(40, 28, 20)), high=False), studs([(0.08 + 0.12 * k, 0.72) for k in range(8)], 3.4), grime(0, 0.35)]),
             baldric(jerkin, 0.75, 1.00, 1.52, 0.050, 0.006, [*dark, seam(s=0.006, twin=0.01, height=0), seam(s=-0.006, twin=0.01, height=0), studs((0.045, 0.05), 3.0)], lift=0.002),
             belt(jerkin, 1.02, 0.085, 0.007, [*dark, seam(s=0.012, twin=2, height=0.5), seam(s=-0.012, twin=2, height=0.5), studs([(k / 22, 0.5) for k in range(22)], 5, BRONZE)]),
             buckle(jerkin, 1.02, 0.5, 0.070, 0.095, metal_bits(BRONZE), 0.011),
             lump(jerkin, 0.965, 0.33, (0.105, 0.045, 0.115), [leather(rgb(78, 52, 33)), seam(v=0.68, twin=2), grime(0, 0.3)], 0.006)]
    hands = [glove([leather(rgb(66, 45, 30)), grime(0, 0.45)], fingers=False),
             arm_band(0.545, 0.765, 0.014, [leather(rgb(84, 54, 33)), seam(s=0.012, twin=0.01, height=0), seam(s=-0.012, twin=0.01, height=0), lacing(0.03, 0.05, 0.95, 0.024, 0.026), emblem(swords, 0.5, 0.5, 0.075, rgb(40, 27, 19), thread=False, lift=-0.6), grime(0, 0.4)], flare=0.006, nv=10, edge=0.002),
             arm_band(0.60, 0.622, 0.018, dark, edge=0.003), arm_band(0.70, 0.722, 0.018, dark, edge=0.003)]
    legs = [*trousers([wool(rgb(78, 62, 46)), crumple(0.9, 12), seam(u=0.5, twin=3), patchwork(0.27, 0.46, 0.12, 0.14, leather(rgb(80, 54, 35))), grime(0.6, 0.45)], baggy=0.012, folds=0.006)]
    feet = [*boots([leather(rgb(70, 47, 31)), seam(u=0.5, twin=2.5), grime(0.9, 0.4)], top=0.34, wrinkle=0.006, cuff=(0.075, 0.006, [fur(rgb(120, 98, 72)), grime(0.2, 0.4)])),
            leg_band(0.145, 0.168, 0.0165, dark, edge=0.003), leg_band(0.215, 0.238, 0.0165, dark, edge=0.003)]
    head = [cap([leather(rgb(74, 49, 31), 0.36), seam(u=0.25, twin=3), seam(u=0.75, twin=3), seam(u=0.0, twin=3), seam(u=0.5, twin=3), trim(0.026, leather(rgb(46, 32, 23))), studs([(k / 16, 0.085) for k in range(16)], 3.6, BRONZE), grime(0, 0.35)], low=0.16, ease=0.012, back=0.42),
            *chin_strap(dark)]
    return {"HewerHead": head, "HewerChest": chest, "HewerHands": hands, "HewerLegs": legs, "HewerFeet": feet}


def spaulder_right(paint):
    """One shoulder only: the axe side."""
    out = spaulder(paint, 3, 0.130, 0.300, 0.030, 0.006)
    for p in out:
        flip, p.mirror, p.bone = p.place, False, "upperarm_r"
        p.place = lambda u, v, f=flip: f(u, v) * (-1, 1, 1)
    return out


@clothes
def College():
    """The College of the archivist: a long ink-blue robe with a stole of rank, its embroidered eye half picked out; a soft cap."""
    blue, gold = rgb(35, 41, 57), rgb(150, 124, 74)
    robe = Coat(hem=0.20, ease=0.020, flare=0.13, pleats=13, pleat=0.022, blouse=0.010, cinch=0.004)
    border = [velvet(rgb(26, 30, 46)), emblem(lambda x, y: np.abs(np.abs((x * 1 + 0.5) % 1 - 0.5) - 0.25 - y * 0.35) - 0.05, 0.0, 0.0, 0.05, gold)]
    stole = [velvet(rgb(72, 30, 30)), trim(0.006, linen(gold), high=False), crumple(0.3, 14)]

    def hanging(side):
        def place(u, v):
            t = np.pi + side * (0.40 - 0.10 * v) + (u - 0.5) * 0.115 / 0.16
            s = 0.62 + (1.535 - 0.62) * v
            return robe.on(s, t, 0.006 + 0.003 * round_edge(u, 0.1))
        paint = [*stole, seam(u=0.09, twin=0.01, height=0, thread=(178, 150, 90)), seam(u=0.91, twin=0.01, height=0, thread=(178, 150, 90)), trim(0.035, linen(gold * 0.8)),
                 emblem(ring_eye, 0.5, 0.17, 0.078, gold), emblem(ring_eye, 0.5, 0.74, 0.060, gold, worn=0.9), grime(0.2, 0.3)]
        return Patch(place, 6, 40, paint, closed=False, lining=True, skirt=1.0, thick=2 * MM)
    chest = [robe.patch([wool(blue), crumple(0.9, 9), seam(u=0.25), seam(u=0.75), region(band(0, 0.05), *border), seam(s=0.052, twin=0.01, height=0, thread=(170, 140, 84)), fade(0.25, (120, 124, 136)), grime(0.55, 0.3, height=0.45)], nv=56),
             sleeve(ease=0.018, puff=0.010, cuff=0.010, x1=0.735, paint=[wool(blue), crumple(1.0, 12, (0.25, 1, 1)), seam(u=0.0), region(band(-0.05, 0), *border), seam(s=-0.052, twin=0.01, height=0, thread=(170, 140, 84)), grime(0, 0.35)]),
             hanging(1), hanging(-1),
             collar([wool(blue), trim(0.010, linen(gold * 0.9), low=False, high=True), grime(0, 0.3)], ease=0.012, high=1.578),
             belt(robe, 1.045, 0.034, 0.006, [linen(rgb(120, 98, 62)), winding(0.011, 0.0, lift=0.6), grime(0, 0.3)]),
             lump(robe, 0.97, 0.63, (0.13, 0.050, 0.165), [leather(rgb(66, 42, 30)), trim(0.012, metal_bits(BRASS)[0], high=True), emblem(ring_eye, 0.25, 0.5, 0.07, gold, 0.8, thread=False), grime(0, 0.3)], 0.004, 0.25)]
    hands = [glove([leather(rgb(52, 44, 44), 0.34), seam(v=0.5, twin=2), grime(0, 0.35)], fingers=False),
             arm_band(0.655, 0.768, 0.0155, [velvet(rgb(26, 30, 46)), trim(0.008, linen(gold * 0.85), high=True), emblem(ring_eye, 0.5, 0.5, 0.058, gold), grime(0, 0.35)], flare=0.010, edge=0.002)]
    legs = trousers([wool(rgb(52, 48, 50)), crumple(0.8, 12), seam(u=0.5, twin=3), grime(0.5, 0.35)])
    feet = boots([leather(rgb(50, 36, 32), 0.36), seam(u=0.5, twin=2.5), region(strip(0.25, 0.028), leather(rgb(34, 25, 23))), lacing(0.25, 0.10, 0.52, 0.026, 0.026), grime(0.7, 0.35)], top=0.27, cuff=(0.03, 0.003, [velvet(rgb(26, 30, 46)), grime(0.2, 0.3)]))
    head = [cap([velvet(blue * 0.9), crumple(1.3, 15), *[seam(u=k / 6, twin=2) for k in range(6)], grime(0, 0.25)], low=0.32, ease=0.018, tall=0.012, slouch=0.020, back=0.28),
            head_ring([velvet(rgb(26, 30, 46)), trim(0.005, linen(gold), high=True), emblem(ring_eye, 0.5, 0.5, 0.040, gold, 0.9, thread=False), grime(0, 0.25)], 0.24, 0.045, 0.021, 0.28)]
    return {"CollegeHead": head, "CollegeChest": chest, "CollegeHands": hands, "CollegeLegs": legs, "CollegeFeet": feet}


def head_ring(paint, elevation=0.2, width=0.04, ease=0.016, back=0.25, nu=44):
    """A band round the head."""
    def place(u, v):
        t = TAU * u
        e = elevation - back * (0.5 + 0.5 * np.cos(t)) + (v - 0.5) * width / 0.115
        d = np.stack([np.sin(t) * np.cos(e), np.cos(t) * np.cos(e), np.sin(e)], -1)
        return SKULL + d * (ray(SKULL_HULL, SKULL, d) + ease + 0.004 * round_edge(v, 0.2))[..., None]
    return Patch(place, nu, 5, paint, bone="Head", inward=tuple(SKULL))


@clothes
def Vault():
    """The keeper of the vault: an ash-grey work coat, a leather bib with scroll loops, dust scarf, keys on the belt."""
    grey_, hide = rgb(112, 106, 94), rgb(84, 60, 42)
    coat = Coat(hem=0.46, ease=0.020, flare=0.105, pleats=9, pleat=0.016, blouse=0.008, slit=(0.5,))
    strap = [leather(rgb(52, 37, 27)), grime(0.1, 0.3)]

    def bib(u, v):
        t = np.pi + (u - 0.5) * (1.75 - 0.35 * step(0.5, 1.0, v))
        return coat.on(0.66 + (1.40 - 0.66) * v, t, 0.007 + 0.002 * round_edge(u, 0.05))
    chest = [coat.patch([twill(grey_), crumple(0.9, 10), seam(u=0.25), seam(u=0.75), seam(u=0.0), trim(0.02, twill(grey_ * 0.75)), patchwork(0.18, 0.2, 0.10, 0.12, wool(rgb(74, 66, 60))), fade(0.3), grime(0.5, 0.4, (84, 78, 68))], nv=48),
             Patch(bib, 24, 34, [leather(hide), crumple(0.4, 9), seam(u=0.03, twin=0.01, height=0), seam(u=0.97, twin=0.01, height=0), trim(0.014, leather(rgb(54, 38, 28)), high=True), studs([(0.07, 0.96), (0.93, 0.96)], 5, BRASS),
                                region(lambda c: (np.abs(c.u - 0.5) < 0.33) * (np.abs(c.v - 0.26) < 0.12), leather(hide * 0.85), raised(1.4)), seam(v=0.38, twin=2), grime(0.3, 0.4)], closed=False, lining=True, skirt=1.0, thick=2 * MM),
             sleeve(ease=0.017, puff=0.008, paint=[twill(grey_), crumple(1.0, 13, (0.25, 1, 1)), seam(u=0.0), patchwork(0.62, 0.60, 0.085, 0.12, leather(rgb(78, 56, 40))), grime(0, 0.4, (84, 78, 68))]),
             *scarf([linen(rgb(126, 92, 58)), crumple(0.8, 24), grime(0, 0.35)]),
             baldric(coat, 0.25, 1.00, 1.515, 0.040, 0.006, [*strap, seam(s=0.005, twin=0.01, height=0), seam(s=-0.005, twin=0.01, height=0)], lift=0.010),
             belt(coat, 1.035, 0.042, 0.010, [*strap, seam(s=0.006, twin=0.01, height=0), seam(s=-0.006, twin=0.01, height=0)]),
             buckle(coat, 1.035, 0.5, 0.045, 0.054, metal_bits(BRASS), 0.014)]
    # Scroll cases along the strap, a book at the hip.
    for k, (z, t) in enumerate(((1.20, 0.545), (1.255, 0.505), (1.31, 0.465))):
        chest.append(lump(coat, z, t, (0.026, 0.026, 0.105), [linen(rgb(176, 156, 116)) if k != 1 else leather(rgb(60, 40, 30)), region(lambda c: (np.abs(c.v - 0.5) > 0.40), steel(0.6, 0, BRASS)), seam(v=0.5, twin=2, thread=(120, 40, 34)), grime(0, 0.3)], 0.016, 0.8, turn=0.75, nu=10, nv=8))
    chest.append(lump(coat, 0.955, 0.70, (0.125, 0.048, 0.155), [leather(rgb(70, 34, 28)), trim(0.016, steel(0.5, 0.1, BRASS), high=True), emblem(ring_eye, 0.25, 0.5, 0.06, rgb(168, 134, 74), 0.8, thread=False), grime(0, 0.3)], 0.010, 0.22))
    hands = [glove([leather(rgb(96, 84, 68)), seam(v=0.5, twin=2), grime(0, 0.45, (74, 68, 60))]),
             arm_band(0.61, 0.768, 0.0145, [leather(rgb(78, 56, 40)), trim(0.010, leather(rgb(48, 34, 25)), high=True), lacing(0.0, 0.08, 0.92, 0.022, 0.024), grime(0, 0.4)], flare=0.012, edge=0.002)]
    legs = trousers([wool(rgb(72, 66, 58)), crumple(0.8, 12), seam(u=0.5, twin=3), patchwork(0.26, 0.46, 0.13, 0.13, twill(rgb(96, 88, 74))), grime(0.6, 0.4)])
    feet = boots([leather(rgb(74, 54, 40)), seam(u=0.5, twin=2.5), grime(0.8, 0.45, (92, 84, 72))], top=0.33, cuff=(0.05, 0.004, [leather(rgb(94, 70, 50)), seam(s=0.008, twin=0.01, height=0), grime(0.2, 0.35)]))
    head = [cap([leather(rgb(80, 58, 41)), *[seam(u=k / 4, twin=3) for k in range(4)], grime(0, 0.4)], low=0.18, ease=0.012, back=0.55),
            head_ring([leather(rgb(48, 34, 26)), seam(s=0.005, twin=0.01, height=0), seam(s=-0.005, twin=0.01, height=0), grime(0, 0.3)], 0.36, 0.032, 0.013, 0.42)]
    for sign in (1, -1):
        head.append(lens(sign, [steel(0.6, 0.05, BRASS, 0.3), region(lambda c: c.v > 0.62, lambda c: setattr(c, "color", mix(rgb(40, 58, 60), rgb(120, 146, 140), 0.5 + 0.5 * np.cos(TAU * c.u + 1))), lambda c: setattr(c, "smooth", c.smooth * 0 + 0.93))]))
    return {"VaultHead": head, "VaultChest": chest, "VaultHands": hands, "VaultLegs": legs, "VaultFeet": feet}


def lens(sign, paint, elevation=0.40, turn=0.36, radius=0.023, deep=0.020, ease=0.014):
    """A round glass of the goggles pushed up on the brow."""
    t = np.pi + sign * turn
    d = np.array([np.sin(t) * np.cos(elevation), np.cos(t) * np.cos(elevation), np.sin(elevation)])
    base = SKULL + d * (ray(SKULL_HULL, SKULL, d[None])[0] + ease)
    side = unit(np.cross(d, (0, 0, 1.0)))
    up = np.cross(side, d)

    def place(u, v):
        r = radius * np.interp(v, [0, 0.12, 0.45, 0.56, 0.62, 1], [1.08, 1.0, 1.0, 0.92, 0.80, 0.02])
        h = deep * np.interp(v, [0, 0.12, 0.45, 0.56, 0.62, 1], [-0.4, 0.2, 1.0, 1.02, 0.80, 0.98])
        a = TAU * u
        return base + side * (r * np.cos(a))[..., None] + up * (r * np.sin(a))[..., None] + d * h[..., None]
    return Patch(place, 16, 6, paint, rows=[0, 0.12, 0.45, 0.56, 0.62, 0.8, 1], hem=(False, False), bone="Head", inward=tuple(base - d * 0.05))


@clothes
def Distiller():
    """The thrown-out apprentice: rolled ochre shirt, a long scorched apron, vials across the chest, a brass-eyed hood pushed back."""
    shirt, apron = rgb(122, 102, 68), rgb(84, 62, 44)
    body_ = Coat(hem=0.70, ease=0.018, flare=0.055, pleats=10, pleat=0.014)
    strap = [leather(rgb(54, 37, 26)), grime(0.1, 0.35)]
    burn = lambda c: c.__setattr__("color", mix(c.color, c.color * np.array([0.30, 0.26, 0.24]), step(0.55, 1.1, fbm(c.P, 8, 4, 90.0) + 0.15)))

    def front(u, v):
        t = np.pi + (u - 0.5) * (2.35 - 1.05 * step(0.60, 0.80, v))
        return body_.on(0.43 + (1.42 - 0.43) * v, t, 0.008 + 0.002 * round_edge(u, 0.05) + 0.010 * step(0.45, 0.0, v))
    chest = [body_.patch([linen(shirt), crumple(1.0, 11), seam(u=0.25), seam(u=0.75), trim(0.014, linen(shirt * 0.8)), grime(0.4, 0.4)], nv=42),
             Patch(front, 28, 42, [leather(apron), crumple(0.6, 8), burn, seam(u=0.02, twin=0.01, height=0), seam(u=0.98, twin=0.01, height=0), trim(0.018, leather(rgb(58, 40, 29)), high=True), studs([(0.06, 0.965), (0.94, 0.965)], 5.5, BRASS),
                                   emblem(flask, 0.5, 0.84, 0.15, rgb(50, 34, 25), thread=False, lift=-0.5), patchwork(0.7, 0.24, 0.12, 0.10, leather(rgb(116, 84, 56))), grime(0.4, 0.45)], closed=False, lining=True, skirt=1.0, thick=2 * MM),
             sleeve(ease=0.018, puff=0.014, folds=0.006, paint=[linen(shirt), crumple(1.1, 13, (0.25, 1, 1)), seam(u=0.0), burn, grime(0, 0.45)]),
             collar([linen(shirt * 0.95), crumple(0.5, 20), grime(0, 0.35)], ease=0.010, high=1.571),
             baldric(body_, 0.75, 1.02, 1.515, 0.052, 0.006, [*strap, seam(s=0.006, twin=0.01, height=0), seam(s=-0.006, twin=0.01, height=0)], lift=0.011),
             belt(body_, 1.03, 0.044, 0.010, [*strap, seam(s=0.006, twin=0.01, height=0), seam(s=-0.006, twin=0.01, height=0)]),
             buckle(body_, 1.03, 0.5, 0.046, 0.056, metal_bits(BRASS), 0.016)]
    for k, (z, t, color) in enumerate(((1.175, 0.565, (38, 62, 40)), (1.225, 0.530, (84, 36, 24)), (1.275, 0.495, (40, 54, 66)), (1.325, 0.460, (92, 76, 32)))):
        glass = lambda c, color=color: (setattr(c, "color", rgb(*color) * (0.55 + 0.6 * c.v[..., None])), setattr(c, "smooth", c.smooth * 0 + 0.90))
        chest.append(lump(body_, z, t, (0.027, 0.027, 0.075), [glass, region(lambda c: c.v > 0.78, sack(rgb(120, 88, 54))), region(band(0.02, 0.034), leather(rgb(54, 37, 26)))], 0.017, 0.8, nu=10, nv=8, density=1.2))
    chest += [lump(body_, 0.96, 0.31, (0.115, 0.060, 0.120), [leather(rgb(84, 58, 38)), seam(v=0.66, twin=2), studs([(0.25, 0.60)], 6, BRASS), grime(0, 0.35)], 0.010, 0.4),
              lump(body_, 0.965, 0.71, (0.075, 0.060, 0.105), [steel(0.6, 0.0, BRASS), seam(v=0.75, twin=3, thread=(90, 70, 40)), grime(0, 0.3)], 0.012, 0.8)]
    hands = [glove([leather(rgb(72, 50, 36)), seam(v=0.5, twin=2), burn, grime(0, 0.45)]),
             arm_band(0.545, 0.768, 0.0145, [leather(rgb(86, 60, 42)), crumple(0.6, 18), trim(0.014, leather(rgb(52, 37, 27)), high=False), burn, grime(0, 0.4)], flare=0.016, nv=12, edge=0.002),
             arm_band(0.735, 0.757, 0.0175, strap, edge=0.003)]
    legs = trousers([wool(rgb(74, 66, 52)), crumple(0.9, 12), seam(u=0.5, twin=3), burn, grime(0.6, 0.45)], baggy=0.008)
    feet = [*boots([leather(rgb(66, 46, 33)), seam(u=0.5, twin=2.5), burn, grime(0.8, 0.4)], top=0.30), leg_band(0.155, 0.180, 0.0165, strap, edge=0.003), leg_band(0.235, 0.260, 0.0170, strap, edge=0.003)]
    head = [cap([linen(rgb(120, 92, 54)), crumple(1.4, 16), burn, grime(0, 0.45)], low=0.26, ease=0.013, back=0.62, slouch=0.006),
            head_ring([linen(rgb(96, 50, 36)), crumple(1.0, 26), grime(0, 0.4)], 0.30, 0.046, 0.013, 0.55), head_ring(strap, 0.36, 0.020, 0.019, 0.50)]
    for sign in (1, -1):
        head.append(lens(sign, [steel(0.6, 0.05, BRASS, 0.3), region(lambda c: c.v > 0.62, lambda c: setattr(c, "color", mix(rgb(70, 48, 20), rgb(186, 140, 62), 0.5 + 0.5 * np.cos(TAU * c.u + 1))), lambda c: setattr(c, "smooth", c.smooth * 0 + 0.93))], radius=0.026, deep=0.024, ease=0.020))
    return {"DistillerHead": head, "DistillerChest": chest, "DistillerHands": hands, "DistillerLegs": legs, "DistillerFeet": feet}


@clothes
def Fumer():
    """The fumer: a waxed black-green coat shut to the throat, a caped shoulder, a hood with a cloth filter, acid stains."""
    wax, dark = rgb(56, 62, 46), rgb(36, 32, 28)
    acid = lambda c: c.__setattr__("color", mix(c.color, rgb(112, 108, 70), 0.40 * step(0.8, 1.35, fbm(c.P, 22, 4, 120.0) + 0.1)))
    coat = Coat(hem=0.34, ease=0.022, flare=0.12, pleats=7, pleat=0.014, blouse=0.006, slit=(0.5,))
    cloth_ = [leather(wax, 0.42, worn=0.35), crumple(0.9, 9)]
    strap = [leather(dark), grime(0.1, 0.3)]

    def flap(u, v):
        t = np.pi + 0.30 - 0.52 * (1 - u) + 0.03 * v
        return coat.on(0.62 + (1.49 - 0.62) * v, t, 0.004 + 0.002 * round_edge(u, 0.08))
    chest = [coat.patch([*cloth_, seam(u=0.25), seam(u=0.75), seam(u=0.0, twin=5), trim(0.026, leather(dark, 0.35)), acid, grime(0.6, 0.3)], nv=52),
             Patch(flap, 10, 36, [*cloth_, seam(u=0.95, twin=0.01, height=0), seam(u=0.05, twin=0.01, height=0), studs([(0.86, k / 9 + 0.05) for k in range(9)], 6.5, BRONZE, 0.7), acid, grime(0.3, 0.3)], closed=False, lining=True, skirt=1.0, thick=2 * MM),
             sleeve(ease=0.019, puff=0.008, paint=[*cloth_, seam(u=0.0), acid, grime(0, 0.35)]),
             mantle([*cloth_, seam(u=0.0), trim(0.018, leather(dark, 0.35)), acid, grime(0, 0.35)], low=0.10, ease=0.036, flare=0.022),
             collar([leather(dark, 0.36), seam(v=0.5, twin=3), grime(0, 0.3)], ease=0.016, high=1.600, lean=0.018),
             belt(coat, 1.03, 0.055, 0.008, [*strap, seam(s=0.007, twin=0.01, height=0), seam(s=-0.007, twin=0.01, height=0)]),
             buckle(coat, 1.03, 0.5, 0.055, 0.068, metal_bits(BRONZE), 0.012)]
    for t in (0.36, 0.415, 0.60, 0.655):
        chest.append(lump(coat, 0.975, t, (0.052, 0.036, 0.082), [leather(rgb(64, 48, 34)), seam(v=0.66, twin=2), studs([(0.25, 0.60)], 4.5, BRONZE), grime(0, 0.3)], 0.006, 0.35, nu=12, nv=8))
    hands = [glove([leather(rgb(44, 40, 34), 0.40), seam(v=0.5, twin=2), acid, grime(0, 0.35)]),
             arm_band(0.52, 0.768, 0.0150, [leather(rgb(48, 44, 36), 0.40), crumple(0.8, 15), trim(0.016, leather(dark)), acid, grime(0, 0.35)], flare=0.022, nv=12, edge=0.002), arm_band(0.725, 0.750, 0.0180, strap, edge=0.003)]
    legs = [*trousers([leather(rgb(52, 50, 42), 0.34, worn=0.3), crumple(0.8, 12), seam(u=0.5, twin=3), acid, grime(0.6, 0.35)]), leg_band(0.70, 0.725, 0.0145, strap, edge=0.003)]
    feet = [*boots([leather(rgb(42, 38, 32), 0.38), seam(u=0.5, twin=3), acid, grime(0.8, 0.35)], top=0.42, cuff=(0.05, 0.004, [leather(dark), seam(s=0.008, twin=0.01, height=0), grime(0.2, 0.3)])),
            *[leg_band(z, z + 0.022, 0.0165, strap, edge=0.003) for z in (0.15, 0.22, 0.29)]]
    head = [hood([*cloth_, seam(u=0.5, twin=4), trim(0.020, leather(dark, 0.35)), acid, grime(0, 0.3)], ease=0.016, peak=0.022, crown=0.010, open_=1.0),
            mask([leather(rgb(50, 38, 29), 0.36), seam(v=0.9, twin=0.01, height=0), seam(u=0.5, twin=3), studs([(0.12, 0.6), (0.88, 0.6)], 4.5, BRONZE), grime(0, 0.3)], ease=0.007, top=-0.05)]
    for sign in (1, -1):
        head.append(canister(sign, [steel(0.55, 0.05, BRONZE, 0.3), region(lambda c: c.v > 0.62, sack(rgb(96, 88, 66))), seam(v=0.3, twin=2, thread=(110, 90, 60)), grime(0, 0.3)]))
    return {"FumerHead": head, "FumerChest": chest, "FumerHands": hands, "FumerLegs": legs, "FumerFeet": feet}


def canister(sign, paint, elevation=-0.62, turn=0.42):
    """A filter pot on the cheek of the mask."""
    return lens(sign, paint, elevation, turn, 0.021, 0.030, 0.010)


@clothes
def Burier():
    """The burier of the Cathedral of Repose: a bone-white alb gone grey with ash, a black scapular with the cross, a censer chain."""
    white, black, silver = rgb(164, 156, 138), rgb(34, 32, 34), rgb(168, 166, 160)
    ash = grime(0.75, 0.45, (74, 70, 68), 0.6)
    alb = Coat(hem=0.17, ease=0.020, flare=0.12, pleats=15, pleat=0.020, blouse=0.010)

    def scapular(back):
        def place(u, v):
            w = 0.34 - 0.05 * step(0.45, 0.8, v)
            t = (0 if back else np.pi) + (u - 0.5) * w / 0.165
            return alb.on(0.34 + (1.500 - 0.34) * v, t, 0.012 + 0.002 * round_edge(u, 0.05))
        sign = emblem(cross, 0.5, 0.72 if not back else 0.70, 0.26, silver * 0.95)
        return Patch(place, 16, 46, [wool(black), crumple(0.7, 9), seam(u=0.04, twin=0.01, height=0, thread=(150, 148, 142)), seam(u=0.96, twin=0.01, height=0, thread=(150, 148, 142)), region(band(0, 0.045), linen(silver * 0.8)), sign, emblem(cross, 0.5, 0.13, 0.12, silver * 0.9, worn=0.6), fade(0.2, (110, 108, 106)), grime(0.5, 0.35, (84, 80, 76), 0.6)],
                     closed=False, lining=True, skirt=1.0, thick=2 * MM)
    chest = [alb.patch([linen(white), crumple(1.0, 9), seam(u=0.25), seam(u=0.75), trim(0.02, linen(white * 0.85)), ash], nv=56), scapular(False), scapular(True),
             sleeve(ease=0.012, puff=0.0, cuff=0.010, paint=[linen(white), crumple(1.1, 12, (0.25, 1, 1)), seam(u=0.0), region(band(-0.045, 0), wool(black)), seam(s=-0.047, twin=0.01, height=0, thread=(150, 148, 142)), grime(0, 0.4, (74, 70, 68))]),
             mantle([wool(black), crumple(0.6, 10), trim(0.012, linen(silver * 0.8)), seam(u=0.0), fade(0.2, (110, 108, 106)), grime(0, 0.3, (84, 80, 76))], low=0.12, ease=0.044, flare=0.018),
             collar([wool(black), trim(0.007, linen(silver * 0.85), low=False, high=True), grime(0, 0.25)], ease=0.014, high=1.585),
             belt(alb, 1.045, 0.030, 0.012, [linen(rgb(128, 116, 92)), winding(0.010, 0.0, lift=0.7), grime(0, 0.35)]),
             lump(alb, 0.955, 0.36, (0.062, 0.062, 0.075), [steel(0.6, 0.05, (0.9, 0.86, 0.78)), region(lambda c: (np.abs(c.v - 0.62) < 0.10) * (np.cos(TAU * c.u * 8) > 0.2), lambda c: setattr(c, "color", c.color * 0 + rgb(20, 16, 14))), seam(v=0.45, twin=3, thread=(80, 76, 70)), grime(0, 0.3)], 0.014, 0.9),
             lump(alb, 1.005, 0.36, (0.010, 0.010, 0.055), [mail(0.006), grime(0, 0.2)], 0.030, 1.0, nu=8, nv=6)]
    hands = [glove([leather(rgb(40, 37, 37), 0.32), seam(v=0.5, twin=2), grime(0, 0.4, (84, 80, 76))]),
             arm_band(0.660, 0.768, 0.0150, [wool(black), trim(0.009, linen(silver * 0.8), high=True), emblem(cross, 0.5, 0.5, 0.070, silver * 0.9), grime(0, 0.35, (84, 80, 76))], flare=0.010, edge=0.002)]
    legs = trousers([wool(rgb(58, 54, 52)), crumple(0.8, 12), seam(u=0.5, twin=3), ash])
    feet = [*boots([leather(rgb(46, 40, 38), 0.30), seam(u=0.5, twin=2.5), grime(0.9, 0.4, (84, 78, 74))], top=0.28), leg_band(0.15, 0.175, 0.0165, [leather(rgb(34, 29, 27)), grime(0, 0.3)], edge=0.003), leg_band(0.225, 0.25, 0.017, [leather(rgb(34, 29, 27)), grime(0, 0.3)], edge=0.003)]
    head = [hood([wool(black), crumple(0.7, 12), seam(u=0.5, twin=4), trim(0.018, linen(silver * 0.8)), fade(0.2, (110, 108, 106)), grime(0, 0.3, (84, 80, 76))], ease=0.015, peak=0.045, crown=0.012, open_=1.02),
            head_ring([linen(white), crumple(0.8, 26), grime(0, 0.35)], 0.22, 0.040, 0.007, 0.5)]
    return {"BurierHead": head, "BurierChest": chest, "BurierHands": hands, "BurierLegs": legs, "BurierFeet": feet}


@clothes
def Penitent():
    """The penitent: a mail shirt to mid-thigh under a torn ash tabard, mail coif, the cross on the heart, iron cuffs as worn by those who atone."""
    ash_, black = rgb(122, 114, 104), rgb(38, 34, 34)
    strap = [leather(rgb(52, 38, 29)), grime(0.1, 0.35)]
    rings = [mail(0.0095), grime(0.2, 0.25)]
    pad = Coat(hem=0.58, ease=0.018, flare=0.060, pleats=0, blouse=0.0)
    hauberk = Coat(under=pad, hem=0.68, ease=0.025, flare=0.060, pleats=8, pleat=0.006, blouse=0.008, top=1.548)
    plate = [steel(0.42, 0.28), trim(0.006, steel(0.8, 0.0), high=True, lift=0.6, thread=(110, 106, 100)), grime(0.3, 0.3)]

    def tabard(back):
        def place(u, v):
            t = (0 if back else np.pi) + (u - 0.5) * (0.37 - 0.05 * step(0.5, 0.9, v)) / 0.17
            torn = 0.05 * (0.5 + 0.5 * noise(np.stack([u, u * 0, u * 0], -1), 7.0, 11.0 + back)) * (1 - v)
            return hauberk.on(0.47 + torn + (1.505 - 0.47 - torn) * v, t, 0.007 + 0.002 * round_edge(u, 0.05))
        return Patch(place, 18, 42, [sack(ash_), crumple(1.0, 9), seam(u=0.04, twin=0.01, height=0), seam(u=0.96, twin=0.01, height=0), emblem(cross, 0.5, 0.735, 0.30, rgb(104, 30, 26), worn=0.55), patchwork(0.72, 0.30, 0.10, 0.12, wool(rgb(84, 76, 70))), fade(0.25), grime(0.7, 0.45, (66, 58, 50), 0.75)],
                     closed=False, lining=True, skirt=1.0, thick=2 * MM)
    chest = [pad.patch([linen(rgb(92, 80, 62)), quilt(0.045, 2.4), grime(0.5, 0.4)], nv=34), hauberk.patch(rings, nv=40, density=1.15), tabard(False), tabard(True),
             sleeve(ease=0.018, puff=0.004, x1=0.735, paint=[mail(0.0095), grime(0, 0.25)], folds=0.003),
             collar([mail(0.0085), grime(0, 0.2)], ease=0.013, high=1.578),
             belt(hauberk, 1.03, 0.052, 0.013, [*strap, seam(s=0.007, twin=0.01, height=0), seam(s=-0.007, twin=0.01, height=0), studs((0.06, 0.06), 3.6)]), buckle(hauberk, 1.03, 0.5, 0.054, 0.066, metal_bits(), 0.017),
             *spaulder(plate, 3, 0.130, 0.270, 0.030),
             lump(hauberk, 0.965, 0.69, (0.105, 0.050, 0.110), [leather(rgb(74, 52, 37)), seam(v=0.66, twin=2), emblem(cross, 0.25, 0.42, 0.05, rgb(150, 146, 138), 0.8, thread=False), grime(0, 0.35)], 0.012, 0.4)]
    hands = [glove([leather(rgb(62, 46, 35)), grime(0, 0.4)]), arm_band(0.590, 0.768, 0.0160, [*plate, seam(u=0.0, twin=4, height=0.8, thread=(60, 58, 55)), emblem(cross, 0.5, 0.5, 0.085, rgb(52, 50, 48), 0.6, thread=False, lift=-0.5)], flare=0.012, nv=10),
             arm_band(0.640, 0.662, 0.022, strap, edge=0.003)]
    legs = [*trousers([wool(rgb(60, 54, 50)), crumple(0.7, 12), seam(u=0.5, twin=3), grime(0.6, 0.4)]),
            leg_band(0.47, 0.80, 0.0155, [mail(0.0095), trim(0.014, leather(rgb(50, 36, 28)), high=True), grime(0.3, 0.25)], arc=(-0.08, 0.60), nv=16, nu=20, lining=True), knee(plate, 0.022)]
    feet = [*boots([leather(rgb(56, 42, 33)), seam(u=0.5, twin=2.5), grime(0.85, 0.4)], top=0.39), leg_band(0.15, 0.455, 0.0235, plate, arc=(0.0, 0.50), nv=12, ridge=0.006, bone="calf_l", lining=True),
            leg_band(0.21, 0.232, 0.0180, strap, edge=0.003), leg_band(0.36, 0.382, 0.0195, strap, edge=0.003)]
    head = [hood([mail(0.0090), trim(0.012, leather(rgb(58, 42, 32))), grime(0, 0.2)], ease=0.012, peak=0.0, open_=0.86, rim=0.004, tilt=0.05),
            head_ring([*strap, studs([(k / 20, 0.5) for k in range(20)], 3.2)], 0.30, 0.026, 0.016, 0.35),
            mantle([mail(0.0095), trim(0.010, mail(0.007, BRASS)), grime(0, 0.25)], low=0.35, ease=0.036, flare=0.012, high=1.10, nv=10)]
    return {"PenitentHead": head, "PenitentChest": chest, "PenitentHands": hands, "PenitentLegs": legs, "PenitentFeet": feet}


@clothes
def Deadwood():
    """The hunter of the dead forest: a moss-grey hooded cape with a leafed edge over a suede jerkin, quiver strap, wrapped shins."""
    moss, suede = rgb(74, 78, 58), rgb(104, 82, 54)
    strap = [leather(rgb(56, 40, 27)), grime(0.1, 0.35)]
    tunic = Coat(hem=0.68, ease=0.018, flare=0.060, pleats=11, pleat=0.014)
    jerkin = Coat(under=tunic, hem=0.86, top=1.548, ease=0.026, flare=0.050, pleats=0, blouse=0.006, slit=(0.5,))
    cape = [wool(moss), crumple(0.8, 10), fade(0.3, (128, 126, 104)), grime(0.1, 0.4)]
    chest = [tunic.patch([linen(rgb(94, 90, 66)), crumple(1.0, 11), trim(0.016, linen(rgb(66, 62, 46))), grime(0.45, 0.45)], nv=42),
             jerkin.patch([leather(suede, 0.18), crumple(0.6, 10), seam(u=0.25), seam(u=0.75), seam(u=0.0), lacing(0.5, 0.30, 0.86, 0.032, 0.032), trim(0.016, leather(rgb(64, 47, 32))), region(lambda c: np.abs(c.v - 0.62) * c.L < 0.004 + 0.0 * c.u, leather(rgb(64, 47, 32)), raised(0.8)), grime(0.1, 0.4)], nv=30, density=1.1),
             sleeve(ease=0.017, puff=0.008, paint=[linen(rgb(94, 90, 66)), crumple(1.0, 13, (0.25, 1, 1)), seam(u=0.0), patchwork(0.55, 0.62, 0.08, 0.11, leather(suede * 0.9, 0.2)), grime(0, 0.45)]),
             mantle([*cape, seam(u=0.5, twin=3), trim(0.010, leather(rgb(64, 47, 32)))], low=-0.02, ease=0.036, flare=0.030, points=13, nu=104, nv=12),
             *scarf([wool(moss * 0.92), crumple(0.9, 22), grime(0, 0.35)], rolls=2, low=1.500, thick=0.017),
             baldric(jerkin, 0.75, 1.00, 1.50, 0.038, 0.006, [*strap, seam(s=0.005, twin=0.01, height=0), seam(s=-0.005, twin=0.01, height=0)], lift=0.002),
             belt(jerkin, 1.025, 0.048, 0.007, [*strap, seam(s=0.006, twin=0.01, height=0), seam(s=-0.006, twin=0.01, height=0)]), buckle(jerkin, 1.025, 0.5, 0.050, 0.060, metal_bits(BRONZE), 0.011),
             lump(jerkin, 0.955, 0.335, (0.105, 0.050, 0.120), [fur(rgb(112, 92, 66)), region(lambda c: c.v > 0.62, leather(rgb(74, 54, 36))), studs([(0.25, 0.60)], 5, BRONZE), grime(0, 0.3)], 0.006, 0.45),
             lump(jerkin, 0.965, 0.66, (0.038, 0.030, 0.19), [leather(rgb(60, 43, 30)), region(lambda c: c.v > 0.62, linen(rgb(170, 154, 122))), seam(v=0.62, twin=3), grime(0, 0.35)], 0.006, 0.5, turn=0.15)]
    for k, t in enumerate((0.44, 0.475, 0.51, 0.545)):
        chest.append(lump(jerkin, 1.355 - 0.01 * (k % 2), t, (0.012, 0.011, 0.042), [lambda c: (setattr(c, "color", mix(rgb(120, 100, 72), rgb(206, 192, 158), c.v)), setattr(c, "smooth", c.smooth * 0 + 0.45)), grime(0, 0.3)], 0.014, 1.0, nu=8, nv=6, tilt=0.1))
    hands = [glove([leather(rgb(82, 62, 42), 0.22), seam(v=0.5, twin=2), grime(0, 0.45)], fingers=False),
             arm_band(0.545, 0.765, 0.0145, [leather(rgb(78, 57, 38), 0.24), trim(0.010, leather(rgb(52, 38, 27)), high=True), lacing(0.72, 0.06, 0.94, 0.026, 0.026), emblem(antlers, 0.35, 0.5, 0.085, rgb(44, 31, 22), thread=False, lift=-0.6), grime(0, 0.4)], flare=0.008, nv=10, edge=0.002)]
    legs = [*trousers([leather(rgb(84, 68, 46), 0.15), crumple(0.9, 12), seam(u=0.5, twin=4, thread=(120, 100, 66)), patchwork(0.26, 0.47, 0.11, 0.15, leather(rgb(66, 50, 34))), grime(0.6, 0.45)], baggy=0.006)]
    feet = [*boots([leather(rgb(72, 54, 37), 0.2), seam(u=0.5, twin=2.5), grime(0.9, 0.45)], top=0.24), leg_band(0.17, 0.43, 0.0165, [linen(rgb(110, 102, 78)), winding(0.042, 1.0), grime(0.7, 0.45)], nv=14, edge=0.002),
            leg_band(0.215, 0.232, 0.021, strap, edge=0.003), leg_band(0.375, 0.392, 0.021, strap, edge=0.003)]
    head = [hood([*cape, seam(u=0.5, twin=4), trim(0.016, leather(rgb(64, 47, 32)))], ease=0.016, peak=0.060, crown=0.012, open_=1.0)]
    return {"DeadwoodHead": head, "DeadwoodChest": chest, "DeadwoodHands": hands, "DeadwoodLegs": legs, "DeadwoodFeet": feet}


@clothes
def Beastskin():
    """The beastskin: pelts with the hair out over a hide coat, a bone-toggled front, fur at every edge."""
    pelt, hide, bone = rgb(104, 82, 58), rgb(96, 68, 44), rgb(200, 186, 154)
    strap = [leather(rgb(50, 36, 26)), grime(0.1, 0.35)]
    hair = [fur(pelt), grime(0.2, 0.3)]
    coat = Coat(hem=0.70, ease=0.022, flare=0.055, pleats=0, blouse=0.008, slit=(0.5,))
    vest = Coat(under=coat, hem=0.96, top=1.548, ease=0.034, flare=0.03, pleats=0, blouse=0.006, cinch=0.012)
    ivory = lambda c: (setattr(c, "color", mix(bone * 0.6, bone, np.clip(0.6 + 0.4 * fbm(c.P, 120, 3), 0, 1))), setattr(c, "smooth", c.smooth * 0 + 0.42))
    chest = [coat.patch([leather(hide, 0.2), crumple(0.8, 9), seam(u=0.25, twin=4, thread=(150, 126, 86)), seam(u=0.75, twin=4, thread=(150, 126, 86)), region(band(0, 0.055), fur(pelt)), grime(0.4, 0.4)], nv=38),
             vest.patch([fur(pelt), region(strip(0.5, 0.055), leather(hide * 0.8)), region(strip(0.25, 0.012), leather(hide * 0.7)), region(strip(0.75, 0.012), leather(hide * 0.7)), grime(0.1, 0.3)], nv=26),
             sleeve(ease=0.018, puff=0.006, paint=[leather(hide, 0.2), crumple(1.0, 13, (0.25, 1, 1)), seam(u=0.0, twin=4), seam(u=0.5, twin=5, thread=(150, 126, 86), pitch=9), region(band(-0.045, 0), fur(pelt)), grime(0, 0.4)]),
             mantle([fur(pelt * np.array([0.86, 0.84, 0.84]), 0.28), grime(0, 0.25)], low=0.05, ease=0.050, flare=0.020, points=9, nu=90, pleat=0.008),
             collar(hair, ease=0.030, high=1.588, lean=0.02),
             belt(vest, 1.035, 0.070, 0.006, [*strap, seam(s=0.010, twin=2, height=0.4), seam(s=-0.010, twin=2, height=0.4)]),
             lump(vest, 1.035, 0.5, (0.075, 0.022, 0.062), [ivory, emblem(antlers, 0.25, 0.5, 0.045, rgb(58, 42, 30), thread=False, lift=-0.5), grime(0, 0.35)], 0.008, 0.7),
             lump(vest, 0.965, 0.32, (0.110, 0.055, 0.125), [leather(rgb(78, 55, 37), 0.2), region(lambda c: c.v > 0.60, fur(pelt)), grime(0, 0.3)], 0.004, 0.5)]
    for z in (1.12, 1.19, 1.26, 1.33):
        chest.append(lump(vest, z, 0.5, (0.075, 0.015, 0.016), [ivory, seam(u=0.5, twin=3, thread=(60, 44, 30)), grime(0, 0.35)], 0.006, 0.9, nu=10, nv=8))
    hands = [glove([leather(rgb(80, 57, 38), 0.2), seam(v=0.5, twin=2, thread=(150, 126, 86)), grime(0, 0.45)], fingers=False), arm_band(0.555, 0.765, 0.0160, hair, flare=0.010, nv=10, edge=0.006),
             arm_band(0.600, 0.618, 0.0250, strap, edge=0.003), arm_band(0.690, 0.708, 0.0230, strap, edge=0.003)]
    legs = [*trousers([leather(rgb(84, 60, 40), 0.18), crumple(0.9, 12), seam(u=0.5, twin=5, thread=(150, 126, 86), pitch=9), grime(0.6, 0.45)], baggy=0.006),
            leg_band(0.52, 0.80, 0.0170, [fur(pelt), trim(0.012, leather(hide * 0.7), high=True), grime(0.3, 0.35)], arc=(0.02, 0.54), nv=12, edge=0.004, lining=True)]
    feet = [*boots([leather(rgb(66, 47, 33), 0.2), seam(u=0.5, twin=3), grime(0.9, 0.45)], top=0.26), leg_band(0.17, 0.42, 0.0180, hair, nv=12, edge=0.007), *[leg_band(z, z + 0.017, 0.028, strap, edge=0.003) for z in (0.215, 0.285, 0.355)]]
    head = [cap([fur(pelt, 0.3), grime(0, 0.25)], low=0.20, ease=0.022, back=0.62, tall=0.006), head_ring([*strap, seam(v=0.5, twin=3, thread=(150, 126, 86))], 0.27, 0.030, 0.026, 0.55)]
    for sign in (1, -1):
        head += [horn(sign, [ivory, lambda c: setattr(c, "color", mix(rgb(52, 40, 30), c.color, step(0.0, 0.55, c.v + 0.12 * noise(c.P, 60)))), grime(0, 0.35)]), ear_flap(sign, hair)]
    return {"BeastskinHead": head, "BeastskinChest": chest, "BeastskinHands": hands, "BeastskinLegs": legs, "BeastskinFeet": feet}


def horn(sign, paint):
    """A short prong of a young stag, lying back along the cap."""
    base = SKULL + np.array([sign * 0.075, -0.030, 0.085])

    def place(u, v):
        a = v * 0.95
        c = base + np.stack([sign * (0.055 * np.sin(a * 1.3)), 0.055 * a ** 1.5, 0.085 * np.sin(a * 1.4)], -1)
        f = unit(np.stack([sign * np.cos(a * 1.3) * 0.0715, 0.0825 * a ** 0.5, 0.119 * np.cos(a * 1.4)], -1))
        x = unit(np.cross(f, (0, 1.0, 0.2)))
        y = np.cross(f, x)
        r = 0.0125 * (1 - v) ** 0.75 + 0.0006
        return c + x * (r * np.cos(TAU * u))[..., None] + y * (r * np.sin(TAU * u))[..., None]
    return Patch(place, 10, 9, paint, hem=(False, False), bone="Head", inward=None)


def ear_flap(sign, paint):
    def place(u, v):
        t = np.pi / 2 * sign + (u - 0.5) * (1.15 - 0.45 * v) + 0.12 * sign
        e = 0.12 - 0.95 * v
        d = np.stack([np.sin(t) * np.cos(e), np.cos(t) * np.cos(e), np.sin(e)], -1)
        return SKULL + d * (ray(NECK_HULL, SKULL, d) + 0.015 + 0.008 * v)[..., None]
    return Patch(place, 10, 8, paint, closed=False, lining=True, bone="Head", inward=tuple(SKULL), thick=5 * MM)


@clothes
def Gravedigger():
    """The grave digger: a short black-brown doublet buckled askew, a cowl and a rag over the face, coffin nails and a crowbar loop, clay to the knees."""
    dark, rag, clay = rgb(58, 46, 40), rgb(92, 84, 72), (96, 72, 50)
    strap = [leather(rgb(38, 28, 23)), grime(0.1, 0.35)]
    shirt = Coat(hem=0.76, ease=0.018, flare=0.045, pleats=11, pleat=0.012)
    doublet = Coat(under=shirt, hem=0.86, top=1.548, ease=0.025, flare=0.045, pleats=0, blouse=0.005, cinch=0.006)
    earth = grime(0.95, 0.4, clay, 0.62)

    def flap(u, v):
        t = np.pi + 0.55 - 1.15 * (1 - u) * (0.35 + 0.65 * v)
        return doublet.on(0.90 + (1.46 - 0.90) * v, t, 0.005 + 0.002 * round_edge(u, 0.05))
    chest = [shirt.patch([sack(rag), crumple(1.0, 12), trim(0.012, sack(rag * 0.8)), earth], nv=40),
             doublet.patch([leather(dark, 0.26), crumple(0.7, 10), seam(u=0.25), seam(u=0.75), seam(u=0.0), trim(0.014, leather(rgb(36, 27, 22))), grime(0.3, 0.45, clay)], nv=30, density=1.1),
             Patch(flap, 14, 26, [leather(dark * 0.88, 0.26), crumple(0.6, 11), seam(u=0.96, twin=0.01, height=0), seam(u=0.04, twin=0.01, height=0), trim(0.008, leather(rgb(36, 27, 22)), high=True), grime(0.1, 0.45, clay)], closed=False, lining=True, skirt=1.0, thick=2 * MM),
             sleeve(ease=0.016, puff=0.006, paint=[sack(rag), crumple(1.0, 13, (0.25, 1, 1)), seam(u=0.0), patchwork(0.4, 0.35, 0.09, 0.11, wool(rgb(60, 50, 44))), grime(0, 0.55, clay)]),
             mantle([wool(rgb(50, 44, 42)), crumple(1.0, 13), trim(0.010, wool(rgb(36, 32, 31))), seam(u=0.0), grime(0, 0.45, clay)], low=0.22, ease=0.034, flare=0.016),
             baldric(doublet, 0.25, 0.99, 1.49, 0.036, 0.006, [*strap, seam(s=0.005, twin=0.01, height=0), seam(s=-0.005, twin=0.01, height=0), studs((0.05, 0.05), 3.4)], lift=0.008),
             belt(doublet, 1.03, 0.040, 0.009, strap), belt(doublet, 0.985, 0.032, 0.012, strap, tilt=0.030), buckle(doublet, 1.03, 0.5, 0.040, 0.050, metal_bits(BRONZE), 0.013),
             lump(doublet, 0.945, 0.34, (0.115, 0.055, 0.115), [sack(rgb(104, 88, 62)), crumple(1.0, 22), seam(v=0.72, twin=3), grime(0, 0.45, clay)], 0.010, 0.75),
             lump(doublet, 0.95, 0.67, (0.080, 0.042, 0.100), [leather(rgb(62, 44, 32)), seam(v=0.66, twin=2), studs([(0.25, 0.6)], 5, BRONZE), grime(0, 0.4)], 0.010, 0.4)]
    for k, (z, t) in enumerate(((1.10, 0.62), (1.18, 0.605), (1.26, 0.595))):
        chest += [lump(doublet, z, t - 0.055, (0.085, 0.008, 0.016), strap, 0.006, 0.35, nu=10, nv=6), buckle(doublet, z, t - 0.045, 0.024, 0.026, metal_bits(BRONZE), 0.013)]
    hands = [glove([leather(rgb(52, 40, 33), 0.28), seam(v=0.5, twin=2), grime(0, 0.5, clay)], fingers=False), arm_band(0.560, 0.768, 0.0135, [linen(rag), winding(0.036, 1.0), grime(0, 0.55, clay)], nv=12), arm_band(0.60, 0.617, 0.0175, strap, edge=0.003), arm_band(0.735, 0.752, 0.0175, strap, edge=0.003)]
    legs = [*trousers([wool(rgb(62, 54, 47)), crumple(0.9, 12), seam(u=0.5, twin=3), patchwork(0.26, 0.47, 0.13, 0.15, leather(rgb(56, 42, 33))), earth], baggy=0.006), leg_band(0.70, 0.722, 0.0165, strap, edge=0.003)]
    feet = [*boots([leather(rgb(52, 40, 32), 0.24), seam(u=0.5, twin=2.5), earth], top=0.37, wrinkle=0.006), *[leg_band(z, z + 0.020, 0.0165, strap, edge=0.003) for z in (0.150, 0.225, 0.300)]]
    head = [hood([wool(rgb(50, 44, 42)), crumple(0.9, 14), seam(u=0.5, twin=4), trim(0.014, wool(rgb(36, 32, 31))), fade(0.2, (112, 102, 92)), grime(0, 0.4, clay)], ease=0.014, peak=0.030, crown=0.006, open_=1.0),
            mask([sack(rag * 0.9), crumple(1.2, 26), seam(v=0.95, twin=0.01, height=0), grime(0, 0.45, clay)], ease=0.006, top=-0.02)]
    return {"GravediggerHead": head, "GravediggerChest": chest, "GravediggerHands": hands, "GravediggerLegs": legs, "GravediggerFeet": feet}


@clothes
def Shroud():
    """Clothes of stolen shrouds: burial linen wound over the whole body, a dead man's red sash, grave silver on a cord."""
    cloth_, old, red = rgb(158, 146, 118), rgb(124, 112, 88), rgb(96, 32, 30)
    stain = grime(0.5, 0.45, (88, 70, 46), 0.55)
    dirty = lambda c: c.__setattr__("color", mix(c.color, c.color * np.array([0.62, 0.50, 0.38]), 0.7 * step(0.5, 1.2, fbm(c.P, 7, 4, 77.0) + 0.1)))
    under_ = Coat(hem=0.66, ease=0.018, flare=0.065, pleats=9, pleat=0.014, blouse=0.004)
    wound = Coat(under=under_, hem=0.90, top=1.548, ease=0.025, flare=0.03, pleats=0, blouse=0.004, cinch=0.004)
    strap = [leather(rgb(46, 34, 27)), grime(0.1, 0.35)]
    chest = [under_.patch([linen(old), crumple(1.1, 11), dirty, stain], nv=42),
             wound.patch([linen(cloth_), winding(0.062, 1.0, lift=1.8), crumple(0.5, 16), dirty, grime(0.1, 0.4, (88, 70, 46))], nv=34, density=1.15),
             sleeve(ease=0.016, puff=0.002, folds=0.002, paint=[linen(cloth_), winding(0.045, 1.0, lift=1.6), crumple(0.4, 18), dirty, grime(0, 0.45, (88, 70, 46))]),
             *scarf([linen(red), crumple(1.0, 22), fade(0.3, (140, 90, 80)), grime(0, 0.35)], rolls=3, low=1.488),
             belt(wound, 1.035, 0.095, 0.008, [linen(red), crumple(1.2, 20, (0.6, 0.6, 2.4)), seam(s=0.03, twin=0.01, height=0.6), fade(0.3, (140, 90, 80)), grime(0, 0.35)]),
             belt(wound, 1.035, 0.024, 0.014, strap), buckle(wound, 1.035, 0.5, 0.034, 0.036, metal_bits(BRONZE), 0.017),
             baldric(wound, 0.75, 1.02, 1.50, 0.044, 0.005, [linen(old * 0.8), crumple(0.8, 24), dirty, grime(0, 0.4)], lift=0.002),
             lump(wound, 0.955, 0.33, (0.095, 0.050, 0.105), [leather(rgb(66, 47, 34)), seam(v=0.66, twin=2), grime(0, 0.4)], 0.010, 0.5)]
    def tail(u, v):
        t = np.pi - 0.62 + (u - 0.5) * 0.42 + 0.05 * np.sin(6 * v)
        return under_.on(0.70 + 0.30 * v + 0.035 * (1 - v) * u, t, 0.016 + 0.004 * np.sin(u * 9 + 2 * v))
    chest.append(Patch(tail, 8, 16, [linen(red), crumple(1.0, 16), trim(0.012, linen(red * 0.7)), fade(0.3, (140, 90, 80)), grime(0.2, 0.4)], closed=False, lining=True, skirt=1.0, thick=2 * MM))
    for k, t in enumerate((0.445, 0.472, 0.5, 0.528, 0.555)):
        z = 1.375 - 0.03 * np.sin(np.pi * (k + 0.5) / 5)
        chest.append(lump(wound, z, t, (0.020, 0.008, 0.026), [steel(0.7, 0.0, (0.95, 0.94, 0.9), 0.4), grime(0, 0.35)], 0.004, 0.9, nu=10, nv=6))
    hands = [glove([linen(cloth_), crumple(1.0, 45), dirty, grime(0, 0.5, (88, 70, 46))], fingers=False), arm_band(0.52, 0.772, 0.0135, [linen(cloth_), winding(0.030, 1.0), dirty, grime(0, 0.45, (88, 70, 46))], nv=14), arm_band(0.655, 0.675, 0.0180, [linen(red), crumple(1, 40), grime(0, 0.35)], edge=0.004)]
    legs = [*trousers([linen(old), crumple(1.1, 11), seam(u=0.5, twin=3), dirty, stain], baggy=0.016, folds=0.007), leg_band(0.62, 0.70, 0.0200, [linen(cloth_), winding(0.028, 1.0), dirty, stain], nv=6, edge=0.002)]
    feet = [*boots([leather(rgb(58, 44, 34), 0.2), seam(u=0.5, twin=2.5), stain], top=0.20), leg_band(0.10, 0.45, 0.0155, [linen(cloth_), winding(0.042, 1.0, lift=1.7), dirty, stain], nv=20, edge=0.001), leg_band(0.27, 0.288, 0.0195, [linen(red), crumple(1, 40), grime(0.2, 0.35)], edge=0.004)]
    head = [hood([linen(cloth_), winding(0.05, 1.0, lift=1.7, level=True), crumple(0.6, 18), dirty, grime(0, 0.4, (88, 70, 46))], ease=0.012, peak=0.0, crown=0.0, open_=0.92, rim=0.004, tilt=0.0),
            mask([linen(red), crumple(1.3, 24), seam(v=0.95, twin=0.01, height=0), fade(0.3, (140, 90, 80)), grime(0, 0.4)], ease=0.008, top=-0.06)]
    return {"ShroudHead": head, "ShroudChest": chest, "ShroudHands": hands, "ShroudLegs": legs, "ShroudFeet": feet}


def clasp(paint, z=1.47, x=0.085, size=(0.040, 0.012, 0.040), square=0.9):
    """A brooch on each side of the throat."""
    t = np.pi - np.arctan2(x, 0.11)
    elevation = (z - CHEST) / CONE * 1.25
    return lump(CLOAKED, CHEST + elevation * CONE, t / TAU, size, paint, 0.0, square, mirror=True, bone="spine_03", tilt=0.5)


CLOAKED = Coat(ease=0.046, pleats=0, blouse=0, cinch=0, flare=0, sweep=SHOULDERS)


@clothes
def Cloaks():
    """The cloaks: a company's, a scholar's, a forester's, a mourner's and a waxed one."""
    # A cloak runs from the neck down: its drawings are turned over.
    edge = lambda *layers, w=0.02: [region(lambda c: 1 - step(w - 0.001, w, (1 - c.u) * c.W), *layers, raised(0.8)), region(band(-w, 0), *layers, raised(0.8))]
    middle = seam(u=0.0, twin=4)
    red, blue, moss, black, wax = rgb(84, 32, 28), rgb(33, 39, 56), rgb(70, 74, 54), rgb(36, 34, 36), rgb(64, 58, 42)
    gold, silver = rgb(150, 124, 74), rgb(158, 156, 150)
    mud = lambda k=0.6, **o: grime(k, 0.35, height=0.62, **o)
    soldier = [cloak([wool(red), crumple(1.4, 8), middle, *edge(leather(rgb(58, 40, 29)), w=0.018), emblem(lambda x, y: swords(x, -y), 0.0, 0.52, 0.42, rgb(150, 132, 96), worn=0.12), fade(0.3, (140, 110, 96)), mud()], hem=0.40),
               mantle([fur(rgb(82, 66, 50)), grime(0, 0.3)], low=0.42, ease=0.053, flare=0.012, high=1.02, nv=8, nu=48, weights=cloak_weights, pleat=0.006), clasp([steel(0.6, 0.0, BRASS), grime(0, 0.3)])]
    scholar = [cloak([velvet(blue), crumple(1.3, 8), middle, *edge(velvet(rgb(70, 28, 30)), w=0.034), region(lambda c: np.abs((1 - c.u) * c.W - 0.040) < 0.0022, linen(gold)), region(band(-0.044, -0.039), linen(gold)), emblem(ring_eye, 0.0, 0.50, 0.30, gold, worn=0.45), mud(0.45)], hem=0.30, pleats=13),
               mantle([velvet(rgb(70, 28, 30)), crumple(0.6, 12), trim(0.008, linen(gold)), grime(0, 0.25)], low=0.30, ease=0.053, flare=0.014, nv=8, nu=48, weights=cloak_weights), clasp([steel(0.7, 0.0, BRASS), emblem(ring_eye, 0.25, 0.5, 0.030, rgb(40, 30, 22), thread=False, worn=0), grime(0, 0.2)], size=(0.050, 0.012, 0.040))]
    forester = [cloak([wool(moss), crumple(1.5, 8), middle, patchwork(0.45, 0.75, 0.14, 0.16, wool(rgb(88, 74, 52))), patchwork(0.7, 0.45, 0.10, 0.12, leather(rgb(84, 64, 42), 0.2)), fade(0.35, (126, 124, 100)), mud(0.8)], hem=0.44, ragged=0.13, spread=0.33),
                mantle([wool(rgb(60, 62, 46)), crumple(0.9, 12), grime(0, 0.35)], low=0.12, ease=0.053, flare=0.022, points=11, nu=88, nv=8, weights=cloak_weights), clasp([leather(rgb(70, 50, 34)), grime(0, 0.3)], size=(0.050, 0.014, 0.034))]
    mourner = [cloak([wool(black), crumple(1.3, 8), middle, *edge(linen(silver * 0.75), w=0.016), emblem(lambda x, y: cross(x, -y), 0.0, 0.50, 0.46, silver * 0.9, worn=0.25), fade(0.25, (112, 110, 108)), mud(0.7, color=(92, 88, 84))], hem=0.26, pleats=13),
               mantle([wool(black), crumple(0.6, 12), trim(0.010, linen(silver * 0.75)), grime(0, 0.25, (92, 88, 84))], low=0.22, ease=0.053, flare=0.016, nv=8, nu=48, weights=cloak_weights), clasp([steel(0.7, 0.0), emblem(cross, 0.25, 0.5, 0.034, rgb(30, 28, 28), thread=False, worn=0), grime(0, 0.2)])]
    waxed = [cloak([leather(wax, 0.42, worn=0.4), crumple(1.4, 9), middle, seam(v=0.5, twin=4), *edge(leather(rgb(40, 34, 26), 0.36), w=0.024), mud(0.55)], hem=0.50, spread=0.34, pleats=9),
             mantle([leather(wax * 0.9, 0.42, worn=0.4), crumple(0.8, 11), trim(0.014, leather(rgb(40, 34, 26), 0.36)), grime(0, 0.3)], low=0.02, ease=0.053, flare=0.026, nv=10, nu=48, weights=cloak_weights), clasp([steel(0.6, 0.0, BRONZE), grime(0, 0.3)], size=(0.036, 0.012, 0.046), square=0.5)]
    return {"SoldierCloak": soldier, "ScholarCloak": scholar, "ForesterCloak": forester, "MournerCloak": mourner, "WaxedCloak": waxed}
