"""つぐみの新しい姿(桜の和装)を、ゲームで動く VRM 1.0 にする。
blender -b --python-exit-code 1 -P Tools/blender/tsugumi_model.py -- 元の姿.glb 体格を直した tsugumi.vrm 出力.vrm

元の .glb は、髪・顔・羽織がひとつながりの面で、腕を下ろした姿勢。ここで
 1) 腰に溶け込んだ刀を外し、面を細かくしてなめらかにする  2) 髪・肌・羽織・袖に切り分ける(tsugumi_parts.py)
 3) 本編の骨組み(tsugumi_body.py)に重みを付ける  4) 顔の絵を整え、まぶた・眉・口を足す  5) 背に、桜の紋の数だけ灯る花びらを付ける
 6) VRM の情報と揺れものを書く。絵は .vrm の隣にも置く(ゲームでは、圧縮したそちらを使う)
下着にあたる内側の面は使わない。脚は不透明な靴下のまま。長さは元の座標(高さ 1)で書き、最後に SCALE 倍する"""
import bpy, bmesh, sys, os, json, math, io, pathlib, tempfile
import numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import tsugumi_body as TB, tsugumi_parts as TP
SRC, BASE, OUT = [pathlib.Path(p).resolve() for p in sys.argv[sys.argv.index("--")+1:][:3]]; TMP = pathlib.Path(tempfile.mkdtemp(prefix="tsugumi_"))
ss = lambda a, b, x: (lambda t: t*t*(3-2*t))(np.clip((np.asarray(x, float)-a)/(b-a), 0, 1))
unit = lambda v: v/np.maximum(1e-12, np.linalg.norm(v, axis=-1, keepdims=True))

# ---------- 1) 形 ----------
bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.gltf(filepath=str(SRC)); sc = bpy.context.scene
src = next(o for o in sc.objects if o.type == "MESH" and o.data.name.split(".")[0] == "Wasou"); image = next(i for i in bpy.data.images if i.size[0] > 100)
bm = bmesh.new(); bm.from_mesh(src.data); bm.transform(src.matrix_world); bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5); bm.verts.index_update(); bm.faces.index_update(); uvl = bm.loops.layers.uv.active
P = np.array([v.co[:] for v in bm.verts]); F = np.array([[v.index for v in f.verts] for f in bm.faces]); UV = np.array([[l[uvl].uv[:] for l in f.loops] for f in bm.faces])
for o in list(sc.objects): bpy.data.objects.remove(o)
TW = image.size[0]; TEX = np.array(image.pixels[:], np.float32).reshape(TW, TW, 4)[:, :, :3]      # 下の行から
part, comp = TP.split(P, F, UV, TEX)
def box(c): q = P[np.unique(F[comp == c])]; return len(q), q.min(0), q.max(0), q.mean(0)
SWORD = [c for c in range(comp.max()+1) if (box(c)[0] == 49 or box(c)[0] in (26, 19) and box(c)[3][2] > .60) and box(c)[3][1] < -.15 and 0 < box(c)[3][0] < .12]
assert len(SWORD) == 3, SWORD; keep = ~np.isin(comp, SWORD); F, UV, part, comp = F[keep], UV[keep], part[keep], comp[keep]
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
RAW = (P, F, UV, part, comp); P, F, UV, (part, comp) = finer(P, F, UV, (part, comp)); print("MESH", len(F), "tri")
HAIR, SKIN, COAT, SL, SR, INNER = range(6)
# 種類の境目は切り離す。羽織と袖は、脇の下(z=.70)から上だけをつないだままにする
def group(f): p = part[f]; return np.where(np.isin(p, (SKIN, COAT)), 1, p)
G = group(np.arange(len(F))); high = P[:, 2] > .700; Fg = np.where(np.isin(G, (1, SL, SR))[:, None] & high[F], 1, G[:, None]); key = F*1000+Fg; u, inv = np.unique(key.ravel(), return_inverse=True); V = P[u//1000]; VG = u % 1000; F = inv.reshape(-1, 3); VN = corner_normals(P, (u//1000)[F], 62)
VP = np.zeros(len(V), int); VC = np.zeros(len(V), int); VP[F.ravel()] = np.repeat(part, 3); VC[F.ravel()] = np.repeat(comp, 3)

# ---------- 2) 骨と重み。左(+x)が L ----------
g0, _ = TB.load(BASE); N0 = g0["nodes"]; R0, P0 = TB.worlds(N0); name0 = [n["name"] for n in N0]; old = {n: P0[i] for i, n in enumerate(name0)}; REST, POSE, TURN = TB.rest(old)
hum = {k: name0[v["node"]] for k, v in g0["extensions"]["VRMC_vrm"]["humanoid"]["humanBones"].items()}
for n in ("eye.L", "eye.R"): REST[n] = POSE[n] = old[n]; TURN[n] = np.eye(3)
for n in hum.values(): assert np.linalg.norm(REST[n]-old[n]) < 1e-4, (n, REST[n], old[n])      # 体格を直した本体と、骨の位置が同じ
CHAIN = {}                                      # 揺れる骨: 名前 → (親, [原画の座標での節 …])
A8 = [math.radians(-90+45*i) for i in range(8)]      # 裾の向き。0 が正面
def hem(a, z): r = np.interp(z, [.25, .33, .43, .56], [.158, .148, .112, .074]); back = np.interp(z, [.25, .56], [.022, .0]); return (math.cos(a)*r, -.062+math.sin(a)*r+max(0, math.sin(a))*back, z)
for n in ("suso", "haori"):                     # 袴の裾と、その上に掛かる羽織の裾
    for i, a in enumerate(A8): CHAIN[f"{n}{i+1}"] = ("hips", [hem(a, z) for z in (.555, .455, .355, .262)])
COLS = [-.150, -.075, 0, .075, .150]
for i, x in enumerate(COLS): CHAIN[f"hair_back{i+1}"] = ("head", [(x*k, y, z) for k, y, z in ((.55, .005, .815), (.75, .040, .735), (.95, .085, .660), (1.08, .130, .585), (1.15, .165, .515))])
for s, x in (("L", 1), ("R", -1)):
    CHAIN["hair_side."+s] = ("head", [(.062*x, -.118, .850), (.070*x, -.122, .800), (.076*x, -.120, .750)])
    CHAIN["sode."+s] = ("forearm."+s, [(.190*x, -.045, .520), (.205*x, .000, .400), (.215*x, .035, .265)])
CHAIN["braid"] = ("head", [(-.058, -.128, .835), (-.062, -.135, .775), (-.060, -.150, .715), (-.058, -.172, .655), (-.056, -.185, .590)])
CHAIN["ahoge"] = ("head", [(0, -.085, .962), (0, -.075, .998)])
CHAIN["himo"] = ("hips", [(.022, -.190, .600), (.030, -.200, .530), (.030, -.200, .455)])
BONE = {}                                       # 揺れる骨: 名前 → (親, 原画の位置)
for c, (p, L) in CHAIN.items():
    pre, sfx = (c[:-2], c[-2:]) if c.endswith((".L", ".R")) else (c, "")
    for i, q in enumerate(L): BONE[f"{pre}_{i+1}{sfx}"] = (p if i == 0 else f"{pre}_{i}{sfx}", np.array(q, float))
JN = {**{k: np.array([v[0], -(v[2]+.014)/TB.SCALE-.083, v[1]/TB.SCALE]) for k, v in POSE.items()}, **{k: v[1] for k, v in BONE.items()}}      # 原画の座標での節
x, y, z = V.T; one = np.ones(len(V)); W = [dict() for _ in V]
def add(m, d):
    idx = np.nonzero(m)[0]
    for b, w in d.items():
        w = np.broadcast_to(w, len(V))
        for i in idx:
            if w[i] > 1e-4: W[i][b] = W[i].get(b, 0)+float(w[i])
def mul(d, k): return {b: w*k for b, w in d.items()}
def mix(*ds):
    o = {}
    for d in ds:
        for b, w in d.items(): o[b] = o.get(b, 0)+w
    return o
def chain(base, zs, v):
    """v(下がるほど小さい)に沿って、節へ順に渡す"""
    n = len(zs)-1; o = {}
    for i in range(n): up = 1 if i == 0 else ss(zs[i]+(zs[i-1]-zs[i])*.35, zs[i]-(zs[i]-zs[i+1])*.35, v); dn = 0 if i == n-1 else ss(zs[i+1]+(zs[i]-zs[i+1])*.35, zs[i+1]-(zs[i+1]-zs[i+2])*.35, v); o[base(i+1)] = up*(1-dn)
    return o
ang = np.arctan2(y+.062, x); t8 = ((ang+math.pi/2)/(math.pi/4)) % 8; i8 = np.floor(t8).astype(int) % 8; f8 = ss(0, 1, t8-np.floor(t8))
def torso(cloth):
    c, s = ss(.605, .655, z), ss(.545, .590, z); hem_ = ss(.578, .515, z); body = {"chest": c, "spine": s*(1-c), "hips": (1-s)*(1-hem_)}; h = {}
    for i in range(8):
        k = np.where(i8 == i, 1-f8, 0)+np.where((i8+1) % 8 == i, f8, 0)
        for b, w in chain(lambda j: f"{cloth}{i+1}_{j}", (.555, .455, .355, .262), z).items(): h[b] = w*k*hem_*(1-s)
    return mix(body, h)
def neck(d):
    h, n = ss(.800, .838, z), ss(.752, .795, z); k = np.where((np.abs(x) < .062) | (z > .80), 1, 0)*n; return mix(mul(d, 1-k), {"head": k*h, "neck": k*(1-h)})
def arm(s):
    sg = 1 if s == "L" else -1; a, e, w = (JN[b+"."+s] for b in ("upper_arm", "forearm", "hand")); d1, d2 = e-a, w-e; L1, L2 = np.linalg.norm(d1), np.linalg.norm(d2); ax = unit(d1/L1+d2/L2); q = (V-e)@ax; f = ss(-.034, .034, q)
    return {"upper_arm."+s: 1-f, "forearm."+s: f}
def bag(s):
    b1, b2 = ss(.560, .460, z)*ss(-.075, -.035, y)*one, ss(.42, .33, z); b1 = np.maximum(b1, ss(.50, .43, z)); return b1*(1-b2), b1*b2
T_, HAKAMA = torso("haori"), torso("suso"); robe = np.isin(VP, (SKIN, COAT, SL, SR)) & (VC == 0)
# 肩: 袖に入る割合を面ごとに決め、つながった所をならしてから、胴と腕へ分ける
raw = np.where(np.isin(VP, (SL, SR)), 1, 0)*ss(.775, .715, z); raw = np.where(np.isin(VP, (SKIN, COAT)), ss(.060, .098, np.abs(x))*ss(.690, .725, z)*ss(.790, .750, z), raw); raw = np.where(np.isin(VP, (SL, SR)) & (z < .700), 1, raw)
E2 = np.unique(np.sort(np.concatenate([F[:, [0, 1]], F[:, [1, 2]], F[:, [2, 0]]]), 1), axis=0); E2 = E2[robe[E2[:, 0]] & robe[E2[:, 1]]]
for _ in range(14):
    s_, c_ = np.zeros(len(V)), np.zeros(len(V)); np.add.at(s_, E2[:, 0], raw[E2[:, 1]]); np.add.at(s_, E2[:, 1], raw[E2[:, 0]]); np.add.at(c_, E2[:, 0], 1); np.add.at(c_, E2[:, 1], 1); free = robe & (z > .665) & (c_ > 0); raw = np.where(free, .5*raw+.5*s_/np.maximum(c_, 1), raw)
for s, sg in (("L", 1), ("R", -1)):
    m = robe & (x*sg >= 0); k = raw; sh = ss(.03, .075, x*sg)*ss(.68, .73, z)*.45*(1-k); b1, b2 = (b*np.isin(VP, (SL, SR)) for b in bag(s)); a_ = mul(arm(s), 1-b1-b2)
    add(m, mix(mul(neck(T_), (1-k)*(1-sh)), {"shoulder."+s: (1-k)*sh}, mul(mix(a_, {"sode_1."+s: b1, "sode_2."+s: b2}), k)))
    m = (VP == INNER) & (x*sg > 0); b = ss(.500, .445, z)*.8; add(m, mix(mul(arm(s), 1-b), {"sode_1."+s: b}))
# 髪
hair = VP == HAIR; crown = ss(.860, .765, z)*ss(-.075, -.030, y); xc = np.clip(np.interp(x/np.interp(z, [.50, .60, .80], [1.15, 1.02, .55]), COLS, range(5)), 0, 4); ic = np.minimum(np.floor(xc).astype(int), 3); fc = xc-ic
braid = hair & (x < -.030) & (x > -.100) & (y < np.interp(z, [.55, .70, .78, .84], [-.10, -.112, -.105, -.112])) & (z < .845); lock = hair & ~braid & (y < -.075) & (np.abs(x) > .035) & (z < .865); d = {"head": 1-crown}
for i in range(5):
    k = np.where(ic == i, 1-fc, 0)+np.where(ic+1 == i, fc, 0)
    for b, w in chain(lambda j: f"hair_back{i+1}_{j}", (.815, .735, .660, .585, .515), z).items(): d[b] = w*k*crown
add(hair & ~braid & ~lock, d); kb = ss(.845, .815, z); add(braid, mix({"head": 1-kb}, mul(chain(lambda j: f"braid_{j}", (.835, .775, .715, .655, .590), z), kb)))
for s, sg in (("L", 1), ("R", -1)): kl = ss(.860, .815, z); add(lock & (x*sg > 0), mix({"head": 1-kl}, mul(chain(lambda j: f"hair_side_{j}."+s, (.850, .800, .750), z), kl)))
# そのほかの部品
info = {c: (lambda q: (len(q), q.min(0), q.max(0), q.mean(0)))(V[VC == c]) for c in np.unique(VC) if c}; big = {}
for c, (n, lo, hi, mean) in info.items():
    m = VC == c; s = "L" if mean[0] > 0 else "R"
    if hi[2]-lo[2] > .3 and hi[2] < .53 and hi[0]-lo[0] > .15:      # 脚
        for q, sg in (("L", 1), ("R", -1)): w = m & (x*sg >= 0); h, k, f = ss(.495, .525, z)*.6, ss(.245, .309, z), ss(.095, .060, z); add(w, {"hips": h, "thigh."+q: (1-h)*k, "shin."+q: (1-h)*(1-k)*(1-f), "foot."+q: (1-h)*(1-k)*f})
        big[c] = "脚"
    elif lo[2] < .01: k, t = ss(.105, .058, z), ss(-.112, -.138, y)*ss(.05, .035, z); add(m, {"shin."+s: 1-k, "foot."+s: k*(1-t), "toe."+s: k*t}); big[c] = "靴"
    elif hi[2] < .165: add(m, {"shin."+s: one}); big[c] = "靴ひも"
    elif lo[0] < -.12 and hi[0] > .12 and hi[2] < .70 and lo[2] < .35: add(m, HAKAMA); big[c] = "袴"
    elif abs(mean[0]) > .18 and .45 < mean[2] < .56 and hi[2]-lo[2] > .06:      # 手
        wr = JN["hand."+s]; k = ss(-.010, .008, (V-wr)@unit(JN["index_1."+s]*.34+JN["middle_1."+s]*.33+JN["ring_1."+s]*.33-wr)); d = {"forearm."+s: 1-k}; seg = []; tip = {}
        fig = list(TB.FINGERS); pts = {f_: [np.array(q)/1000*[1 if s == "L" else -1, 1, 1] for q in TB.FINGERS[f_]] for f_ in fig}; dist = []
        for f_ in fig: best = np.min([np.linalg.norm(V-(a+np.clip(((V-a)@(b-a))/((b-a)@(b-a)), 0, 1)[:, None]*(b-a)), axis=1) for a, b in zip(pts[f_], pts[f_][1:])], 0); dist.append(best)
        near = np.argmin(dist, 0)
        for j, f_ in enumerate(fig):
            L_ = pts[f_]; own = near == j; g_ = ss(-.0045, .0035, (V-L_[0])@unit(L_[1]-L_[0]))*own; a2, a3 = ss(-.003, .003, (V-L_[1])@unit(L_[2]-L_[0])), ss(-.003, .003, (V-L_[2])@unit(L_[3]-L_[1])); d = mix(mul(d, 1-g_), {f"{f_}_1.{s}": g_*(1-a2), f"{f_}_2.{s}": g_*a2*(1-a3), f"{f_}_3.{s}": g_*a2*a3}) if j else mix(d, {f"{f_}_1.{s}": g_*(1-a2), f"{f_}_2.{s}": g_*a2*(1-a3), f"{f_}_3.{s}": g_*a2*a3})
            if j == 0: gt = g_
        d["hand."+s] = np.clip(k-sum(np.maximum(0, d.get(f"{f_}_{i}.{s}", 0)) for f_ in fig for i in (1, 2, 3)), 0, 1); add(m, d); big[c] = "手"
    elif mean[2] > .93: k = ss(.955, .985, z); add(m, {"head": 1-k, "ahoge_1": k}); big[c] = "あほ毛"
    elif mean[2] > .85: add(m, {"head": one}); big[c] = "髪飾り"
    elif abs(mean[0]) > .18: add(m, {"sode_2."+s: one}); big[c] = "袖の房"
    elif mean[0] < -.03 and mean[1] < -.15 and .60 < mean[2] < .70: add(m, {"braid_3": .5*one, "braid_4": .5*one}); big[c] = "おさげの結び"
    elif .40 < mean[2] < .60 and mean[1] < -.15: add(m, chain(lambda j: f"himo_{j}", (.600, .530, .455), z) if hi[2] < .60 else mix(mul(HAKAMA, ss(.55, .60, z)), mul({"himo_1": one}, ss(.60, .55, z)))); big[c] = "腰の飾り"
    else:                                         # 肩の飾り・胸の結び・帯: いちばん近い布についていく
        q = V[m]; w = np.nonzero(robe)[0]; j = w[np.argmin(((V[w][:, None]-q[None])**2).sum(2).min(1))]; big[c] = "飾り"
        for i in np.nonzero(m)[0]: W[i] = dict(W[j])
print("PARTS", {k: list(big.values()).count(k) for k in dict.fromkeys(big.values())}, "重みなし", sum(not w for w in W)); assert all(W)

# ---------- 3) 絵 ----------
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
def store(a, name, small, fmt="JPEG"):
    """絵を書く。隣に置く大きい絵と、.vrm に入れる小さい絵"""
    H, K = a.shape[:2]; o = np.ones((H, K, 4), np.float32); o[..., :3] = np.clip(a, 0, 1); i = bpy.data.images.new(name, K, H, alpha=False); i.pixels.foreach_set(o.ravel()); ext = "jpg" if fmt == "JPEG" else "png"; st = sc.render.image_settings; st.file_format = fmt; st.quality = 93; sc.view_settings.view_transform = "Standard"
    p = OUT.parent/f"{name}.{ext}"; i.file_format = fmt; i.filepath_raw = str(p); i.save(quality=93); i.scale(int(K*small), int(H*small)); q = TMP/f"{name}.{ext}"; i.filepath_raw = str(q); i.save(quality=88); return q.read_bytes(), ("image/jpeg" if fmt == "JPEG" else "image/png")
# 使っていない黒いすき間を、隣の色で埋める(遠くで黒い筋が出ないように)
def covered():
    m = np.zeros((TW, TW), bool)
    for t in RAW[2]*TW-.5:
        lo, hi = np.floor(t.min(0)).astype(int), np.ceil(t.max(0)).astype(int); X, Y = np.meshgrid(np.arange(lo[0], hi[0]+1), np.arange(lo[1], hi[1]+1)); a, b, c = t; dd = (b[0]-a[0])*(c[1]-a[1])-(c[0]-a[0])*(b[1]-a[1])
        if abs(dd) < 1e-9: continue
        w1 = ((X-a[0])*(c[1]-a[1])-(c[0]-a[0])*(Y-a[1]))/dd; w2 = ((b[0]-a[0])*(Y-a[1])-(X-a[0])*(b[1]-a[1]))/dd; k = (w1 >= -.02) & (w2 >= -.02) & (w1+w2 <= 1.02); m[np.clip(Y[k], 0, TW-1), np.clip(X[k], 0, TW-1)] = True
    return m
cov = covered(); body_tex = pull(TEX, ~cov); pics = {"tsugumi_fuku": store(body_tex, "tsugumi_fuku", .25)}
# 顔: 正面から見た絵に描き直し、左右の目をそろえ、しみを消す
FS, FX, FZ = 1024, .08, .87; px = lambda X, Y: (X*900/1024, Y*900/1024)      # 画素の位置は、下調べの 900px の絵で書く
f0, u0, p0 = RAW[1], RAW[2], RAW[3]; tree = BVHTree.FromPolygons([tuple(v) for v in RAW[0]], [tuple(map(int, f)) for f in f0[p0 == SKIN]]); us = u0[p0 == SKIN]; vs_ = RAW[0][f0[p0 == SKIN]]
face = np.zeros((FS, FS, 3), np.float32); hit = np.zeros((FS, FS), bool); depth = np.full((FS, FS), np.nan)
for j in range(FS):
    for i in range(FS):
        X, Z = ((i+.5)/FS-.5)*2*FX, FZ+(.5-(j+.5)/FS)*2*FX; h = tree.ray_cast(Vector((X, -1, Z)), Vector((0, 1, 0)))
        if h[0] is None: continue
        t = vs_[h[2]]; q = np.array(h[0]); e0, e1, e2 = t[1]-t[0], t[2]-t[0], q-t[0]; d00, d01, d11, d20, d21 = e0@e0, e0@e1, e1@e1, e2@e0, e2@e1; dn = d00*d11-d01*d01
        if dn < 1e-16: continue
        b1, b2 = (d11*d20-d01*d21)/dn, (d00*d21-d01*d20)/dn; uv = us[h[2]][0]*(1-b1-b2)+us[h[2]][1]*b1+us[h[2]][2]*b2; a = uv*TW-.5; x0, y0 = np.floor(a).astype(int); fx, fy = a-[x0, y0]; g_ = lambda yy, xx: body_tex[min(max(yy, 0), TW-1), min(max(xx, 0), TW-1)]
        face[j, i] = (g_(y0, x0)*(1-fx)+g_(y0, x0+1)*fx)*(1-fy)+(g_(y0+1, x0)*(1-fx)+g_(y0+1, x0+1)*fx)*fy; hit[j, i] = True; depth[j, i] = q[1]
YY, XX = np.meshgrid(np.arange(FS)*900/FS, np.arange(FS)*900/FS, indexing="ij"); CX = 451.
def poly(pts):
    m = np.zeros((FS, FS), bool); n = len(pts)
    for i in range(n): (x1, y1), (x2, y2) = pts[i], pts[(i+1) % n]; k = ((y1 > YY) != (y2 > YY)) & (XX < (x2-x1)*(YY-y1)/((y2-y1) or 1e-9)+x1); m ^= k
    return m
def heal(m, n=3, more=None): global face; f = pull(face, m | ~hit | (more if more is not None else False)); k = soft(m, n)[..., None]; k = np.maximum(k, m[..., None]); face = face*(1-k)+f*k
def rect(a, b, c, d): return (XX > a) & (XX < c) & (YY > b) & (YY < d)
lum = face@np.array([.3, .5, .2], np.float32); eyes = rect(170, 392, 392, 545) | rect(540, 392, 716, 545); mouth = rect(392, 632, 514, 668)
heal(poly([(470, 492), (470, 385), (600, 385), (590, 412), (560, 424), (551, 440), (549, 462), (538, 475), (520, 492)]), 3, rect(170, 392, 392, 545) | rect(480, 385, 716, 545))      # 目頭の赤いしみ
heal(rect(545, 322, 712, 390) | rect(212, 330, 350, 356)); heal(mouth); eyes_only = rect(170, 392, 392, 545) | rect(540, 396, 716, 545)
blur = pull(face, np.zeros((FS, FS), bool)); 
for _ in range(40): blur = (blur+np.roll(blur, 2, 0)+np.roll(blur, -2, 0)+np.roll(blur, 2, 1)+np.roll(blur, -2, 1))/5
heal(((blur-face)@np.array([.3, .5, .2]) > .035) & ~eyes_only & hit & (YY < 700)); heal((face[..., 2] > face[..., 0]-.015) & ~eyes_only & (YY < 640) & hit)      # 点々と、髪の色の写り込み
mir = face[:, np.clip(np.round((2*CX-XX[0])*FS/900).astype(int), 0, FS-1)]; k = soft(poly([(178, 392), (376, 392), (376, 440), (366, 545), (232, 545), (178, 520)]), 9)[..., None]; face = face*(1-k)+mir*k
bare = face.copy(); hole = poly([(542, 470), (548, 400), (640, 394), (716, 418), (716, 500), (690, 542), (552, 542)]); hole |= hole[:, np.clip(np.round((2*CX-XX[0])*FS/900).astype(int), 0, FS-1)]; f = pull(face, hole | ~hit); k = np.maximum(soft(hole, 4), hole)[..., None]; bare = face*(1-k)+f*k
face = pull(face, ~hit); INK = {"lash": (.30, .13, .15), "brow": (.56, .53, .70), "line": (.60, .28, .30), "in": (.50, .16, .20), "tongue": (.86, .46, .46)}; ink = np.zeros((FS, 64*len(INK), 3), np.float32)
for i, c in enumerate(INK.values()): ink[:, i*64:i*64+64] = c
sheet = np.concatenate([face, bare, ink], 1); SW = sheet.shape[1]; pics["tsugumi_kao"] = store(sheet[::-1], "tsugumi_kao", 1); spot = lambda n: ((2*FS+64*list(INK).index(n)+32)/SW, .5)
gauge = np.zeros((64, 256, 3), np.float32); ty = np.linspace(0, 1, 64)[:, None, None]; gauge[:, :128] = np.array([.40, .33, .50])*(1-ty)+np.array([.62, .50, .66])*ty; gauge[:, 128:] = np.array([1., .36, .66])*(1-ty)+np.array([1., .95, .98])*ty; pics["tsugumi_mon"] = store(gauge, "tsugumi_mon", 1, "PNG")

# ---------- 4) 材質ごとの面 ----------
is_face = np.zeros(len(F), bool); cn = VN.mean(1); cen = V[F].mean(1); is_face = (part == SKIN) & (comp == 0) & (cen[:, 2] > .803) & (cn[:, 1] < -.10) & (np.abs(cen[:, 0]) < .062) & (cen[:, 1] < -.078)
is_skin = (part == SKIN) & (comp == 0) & ~is_face & (cen[:, 2] > .775) & (np.abs(cen[:, 0]) < .075); hands = [c for c, n in big.items() if n == "手"]; is_skin |= np.isin(comp, hands); is_hair = (part == HAIR) & (comp == 0) | np.isin(comp, [c for c, n in big.items() if n == "あほ毛"])
UV = UV.copy(); q = V[F[is_face]]; UV[is_face] = np.stack([((q[..., 0]/(2*FX)+.5)*FS)/SW, .5+(q[..., 2]-FZ)/(2*FX)], -1)
class Mesh:
    def __init__(s): s.v, s.n, s.t, s.w, s.f, s.key, s.tar = [], [], [], [], {}, {}, []
    def vert(s, p, n, t, w, k=None, tar=None):
        if k is not None and k in s.key: return s.key[k]
        i = len(s.v); s.v.append(p); s.n.append(n); s.t.append(t); s.w.append(w); s.tar.append(tar or {})
        if k is not None: s.key[k] = i
        return i
body, bits = Mesh(), Mesh(); kind = np.where(is_face, 0, np.where(is_skin, 1, np.where(is_hair, 2, 3))); NAMES = ["vrm_face", "vrm_skin", "vrm_hair", "vrm_cloth"]
for fi in range(len(F)):
    L = body.f.setdefault(NAMES[kind[fi]], [])
    for c in range(3): v = F[fi, c]; n = VN[fi, c]; t = UV[fi, c]; L.append(body.vert(V[v], n, t, W[v], (v, tuple(np.round(n, 2)), tuple(np.round(t, 5)))))
# 背の花びら: 羽織の裾の中央。面に沿わせて浮かせる
coat = np.isin(part, (COAT,)) & (comp == 0); ct = BVHTree.FromPolygons([tuple(v) for v in V], [tuple(map(int, f)) for f in F[coat]]); cf = F[coat]; PET = (0, .425); L = body.f.setdefault("vrm_petal", [])
def lay(X, Z, lift=.0022):
    h = ct.ray_cast(Vector((X, 1, Z)), Vector((0, -1, 0))); f = cf[h[2]]; q = np.array(h[0]); w = 1/np.maximum(1e-5, np.linalg.norm(V[f]-q, axis=1)); w /= w.sum(); o = {}
    for a, i in zip(w, f):
        for b, k in W[i].items(): o[b] = o.get(b, 0)+a*k
    n = np.array(h[1]); n = n if n[1] > 0 else -n; return q+n*lift, n, o
for i in range(5):
    a = math.radians(90+72*i); out = []; RAD = .044; shape = [(.10, 0), (.32, .19), (.62, .30), (.86, .27), (1.0, .13), (.90, 0), (1.0, -.13), (.86, -.27), (.62, -.30), (.32, -.19)]; ctr = (.60, 0)
    for r_, s_ in [ctr]+shape: X = PET[0]+(math.cos(a)*r_-math.sin(a)*s_)*RAD; Z = PET[1]+(math.sin(a)*r_+math.cos(a)*s_)*RAD; p, n, w = lay(X, Z); out.append(body.vert(p, n, (.426-.094*i+s_*.07, .06+.86*r_), w))
    for j in range(len(shape)): L += [out[0], out[1+j], out[1+(j+1) % len(shape)]]
# まぶた・眉・口: 顔の面に沿わせた薄い板。形は「正面の絵の画素」で決める
ftree = BVHTree.FromPolygons([tuple(v) for v in V], [tuple(map(int, f)) for f in F[(part == SKIN) & (comp == 0)]])
def on(X, Y, lift):
    wx, wz = (X/900-.5)*2*FX, FZ+(.5-Y/900)*2*FX; h = ftree.ray_cast(Vector((wx, -1, wz)), Vector((0, 1, 0)))
    if h[0] is None: return np.array([wx, -.13, wz]), np.array([0, -1., 0])
    n = np.array(h[1]); n = n if n[1] < 0 else -n; return np.array([wx, h[0][1]-lift, wz]), n
skinuv = lambda X, Y: ((FS+X*FS/900)/SW, 1-Y/900); HEADW = {"head": 1.}
MOODS = ["blink_L", "blink_R", "smile_eyes", "resolve", "angry", "sad", "surprise", "relaxed", "happy", "mouth_a", "mouth_i", "mouth_u", "mouth_e", "mouth_o"]
def grid(mat, rows, cols, at, uv, lift, normal=None):
    """at(形の名前, 列 0–1, 行 0–1) → 画素。形ごとの位置の差を、表情の動きにする"""
    I = []
    for r in range(rows+1):
        for c in range(cols+1):
            p, n = on(*at(None, c/cols, r/rows), lift); tar = {}
            for m in MOODS:
                a = at(m, c/cols, r/rows)
                if a != at(None, c/cols, r/rows): tar[m] = on(*a, lift)[0]-p
            I.append(bits.vert(p, n, uv(m_ := None, c/cols, r/rows) if False else uv(at(None, c/cols, r/rows), c/cols, r/rows), HEADW, None, tar))
    L = bits.f.setdefault(mat, [])
    for r in range(rows):
        for c in range(cols): a, b, d, e = (I[r*(cols+1)+c], I[r*(cols+1)+c+1], I[(r+1)*(cols+1)+c], I[(r+1)*(cols+1)+c+1]); L += [a, d, b, b, d, e]
bow = lambda c: 4*c*(1-c)
for s, sg in (("L", 1), ("R", -1)):
    X = lambda c: CX+sg*(543+c*(712-543)-CX)
    top = lambda c: 424-24*bow(c)-6*c; shut = lambda c: 503+32*bow(c)-10*c; arch = lambda c: 506-34*bow(c)-8*c; floor = lambda c: 524+26*bow(c)-8*c
    def edge(m, c):
        """上まぶたの下の縁"""
        if m == "blink_"+s: return shut(c)
        if m in ("smile_eyes", "happy"): return arch(c)
        part_ = {"resolve": (14, 4), "angry": (22, 2), "sad": (4, 22), "relaxed": (26, 26)}.get(m)
        return top(c) if not part_ else top(c)+6+(part_[0]*(1-c)+part_[1]*c)+bow(c)*(8 if m != "relaxed" else 16)
    low = lambda m, c: arch(c) if m in ("smile_eyes", "happy") else floor(c)
    moved = lambda m: m in ("blink_"+s, "smile_eyes", "happy", "resolve", "angry", "sad", "relaxed")
    grid("vrm_lid", 8, 14, lambda m, c, r: (X(c), top(c)-3+(edge(m, c)-top(c)+3)*r if moved(m) else top(c)-3), lambda a, c, r: skinuv(X(c), top(c)-3+(shut(c)-top(c))*r), .0011)
    grid("vrm_lid", 4, 14, lambda m, c, r: (X(c), floor(c)+(low(m, c)-floor(c))*r), lambda a, c, r: skinuv(X(c), floor(c)-40*r*bow(c)), .0011)
    thick = lambda c: 2+9*min(1, c*5)*min(1, (1-c)*7+.15)
    grid("vrm_eyes", 2, 14, lambda m, c, r: (X(c), edge(m, c)+(thick(c)*(r-.55) if moved(m) else 0)), lambda a, c, r: spot("lash"), .0016)
    def brow(m, c, r):
        inn, outn, up = {"angry": (17, -5, 3), "resolve": (12, -2, 3), "sad": (-13, 9, 0), "surprise": (0, 0, -15), "happy": (0, 0, -7), "smile_eyes": (0, 0, -4), "relaxed": (-2, 4, 0)}.get(m, (0, 0, 0)); return (CX+sg*(562+c*132-CX), 352-14*math.sin(math.pi*min(1, c*1.05)*.85)+c*c*c*22+inn*(1-c)**1.5+outn*c+up+(r-.5)*7.5*min(1, .35+c*4)*min(1, .2+(1-c)*3))
    grid("vrm_eyes", 1, 12, brow, lambda a, c, r: spot("brow"), .0013)
MOUTH = {None: (50, 657, 657, -9), "mouth_a": (37, 648, 692, -2), "mouth_i": (47, 652, 668, -5), "mouth_u": (17, 648, 668, 2), "mouth_e": (43, 650, 677, -4), "mouth_o": (25, 645, 684, 2), "happy": (50, 652, 688, -9), "smile_eyes": (54, 660, 660, -13), "surprise": (17, 647, 676, 2), "angry": (36, 652, 652, 5), "resolve": (38, 654, 654, 2), "sad": (34, 653, 653, 6), "relaxed": (52, 660, 660, -11)}
def lip(m, c, upper):
    w, a, b, e = MOUTH.get(m, MOUTH[None]); mid, open_ = (a if upper else b), b-a; k = bow(c); k = k if open_ < 3 else math.sqrt(max(0, k)) if not upper else k; corner = a+e+open_*.12; return CX+(c-.5)*2*w, corner+(mid-corner)*k
tk = lambda c: 1.0+3.2*min(1, c*6)*min(1, (1-c)*6)
grid("vrm_eyes", 4, 14, lambda m, c, r: (lip(m, c, True)[0], lip(m, c, True)[1]*(1-r)+lip(m, c, False)[1]*r), lambda a, c, r: spot("tongue" if r > .7 else "in"), .0010)
for up in (True, False): grid("vrm_eyes", 1, 14, lambda m, c, r: (lip(m, c, up)[0], lip(m, c, up)[1]+(r-.5)*tk(c)), lambda a, c, r: spot("line"), .0014)

# ---------- 5) 書き出し。形は原画の姿勢のままで、骨だけを基本姿勢にする ----------
HN = list(hum.values()); keepn = [i for i, n in enumerate(name0) if n in HN or n in ("root", "tsugumi_rig")]; par0 = TB.parents(N0); nodes = []; idx = {}
for i in keepn: n = {k: v for k, v in N0[i].items() if k in ("name", "translation", "rotation")}; idx[n["name"]] = len(nodes); nodes.append(n)
def child(p, c): nodes[p].setdefault("children", []).append(c)
for i in keepn:
    if i in par0: child(idx[name0[par0[i]]], idx[name0[i]])
RESTR = {n: R0[name0.index(n)] for n in HN}; BINDR = {n: TURN[n]@RESTR[n] for n in HN}; BINDP = {n: POSE[n] for n in HN}; RESTP = {n: REST[n] for n in HN}
SWAY = {"L": 1, "R": -1}
for b, (p, q) in BONE.items():                 # 揺れる骨: 原画では向きなし。袖だけは、腕を開いた姿勢でも下がるように立て直す
    BINDP[b] = TB.W(q); BINDR[b] = np.eye(3)
    if p in HN:
        d = RESTR[p]@BINDR[p].T; RESTP[b] = RESTP[p]+d@(BINDP[b]-BINDP[p]); RESTR[b] = d
        if b.startswith("sode"): s = SWAY[b[-1]]; a = math.radians(24*s); RESTR[b] = np.array([[math.cos(a), -math.sin(a), 0], [math.sin(a), math.cos(a), 0], [0, 0, 1]])
    else: RESTR[b] = RESTR[p]; RESTP[b] = RESTP[p]+RESTR[p]@(BINDP[b]-BINDP[p])
    L_ = RESTR[p].T@(RESTP[b]-RESTP[p]); r = TB.quat(RESTR[p].T@RESTR[b]); idx[b] = len(nodes); nodes.append({"name": b, "translation": [round(float(v), 7) for v in L_], "rotation": [round(float(v), 7) for v in r]}); child(idx[p], idx[b])
joints = [n for n in HN if not n.startswith("eye")]+list(BONE); jn = {n: i for i, n in enumerate(joints)}; BIN = bytearray(); g = {"asset": {"version": "2.0", "generator": "Tools/blender/tsugumi_model.py"}, "accessors": [], "bufferViews": [], "buffers": [{}]}
def buf(b, target=None):
    while len(BIN) % 4: BIN.append(0)
    v = {"buffer": 0, "byteOffset": len(BIN), "byteLength": len(b)}
    if target: v["target"] = target
    BIN.extend(b); g["bufferViews"].append(v); return len(g["bufferViews"])-1
def acc(a, t, ct, target=None, box_=False):
    e = {"bufferView": buf(a.tobytes(), target), "componentType": ct, "count": len(a), "type": t}
    if box_: e["min"], e["max"] = a.min(0).tolist(), a.max(0).tolist()
    g["accessors"].append(e); return len(g["accessors"])-1
dirv = lambda n: np.stack([n[:, 0], n[:, 2], -n[:, 1]], 1); g["images"], g["textures"] = [], []; tex = {}
for n, (b, mime) in pics.items(): tex[n] = len(g["textures"]); g["images"].append({"bufferView": buf(b), "mimeType": mime, "name": n}); g["textures"].append({"sampler": 0, "source": len(g["images"])-1})
g["samplers"] = [{"magFilter": 9729, "minFilter": 9987}]; g["materials"] = []; mat = {}
def material(n, t, shade, line=None, width=.0012, shift=0., toony=.94, rim=.09):
    q = {"index": tex[t]}; m = dict(specVersion="1.0", transparentWithZWrite=False, renderQueueOffsetNumber=0, shadeColorFactor=list(shade), shadeMultiplyTexture=dict(q), shadingToonyFactor=toony, shadingShiftFactor=shift, giEqualizationFactor=.9, matcapFactor=[0, 0, 0], parametricRimColorFactor=[rim, rim, rim*1.2], parametricRimFresnelPowerFactor=3., parametricRimLiftFactor=0., rimLightingMixFactor=1., outlineWidthMode="none")
    if line: m.update(outlineWidthMode="worldCoordinates", outlineWidthFactor=width, outlineColorFactor=list(line), outlineLightingMixFactor=0.)
    mat[n] = len(g["materials"]); g["materials"].append(dict(name=n, doubleSided=True, pbrMetallicRoughness=dict(baseColorTexture=q, baseColorFactor=[1, 1, 1, 1], metallicFactor=0, roughnessFactor=1), extensions={"KHR_materials_unlit": {}, "VRMC_materials_mtoon": m}))
material("vrm_face", "tsugumi_kao", (.93, .72, .72), (.21, .07, .07), .0011, .28, .88); material("vrm_skin", "tsugumi_fuku", (.88, .66, .68), (.21, .07, .07), .0011)
material("vrm_hair", "tsugumi_fuku", (.56, .53, .82), (.13, .12, .33)); material("vrm_cloth", "tsugumi_fuku", (.62, .54, .74), (.10, .06, .10)); material("vrm_petal", "tsugumi_mon", (1, 1, 1), rim=0.)
material("vrm_lid", "tsugumi_kao", (.93, .72, .72), None, 0, .28, .88); material("vrm_eyes", "tsugumi_kao", (1, 1, 1), rim=0.)
def mesh(M, name):
    v = TB.W(np.array(M.v)).astype("<f4"); n = unit(dirv(np.array(M.n))).astype("<f4"); t = np.array(M.t, np.float32); t = np.stack([t[:, 0], 1-t[:, 1]], 1).astype("<f4"); J, Wt = np.zeros((len(v), 4), "<u2"), np.zeros((len(v), 4), "<f4")
    for i, w in enumerate(M.w):
        q = sorted(w.items(), key=lambda a: -a[1])[:4]; s = sum(a[1] for a in q)
        for k, (b, a) in enumerate(q): J[i, k], Wt[i, k] = jn[b], a/s
    prims = []
    for m, L in M.f.items():
        use, ix = np.unique(np.array(L), return_inverse=True); a = {"POSITION": acc(v[use], "VEC3", 5126, 34962, True), "NORMAL": acc(n[use], "VEC3", 5126, 34962), "TEXCOORD_0": acc(t[use], "VEC2", 5126, 34962), "JOINTS_0": acc(J[use], "VEC4", 5123, 34962), "WEIGHTS_0": acc(Wt[use], "VEC4", 5126, 34962)}
        # ゲームの座標は左右を裏返さないので、面の向きもそのまま
        p = {"attributes": a, "indices": acc(ix.astype("<u4"), "SCALAR", 5125, 34963), "material": mat[m]}
        if M is bits: p["targets"] = [{"POSITION": acc(np.stack([(lambda d: dirv(d[None])[0]*TB.SCALE)(M.tar[i][k]) if k in M.tar[i] else np.zeros(3) for i in use]).astype("<f4"), "VEC3", 5126, None, True)} for k in MOODS]
        prims.append(p)
    e = {"name": name, "primitives": prims}
    if M is bits: e["extras"] = {"targetNames": MOODS}
    g.setdefault("meshes", []).append(e); idx[name] = len(nodes); nodes.append({"name": name, "mesh": len(g["meshes"])-1, "skin": 0}); child(idx["tsugumi_rig"], idx[name]); print("BUILD", name, len(v), "点", {m: len(L)//3 for m, L in M.f.items()})
mesh(body, "Tsugumi_body"); mesh(bits, "Tsugumi_eyes"); ib = np.zeros((len(joints), 16), "<f4")
for n, i in jn.items(): X = np.eye(4); X[:3, :3] = BINDR[n].T; X[:3, 3] = -BINDR[n].T@BINDP[n]; ib[i] = X.T.ravel()
g["skins"] = [{"inverseBindMatrices": acc(ib, "MAT4", 5126), "joints": [idx[n] for n in joints], "skeleton": idx["root"]}]; g["nodes"] = nodes; g["scenes"] = [{"name": "Scene", "nodes": [idx["tsugumi_rig"]]}]; g["scene"] = 0
fn = idx["Tsugumi_eyes"]
def expr(b, blink="none", mouth_="none", extra=None): e = dict(isBinary=False, overrideBlink=blink, overrideLookAt="none", overrideMouth=mouth_); e.update({"morphTargetBinds": [dict(node=fn, index=MOODS.index(k), weight=w) for k, w in b.items()]} if b else {}); e.update(extra or {}); return e
PRE = dict(happy=expr({"happy": 1}, "block", "block"), relaxed=expr({"relaxed": 1}, "block"), sad=expr({"sad": 1}, "block"), angry=expr({"angry": 1}, "block", "block"), surprised=expr({"surprise": 1}, "none", "block"), blink=expr({"blink_L": 1, "blink_R": 1}), blinkLeft=expr({"blink_L": 1}), blinkRight=expr({"blink_R": 1}), **{a: expr({"mouth_"+b: 1}) for a, b in (("aa", "a"), ("ih", "i"), ("ou", "u"), ("ee", "e"), ("oh", "o"))})
CUS = dict(eyeSmile=expr({"smile_eyes": 1}, "block"), mouthOpen=expr({"mouth_a": 1}, "none", "block"), resolve=expr({"resolve": 1}, "block", "block"), gauge=expr({}, extra={"textureTransformBinds": [dict(material=mat["vrm_petal"], scale=[1, 1], offset=[.47, 0])]}))
x0 = g0["extensions"]["VRMC_vrm"]; meta = dict(x0["meta"], name="灯野つぐみ 桜の和装", version="3.0")
g["extensions"] = {"VRMC_vrm": dict(specVersion="1.0", meta=meta, humanoid=dict(humanBones={k: dict(node=idx[v]) for k, v in hum.items()}), firstPerson=dict(meshAnnotations=[dict(node=idx[n], type="auto") for n in ("Tsugumi_body", "Tsugumi_eyes")]), lookAt=x0["lookAt"], expressions=dict(preset=PRE, custom=CUS))}
def ball(b, a, r, c=None, off=(0, 0, 0)):
    f = lambda q: [round(float(v), 5) for v in RESTR[b].T@(q+np.array(off)-RESTP[b])]; return dict(node=idx[b], shape={"capsule": dict(offset=f(a), radius=r, tail=f(c))} if c is not None else {"sphere": dict(offset=f(a), radius=r)})
T = RESTP; up = np.array([0, 1., 0]); COL = [ball("head", T["head"]+up*.11, .088, off=(0, 0, .01)), ball("neck", T["neck"], .045, T["head"]), ball("chest", T["chest"], .098, T["neck"]-up*.045, (0, 0, -.004)), ball("spine", T["spine"]-up*.06, .100, T["chest"], (0, 0, -.004))]
for s in "LR": COL += [ball("thigh."+s, T["thigh."+s]-up*.06, .082, T["shin."+s]), ball("shin."+s, T["shin."+s], .066, T["foot."+s]), ball("upper_arm."+s, T["upper_arm."+s], .055, T["forearm."+s])]
GR = {"head": [0, 1, 2, 3], "arms": [6, 9], "legs": [4, 5, 7, 8]}; order = list(GR); springs = []
def sway(names, stiff, grav, drag, hit_, groups, calm=False):
    last = names[-1]; q = CHAIN_END[last]; idx[last+"_end"] = len(nodes); nodes.append({"name": last+"_end", "translation": [round(float(v), 6) for v in RESTR[last].T@q]}); child(idx[last], idx[last+"_end"])
    springs.append(dict(name=names[0], **({"center": idx["hips"]} if calm else {}),      # calm: 体の移動と回転にはつられない(踏み込んでも回っても、裾がめくれない)
                        joints=[dict(node=idx[n], hitRadius=hit_, stiffness=stiff, gravityPower=grav, gravityDir=[0, -1, 0], dragForce=drag) for n in names+[last+"_end"]], colliderGroups=[order.index(k) for k in groups]))
CHAIN_END = {}
for c, (p, L) in CHAIN.items():
    pre, sfx = (c[:-2], c[-2:]) if c.endswith((".L", ".R")) else (c, ""); ns = [f"{pre}_{i+1}{sfx}" for i in range(len(L))]
    if len(ns) > 2: gone = ns.pop(); CHAIN_END[ns[-1]] = RESTR[ns[-1]]@(BINDP[gone]-BINDP[ns[-1]])
    else: gone = ns.pop(); CHAIN_END[ns[-1]] = RESTR[ns[-1]]@(BINDP[gone]-BINDP[ns[-1]])
    k = ("suso", "haori", "hair_back", "hair_side", "sode", "braid", "ahoge", "himo"); st = dict(suso=(1.5, .22, .24, .012, ["legs"], True), haori=(1.5, .22, .24, .036, ["legs"], True), hair_back=(2.4, .40, .28, .018, ["head", "arms"]), hair_side=(1.2, .10, .20, .012, ["head"]), sode=(.55, .85, .34, .015, ["legs"]), braid=(1.1, .25, .22, .018, ["head"]), ahoge=(1.2, 0., .20, .0, []), himo=(.7, .6, .3, .010, ["legs"]))[next(q for q in k if c.startswith(q))]; sway(ns, *st)
g["extensions"]["VRMC_springBone"] = dict(specVersion="1.0", colliders=COL, colliderGroups=[dict(name=k, colliders=v) for k, v in GR.items()], springs=springs); g["extensionsUsed"] = ["KHR_materials_unlit", "VRMC_vrm", "VRMC_springBone", "VRMC_materials_mtoon"]; TB.save(OUT, g, BIN); print("MODEL", OUT.name, OUT.stat().st_size//1024, "KB")
