# 灯野の里(序章): 地形・遠い山・茅葺きの家・丸太の木橋・一本桜・杉・小物・配置(village.json)
# 地形(sato_ground, sato_mount)と、時代で変わる建物や草木は別のモデルに分けてある
import json, sys, os; sys.path.insert(0, os.path.dirname(__file__)); from village_plan import *; from foliage import *
WOOD, OLD, POST, LOG, STONE, MOSS, STRAW, BARK, CEDAR = (hexc(h) for h in ('#A38A72', '#846B58', '#62493A', '#A08A70', '#A6A49C', '#7E9142', '#DCC596', '#80685C', '#7C5C4C'))
def plank(k, c, d, col, rot=0, bevel=.012, seed=None, mat='wood', **q):
    """木目が長い向きに流れる板や角材"""
    x, y, z = np.array(d, float) / 2; v = np.array([[a * x, b * y, t * z] for t in (-1, 1) for a, b in ((-1, -1), (1, -1), (1, 1), (-1, 1))]); L = int(np.argmax(d)); o = [i for i in range(3) if i != L]; r = random.Random(repr(c) if seed is None else seed); u0, v0 = r.random(), r.random()
    uv = np.stack([v[:, L] * .28 + u0, (v[:, o[0]] + v[:, o[1]]) * .42 + v0], 1); cr, sr = math.cos(rot), math.sin(rot); w = v @ np.array([[cr, sr, 0], [-sr, cr, 0], [0, 0, 1]])
    k.mesh(w + np.array(c, float), [(3, 2, 1, 0), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)], mat, np.array(col) * r.uniform(.86, 1.10), bevel=bevel, seg=1, uvs=uv, edge=1.16, **q)
def log(k, a, b, r, col, seg=12, noise=.02, n=8, ends=True):
    """丸太。樹皮の凹凸と、明るい切り口"""
    a, b = np.array(a, float), np.array(b, float); L = np.linalg.norm(b - a); P = [a + (b - a) * t for t in np.linspace(0, 1, n)]; V = []; T = (b - a) / L; u = np.cross(T, [0, 0, 1]); u = u if np.linalg.norm(u) > .1 else np.cross(T, [1, 0, 0]); u /= np.linalg.norm(u); w = np.cross(T, u); UV = []; o = random.random()
    for i, p in enumerate(P):
        for j in range(seg + 1): q = j / seg * tau; rr = r * (1 + noise * 4 * n3(p * 1.0 + np.array([math.cos(q), math.sin(q), 0]), 1.7, 2, o * 9)); V.append(p + (u * math.cos(q) + w * math.sin(q)) * rr); UV.append((i / (n - 1) * L * .3 + o, j / seg * .55 + o))
    m = seg + 1; k.mesh(V, [(i * m + j, i * m + j + 1, (i + 1) * m + j + 1, (i + 1) * m + j) for i in range(n - 1) for j in range(seg)], 'wood', col, smooth=True, uvs=UV, var=.18)
    if ends:
        for e, s in ((a, -1), (b, 1)):
            V = [e + (u * math.cos(j / seg * tau) + w * math.sin(j / seg * tau)) * r for j in range(seg)] + [e + T * s * .01]; k.mesh(V, [(j, (j + 1) % seg, seg) if s > 0 else ((j + 1) % seg, j, seg) for j in range(seg)], 'wood', col * 1.35, uvs=[(.5 + .02 * math.cos(j), .3) for j in range(seg + 1)], angle=60)
def rope(k, c, r, axis=(0, 0, 1), turns=4, w=.026, col=STRAW * .82):
    axis = np.array(axis, float); axis /= np.linalg.norm(axis); u = np.cross(axis, [.3, .9, .1]); u /= np.linalg.norm(u); v = np.cross(axis, u); n = turns * 10
    k.tube([np.array(c) + axis * ((i / n - .5) * turns * w * 1.7) + (u * math.cos(i / 10 * tau) + v * math.sin(i / 10 * tau)) * (r + w * .5) for i in range(n + 1)], w, 'plain', col, seg=5, var=.3)
def stone_col(v, n, lo=.35): t = np.array([n3(p, 1.5, 3, 7) for p in v]); m = sstep(lo, lo + .35, n[:, 2] * .75 + t * .8)[:, None]; g = lerp(STONE * .66, STONE * 1.12, np.clip(t * .8 + .5 + n[:, 2] * .15, 0, 1)[:, None]); return lerp(g, lerp(MOSS * .62, MOSS * 1.05, np.clip(t + .5, 0, 1)[:, None]), m * .82)

# ---- 茅葺きの家 -----------------------------------------------------------
def thatch(k, hx, hy, z0, top, rl, over=1.35, thick=.50, seed=1):
    """寄せ棟の茅屋根。軒は厚く切りそろえ、上へ少し反る"""
    def ring(ax, ay, z, rnd, jit=0.0, seed_=0):
        P = []; per = 0; nx, ny = 34, 26; rg = random.Random(seed_)
        for sx, sy, n, hor in ((1, -1, ny, 0), (1, 1, nx, 1), (-1, 1, ny, 0), (-1, -1, nx, 1)):
            for i in range(n):
                t = i / n * 2 - 1; x, y = (ax * sx, ay * t * (1 if sx > 0 else -1)) if not hor else (ax * -t * (1 if sy > 0 else -1), ay * sy)
                q = max(abs(x) / ax if ax else 0, 1e-6), max(abs(y) / ay if ay else 0, 1e-6); e = (q[0] ** 7 + q[1] ** 7) ** (1 / 7); P.append((x * lerp(1, 1 / e, rnd), y * lerp(1, 1 / e, rnd), z + rg.uniform(-jit, jit)))
        return P + [P[0]]
    H = top - z0; R = [(ring(hx + .15, hy + .15, z0 + .55, .4), 0), (ring(hx + over * .62, hy + over * .62, z0 - .02, .6, .02, 1), .25), (ring(hx + over * .92, hy + over * .92, z0 - .17, .8, .05, 2), .5), (ring(hx + over, hy + over, z0 - .02, .9, .05, 3), .60), (ring(hx + over + .03, hy + over + .03, z0 + thick * .62, .9, .03, 4), .86)]
    for i in range(1, 15): t = i / 14; s = t ** .92; ax, ay = lerp(hx + over - .02, rl, s), lerp(hy + over - .02, .16, s); R.append((ring(ax, ay, z0 + thick * .62 + (H - thick * .62) * (t * .90 + .10 * t * t), .9 * (1 - t) ** .5, .012, 10 + i), .86 + t * 2.6))
    m = len(R[0][0]); V, UV = [], []
    for P, v in R:
        u = 0
        for j, p in enumerate(P):
            if j: u += math.dist(R[4][0][j], R[4][0][j - 1])
            V.append(p); UV.append((u * .42, -v * .55))
    F = [(i * m + j, i * m + j + 1, (i + 1) * m + j + 1, (i + 1) * m + j) for i in range(len(R) - 1) for j in range(m - 1)]
    def col(v, n): t = np.array([n3(p, .8, 3, seed) for p in v]); under = sstep(.1, -.4, n[:, 2])[:, None]; c = lerp(np.array([.86, .80, .70]), np.array([1, .95, .84]), np.clip(t + .5, 0, 1)[:, None]); mo = sstep(.30, .62, t + sstep(z0 + 1, top, v[:, 2]) * .25)[:, None] * .38; return lerp(lerp(c, np.array([.62, .74, .40]), mo), c * .62, under)
    k.mesh(V, F, 'thatch', col, smooth=False, angle=48, noise=.05, nscale=1.8, uvs=UV, var=.10)
    # 棟: 杉皮をかぶせ、丸太を馬乗りに組む
    k.tube([(x, 0, top - .02 + .05 * abs(x / (rl + .3)) ** 2) for x in np.linspace(-rl - .30, rl + .30, 14)], .36, 'thatch', (.70, .62, .54), seg=12, flat=.8, noise=.05, nscale=3, uvlen=.3)
    for s in (-1, 1): log(k, (-rl - .5, s * .30, top + .20), (rl + .5, s * .30, top + .20), .055, LOG * .8, 7, n=4)
    for x in np.linspace(-rl + .1, rl - .1, max(3, int(rl * 1.5))): 
        for s in (-1, 1): log(k, (x + s * .05, s * .62, top - .30), (x + s * .05, -s * .26, top + .60), .062, WOOD * .78, 7, n=3)
def shoji(k, c, w, h, rot, nx=4, nz=5, col=(.97, .95, .88)):
    cr, sr = math.cos(rot), math.sin(rot); at = lambda x, y, z: (c[0] + x * cr - y * sr, c[1] + x * sr + y * cr, c[2] + z)
    k.box(at(0, 0, 0), (w, .02, h), 'paper', col, 0, rot=rot, var=.04)
    for i in range(nx + 1): e = i in (0, nx); plank(k, at(-w / 2 + w * i / nx, .02, 0), (.055 if e else .022, .05 if e else .035, h), POST * 1.05, rot, 0)
    for i in range(nz + 1): e = i in (0, nz); plank(k, at(0, .02, -h / 2 + h * i / nz), (w, .05 if e else .034, .06 if e else .022), POST * 1.05, rot, 0)
def wall(k, a, b, z0, z1, kind, bays):
    """a から b へ。左手側が外。kind は 1 柱間ごとの記号: b=板 s=障子 o=開いた所 w=腰板と窓"""
    a, b = np.array(a, float), np.array(b, float); d = b - a; L = np.linalg.norm(d); d /= L; out = np.array([d[1], -d[0]]); rot = math.atan2(d[1], d[0]); W = L / bays
    P = lambda t, o, z: (*(a + d * t + out * o), z)
    for i in range(bays + 1): plank(k, P(W * i, .04, (z0 + z1) / 2 - .2), (.19, .19, z1 - z0 + .5), POST, rot, .015)
    for z, h in ((z0 + .06, .16), (z1 - .1, .20)): plank(k, P(L / 2, .02, z), (L, .15, h), POST * 1.05, rot)
    for i in range(bays):
        q = kind[i % len(kind)]; mid = W * (i + .5); zm, H = (z0 + z1) / 2, z1 - z0 - .3
        def boards(z, h, tone=1.0):
            n = max(3, round(W / .24))
            for j in range(n): plank(k, P(W * i + (j + .5) * W / n, -.03 + (j % 2) * .012, z), (W / n - .008, .035, h), OLD * tone, rot, 0, seed=i * 31 + j + int(L * 10))
        if q == 'b': boards(zm, H); plank(k, P(mid, .03, zm + .1), (W, .05, .09), POST, rot)
        if q in 'sw':
            lo = .62 if q == 's' else 1.0; boards(z0 + .12 + lo / 2, lo, .95); plank(k, P(mid, .02, z0 + .16 + lo), (W, .10, .07), POST, rot); h = min(1.42, H - lo - .1) if q == 's' else .72
            for s in (-.25, .25): shoji(k, P(mid + s * W * .98, .0 + s * .06, z0 + .2 + lo + h / 2), W * .47, h, rot + math.pi, 3, 4)
            rest = z1 - .2 - (z0 + .2 + lo + h)
            if rest > .12: plank(k, P(mid, .02, z0 + .2 + lo + h + .04), (W, .10, .08), POST, rot); k.box(P(mid, -.03, z1 - .2 - rest / 2), (W - .1, .06, rest), 'plain', hexc('#D9C6A2'), 0, rot=rot)
        if q == 'o': k.box(P(mid, -.9, zm), (W, .05, H), 'plain', (.09, .07, .06), 0, rot=rot, var=0)
def engawa(k, x0, x1, y0, y1, z=.52):
    n = int((y1 - y0) / .19)
    for i in range(n): plank(k, ((x0 + x1) / 2, y0 + (i + .5) * (y1 - y0) / n, z), (x1 - x0, (y1 - y0) / n - .012, .06), WOOD * 1.02, 0, .006, seed=i)
    plank(k, ((x0 + x1) / 2, y1 - .05, z - .11), (x1 - x0, .10, .16), POST)
    for x in np.linspace(x0 + .15, x1 - .15, max(3, int((x1 - x0) / 1.6))): plank(k, (x, y1 - .14, z / 2 - .15), (.12, .12, z + .2), POST); k.lathe([(.18, -.1), (.17, .06), (.10, .08)], 'rock', stone_col, (x, y1 - .14, 0), 9)
    k.mesh([(-.62 + x0 * .3 + x1 * .7, y1 + .12, -.05), (.62 + x0 * .3 + x1 * .7, y1 + .12, -.05), (.55 + x0 * .3 + x1 * .7, y1 + .62, -.05), (-.55 + x0 * .3 + x1 * .7, y1 + .62, -.05)] + [(-.58 + x0 * .3 + x1 * .7, y1 + .14, .24), (.58 + x0 * .3 + x1 * .7, y1 + .14, .24), (.50 + x0 * .3 + x1 * .7, y1 + .58, .24), (-.50 + x0 * .3 + x1 * .7, y1 + .58, .24)], [(3, 2, 1, 0), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)], 'rock', stone_col, bevel=.06, noise=.03, dens=.3)     # 沓脱石
def lean(k, x0, x1, y0, y1, z0, z1):
    """板葺きの庇"""
    n = int((x1 - x0) / .30); ang = math.atan2(z0 - z1, y1 - y0); L = math.hypot(y1 - y0, z1 - z0)
    for i in range(n):
        x = x0 + (i + .5) * (x1 - x0) / n
        for j in range(3): t = (j + .5) / 3; w = (x1 - x0) / n * .97; y, z = lerp(y0, y1, t), lerp(z1, z0, t) + .02 + (i % 2) * .012; h = L / 3 * 1.2 / 2; V = [(x + a * w / 2, y + b * h * math.cos(ang), z + b * h * math.sin(ang) + s * .02 + b * -.012) for s in (-1, 1) for a, b in ((-1, -1), (1, -1), (1, 1), (-1, 1))]; r = random.random(); k.mesh(V, [(3, 2, 1, 0), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)], 'wood', hexc('#8A7A6C') * random.uniform(.82, 1.12), uvs=[(p[1] * .3 + r, p[0] * .5 + r) for p in V])
    for y, z in ((y1 - .06, z0 - .07), (lerp(y0, y1, .5), lerp(z1, z0, .5) - .08)): log(k, (x0 - .1, y, z), (x1 + .1, y, z), .055, POST * 1.1, 7, n=3)
    for x in np.linspace(x0 + .1, x1 - .1, 4): log(k, (x, y0, z1 - .06), (x, y1 + .05, z0 - .05), .05, POST, 7, n=3)
def sudare(k, c, w, h, rot=0):
    cr, sr = math.cos(rot), math.sin(rot); at = lambda x, y, z: (c[0] + x * cr - y * sr, c[1] + x * sr + y * cr, c[2] + z); n = int(h / .034)
    for i in range(n): k.box(at(0, .008 * math.sin(i * 2.1), -i * .034), (w, .016, .028), 'plain', STRAW * random.uniform(.78, 1.05), 0, rot=rot)
    for z, r in ((.03, .035), (-h, .028)): a, b = at(-w / 2 - .08, 0, z), at(w / 2 + .08, 0, z); log(k, a, b, r, LOG * .95, 7, n=2)
    for x in (-.32, 0, .32): k.box(at(x * w, .02, -h / 2), (.02, .012, h), 'plain', POST * .8, 0, rot=rot)
def house(name, hx, hy, h, top, rl, front, back, side1, side2, bf, bs, eng=None, extra=None, seed=1):
    k = Kit(); random.seed(seed); z = .50
    wall(k, (hx, hy), (-hx, hy), z, h, front, bf); wall(k, (-hx, -hy), (hx, -hy), z, h, back, bf); wall(k, (hx, -hy), (hx, hy), z, h, side1, bs); wall(k, (-hx, hy), (-hx, -hy), z, h, side2, bs)
    for x, y, lx, ly in ((0, hy - .05, hx * 2, .3), (0, -hy + .05, hx * 2, .3), (hx - .05, 0, .3, hy * 2), (-hx + .05, 0, .3, hy * 2)): k.box((x, y, .16), (lx, ly, .62), 'rock', stone_col, .05, dens=.4, noise=.05, nscale=2.4)
    k.box((0, 0, h + .02), (hx * 2 + .1, hy * 2 + .1, .10), 'plain', POST * .6, 0)
    for x in np.linspace(-hx - .7, hx + .7, int(hx * 2.4)):
        for s in (-1, 1): log(k, (x, s * (hy - .2), h + .30), (x, s * (hy + 1.02), h - .05), .05, POST * .95, 6, n=2, ends=False)
    thatch(k, hx, hy, h + .06, top, rl, seed=seed)
    if eng: engawa(k, *eng)
    if extra: extra(k)
    k.ao(1.8, 18, ground=0); k.save(name)
def houses():
    def e0(k):
        lean(k, -3.4, 3.4, 3.05, 4.25, 2.28, 2.62); sudare(k, (-1.75, 3.62, 2.20), 1.75, 1.05); sudare(k, (.15, 3.62, 2.20), 1.6, .70)
        for x in (-3.3, 3.3): plank(k, (x, 4.12, 1.1), (.17, .17, 2.4), POST)
    house('sato_house0', 3.6, 3.0, 2.75, 6.6, 2.1, 'sssb', 'bbwb', 'bwb', 'bwb', 4, 3, None, e0, 1)
def house1():
    def e1(k):
        for x in (-4.2, -1.4, 1.4, 4.2): plank(k, (x, 4.55, 1.45), (.15, .15, 2.7), POST)
        plank(k, (0, 4.55, 2.62), (8.7, .15, .17), POST)
        k.lathe([(.13, 0), (.15, .10), (.05, .19), (.02, .22)], 'plain', hexc('#6A5A50'), (2.6, 4.5, 2.2), 10); k.tube([(2.6, 4.5, 2.4), (2.6, 4.5, 2.56)], .008, 'plain', POST, seg=4)     # 軒の風鈴
    house('sato_house1', 4.4, 3.4, 2.85, 7.2, 2.7, 'bsosb', 'bbwbb', 'bwb', 'bbb', 5, 3, (-4.2, 4.2, 3.45, 4.7), e1, 2)
def house2():
    house('sato_house2', 3.0, 2.4, 2.45, 5.6, 1.6, 'bso', 'bwb', 'wb', 'bb', 3, 2, (-2.9, 2.9, 2.45, 3.4), lambda k: [plank(k, (x, 3.3, 1.2), (.13, .13, 2.3), POST) for x in (-2.8, 0, 2.8)], 3)

# ---- 木橋と柵 -------------------------------------------------------------
def bridge():
    k = Kit(); random.seed(4); L, W = 7.3, 1.62; arc = lambda y: BRIDGE_Z + .16 * (1 - (y / L) ** 2)
    for x in (-1.15, 0, 1.15):
        for a, b in ((-L, -2.4), (-2.5, 2.5), (2.4, L)): log(k, (x, a, arc(a) - .24), (x, b, arc(b) - .24), .17, LOG * .72, 12)
    n = 48
    for i in range(n): y = -L + (i + .5) * 2 * L / n; w = 2 * L / n; plank(k, (random.uniform(-.03, .03), y, arc(y) - .045 + random.uniform(-.006, .006)), (W * 2 + random.uniform(-.05, .07), w - .018, .085), WOOD * random.uniform(.74, .92), random.uniform(-.006, .006), .012, seed=i, dens=.9)
    for y in (-2.45, 2.45):
        for x in (-1.25, 1.25): log(k, (x * 1.12, y, -1.6), (x, y, arc(y) - .28), .15, LOG * .62, 12)
        log(k, (-1.75, y, arc(y) - .40), (1.75, y, arc(y) - .40), .13, LOG * .66, 10); log(k, (-1.3, y + .1, .1), (1.3, y + .1, .95), .07, LOG * .62, 8); log(k, (1.3, y - .1, .1), (-1.3, y - .1, .95), .07, LOG * .62, 8)
    for s in (-1, 1):
        ys = [-L + .15, -4.3, -1.45, 1.45, 4.3, L - .15]
        for i, y in enumerate(ys):
            e = i in (0, 5); r, h = (.19, 1.20) if e else (.12, 1.0); z = arc(y); x = s * (W + .04); log(k, (x, y, z - .55), (x, y, z + h), r, LOG * (.98 if e else .92), 14, .03)
            k.lathe([(r * 1.02, 0), (r * .8, .035), (.02, .05)], 'wood', LOG * 1.25, (x, y, z + h - .005), 14); rope(k, (x, y, z + .86), r, turns=5); rope(k, (x, y, z + .42), r, turns=3)
            if e: k.lathe([(r * 1.10, -.5), (r * 1.13, 0), (r * 1.09, .22), (r * 1.0, .30)], 'moss', MOSS * .9, (x, y, z), 14, noise=.02, nscale=6)
        for z0, r in ((.86, .068), (.42, .058)):
            for a, b in zip(ys[:-1], ys[1:]): log(k, (s * (W - .06), a - .10, arc(a) + z0 + .02), (s * (W - .06), b + .10, arc(b) + z0 - .02), r, LOG, 9, .03)
    k.ao(1.2, 18, ground=-1.2); k.save('sato_bridge')
def fence():
    k = Kit(); random.seed(5)
    for x, h in ((-1.2, 1.02), (0, .86)): log(k, (x, 0, -.4), (x + .02, .01, h), .095, LOG * .92, 11, .04, n=5); k.lathe([(.096, 0), (.07, .02), (.01, .03)], 'wood', LOG * 1.25, (x + .02, .01, h - .004), 11); rope(k, (x, 0, h - .24), .095, turns=4)
    log(k, (-1.42, .10, .78), (1.32, .09, .74), .056, LOG, 9, .04); log(k, (-1.32, .10, .36), (1.42, .10, .40), .050, LOG * .95, 9, .04); k.ao(.8, 14, ground=0); k.save('sato_fence')

# ---- 石段・岩・手水鉢 -------------------------------------------------------
def stairs():
    k = Kit(); random.seed(6)
    for f in FLIGHTS:
        (ax, ay, az), (bx, by, bz), n, w = f; dx, dy = bx - ax, by - ay; L = math.hypot(dx, dy); ux, uy = dx / L, dy / L; rot = math.atan2(-ux, uy); rise, run = (bz - az) / n, L / n
        for i in range(n):
            x = -w; z = az + rise * (i + 1); c = (i + .5) * run
            while x < w - .05:
                l = random.uniform(.7, 1.5); l = w - x if w - x - l < .45 else l; o = x + l / 2; j = random.uniform(-.02, .02)
                k.box((ax + ux * (c + .06 + j) + uy * o, ay + uy * (c + .06 + j) - ux * o, z - .16 + random.uniform(-.012, .012)), (l - .025, run + .16, .34), 'stair2', stone_col, .035, rot=rot, dens=.35, noise=.022, nscale=2.6); x += l
    # 川へ下りる石段の、三日月の彫り。何なのかは語らない
    a = FLIGHTS[2]; i = 5; z = a[0][2] + (a[1][2] - a[0][2]) / a[2] * (i + 1) + .046; c = (a[0][0], a[0][1] + (i + .55) * (a[1][1] - a[0][1]) / a[2]); P = []
    for t in np.linspace(-1.9, 1.9, 15): P.append((math.sin(t) * .20, -math.cos(t) * .20))
    for t in np.linspace(1.62, -1.62, 13): P.append((math.sin(t) * .18, -math.cos(t) * .165 + .075))
    m = 15; V = [(c[0] + y * 1.25, c[1] + x * 1.0, z) for x, y in P]; mid = [(c[0] + (P[j][1] + P[len(P) - 1 - min(12, j * 12 // 14)][1]) / 2 * 1.25, c[1], z) for j in range(0)]; F = []
    for j in range(14): q0, q1 = 27 - round(j * 12 / 14), 27 - round((j + 1) * 12 / 14); F.append((j, j + 1, q1, q0) if q0 != q1 else (j, j + 1, q1))
    k.ao(.8, 16); up = F if sum(np.cross(np.subtract(V[f[1]], V[f[0]]), np.subtract(V[f[2]], V[f[0]]))[2] for f in F) > 0 else [f[::-1] for f in F]; k.mesh(V, up, 'plain', hexc('#34362F'), var=.05); k.save('sato_stairs')
def boulders():
    for r in range(3):
        rng = np.random.default_rng(70 + r); ns = rng.normal(size=(11, 3)); ns[:, 2] = np.abs(ns[:, 2]) * .8; ns /= np.linalg.norm(ns, axis=1)[:, None]; ds = rng.uniform(.70, .95, 11); sc = [(1.05, .85, .72), (1.3, .9, .58), (.9, .85, .9)][r]
        def f(X, Y, Z):
            x, y, z = X / sc[0], Y / sc[1], Z / sc[2]; d = np.sqrt(x * x + y * y + z * z) - .93
            for n, q in zip(ns, ds): d = -smin(-d, -(x * n[0] + y * n[1] + z * n[2] - q), .10)
            return np.maximum(d, -(Z + .45) * .8) + np.sin(X * 5 + Y * 4 + Z * 3 + r) * .015
        V, F = sdf_mesh(f, (-1.6, -1.4, -1.2), (1.6, 1.4, 1.3), .10, .02); k = Kit(); k.mesh(V, F, 'rock2', lambda v, n: stone_col(v, n, .52), noise=.05, nscale=2.4, angle=40); k.ao(1.0, 16, ground=-.3); k.save('boulder%d' % r)
def basin():
    k = Kit(); random.seed(8)
    def f(X, Y, Z): b = np.maximum(np.sqrt((X / .78) ** 2 + (Y / .56) ** 2) - 1 - np.sin(X * 6 + Z * 4) * .03, 0 * X - 9) * .56; b = np.maximum(b, np.abs(Z - .34) - .40); return np.maximum(b, -np.maximum((np.sqrt((X / .56) ** 2 + (Y / .36) ** 2) - 1) * .36, .52 - Z))
    V, F = sdf_mesh(f, (-1, -.8, -.2), (1, .8, .9), .035, .05); k.mesh(V, F, 'rock2', lambda v, n: stone_col(v, n, .7), noise=.02, nscale=4, angle=35)
    n = 28; k.mesh([(math.cos(i / n * tau) * .555, math.sin(i / n * tau) * .355, .665) for i in range(n)] + [(0, 0, .665)], [(i, (i + 1) % n, n) for i in range(n)], 'bowl', hexc('#5E8E96'), var=0)
    log(k, (0, .95, -.2), (0, .95, 1.08), .05, hexc('#9DB060'), 9, .01); log(k, (0, 1.05, .98), (0, .18, .90), .036, hexc('#A9BC6C'), 9, .01)     # 竹の樋
    for x in (-.6, .6): log(k, (x * .9, -.44, .76), (x * .9 + .02, .46, .77), .02, WOOD * 1.1, 6, .01)
    k.lathe([(.055, 0), (.06, .09), (.05, .09), (.045, .01)], 'wood', WOOD * 1.15, (-.54, -.12, .775), 12); log(k, (-.54, -.12, .83), (-.53, .52, .84), .010, WOOD, 6, 0)
    k.ao(.8, 18, ground=0); k.save('sato_basin')

# ---- 小物 -----------------------------------------------------------------
def props():
    k = Kit(); random.seed(9)                                 # 樽
    for i in range(18): a = (i + .5) / 18 * tau; V = []; [V.append((math.cos(a + s * tau / 37) * r, math.sin(a + s * tau / 37) * r, z)) for z, r in ((0, .30), (.4, .345), (.82, .36)) for s in (-1, 1)]; W = [(x * .9, y * .9, z) for x, y, z in V]; n = 6; o = random.random(); k.mesh(V + W, [(0, 1, 3, 2), (2, 3, 5, 4), (7, 6, 8, 9), (9, 8, 10, 11), (4, 5, 11, 10), (1, 0, 6, 7), (1, 7, 9, 3), (3, 9, 11, 5), (0, 2, 8, 6), (2, 4, 10, 8)], 'wood', WOOD * random.uniform(.88, 1.12), uvs=[(v[2] * .4 + o, o + .05 * j) for j, v in enumerate(V + W)], angle=50)
    for z, r in ((.12, .317), (.40, .352), (.70, .362)): k.tube([(math.cos(i / 30 * tau) * r, math.sin(i / 30 * tau) * r, z) for i in range(31)], .022, 'plain', STRAW * .72, seg=6, cap=False)
    k.lathe([(.01, 0), (.34, 0), (.34, .03), (.01, .035)], 'wood', WOOD, (0, 0, .70), 18); k.box((0, 0, .02), (.4, .4, .04), 'plain', POST, 0); k.ao(.6, 14, ground=0); k.save('sato_barrel')
    k = Kit()                                                 # 薪と台
    for y in (-.2, 0, .2): plank(k, (0, y, .50), (1.7, .19, .06), OLD * 1.1)
    for x in (-.7, .7):
        for y in (-.22, .22): plank(k, (x, y, .22), (.09, .09, .54), POST)
        plank(k, (x, 0, .42), (.08, .5, .08), POST)
    for row, m in enumerate((5, 4, 3)):
        for i in range(m): y = (i - (m - 1) / 2) * .165; log(k, (-.68 + random.uniform(-.05, .05), y, .615 + row * .145), (.60 + random.uniform(-.07, .07), y, .615 + row * .145), .080, hexc('#A47C54') * random.uniform(.85, 1.1), 10, .05, n=4)
    for x in (-.35, .3): k.tube([(x, math.cos(a) * .44 * (1 - .35 * max(0, math.sin(a))), .74 + math.sin(a) * .25) for a in np.linspace(-.6, math.pi + .6, 18)], .014, 'plain', STRAW * .8, seg=5)
    k.ao(.8, 14, ground=0); k.save('sato_firewood')
    k = Kit()                                                 # 物干し
    for x in (-1.0, 1.0): log(k, (x, 0, -.3), (x, 0, 1.95), .05, LOG * .9, 9, .04)
    log(k, (-1.35, .06, 1.78), (1.35, .06, 1.80), .035, hexc('#B7B06C'), 8, .01)
    for x, w, h, c in ((-.45, .62, 1.05, '#F3EFE6'), (.25, .50, .92, '#EDE8DC'), (.78, .22, .62, '#5E6E9A')):
        V, UV, nx, nz = [], [], 9, 10
        for s in (-1, 1):
            for j in range(nz + 1):
                for i in range(nx + 1): u, v = i / nx, j / nz; V.append((x + (u - .5) * w * (1 - .06 * v), .06 + s * (.035 + .03 * v) + math.sin(u * 9 + v * 2 + x * 5) * .03 * v, 1.82 - v * h * (1 if s > 0 else .8)))
        m = nx + 1; F = []
        for s in (0, 1):
            b = s * m * (nz + 1); F += [(b + j * m + i, b + j * m + i + 1, b + (j + 1) * m + i + 1, b + (j + 1) * m + i) for j in range(nz) for i in range(nx)]
        k.mesh(V, F, 'paper', hexc(c), smooth=True, var=.03)
    k.ao(.8, 12, ground=0); k.save('sato_laundry')
    k = Kit()                                                 # 竹籠2つ
    for cx, cy, r, h in ((0, 0, .30, .46), (.58, .12, .25, .38)):
        R = []; [R.append([(cx + math.cos(j / 36 * tau) * r * q * (1 + .022 * (1 if (j // 2 + i) % 2 else -1)), cy + math.sin(j / 36 * tau) * r * q * (1 + .022 * (1 if (j // 2 + i) % 2 else -1)), h * i / 12) for j in range(36)]) for i, q in enumerate([.78 + .24 * math.sin(i / 12 * 2.0) for i in range(13)])]; k.loft(R, 'plain', lambda v, n: hexc('#C79F62') * (1 + .22 * np.sign(np.sin(np.arctan2(v[:, 1] - cy, v[:, 0] - cx) * 18) * np.sin(v[:, 2] / h * 38)))[:, None], angle=70); k.tube([(cx + math.cos(j / 24 * tau) * r * 1.02, cy + math.sin(j / 24 * tau) * r * 1.02, h) for j in range(25)], .022, 'plain', hexc('#B58A50'), seg=6, cap=False)
    k.ao(.5, 12, ground=0); k.save('sato_baskets')
    k = Kit(); nx, ny = 30, 20; V = []                        # 弁当の敷物と籠
    for j in range(ny + 1):
        for i in range(nx + 1): V.append((-1.25 + 2.5 * i / nx, -.85 + 1.7 * j / ny, .035 + .012 * math.sin(i * .9) * math.cos(j * .7)))
    for j in range(ny):
        for i in range(nx):
            a, b = (i // 2) % 2, (j // 2) % 2; c = [hexc('#F2DDCB'), hexc('#DC8C84'), hexc('#C44A4C')][a + b]; q = [V[j * (nx + 1) + i], V[j * (nx + 1) + i + 1], V[(j + 1) * (nx + 1) + i + 1], V[(j + 1) * (nx + 1) + i]]; k.raw(q, [(0, 0, 1)] * 4, c, None, [(0, 1, 2), (0, 2, 3)], 'paper')
    R = [[(.62 + math.cos(j / 32 * tau) * .24 * q * (1 + .02 * (1 if (j // 2 + i) % 2 else -1)), .36 + math.sin(j / 32 * tau) * .18 * q * (1 + .02 * (1 if (j // 2 + i) % 2 else -1)), .05 + i * .026) for j in range(32)] for i, q in enumerate((.9, .95, 1, 1.03, 1.05, 1.06, 1.06, 1.05))]; k.loft(R, 'plain', lambda v, n: hexc('#C99A58') * (1 + .20 * np.sign(np.sin(np.arctan2(v[:, 1] - .36, v[:, 0] - .62) * 16) * np.sin(v[:, 2] * 120)))[:, None], angle=70)
    k.tube([(.62 + math.cos(a) * .25, .36, .20 + math.sin(a) * .26) for a in np.linspace(0, math.pi, 16)], .014, 'plain', hexc('#B07F44'), seg=6)
    for x, y, c in ((-.10, .10, '#F6F3EA'), (.03, .16, '#F6F3EA'), (-.03, .02, '#F6F3EA')): k.lathe([(.055, 0), (.062, .03), (.045, .075), (.01, .09)], 'paper', hexc(c), (x, y, .085), 9); k.box((x, y - .055, .115), (.045, .012, .06), 'plain', (.12, .16, .12), 0)
    k.box((-.03, .09, .065), (.36, .28, .035), 'lacquer', hexc('#8C2A22'), .01); k.lathe([(.03, 0), (.045, .02), (.05, .07), (.042, .07), (.036, .02)], 'paper', hexc('#7F95A8'), (-.45, .2, .05), 12); k.ao(.4, 12, ground=.0); k.save('sato_picnic')
    k = Kit(); R = []                                          # 旅の荷: 風呂敷包みと菅笠
    for i in range(15): t = i / 14; z = .30 * t; q = math.sin(math.pi * min(1, .16 + t * .80)) ** .55; R.append([(math.cos(a) * .25 * q * (1 + .035 * math.sin(a * 5 + z * 9)), math.sin(a) * .17 * q * (1 + .03 * math.sin(a * 4)), z) for a in np.linspace(0, tau, 28, endpoint=False)])
    k.loft(R, 'cloth2', lambda v, n: hexc('#3C5488') * (.92 + .16 * np.sin(v[:, :1] * 42) * (np.abs(n[:, 1:2]) > .2)), smooth=True)
    for s in (-1, 1): k.tube([(s * .02, 0, .27), (s * .07, .01, .335), (s * .13, .02, .33), (s * .17, .02, .28)], [.030, .034, .026, .010], 'cloth2', hexc('#3C5488') * .95, seg=8)
    k.lathe([(.005, 0), (.038, .012), (.045, .034), (.036, .058), (.005, .068)], 'cloth2', hexc('#33497A'), (0, 0, .262), 12); k.lathe([(.255, .0), (.17, .055), (.08, .115), (.012, .150), (.010, .142), (.08, .104), (.17, .044), (.245, -.004)], 'plain', lambda v, n: hexc('#D8BC7C') * (.86 + .16 * np.abs(np.sin(np.arctan2(v[:, 1:2] + .10, v[:, :1] - .33) * 13))), (.33, -.10, .02), 26); k.ao(.4, 12, ground=0); k.save('sato_pack')
    k = Kit()                                                 # お守り(藍の袋に稲穂の刺繍)
    k.box((0, 0, 0), (.052, .014, .076), 'cloth2', hexc('#2E3E72'), .006, seg=3); k.box((0, 0, .043), (.036, .012, .014), 'cloth2', hexc('#2E3E72'), .005)
    k.tube([(.002, -.0085, -.028), (.003, -.0085, -.008), (-.002, -.0085, .018)], .0011, 'gold', hexc('#EBCB78'), seg=5)
    for i in range(6): z = -.004 + i * .0045; s = 1 if i % 2 else -1; k.tube([(.001, -.0085, z), (.001 + s * .007, -.0088, z + .006)], [.0021, .0010], 'gold', hexc('#EBCB78'), seg=5)
    k.tube([(math.sin(t) * .014, 0, .052 + (1 - math.cos(t)) * .021) for t in np.linspace(0, tau, 22)], .0022, 'paper', hexc('#F3E7C6'), seg=6); k.save('sato_omamori')

# ---- 木と草花 --------------------------------------------------------------
def cherry():
    """一本桜: 右へ大きく傾いだ太い幹と、四方へ張る枝"""
    k = Kit(); rng = np.random.default_rng(1855); tips = []; bark = hexc('#7E665C')
    def limb(P, r0, r1, seg, noise):
        C = np.array(smooth(P, 7)); n = len(C); R = [lerp(r0, r1, (i / (n - 1)) ** .8) for i in range(n)]; prof = [1 + .13 * math.sin(j / seg * tau * 3 + r0 * 9) + .08 * math.sin(j / seg * tau * 5 + 1) for j in range(seg)]
        k.tube(C, R, 'bark2', lambda v, n_: lerp(bark * .80, bark * 1.18, np.clip(np.array([n3(q, 2.4, 3) for q in v]) + .5, 0, 1)[:, None]), seg=seg, prof=prof, uvlen=.35, noise=noise, nscale=1.7); return C, R
    trunk, tr = limb([(-.35, 0, -.5), (.0, .05, .5), (.75, .1, 1.7), (1.75, .0, 2.8), (2.7, -.1, 3.7), (3.3, -.1, 4.6)], 1.02, .62, 26, .16)
    for i in range(11):                                        # 地をつかむ根
        a = i / 11 * tau + rng.uniform(-.2, .2); L = rng.uniform(2.0, 4.0) * (1.25 if math.cos(a) < 0 else .9); w = rng.uniform(-.5, .5); P = [(-.1 + math.cos(a + w * t) * (.45 + L * t), math.sin(a + w * t) * (.45 + L * t), 1.0 * (1 - t) ** 2.2 - .10 - .10 * t) for t in np.linspace(0, 1, 9)]; k.tube(P, [.42 * (1 - t * .85) for t in np.linspace(0, 1, 9)], 'bark2', bark * .95, seg=9, noise=.07, nscale=2.2)
    limbs = [([(1.0, .1, 2.0), (.2, -.5, 3.0), (-1.4, -1.0, 3.9), (-3.4, -1.3, 4.5), (-5.6, -1.2, 4.7), (-7.6, -1.5, 4.4)], .40, .11), ([(2.2, 0, 3.2), (1.7, .4, 4.6), (.4, .7, 6.0), (-1.4, .6, 7.2), (-3.4, .3, 8.0)], .40, .10), ([(3.2, -.1, 4.4), (3.5, .2, 6.0), (3.2, .3, 7.6), (3.6, .1, 9.2)], .42, .10), ([(3.1, -.1, 4.3), (4.4, -.4, 5.4), (6.0, -.5, 6.2), (7.8, -.3, 6.6), (9.6, -.5, 6.3)], .42, .10), ([(2.9, 0, 4.0), (4.6, .5, 4.5), (6.4, 1.2, 4.5), (8.4, 1.6, 4.0)], .30, .09), ([(2.4, 0, 3.4), (2.5, 1.7, 4.8), (2.0, 3.6, 6.0), (1.6, 5.6, 6.5)], .34, .09), ([(2.6, -.1, 3.6), (3.0, -1.8, 4.9), (3.4, -3.8, 5.8), (3.6, -5.8, 5.8)], .34, .09), ([(-1.4, -1.0, 3.9), (-2.6, .8, 5.0), (-4.2, 2.4, 5.7), (-5.8, 3.4, 5.6)], .20, .07), ([(3.3, .2, 6.0), (4.8, 1.0, 7.4), (6.6, 1.6, 8.3)], .24, .08), ([(-.6, .7, 6.7), (-1.2, -1.2, 7.4), (-1.6, -3.0, 7.6)], .18, .07)]
    for P, a, b in limbs:
        C, R = limb(P, a, b, 12, .05); n = len(C); m = max(5, int(n / 4.6))
        for i in range(m):
            j = int(lerp(.38, .97, (i + .5) / m) * (n - 1)); d = C[min(n - 1, j + 1)] - C[j - 1]; d /= np.linalg.norm(d); q = i * 2.4 + rng.uniform(-.5, .5); u = np.cross(d, [.1, .2, 1]); u /= np.linalg.norm(u); v = np.cross(d, u); o = u * math.cos(q) + v * math.sin(q); o[2] = o[2] * .5 + .10; branch(k, rng, C[j], d * .45 + o * .85, rng.uniform(1.7, 2.7), max(.05, R[j] * .55), 2, tips, bark, .8, .5, 3, .45)
        branch(k, rng, C[-1], C[-1] - C[-3], 2.2, b, 2, tips, bark, .8, .6, 3, .45)
    C = np.array([p + rng.normal(size=3) * np.array([.44, .44, .24]) for p, lv in tips for _ in range(3)]); keep = (C[:, 2] > 2.9) & (np.array([n3(c, .55, 2, 3) for c in C]) > -.05); C = C[keep]; cen = np.array([1.6, 0, 4.6]); lo, hi = np.percentile(C[:, 2], [3, 97]); print('花の札', len(C))
    def col(c, r): t = np.clip((c[:, 2] - lo) / (hi - lo), 0, 1); a = lerp(np.array([1.0, .84, .90]), np.array([1, .97, .98]), t[:, None]); return np.hstack([a * r.uniform(.93, 1.03, (len(c), 1)), lerp(.62, 1, t)[:, None]])
    k.T['bark2'] += k.T.pop('bark'); k.ao(1.5, 10, ground=0); cards(k, C, .95, 'blossom', col, lambda r, n: r.integers(0, 2, (n, 2)), cen, seed=5); k.save('sato_cherry')
def cedar():
    for nm, seed, H, wd, z0 in (('sato_cedar0', 1, 26, 4.3, 9.5), ('sato_cedar1', 2, 22, 3.8, 7.0)):
        k = Kit(); rng = np.random.default_rng(seed); seg = 20; prof = [1 + .06 * math.sin(j / seg * tau * 7) for j in range(seg)]; zs = np.linspace(-.6, H * .97, 22); k.tube([(math.sin(z * .2 + seed) * .12, 0, z) for z in zs], [(.74 * (1 - z / H) ** .85 + .05) * (1 + .75 * math.exp(-max(z, 0) / .9)) for z in zs], 'bark2', lambda v, n: lerp(CEDAR * .78, CEDAR * 1.12, np.clip(np.array([n3((p[0] * 3, p[1] * 3, p[2] * .35), 1.2, 3) for p in v]) + .5, 0, 1)[:, None]), seg=seg, prof=prof, noise=.06, nscale=1.4)
        C = []
        for z in np.arange(z0, H, .78):
            t = (z - z0) / (H - z0); R = wd * (1 - t) ** .7 * (.55 + .45 * sstep(0, .25, t)) + .3; n = max(4, int(R * 1.9)); a0 = rng.uniform(0, 6)
            for i in range(n):
                a = a0 + i * tau / n + rng.uniform(-.4, .4); r = R * rng.uniform(.45, 1.22); e = np.array([math.cos(a) * r, math.sin(a) * r, z - r * .30 + rng.uniform(-.3, .3)])
                if r > R * .8 and z < H * .8: k.tube([(math.cos(a) * r * q, math.sin(a) * r * q, z - r * .30 * q * q) for q in (0, .5, .9)], [.07, .05, .02], 'bark2', CEDAR * .8, seg=4)
                for _ in range(4 if r > R * .7 else 2): C.append(e + rng.normal(size=3) * np.array([.55, .55, .30]))
        C = np.array(C); C = np.vstack([C, C + rng.normal(size=C.shape) * np.array([.5, .5, .35])]); C[:, 2] = np.minimum(C[:, 2], H + .2); k.ao(1.2, 8, ground=0); far = np.hypot(C[:, 0], C[:, 1])
        def col(c, r): t = np.clip((c[:, 2:] - z0) / (H - z0), 0, 1); o = np.clip(np.hypot(c[:, 0], c[:, 1])[:, None] / (wd * (1.05 - t * .8)), 0, 1); return np.hstack([lerp(np.array([.50, .60, .56]), np.array([.96, 1.0, .84]), o * .75 + t * .25) * r.uniform(.86, 1.06, (len(c), 1)), lerp(.35, 1, o)])
        cards(k, C, 1.35, 'springleaf', col, lambda r, n: np.tile([0, 1], (n, 1)), np.array([0, 0, z0 + 3]), seed=seed, upb=.25); k.save(nm)
def keyaki():
    for nm, seed, H, r0, ln in (('sato_keyaki0', 5, 4.6, .34, (-.25, .1)), ('sato_keyaki1', 9, 3.6, .24, (.2, -.1))):
        k = Kit(); rng = np.random.default_rng(seed); tips = []; branch(k, rng, (0, 0, -.3), (*ln, 1), H, r0, 0, tips, hexc('#8E7A68'), .9, wind=.35); C = np.array([p + rng.normal(size=3) * .42 for p, lv in tips for _ in range(3)]); C = C[C[:, 2] > 2.4]; cen = C.mean(0) - np.array([0, 0, 1.4]); lo, hi = np.percentile(C[:, 2], [3, 97]); k.T['bark2'] = k.T.pop('bark'); k.ao(1.5, 8, ground=0)
        cards(k, C, 1.05, 'springleaf', lambda c, r: np.hstack([lerp(np.array([.70, .80, .66]), np.array([1, 1, .92]), np.clip((c[:, 2:] - lo) / (hi - lo), 0, 1)) * r.uniform(.9, 1.06, (len(c), 1)), lerp(.5, 1, np.clip((c[:, 2:] - lo) / (hi - lo), 0, 1))]), lambda r, n: np.tile([1, 1], (n, 1)), cen, seed=seed); k.save(nm)
def dapple():
    # 木漏れ日の影だけを落とす枝葉。すき間を多く残す
    k = Kit(); rng = np.random.default_rng(77); C = []
    for i in range(74): a, r = rng.uniform(0, tau), 5.6 * math.sqrt(rng.random()); c = np.array([math.cos(a) * r * 1.25, math.sin(a) * r, 5.5 + rng.uniform(-.6, .6)]); d = rng.uniform(0, tau); C += [c + np.array([math.cos(d), math.sin(d), 0]) * q + rng.normal(size=3) * .10 for q in np.linspace(-.8, .8, 4)]
    cards(k, np.array(C), .62, 'springleaf', lambda c, r: np.ones((len(c), 4)), lambda r, n: np.tile([1, 1], (n, 1)), np.array([0, 0, 0]), seed=7, upb=.9); k.save('sato_dapple')
def shrubs():
    def dome(name, mat, cell, n, size, s, seed): k = Kit(); rng = np.random.default_rng(seed); p = rng.normal(size=(n, 3)); p /= np.linalg.norm(p, axis=1)[:, None]; p[:, 2] = np.abs(p[:, 2]); C = p * s * rng.uniform(.55, 1, (n, 1)); cards(k, C, size, mat, lambda c, r: np.hstack([lerp(np.array([.70, .76, .74]), np.array([1, 1, .96]), np.clip(c[:, 2:] / s[2], 0, 1)) * r.uniform(.92, 1.05, (len(c), 1)), lerp(.45, 1, np.clip(c[:, 2:] / s[2] * 1.3, 0, 1))]), lambda r, m: np.tile(cell, (m, 1)), np.array([0, 0, -.3]), seed=seed); k.save(name)
    dome('sato_azalea', 'springleaf', [1, 0], 46, .72, np.array([.95, .85, .80]), 3); dome('sato_bush', 'springleaf', [1, 1], 44, .85, np.array([1.0, .95, .80]), 4); dome('sato_camellia', 'flowers', [1, 0], 58, .62, np.array([.72, .66, 1.12]), 5)
    def tuft(name, mat, cx, cy, n, w, h, seed, spread=.16):
        k = Kit(); rng = np.random.default_rng(seed); V, N, U, K, T = [], [], [], [], []
        for i in range(n):
            a = i * tau / n + rng.uniform(-.3, .3); d = np.array([math.cos(a), math.sin(a), 0]); o = np.array([*(rng.normal(size=2) * spread), -.03]); hh = h * rng.uniform(.75, 1.15); q = len(V); tl = np.array([*(rng.normal(size=2) * .10), 0])
            for s, z in ((-1, 0), (1, 0), (1, 1), (-1, 1)): V.append(o + d * s * w + tl * z + np.array([0, 0, z * hh])); N.append((0, 0, 1)); U.append(((cx + (s + 1) / 2) * .5, (cy + z) * .5)); K.append((*(lerp(.66, 1.0, z) * np.array([.96, 1, .92])), lerp(.45, 1, z)))
            T += [(q, q + 1, q + 2), (q, q + 2, q + 3)]
        k.raw(V, N, K, U, T, mat, occlude=False); k.save(name)
    tuft('sato_grass0', 'springgrass', 0, 0, 5, .34, .42, 1); tuft('sato_grass1', 'springgrass', 0, 0, 4, .26, .24, 2, .22); tuft('sato_daisy', 'flowers', 0, 1, 3, .34, .52, 3); tuft('sato_rape', 'flowers', 1, 1, 3, .36, .66, 4); tuft('sato_pink', 'flowers', 0, 0, 3, .28, .34, 5)

# ---- 地形・山・配置 ---------------------------------------------------------
def tensor(xs, ys, Z, name, mat, colf, uvf):
    X, Y = np.meshgrid(xs, ys); P = np.stack([X, Y, Z], -1); dx, dy = np.gradient(Z, xs, axis=1), np.gradient(Z, ys, axis=0); N = np.stack([-dx, -dy, np.ones_like(Z)], -1); N /= np.linalg.norm(N, axis=2)[..., None]; m = len(xs); i, j = np.meshgrid(np.arange(len(ys) - 1), np.arange(m - 1), indexing='ij'); a = (i * m + j).ravel(); T = np.vstack([np.stack([a, a + 1, a + m + 1], 1), np.stack([a, a + m + 1, a + m], 1)]); k = Kit(); v, n = P.reshape(-1, 3), N.reshape(-1, 3); k.raw(v, n, colf(v, n), uvf(v, n), T, mat); k.save(name)
def ground():
    xs = np.unique(np.round(np.concatenate([np.arange(-185, -32, 4), np.arange(-32, 42, .8), np.arange(42, 92, 1.7), np.arange(92, 190, 4)]), 3)); ys = np.unique(np.round(np.concatenate([np.arange(-180, -42, 4), np.arange(-42, 48, .8), np.arange(48, 118, 1.25), np.arange(118, 190, 4)]), 3)); X, Y = np.meshgrid(xs, ys); Z = height(X, Y)
    def col(v, n):
        x, y = v[:, 0], v[:, 1]; t = noise2(x, y, .09, 3, 2); g = lerp(np.array([.80, .86, .74]), np.array([1.0, 1.0, .92]), np.clip(t + .5, 0, 1)[:, None]); _, f, lv = terraced(x, y); fm = field(x, y); r = np.modf(np.abs(np.sin(lv * 12.9 + np.floor(noise2(x, y, .035, 1, 9) * 3.2) * 78.2) * 43758.5))[0]
        pal = np.array([[1.0, 1.0, .66], [.74, .94, .62], [1.0, .92, .42], [.62, .84, .66], [1.0, .80, .66]])[np.minimum((r * 5).astype(int), 4)]; g = lerp(g, pal, (fm * .9)[:, None]); ris = (sstep(.74, .82, f) * fm)[:, None]; g = lerp(g, np.array([.46, .40, .34]), ris); g *= 1 - .22 * (sstep(.22, .0, f) * fm)[:, None]; wood = sstep(3, 12, v[:, 2] - valley(x, y) - 5.0)[:, None] * (1 - fm[:, None]); return np.hstack([lerp(g, np.array([.62, .74, .56]), wood), np.ones((len(v), 1))])
    def uv(v, n):
        x, y = v[:, 0], v[:, 1]; d = dirt(x, y); c = np.exp(-(np.hypot(x - CHERRY[0] - 1.5, y - CHERRY[1]) / 8.5) ** 2) * 1.0 + np.exp(-((np.hypot(x, y + 11) / 7.5) ** 2)) * .42 + np.exp(-((np.hypot(x - 2, y - 11) / 8) ** 2)) * .30 + np.exp(-((np.hypot(x + 11, y - 16) / 6) ** 2)) * .2; return np.stack([d, np.clip(c, 0, 1)], 1)
    tensor(xs, ys, Z, 'sato_ground', 'field', col, uv)
def mountains():
    # 丸みのある里山の奥に、青い稜線を重ねる。峰は、橋の南端から見て鳥居と桜のあいだに来る
    th = np.linspace(0, tau, 361); rs = np.concatenate([np.linspace(150, 330, 26), np.linspace(340, 640, 30)]); T, R = np.meshgrid(th, rs); X, Y = np.cos(T) * R, np.sin(T) * R; bump = lambda r, w: np.exp(-((R - r) / w) ** 2)
    near = 50 * bump(262, 52) * np.clip(.80 + 1.0 * noise2(X, Y, .0085, 3, 3), .15, 1.7); far = 104 * bump(478, 78) * np.clip(.86 + .75 * noise2(X, Y, .0060, 3, 9), .25, 1.6)
    for x, y, h, w in ((96, 452, 46, 105), (10, 480, 26, 80), (215, 430, 38, 90), (60, 360, 18, 70), (-190, 420, 50, 90), (400, 200, 55, 90), (-430, 60, 60, 100), (-240, -380, 50, 100), (260, -400, 50, 100)): far = far + h * np.exp(-((X - x) ** 2 + (Y - y) ** 2) / w ** 2)
    H = np.maximum(near, far) + 6 + noise2(X, Y, .030, 4, 3) * 11 * sstep(160, 240, R) + noise2(X, Y, .09, 2, 3) * 2.2 * sstep(150, 200, R); H[-1] = -20; H[:, -1] = H[:, 0]
    P = np.stack([X, Y, H], -1).reshape(-1, 3); m = len(th); i, j = np.meshgrid(np.arange(len(rs) - 1), np.arange(m - 1), indexing='ij'); a = (i * m + j).ravel(); Q = np.vstack([np.stack([a, a + m + 1, a + 1], 1), np.stack([a, a + m, a + m + 1], 1)]); fn = np.cross(P[Q[:, 1]] - P[Q[:, 0]], P[Q[:, 2]] - P[Q[:, 0]])
    if fn[:, 2].sum() < 0: Q = Q[:, ::-1]; fn = -fn
    N = np.zeros_like(P); [np.add.at(N, Q[:, c], fn) for c in range(3)]; t = noise2(P[:, 0], P[:, 1], .045, 4)[:, None]; u = noise2(P[:, 0], P[:, 1], .012, 2, 8)[:, None]; c = lerp(hexc('#23485A'), hexc('#4A7A6C'), np.clip(t * 1.3 + .45, 0, 1)); c = lerp(c, hexc('#3F7266'), np.clip(u + .4, 0, 1) * .5); k = Kit(); k.raw(P, N, np.clip(c, 0, 1), None, Q, 'mount2'); k.save('sato_mount')
def layout():
    rng = np.random.default_rng(12); I = {}
    def put(n, x, y, r=0, s=1, z=None, dz=0): I.setdefault(n, []).extend([round(float(x), 3), round(float(height(x, y) if z is None else z) + dz, 3), round(float(y), 3), round(float(r) % 360, 1), round(float(s), 3)])
    def many(n, X, Y, S, dz=0.0):
        Z = height(X, Y) + dz
        for x, y, z, s in zip(X, Y, Z, S): I.setdefault(n, []).extend([round(float(x), 2), round(float(z), 2), round(float(y), 2), round(float(rng.uniform(0, 360)), 0), round(float(s), 2)])
    for n, x, y, z, r, s in HOUSES: put('sato_' + n, x, y, r, s, z - DROP)
    for x, y, r in ((21, 96, 170), (47, 84, 200), (74, 58, 250)): put('sato_house2', x, y, r, 1.25, dz=-.1)
    put('sato_bridge', 0, 0, z=0); put('sato_stairs', 0, 0, z=0); put('torii', *TORII, 180, .52, z=3.44 - DROP); put('hokora', *SHRINE, 168, .82, z=6.46 - DROP)
    for x in (-14.3, -7.9): put('lantern', x, 16.6, 180, .66)
    for x in (-21.0, -14.8): put('lantern', x, 40.4, 180, .52)
    put('sato_basin', *BASIN, 90, 1.0); put('sato_picnic', CHERRY[0] - 4.0, CHERRY[1] - 4.4, 12, 1, dz=.01)
    put('sato_barrel', -4.3, -7.6, 0, 1.15); put('sato_firewood', -4.1, -9.3, 84, 1.0); put('sato_barrel', -9.7, -34.6, 0, 1.0); put('sato_laundry', -14.0, 9.8, 30, 1.0); put('sato_laundry', -8.8, -36.4, 95, 1); put('sato_baskets', -15.5, 12.4, 20, 1.0); put('sato_baskets', -9.6, -25.6, 60, 1.0); put('sato_firewood', 13.6, -22.6, 40, 1)
    for x, y, s in ((-3.9, -11.3, 1.0), (-4.3, -12.6, .85), (-9.0, -34.2, 1.1), (-10.3, -24.4, .9)): put('sato_camellia', x, y, rng.uniform(0, 360), s)
    for P in ([(2.5, -8.3), (4.9, -9.2), (7.3, -10.0), (9.8, -10.5), (12.3, -10.9), (14.8, -11.1), (17.3, -11.0)], [(-2.5, -8.0), (-4.6, -7.0)], [(4.9, 9.3), (7.4, 9.9), (9.9, 10.1)]):
        for (ax, ay), (bx, by) in zip(P[:-1], P[1:]): put('sato_fence', (ax + bx) / 2, (ay + by) / 2, -math.degrees(math.atan2(by - ay, bx - ax)), math.dist((ax, ay), (bx, by)) / 2.6)
    # 岩: 川岸・川の中・石段の脇・手前
    for x in np.arange(-46, 62, .74):
        for north in (0, 1):
            if (abs(x) < 2.1) or (north and 2.4 < x < 5.0): continue
            c, w = river(x), width(x); q = 1 if north else -1; tall = 1.0 if north and x < -2 else .78
            for row in range(2 if north and x < 3 else 1): s = rng.uniform(.62, 1.12) * tall; yy = c + q * (w * 1.02 + .05 + row * .42 + rng.uniform(-.15, .25)); put('boulder%d' % rng.integers(3), x + rng.uniform(-.3, .3), yy, rng.uniform(0, 360), s, z=.12 + row * .58 + rng.uniform(-.1, .12))
            if rng.random() < .34: put('boulder%d' % rng.integers(3), x, c + q * (w - rng.uniform(.9, 1.8)), rng.uniform(0, 360), rng.uniform(.3, .62), z=-.08)
    for x, y, s, r in ((-5.6, .6, 1.25, 20), (-3.6, -2.2, .72, 60), (-9.6, 2.6, .8, 10), (5.3, 1.9, .95, 0), (8.0, -.2, 1.55, 200), (10.1, .9, .9, 80), (6.9, -3.4, .7, 30), (10.9, -3.7, 1.15, 140), (11.6, 1.3, .7, 0), (14.6, -4.0, 1.2, 40), (15.2, .2, .8, 0), (-14, 1.6, 1.2, 70), (-17, 4, .9, 0)): put('boulder1', x, y, r, s, z=-.16)
    for f in FLIGHTS[:2]:
        (ax, ay, az), (bx, by, bz), n, w = f; dx, dy = bx - ax, by - ay; L = math.hypot(dx, dy)
        for t in np.arange(0, 1.02, .75 / L):
            for q in (-1, 1): put('boulder%d' % rng.integers(3), ax + dx * t + dy / L * q * (w + .42), ay + dy * t - dx / L * q * (w + .42), rng.uniform(0, 360), rng.uniform(.42, .66), z=az + (bz - az) * t + .06)
    for x, y, s in ((-3.2, -8.0, .5), (-3.5, -12.6, .72), (-4.2, -14.0, .6), (-3.0, -10.4, .45), (3.0, -9.6, .7), (4.6, -11.0, 1.0), (6.4, -11.9, .7), (2.3, -8.1, .55), (19.6, 27.0, .9), (29.8, 25.6, .8), (18.4, 22.0, .55), (16.0, 19.6, .7), (12.4, 18.4, .55), (21.5, 14.2, .8), (-14.6, 17.6, 1.0), (-7.6, 18.0, 1.0), (-15.2, 16.4, .7), (31, 20, .8), (-23.8, 37.8, .8), (-23.9, 39.7, .6)): put('boulder%d' % rng.integers(3), x, y, rng.uniform(0, 360), s, dz=-.02)
    # 木
    big = [(-16.4, 22.6), (-5.6, 26.4), (-16.6, 28.2), (-7.4, 33.2), (-21.6, 24.4), (-3.4, 32.6), (-11.4, 41.5), (-25.4, 30.6), (-28.5, 37), (-27.5, 45), (-22.5, 48.5), (-14.5, 49.0), (-9.5, 46), (-29, 24), (-2.8, 38.6), (-31, 17), (-6.4, 40.5), (-30.5, 9), (-18, 53), (-10, 53)]
    for i, (x, y) in enumerate(big): put('sato_cedar%d' % (i % 2), x, y, rng.uniform(0, 360), rng.uniform(.9, 1.12), dz=-.1)
    put('sato_keyaki0', -13.8, -22.0, 40, 1.25); put('sato_keyaki0', 5.2, -18.6, 200, 1.4); put('sato_keyaki1', 13, -29.5, 0, 1.4); put('sato_keyaki1', -23.5, -10, 90, 1.5); put('sato_keyaki0', -23.0, 7.6, 10, 1.1); put('sato_keyaki1', 34, 34.5, 10, 1.2); put('sato_keyaki1', -4.6, -34.5, 120, 1.2); put('sato_keyaki0', 25, -17, 70, 1.3)
    put('sato_cherry', *CHERRY, 0, 1.4, dz=-.05)
    for x, y, s, n in ((6, 60, .8, 0), (17, 74, .9, 1), (30, 78, .95, 0), (2, 82, 1, 1), (42, 66, .9, 0), (12, 106, 1, 1), (24, 116, 1.1, 0), (34, 60, .7, 1), (18, 92, 1.1, 1), (52, 88, 1.1, 0), (70, 60, 1.1, 1), (64, 34, 1, 0), (76, 20, 1.1, 1), (38, 104, 1.2, 0), (56, 4, 1, 1), (-30, -14, .9, 1), (20, -34, .9, 0), (25, 66, .9, 0), (28, 69, .8, 1), (-3, 92, 1.1, 0), (0, 95, .9, 1), (27, 88, 1.0, 1), (31, 91, 1.1, 0), (5, 98, 1.0, 1), (38, 82, 1.0, 0), (22, 99, 1.1, 1), (49, 100, 1.2, 0), (54, 78, 1.0, 1), (84, 84, 1.2, 0), (12, 80, .9, 0)): put('sakura%d' % n, x, y, rng.uniform(0, 360), s, dz=-.1)
    n = 5200; X, Y = rng.uniform(-150, 175, n), rng.uniform(-150, 175, n); near = (X > -29) & (X < 42) & (Y > -40) & (Y < 46); fm = field(X, Y); f1 = noise2(X, Y, .035, 2, 14); ok = ~near & (bank(X, Y) > 3) & (np.hypot(X, Y) < 172) & np.where(fm > .4, f1 > .30, (f1 > -.42) | (np.hypot(X, Y) > 95)); d, _ = poly(X, Y, ROADS['north'][0]); ok &= d > 7; ok &= (np.abs(X - 14) > 9 + (Y - 40) * .10) | (Y < 38) | (Y > 104) | ((Y > 60) & (np.abs(X - 14) > 5) & (noise2(X, Y, .075, 2, 40) > .22)); ok &= ~((X > 38) & (np.abs(Y - 10) < 34) & (X < 62)); ok &= np.minimum.reduce([np.hypot(X - a + b * .1, Y - b + 5) for a, b in ((21, 96), (47, 84), (74, 58))]) > 13; X, Y = X[ok][:1500], Y[ok][:1500]; h = rng.random(len(X)) < .5; many('cedar0', X[h], Y[h], rng.uniform(.75, 1.25, h.sum()), -.2); many('cedar1', X[~h], Y[~h], rng.uniform(.75, 1.25, (~h).sum()), -.2)
    # 低木
    for x, y, s in ((-15.2, 19.6, 1.1), (-15.8, 21.6, 1.2), (-14.4, 21.4, .8), (-7.2, 20.2, 1.1), (-5.9, 21.8, 1.2), (-4.4, 19.6, 1.0), (-7.6, 22.8, .8), (-3.0, 21.6, .8), (-17.5, 19.0, .9), (-19.6, 34.2, 1), (-13.2, 33.4, .9), (-24.6, 41.6, 1), (-13.4, 43.0, 1), (5.4, 28.8, .8), (32, 24, .8), (-10.9, 9.2, .7), (18.6, 13.4, .7)): put('sato_azalea', x, y, rng.uniform(0, 360), s, dz=-.05)
    for x, y, s in ((-14.8, 24.2, 1.3), (-7.0, 25.0, 1.2), (-16.8, 18.0, .9), (-9.0, 28.8, 1.2), (-22, 19, 1.4), (-24.8, 12, 1.3), (-2.0, 25.8, 1.3), (-21.5, 34, 1.2), (-14.6, 38.8, 1), (-24.6, 35.4, 1.2), (-5.6, 7.4, .6), (-10.6, -8.6, .9), (-14.2, -8.4, 1.2), (-16.4, -13, 1.3), (-20.6, -24, 1.4), (-20.5, -33, 1.4), (-15, -36.8, 1.2), (3.6, -29, 1.1), (9, -27.8, 1.3), (21.6, -14, 1.2), (12.8, 37, 1.1), (24, 37.2, 1.2), (4.2, 32.6, 1.2), (36.5, 28, 1.1), (37.4, 16, 1.2), (8.0, -17.8, .8)): put('sato_bush', x, y, rng.uniform(0, 360), s, dz=-.05)
    # 草と花
    n = 60000; X, Y = rng.uniform(-29, 41, n), rng.uniform(-40, 47, n); D = dirt(X, Y); b = bank(X, Y); ok = (D < .30) & (b > .35) & ~covered(X, Y, .1); X, Y, D, b = X[ok], Y[ok], D[ok], b[ok]; view = np.exp(-(np.hypot(X - 1, Y + 9) / 14) ** 2); edge = np.exp(-b / 1.6) + (D > .02) * .9; f = noise2(X, Y, .16, 3, 31); p = .16 + .30 * edge + .30 * view + .12 * np.clip(f, 0, 1); g = rng.random(len(X)) < p * .52; tall = rng.random(len(X)) < .34 + .5 * np.exp(-b / 1.2); a = g & tall; many('sato_grass0', X[a], Y[a], rng.uniform(.7, 1.25, a.sum())); a = g & ~tall; many('sato_grass1', X[a], Y[a], rng.uniform(.8, 1.4, a.sum()))
    hill = np.exp(-(np.hypot(X - 24, Y - 17) / 9) ** 2)
    for nm, sd, bias, amt in (('sato_daisy', 41, 0, .085), ('sato_pink', 52, 0, .075), ('sato_rape', 63, hill * .45 - .28, .085)): q = noise2(X, Y, .22, 2, sd) + bias; a = rng.random(len(X)) < sstep(.18, .52, q + edge * .10 + view * .10) * amt; many(nm, X[a], Y[a], rng.uniform(.75, 1.2, a.sum()))
    pts = {'start': (-6.3, -26.2), 'sister': (-8.9, -30.4), 'viewpoint': (0, -16), 'bridge_s': (0, -7.6), 'bridge_n': (0, 8.2), 'river_look': (1.05, 1.0), 'cherry': (CHERRY[0] - 4.4, CHERRY[1] - 6.0), 'cherry_sis': (CHERRY[0] - 5.8, CHERRY[1] - 5.0), 'back': (11.6, 26.4), 'torii': (-11, 16.0), 'torii_sis': (-10.1, 15.2), 'torii_up': (-11, 24.9), 'basin': (BASIN[0] + 1.35, BASIN[1]), 'short': (-6.5, 14.6),
           'dusk': (.1, 9.6), 'door': (-7.6, -27.4), 'morning': (-3.6, 13.0), 'steps': (-10.4, 15.6), 'bell': (-18.6, 39.9), 'mirror': (-17.5, 39.6)}   # 帰り道の始まり、家の戸口、旅立ちの朝、石段の下、鈴の下、鏡の前
    Pt = [dict(name=k, p=[round(float(v), 3) for v in (x, height(x, y), y)]) for k, (x, y) in pts.items()]
    json.dump(dict(items=[dict(name=k, p=v) for k, v in I.items()], points=Pt, bound=[float(c) for p in BOUND for c in p], paths=[dict(name=k, w=w, p=[round(float(c), 2) for q in P for c in q]) for k, (P, w) in ROADS.items()]), open(os.path.join(OUT, 'village.json'), 'w')); print('MODEL village:', {k: len(v) // 5 for k, v in I.items()})
reset(); [globals()[a]() for a in sys.argv[sys.argv.index('--') + 1:]]
