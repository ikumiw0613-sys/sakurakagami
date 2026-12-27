# 桜・杉・低木・草。幹はうねる枝の管、花と葉は札(カード)を枝先に茂らせる
import sys, os; sys.path.insert(0, os.path.dirname(__file__)); from common import *
BARK, BARK2 = hexc('#5A4450'), hexc('#6E4C44')
def cards(k, C, size, mat, col, cell, centre, cen_w=.6, jit=.35, seed=0, upb=0.0, flat=.0):
    """札をまとめて置く。法線は樹冠の中心から外向き=ふんわり丸い陰影になる"""
    r = np.random.default_rng(seed); C = np.asarray(C, float); n = len(C); s = size * r.uniform(.75, 1.25, n); d = r.normal(size=(n, 3)); d[:, 2] *= 1 - flat; d /= np.linalg.norm(d, axis=1)[:, None]
    a = np.cross(d, r.normal(size=(n, 3))); a /= np.linalg.norm(a, axis=1)[:, None]; b = np.cross(d, a); O = C - centre; O /= np.linalg.norm(O, axis=1)[:, None] + 1e-6; V, N, U, K = [], [], [], []
    cc = cell(r, n); cv = col(C, r)
    for sx, sy, u, v in ((-1, -1, 0, 0), (1, -1, 1, 0), (1, 1, 1, 1), (-1, 1, 0, 1)):
        V.append(C + (a * sx + b * sy) * s[:, None] * .5); q = O * cen_w + (a * sx + b * sy) * jit + np.array([0, 0, upb]); N.append(q / np.linalg.norm(q, axis=1)[:, None]); U.append(np.stack([(cc[:, 0] + u) * .5, (cc[:, 1] + v) * .5], 1)); K.append(cv)
    V, N, U, K = (np.stack(x, 1).reshape(n * 4, -1) for x in (V, N, U, K)); i = np.arange(n)[:, None] * 4; T = np.vstack([i + [0, 1, 2], i + [0, 2, 3]]); k.raw(V, N, K, U, T, mat, occlude=False)
def branch(k, rng, p, d, L, r, lv, tips, bark, spread=.75, droop=0.0, maxlv=3, wind=.32):
    n = max(6, int(L / .32)); P, R = [np.array(p)], [r]; d = np.array(d, float); d /= np.linalg.norm(d); w = rng.normal(size=3) * wind; st = L / n
    for i in range(n):
        t = (i + 1) / n; w = w * .72 + rng.normal(size=3) * wind * .55; d = d + w * st * (1.0 if lv else .5) + np.array([0, 0, (.10 if lv < 2 else -.05) - droop * lv * .06]) * st; d /= np.linalg.norm(d); P.append(P[-1] + d * st); R.append(r * (1 - t * (.52 if lv < maxlv else .85)))
        if lv >= maxlv - 1 and t > .22: tips.append((P[-1].copy(), lv))
    seg = (18, 12, 8, 5)[min(lv, 3)]; prof = [1 + .13 * math.sin(j / seg * tau * 3 + lv) + .07 * math.sin(j / seg * tau * 5) for j in range(seg)]
    if lv == 0: R = [q * (1 + 1.05 * math.exp(-i * st / .55)) for i, q in enumerate(R)]
    k.tube(P, R, 'bark', lambda v, n_: bark[None] * (1 + .22 * np.array([n3(q, 3, 3) for q in v])[:, None]) * lerp(1, 1.12, np.clip(n_[:, 2:], 0, 1)), seg=seg, prof=prof, uvlen=.35, noise=.05 * r / .5 if lv < 2 else 0, nscale=2.6)
    if lv < maxlv:
        m = (5, 5, 5)[lv] if L > 1.2 else 3
        for i in range(m):
            t = lerp(.34 if lv else .45, 1.0, (i + .6) / m); j = min(n, int(t * n)); q = P[j]; dd = P[j] - P[max(0, j - 1)]; dd /= np.linalg.norm(dd); a = i * 2.4 + rng.uniform(-.5, .5); u = np.cross(dd, [.1, .2, 1]); u /= np.linalg.norm(u); v = np.cross(dd, u); out = u * math.cos(a) + v * math.sin(a); out[2] = out[2] * .55 + .12
            branch(k, rng, q, dd * (1 - spread * .55) + out * spread, L * rng.uniform(.52, .74), R[j] * rng.uniform(.52, .7), lv + 1, tips, bark, spread, droop, maxlv, wind)
def sakura(name, seed, H, r0, lean, per, size, spread=.95, fore=False):
    k = Kit(); rng = np.random.default_rng(seed); tips = []; branch(k, rng, (0, 0, -.3), (lean[0], lean[1], 1), H, r0, 0, tips, BARK, spread, droop=.2, wind=.42)
    for i in range(7): a = i * tau / 7 + rng.uniform(-.3, .3); L = r0 * rng.uniform(3.0, 5.0); k.tube([(math.cos(a + t * .5) * L * t, math.sin(a + t * .5) * L * t, r0 * .75 * (1 - t) ** 1.6 - .06) for t in np.linspace(.05, 1, 10)], [r0 * .5 * (1 - t * .8) for t in np.linspace(0, 1, 10)], 'bark', BARK * .95, seg=8, noise=.05)
    C = []
    for p, lv in tips:
        for _ in range(per): C.append(p + rng.normal(size=3) * np.array([.50, .50, .26]) * size)
    C = np.array(C); C = C[(C[:, 2] > 2.1) & (np.array([n3(c, .62, 2, seed) for c in C]) > -.10)]; cen = C.mean(0) - np.array([0, 0, 1.2]); lo, hi = np.percentile(C[:, 2], [3, 97])
    def col(c, r): t = np.clip((c[:, 2] - lo) / (hi - lo), 0, 1); rad = np.clip(np.linalg.norm(c - cen, axis=1) / 5, 0, 1); a = lerp(np.array([.90, .72, .86]), np.array([1, .96, .98]), (t * .55 + rad * .45)[:, None]); return np.hstack([a * r.uniform(.90, 1.04, (len(c), 1)), lerp(.45, 1, t * .5 + rad * .5)[:, None]])
    k.ao(1.5, 10, ground=0); cards(k, C, size, 'blossom', col, lambda r, n: r.integers(0, 2, (n, 2)), cen, seed=seed); k.save(name)
def cedar(name, seed, H, wd):
    k = Kit(); rng = np.random.default_rng(seed); k.tube([(math.sin(z * .3) * .1, 0, z) for z in np.linspace(-.5, H * .97, 14)], [.34 * (1 - t) + .03 for t in np.linspace(0, 1, 14)], 'bark', BARK2, seg=8); C, Z = [], []
    for z in np.arange(H * .14, H, .46):
        t = (z - H * .16) / (H * .84); R = wd * (1 - t) ** .8 + .15; n = max(5, int(R * 5.5)); a0 = rng.uniform(0, 6)
        for i in range(n): a = a0 + i * tau / n + rng.uniform(-.2, .2); C.append((math.cos(a), math.sin(a), z, R * rng.uniform(.7, 1.12)))
    V, N, U, K, T = [], [], [], [], []
    for a, b, z, R in C:                                   # 枝1本=根元から外へ垂れる札
        o = np.array([a * R * .15, b * R * .15, z]); e = np.array([a * R, b * R, z - R * .34]); s = np.array([-b, a, 0]) * (R * .55 + .30); up = np.array([0, 0, .30]); q = len(V); tt = z / H
        for p, u, v in ((o - s, 0, 0), (o + s, 1, 0), (e + s + up, 1, 1), (e - s + up, 0, 1)): V.append(p); nn = np.array([p[0], p[1], R * .55 + .2]); N.append(nn / np.linalg.norm(nn)); U.append((u * .5, .5 + v * .5)); out = v; K.append(np.append(lerp(np.array([.62, .72, .80]), np.array([1, 1, .94]), out * .7 + tt * .3), lerp(.35, 1, out)))
        T += [(q, q + 1, q + 2), (q, q + 2, q + 3)]; q = len(V); hv = np.array([0, 0, R * .34 + .22])          # 横から見ても厚みが出る縦の札
        for p, u, v in ((o + hv * .55, 0, 0), (o - hv * .75, 1, 0), (e - hv * .75, 1, 1), (e + hv * .55, 0, 1)): V.append(p); nn = np.array([p[0], p[1], R * .4 + .1]); N.append(nn / np.linalg.norm(nn)); U.append((u * .5, .5 + v * .5)); K.append(np.append(lerp(np.array([.60, .70, .80]), np.array([.96, .98, .94]), v * .7 + tt * .3), lerp(.35, 1, v)))
        T += [(q, q + 1, q + 2), (q, q + 2, q + 3)]
    k.raw(V, N, K, U, T, 'leaf', occlude=False); k.save(name)
def bush():
    k = Kit(); rng = np.random.default_rng(3); p = rng.normal(size=(64, 3)); p /= np.linalg.norm(p, axis=1)[:, None]; p[:, 2] = np.abs(p[:, 2]); C = p * [1.0, 1.0, .75] * rng.uniform(.6, 1, (64, 1))
    cards(k, C, .95, 'leaf', lambda c, r: np.hstack([lerp(np.array([.62, .74, .80]), np.array([1, 1, .92]), np.clip(c[:, 2:], 0, 1)) * r.uniform(.9, 1.05, (len(c), 1)), lerp(.4, 1, np.clip(c[:, 2:] * 1.3, 0, 1))]), lambda r, n: np.tile([1, 1], (n, 1)), np.array([0, 0, -.3])); k.save('bush')
def grass():
    k = Kit(); rng = np.random.default_rng(4); V, N, U, K, T = [], [], [], [], []
    for i in range(7):
        a = i * tau / 7 + rng.uniform(-.3, .3); d = np.array([math.cos(a), math.sin(a), 0]); o = np.array([*(rng.normal(size=2) * .16), -.03]); w, h = .32, rng.uniform(.38, .62); q = len(V)
        for s, z in ((-1, 0), (1, 0), (1, 1), (-1, 1)): V.append(o + d * s * w + np.array([0, 0, z * h])); N.append((0, 0, 1)); U.append(((s + 1) * .25, z * .5)); K.append((*(lerp(.55, 1.0, z) * np.array([.9, 1, .95])), lerp(.4, 1, z)))
        T += [(q, q + 1, q + 2), (q, q + 2, q + 3)]
    k.raw(V, N, K, U, T, 'leaf', occlude=False); k.save('grass')
reset(); J = {'sakura0': lambda: sakura('sakura0', 21, 5.2, .52, (.30, .12), 6, .92), 'sakura1': lambda: sakura('sakura1', 8, 4.3, .40, (-.22, .1), 6, .90), 'sakura2': lambda: sakura('sakura2', 34, 6.4, .74, (.34, .16), 7, .88, 1.05), 'plants': lambda: (cedar('cedar0', 1, 14, 2.9), cedar('cedar1', 2, 11, 2.6), bush(), grass())}
[J[a]() for a in sys.argv[sys.argv.index('--') + 1:]]
