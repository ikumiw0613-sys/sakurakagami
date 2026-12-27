# 山の上の社: 本殿と小さな社。反りのある屋根、唐破風、朱の柱、灯りの入った格子
import sys, os; sys.path.insert(0, os.path.dirname(__file__)); from common import *
RED, WALL, ROOF, GOLD, WOOD, STONE = hexc('#CF3B28'), hexc('#F1E3CF'), hexc('#39506B'), hexc('#EBC060'), hexc('#6B3A2C'), hexc('#8E95A2')
def grid(k, P, mat, col, uv, solid=.0, **q):
    n, m = len(P), len(P[0]); k.mesh([p for r in P for p in r], [(i * m + j, i * m + j + 1, (i + 1) * m + j + 1, (i + 1) * m + j) for i in range(n - 1) for j in range(m - 1)], mat, col, uvs=[u for r in uv for u in r], solid=solid, **q)
def side(P):                                             # 面の向きを上へそろえる
    a, b, c = (np.array(P[i][j]) for i, j in ((0, 0), (0, 1), (1, 0))); return P if np.cross(b - a, c - a)[2] > 0 else [r[::-1] for r in P]
def ridge(k, pts, w=.22, h=.34, col=ROOF * .9):
    k.tube(pts, w, 'roof2', col, seg=8, flat=h / w); p = np.array(pts); k.tube(p + np.array([0, 0, h * .9]), w * .5, 'gold', GOLD, seg=8)
def irimoya(k, c, hx, hy, z0, z1, z2, inx, iny, up=.7, ov=0):
    """入母屋: 下の四方の屋根と、上の切妻。hx,hy=軒の半幅 inx,iny=上段の半幅"""
    cx, cy = c; n, m = 25, 9; f = lambda t: t * .55 + .45 * t ** 2.4
    for s in range(4):
        P, U = [], []
        for j in range(m):
            t = j / (m - 1); ax, ay = lerp(hx, inx, t), lerp(hy, iny, t); row, ur = [], []
            for i in range(n):
                e = i / (n - 1) * 2 - 1; x, y = ((e * ax, -ay), (ax, e * ay), (-e * ax, ay), (-ax, -e * ay))[s]
                row.append((cx + x, cy + y, z0 + (z1 - z0) * f(t) + up * abs(e) ** 3.4 * (1 - t) ** 1.3)); ur.append(((x if s % 2 == 0 else y), t * math.hypot(hx - inx, z1 - z0)))
            P.append(row); U.append(ur)
        o = side(P); U = U if o is P else [r[::-1] for r in U]; grid(k, o, 'roof', ROOF, U, solid=.16, var=.12)
        ed = [np.array(p) - np.array([0, 0, .20]) for p in P[0]]; k.tube(ed, .13, 'paint', RED * .9, seg=6); k.tube([e + np.array([0, 0, .13]) for e in ed], .06, 'gold', GOLD, seg=6)
        # 垂木
        for i in range(0, 41):
            e = i / 40 * 1.9 - .95; q = lambda t, dz: ((e * lerp(hx, inx, t), -lerp(hy, iny, t)), (lerp(hx, inx, t), e * lerp(hy, iny, t)), (-e * lerp(hx, inx, t), lerp(hy, iny, t)), (-lerp(hx, inx, t), -e * lerp(hy, iny, t)))[s] + (z0 + (z1 - z0) * f(t) + up * abs(e) ** 3.4 * (1 - t) ** 1.3 - dz,)
            a, b = np.array(q(.03, .27)), np.array(q(.5, .30)); k.tube([a + (cx, cy, 0), b + (cx, cy, 0)], .055, 'plain', RED * .75, seg=4, var=0)
    for sx in (-1, 1):
        for sy in (-1, 1): ridge(k, [(cx + sx * lerp(hx * 1.01, inx, t), cy + sy * lerp(hy * 1.01, iny, t), z0 + .12 + (z1 - z0) * f(t) + up * (1 - t) ** 1.3 + (.25 * max(0, .15 - t) / .15)) for t in np.linspace(0, 1, 12)], .15, .22)
    # 上段(切妻): 棟は x 方向
    g = 1.0; gx = inx + g
    for s in (-1, 1):
        P, U = [], []
        for j in range(m):
            t = j / (m - 1); row = []; ur = []
            for i in range(n): e = i / (n - 1) * 2 - 1; x = e * gx; row.append((cx + x, cy + s * iny * 1.08 * (1 - t), z1 + .02 + (z2 - z1) * f(t) + .28 * abs(e) ** 3)); ur.append((x, 5 + t * 4))
            P.append(row); U.append(ur)
        o = side(P); U = U if o is P else [r[::-1] for r in U]; grid(k, o, 'roof', ROOF * 1.04, U, solid=.16, var=.12)
        for sx in (-1, 1):
            B = [np.array((cx + sx * (gx + .02), cy + s * iny * 1.1 * (1 - t), z1 - .20 + (z2 - z1) * f(t) + .28)) for t in np.linspace(0, 1, 12)]; k.tube(B, .17, 'paint', RED, seg=6, flat=.6); k.tube([b + (sx * .06, 0, .17) for b in B], .07, 'gold', GOLD, seg=6); ridge(k, [b + (-sx * .3, 0, .38) for b in B], .11, .16)
    for sx in (-1, 1):
        V = [(cx + sx * inx * .96, cy - iny, z1 - .1), (cx + sx * inx * .96, cy + iny, z1 - .1), (cx + sx * inx * .96, cy, z2 - .15)]; k.mesh(V, [(0, 1, 2) if sx > 0 else (2, 1, 0)], 'plain', WALL * .9, solid=.1)
        k.mesh([(cx + sx * (gx + .08), cy + a, z2 + b) for a, b in ((-.1, .0), (-.55, -.5), (-.2, -.75), (0, -1.25), (.2, -.75), (.55, -.5), (.1, 0))], [tuple(range(7)) if sx < 0 else tuple(range(7))[::-1]], 'gold', GOLD, solid=.08)
    top = [(cx + e * (gx + .15), cy, z2 + .15 + .34 * abs(e) ** 3) for e in np.linspace(-1, 1, 21)]; k.tube(top, .28, 'roof2', ROOF * .85, seg=8, flat=1.3); k.tube([(a, b, c_ + .42) for a, b, c_ in top], .13, 'gold', GOLD, seg=8)
    for sx in (-1, 1):
        e = np.array(top[-1 if sx > 0 else 0]); k.lathe([(.02, 0), (.36, .05), (.40, .3), (.28, .5), (.12, .72), (.02, 1.0)], 'gold', GOLD, e + (0, 0, .15), 10)
        for d in (-1, 1): k.tube([e + (-sx * .7, -d * .3, .1), e + (-sx * .7, d * .9, 1.6)], [.10, .07], 'paint', RED, seg=6)
    for x in np.linspace(-inx * .7, inx * .7, 5): k.tube([(cx + x, cy - .55, z2 + .78), (cx + x, cy, z2 + .80), (cx + x, cy + .55, z2 + .78)], [.12, .16, .12], 'paint', RED * .9, seg=10)
def hall(k, c, hx, hy, z, h, nx, ny, door=0, lit=1.0):
    """柱、壁、灯りの入った格子窓"""
    cx, cy = c; xs, ys = np.linspace(-hx, hx, nx + 1), np.linspace(-hy, hy, ny + 1)
    for x in xs:
        for y in ys:
            if abs(x) > hx - .01 or abs(y) > hy - .01: k.lathe([(.24, 0), (.24, .12), (.2, .14), (.19, h - .35), (.28, h - .28), (.28, h - .1), (.40, h)], 'paint', RED, (cx + x, cy + y, z), 12, angle=40)
    def wall(a, b, open_):
        a, b = np.array(a), np.array(b); d = b - a; L = np.linalg.norm(d); d /= L; r = math.atan2(d[1], d[0]); m = (a + b) / 2; P = lambda t, zz, o=0: (cx + m[0] + d[0] * t + d[1] * o, cy + m[1] + d[1] * t - d[0] * o, z + zz)
        lo = .1 if open_ else h * .30; hi = h * .80
        q = lambda x0, x1, z0, z1, o: [P(x0, z0, o), P(x1, z0, o), P(x1, z1, o), P(x0, z1, o)]
        k.mesh(q(-L / 2, L / 2, lo, hi, .0), [(0, 1, 2, 3)], 'glow', np.array([1, .70, .34]) * lit, var=.06); k.mesh(q(-L / 2, L / 2, hi, h, .02), [(0, 1, 2, 3)], 'plain', WALL)
        if not open_: k.mesh(q(-L / 2, L / 2, 0, lo, .04), [(0, 1, 2, 3)], 'plain', WALL * .95); k.box(P(0, lo, .06), (L, .14, .14), 'paint', RED, .015, rot=r)
        for zz in (.07, hi, h - .1): k.box(P(0, zz, .06), (L, .18, .18), 'paint', RED, .015, rot=r)
        nb = max(4, int(L / .32))
        for i in range(1, nb): k.box(P(-L / 2 + L * i / nb, (lo + hi) / 2, .05), (.045 if i % 4 else .1, .06, hi - lo), 'plain', WOOD, 0, rot=r)
        for zz in np.linspace(lo, hi, 5)[1:-1]: k.box(P(0, zz, .05), (L, .05, .045), 'plain', WOOD, 0, rot=r)
    for i in range(nx): wall((xs[i], -hy), (xs[i + 1], -hy), abs(i - (nx - 1) / 2) <= door); wall((xs[i + 1], hy), (xs[i], hy), 0)
    for i in range(ny): wall((hx, ys[i]), (hx, ys[i + 1]), 0); wall((-hx, ys[i + 1]), (-hx, ys[i]), 0)
def deck(k, c, hx, hy, z, gap=0):
    cx, cy = c; k.box((cx, cy, z - .14), (hx * 2, hy * 2, .28), 'plain', WOOD * 1.25, .03, dens=1.5); k.box((cx, cy, z - .42), (hx * 2 - .3, hy * 2 - .3, .3), 'paint', RED * .85, .02, dens=1.5)
    for s in range(4):
        a, b = ((-hx, -hy), (hx, -hy), (hx, hy), (-hx, hy))[s], ((hx, -hy), (hx, hy), (-hx, hy), (-hx, -hy))[s]; a, b = np.array(a) * .97, np.array(b) * .97; L = np.linalg.norm(b - a); n = int(L / 1.5)
        for i in range(n + 1):
            p = lerp(a, b, i / n)
            if s == 0 and abs(p[0]) < gap: continue
            k.box((cx + p[0], cy + p[1], z + .5), (.12, .12, 1.0), 'paint', RED, .01); k.lathe([(.09, 0), (.11, .06), (.05, .13), (.10, .2), (.02, .32)], 'gold', GOLD, (cx + p[0], cy + p[1], z + 1.0), 8)
            for j in (.18,): k.box((cx + p[0], cy + p[1], z - 1.2), (.2, .2, 2.0), 'paint', RED * .7, 0)
        for zz, w in ((.9, .1), (.6, .06), (.25, .06)):
            seg = [(a, b)] if s or not gap else [(a, np.array((-gap, a[1]))), (np.array((gap, a[1])), b)]
            for p, q in seg: m_ = (p + q) / 2; k.box((cx + m_[0], cy + m_[1], z + zz), (np.linalg.norm(q - p) + .4 * (zz == .9), w, w), 'paint', RED, .01, rot=math.atan2(*(q - p)[::-1]))
def karahafu(k, c, hw, y0, y1, z, h):
    f = lambda t: h * (math.cos(min(1, abs(t) / .62) * math.pi) * .5 + .5) - .10 * h * math.sin(max(0, abs(t) - .55) / .45 * math.pi) + .22 * h * max(0, abs(t) - .72) / .28; ts = np.linspace(-1, 1, 49)
    P = [[(c + t * hw, y, z + f(t)) for t in ts] for y in np.linspace(y0, y1, 7)]; U = [[(y * 1.0, t * hw * 1.2) for t in ts] for y in np.linspace(y0, y1, 7)]; o = side(P); grid(k, o, 'roof', ROOF * 1.05, U if o is P else [r[::-1] for r in U], solid=.2)
    for dz, r, m, col, dy in ((-.24, .19, 'paint', RED, .0), (-.02, .08, 'gold', GOLD, -.08), (-.46, .06, 'gold', GOLD, -.04)): k.tube([(c + t * hw, y0 + dy, z + f(t) + dz) for t in ts], r, m, col, seg=6, up=(0, 1, 0))
    k.mesh([(c + t * hw * .9, y0 + .35, z + f(t * .9) - .3) for t in ts] + [(c + t * hw * .9, y0 + .35, z - .35) for t in ts], [(i, i + 1, 50 + i, 49 + i) for i in range(48)], 'plain', RED * .7)
    k.lathe([(.05, 0), (.5, .1), (.62, .4), (.4, .75), (.1, 1.1), (.02, 1.4)], 'gold', GOLD, (c, y0 + .1, z + h + .05), 10); k.tube([(c, y, z + h + .22) for y in np.linspace(y0 + .1, y1, 5)], .2, 'roof2', ROOF * .85, seg=8)
    k.lathe([(.02, 0), (.42, .02), (.42, .10), (.02, .14)], 'gold', GOLD, (c, y0 + .2, z + h * .35), 16)
def base(k, c, hx, hy, z):
    k.box((c[0], c[1], z / 2 - 1), (hx * 2, hy * 2, z + 2), 'stone', STONE, .08, dens=1.6, noise=.03, nscale=1.2)

def shrine():
    k = Kit(); base(k, (0, 0), 12.6, 9.2, .9); deck(k, (0, 0), 11.4, 8.0, 2.4, gap=2.4)
    for i in range(9): k.box((0, -8.0 - (8 - i) * .34, .15 + i * .27), (4.8, .5, .27), 'stone', STONE * 1.05, .03)
    hall(k, (0, 0), 9.0, 5.8, 2.4, 3.9, 7, 4, door=1); irimoya(k, (0, 0), 12.6, 9.4, 6.0, 8.6, 9.2, 8.2, 5.4, up=1.0)
    hall(k, (0, .4), 6.4, 3.8, 8.0, 2.6, 5, 3, lit=.92); deck(k, (0, .4), 7.4, 4.8, 8.7); irimoya(k, (0, .4), 9.4, 7.0, 10.5, 12.7, 16.0, 6.2, 4.0, up=1.05)
    for x in (-2.6, 2.6): k.lathe([(.36, 0), (.36, .3), (.27, .34), (.25, 3.6), (.42, 3.7), (.42, 4.0)], 'paint', RED, (x, -9.6, 2.0), 16, angle=40)
    k.box((0, -9.6, 5.8), (6.4, .36, .5), 'paint', RED, .03); karahafu(k, 0, 4.4, -11.2, -5.0, 6.3, 1.9)
    P = lambda t: np.array([lerp(-2.4, 2.4, t), -9.95, 5.35 - .75 * (1 - (2 * t - 1) ** 2)])
    for st in range(3): k.tube([P(t) + (0, math.cos(t * 50 + st * 2.094) * .12, math.sin(t * 50 + st * 2.094) * .12) for t in np.linspace(0, 1, 60)], [.10 + .08 * math.sin(math.pi * t) for t in np.linspace(0, 1, 60)], 'plain', hexc('#D9BC84'), seg=6)
    for s in (-1, 1):                                     # 左右の翼舎と渡り廊下
        c = (s * 17.5, 1.5); base(k, c, 4.7, 4.6, .8); hall(k, c, 3.4, 3.3, 1.2, 3.2, 3, 3, door=0); deck(k, c, 4.4, 4.3, 1.2); irimoya(k, c, 5.9, 5.8, 4.2, 5.9, 7.9, 3.0, 2.4, up=.7); hall(k, (s * 12.5, 1.5), 2.0, 1.4, 1.8, 2.6, 2, 1)
        k.mesh([(s * 12.5 + a, 1.5 + b, z) for a in (-2.6, 2.6) for b, z in ((-2.3, 4.3), (0, 5.3), (2.3, 4.3))], [(0, 3, 4, 1), (1, 4, 5, 2)], 'roof', ROOF, solid=.15, uvs=[(a, b) for a in (-2.6, 2.6) for b in (0, 2.5, 5)])
    k.ao(3.0, 14); k.save('shrine')
def hokora():
    k = Kit(); base(k, (0, 0), 2.5, 2.5, .7); hall(k, (0, 0), 1.6, 1.6, .8, 2.5, 2, 2, door=1); deck(k, (0, 0), 2.2, 2.2, .85); irimoya(k, (0, 0), 3.2, 3.2, 3.1, 4.3, 5.7, 1.5, 1.3, up=.55); k.ao(2.0, 16); k.save('hokora')
reset(); [globals()[a]() for a in sys.argv[sys.argv.index('--') + 1:]]
