"""つぐみと母の変換(tsugumi_model.py・haha.py)が、いっしょに使う道具。ひとつながりの形の面と、貼ってある絵を整える"""
import math
import numpy as np
ss = lambda a, b, x: (lambda t: t*t*(3-2*t))(np.clip((np.asarray(x, float)-a)/(b-a), 0, 1))
unit = lambda v: v/np.maximum(1e-12, np.linalg.norm(v, axis=-1, keepdims=True))
def corner_normals(P, F, limit):
    a, b, c = P[F[:, 0]], P[F[:, 1]], P[F[:, 2]]; n = unit(np.cross(b-a, c-a)); ang = np.stack([np.arccos(np.clip((unit(P[F[:, (i+1) % 3]]-P[F[:, i]])*unit(P[F[:, (i+2) % 3]]-P[F[:, i]])).sum(1), -1, 1)) for i in range(3)], 1)
    order = np.argsort(F.ravel(), kind="stable"); vs = F.ravel()[order]; start = np.searchsorted(vs, np.arange(len(P)+1)); out = np.zeros((len(F), 3, 3)); lim = math.cos(math.radians(limit))
    for v in range(len(P)):
        k = order[start[v]:start[v+1]]
        if not len(k): continue
        f, i = k//3, k % 3; N = n[f]; w = (N@N.T > lim)*ang[f, i][None]; out[f, i] = w@N
    return unit(out)
def finer(P, F, UV, tags):
    """面を4つに割る。辺のまん中は、両端の丸みに沿わせる(元の頂点は動かさない)"""
    n = corner_normals(P, F, 62); ed = {}; mid = []; cnt = []; E = np.zeros_like(F)
    for i in range(3):
        a, b = F[:, i], F[:, (i+1) % 3]; pa, pb = P[a], P[b]; d = pb-pa; m = (pa+pb)/2+((-(d*n[:, i]).sum(1)[:, None]*n[:, i])+((d*n[:, (i+1) % 3]).sum(1)[:, None]*n[:, (i+1) % 3]))/8
        for f in range(len(F)):
            k = (min(a[f], b[f]), max(a[f], b[f]))
            if k not in ed: ed[k] = len(mid); mid.append(np.zeros(3)); cnt.append(0)
            q = ed[k]; mid[q] = mid[q]+m[f]; cnt[q] += 1; E[f, i] = q+len(P)
    M = np.array(mid)/np.array(cnt)[:, None]; uv = (UV+UV[:, [1, 2, 0]])/2; C = lambda x, y, z: np.stack([x, y, z], 1); a, b, c = F.T; x, y, z = E.T; A, B_, C_ = UV[:, 0], UV[:, 1], UV[:, 2]; X, Y, Z = uv[:, 0], uv[:, 1], uv[:, 2]
    return np.concatenate([P, M]), np.concatenate([C(a, x, z), C(x, b, y), C(z, y, c), C(x, y, z)]), np.concatenate([C(A, X, Z), C(X, B_, Y), C(Z, Y, C_), C(X, Y, Z)]), [np.tile(t, 4) for t in tags]
def pull(img, hole):
    """穴を、まわりの色からなめらかに埋める"""
    a, w = img*(~hole)[..., None], (~hole).astype(np.float32); L = []
    while min(a.shape[:2]) > 2:
        L.append((a, w)); h, k = a.shape[0]//2*2, a.shape[1]//2*2; a = sum(a[i:h:2, j:k:2] for i in (0, 1) for j in (0, 1)); w = sum(w[i:h:2, j:k:2] for i in (0, 1) for j in (0, 1)); s = np.maximum(w, 1e-6); a = a/s[..., None]*np.minimum(w, 1)[..., None]; w = np.minimum(w, 1)
    a = a/np.maximum(w, 1e-6)[..., None]
    for b, w in reversed(L):
        H, K = b.shape[:2]; yy, xx = np.clip((np.arange(H)+.5)/2-.5, 0, a.shape[0]-1), np.clip((np.arange(K)+.5)/2-.5, 0, a.shape[1]-1); y0, x0 = np.floor(yy).astype(int), np.floor(xx).astype(int); y1, x1 = np.minimum(y0+1, a.shape[0]-1), np.minimum(x0+1, a.shape[1]-1); fy, fx = (yy-y0)[:, None, None], (xx-x0)[None, :, None]
        up = (a[y0][:, x0]*(1-fx)+a[y0][:, x1]*fx)*(1-fy)+(a[y1][:, x0]*(1-fx)+a[y1][:, x1]*fx)*fy; a = b+up*(1-w)[..., None]
    return a
def soft(m, n):
    m = m.astype(np.float32)
    for _ in range(n): m = (m+np.roll(m, 1, 0)+np.roll(m, -1, 0)+np.roll(m, 1, 1)+np.roll(m, -1, 1))/5
    return m
