# 花や葉の札と、うねる枝。桜・杉・里の木が共用する
import sys, os; sys.path.insert(0, os.path.dirname(__file__)); from common import *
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
