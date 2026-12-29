"""母のモデルを、ゲームで動く VRM 1.0 にする。
blender -b --python-exit-code 1 -P Tools/blender/haha.py -- 元の姿.glb Assets/Haha/haha.vrm [確認用の画像を置くフォルダ]

元の .glb は、腕を下ろした形だけで、骨も表情もない。ここで
 1) 面を細かくしてなめらかにする  2) 袖・首・着物を見分けて、骨と重みを付ける  3) 髪に隠れて崩れていた片目を反対の目からそろえ、まぶたと口を足す
 4) 腕を横へ開いた姿勢で書き出し、VRM の情報と揺れものを足す
絵は haha_*.png としても隣に置く(ゲームでは、圧縮したこちらを使う)。元の .glb は書き換えない。長さは元の座標(高さ 1)で書き、最後に SCALE 倍する"""
import bpy, bmesh, sys, os, json, math, struct, pathlib, tempfile
import numpy as np
from mathutils import Vector, Matrix, Quaternion
from mathutils.bvhtree import BVHTree
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from mesh_tools import ss, unit, corner_normals, finer, pull, soft
argv = sys.argv[sys.argv.index("--")+1:]; SRC, OUT = (pathlib.Path(p).resolve() for p in argv[:2]); LOOK = pathlib.Path(argv[2]).resolve() if len(argv) > 2 else None
D, C = bpy.data, bpy.context; TMP = pathlib.Path(tempfile.mkdtemp(prefix="haha_")); OUT.parent.mkdir(parents=True, exist_ok=True)
SCALE = 1.66               # つぐみより少し高い背になる倍率
META = dict(name="母", version="1.0", authors=["未設定"], licenseUrl="https://vrm.dev/licenses/1.0/", avatarPermission="onlyAuthor", allowExcessivelyViolentUsage=False, allowExcessivelySexualUsage=False,
            commercialUsage="personalNonProfit", allowPoliticalOrReligiousUsage=False, allowAntisocialOrHateUsage=False, creditNotation="required", allowRedistribution=False, modification="prohibited")   # つぐみ・ひわと同じ、いちばん厳しい条件

# ---------- 1) 形 ----------
bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.gltf(filepath=str(SRC)); vl = C.view_layer
src = next(o for o in C.scene.objects if o.type == "MESH"); image = next(i for i in D.images if i.size[0] > 100); TW = image.size[0]
TEX = np.empty(TW*TW*4, np.float32); image.pixels.foreach_get(TEX); TEX = TEX.reshape(TW, TW, 4)[..., :3].copy()      # 下の行から
bm = bmesh.new(); bm.from_mesh(src.data); bm.transform(src.matrix_world); uvl = bm.loops.layers.uv.active; bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5); bm.verts.index_update()
P = np.array([v.co[:] for v in bm.verts]); F = np.array([[v.index for v in f.verts] for f in bm.faces]); UV = np.array([[l[uvl].uv[:] for l in f.loops] for f in bm.faces]); bm.free()
for o in list(D.objects): D.objects.remove(o)
def groups(n, pairs):
    g = list(range(n))
    def f(i):
        while g[i] != i: g[i] = g[g[i]]; i = g[i]
        return i
    for a, b in pairs: g[f(a)] = f(b)
    return np.unique([f(i) for i in range(n)], return_inverse=True)[1]
vc = groups(len(P), [(f[i], f[i+1]) for f in F for i in (0, 1)]); num = np.bincount(vc); main = num.argmax(); comp = vc[F[:, 0]]; assert (len(P), num[main]) == (5284, 1550), "別の形です"
# 着物・首すじ・頭を、色とつながりで見分ける。袖は、脇の下(z=.712)より下で胴とつながっていない
cen = P[F].mean(1); q = (np.einsum("kc,fcd->fkd", np.random.default_rng(1).dirichlet((1, 1, 1), 24), UV)*TW).astype(int) % TW; col = np.median(TEX[q[..., 1], q[..., 0]], 1); M = comp == main
skin = M & (col[:, 0] > .80) & (col[:, 2] < .80) & (col[:, 0]-col[:, 2] > .13) & (cen[:, 2] > .775) & (np.abs(cen[:, 0]) < .06)
def side(m):
    """m の面だけをたどった、つながりの番号"""
    e = {}
    for f in np.nonzero(m)[0]:
        for i in range(3): e.setdefault((min(F[f, i], F[f, (i+1) % 3]), max(F[f, i], F[f, (i+1) % 3])), []).append(f)
    return groups(len(F), [(l[0], x) for l in e.values() for x in l[1:]])
g = side(M & ~skin); low = np.nonzero(M & (cen[:, 2] < .2))[0][0]; robe = M & (g == g[low])
g = side(robe & (cen[:, 2] < .712)); part = np.zeros(len(F), int); HEAD_, SKIN, ROBE, SL, SR, HAND, FOOT, HAIR, LOCK, PIN, BOW = range(11); SIDE = {"L": 1, "R": -1}
part[M] = HEAD_; part[skin] = SKIN; part[robe] = ROBE
for s, sg in SIDE.items(): k = np.nonzero(robe & (cen[:, 2] < .60) & (cen[:, 0]*sg > .135))[0][0]; part[robe & (g == g[k])] = SL if sg > 0 else SR; assert (g == g[k]).sum() < 900, "袖が胴とつながっています"
for c in range(num.size):
    m = comp == c; v = P[vc == c]; mid = v.mean(0)
    if c == main: continue
    part[m] = HAND if num[c] == 290 else FOOT if mid[2] < .06 else LOCK if num[c] == 116 else HAIR if num[c] == 1283 or mid[1] < 0 and mid[2] > .85 else PIN if mid[2] > .85 and mid[2] < .91 else HEAD_ if mid[2] > .85 else BOW
print("PARTS", {n: int((part == i).sum()) for i, n in enumerate(("頭", "肌", "着物", "左袖", "右袖", "手", "足", "髪", "おくれ毛", "かんざしの房", "帯の飾り"))})
RAW = (P, F, UV, part, comp); P, F, UV, (part, comp) = finer(P, F, UV, (part, comp)); print("MESH", len(F), "tri")
CLASS = np.array([0, 0, 1, 1, 1, 2, 3, 4, 5, 6, 7])       # 頭と肌、着物と袖は、つながったまま。ほかの境目では切り離す
key = F*10+CLASS[part][:, None]; u, inv = np.unique(key.ravel(), return_inverse=True); V = P[u//10]; F0 = F; F = inv.reshape(-1, 3); VP = np.zeros(len(V), int); VP[F.ravel()] = np.repeat(part, 3); N = corner_normals(P, F0, 62)

# ---------- 2) 骨と重み ----------
B = {}                     # 名前: (根もと, 先, 親)
def bone(n, a, b, p=None): B[n] = (Vector(a), Vector(b), p)
bone("hips", (0, -.025, .545), (0, -.027, .60)); bone("spine", (0, -.027, .60), (0, -.024, .69), "hips"); bone("chest", (0, -.024, .69), (0, -.016, .815), "spine"); bone("neck", (0, -.016, .815), (0, -.022, .860), "chest"); bone("head", (0, -.022, .860), (0, -.022, .985), "neck")
FINGERS = {"index": [(165, -46, 497), (174, -49, 468), (172, -53, 452.5), (163.2, -57.7, 430)], "middle": [(166, -36, 495), (175, -37.5, 464), (171.7, -41, 450), (160.3, -46.4, 428)], "ring": [(166, -26, 494), (172.5, -26, 464), (168.5, -29, 449), (157.3, -34.7, 434)],
           "little": [(164, -17, 490), (168.5, -14.8, 467), (165.5, -16, 457.5), (156.8, -21, 448)], "thumb": [(152, -36, 512), (154.5, -50, 492), (157.4, -59, 475), (162.5, -62.5, 453.5)]}      # 節の位置(1/1000)。手の断面の中心をたどって測った
for s, x in SIDE.items():
    m = lambda *p: (p[0]*x, *p[1:]); bone("shoulder."+s, m(.018, -.016, .785), m(.078, -.010, .775), "chest"); bone("upper_arm."+s, m(.078, -.010, .775), m(.112, -.002, .655), "shoulder."+s); bone("forearm."+s, m(.112, -.002, .655), m(.152, -.022, .530), "upper_arm."+s); bone("hand."+s, m(.152, -.022, .530), m(.166, -.037, .495), "forearm."+s)
    for n, J in FINGERS.items():
        for i in range(3): bone(f"{n}_{i+1}.{s}", m(*np.array(J[i])/1000), m(*np.array(J[i+1])/1000), f"{n}_{i}.{s}" if i else "hand."+s)
    bone("thigh."+s, m(.045, -.020, .530), m(.0455, -.010, .290), "hips"); bone("shin."+s, m(.0455, -.010, .290), m(.0465, .034, .066), "thigh."+s); bone("foot."+s, m(.0465, .034, .066), m(.0475, -.028, .028), "shin."+s); bone("toe."+s, m(.0475, -.028, .028), m(.0475, -.056, .026), "foot."+s)
    # 揺れるもの: 袖のたもと、耳の前のおくれ毛
    bone("sode_1."+s, m(.132, .015, .590), m(.130, .040, .545), "forearm."+s); bone("sode_2."+s, m(.130, .040, .545), m(.125, .062, .497), "sode_1."+s)
    bone("lock_1."+s, m(.041, -.052, .902), m(.044, -.060, .863), "head"); bone("lock_2."+s, m(.044, -.060, .863), m(.041, -.062, .824), "lock_1."+s)
bone("pin_1", (.074, .045, .915), (.0745, .046, .868), "head")
seg = lambda n: (np.array(B[n][0]), np.array(B[n][1])); X, Y, Z = V.T; one = np.ones(len(V)); W = [{} for _ in V]
def along(n): a, b = seg(n); d = b-a; return (V-a)@d/(d@d)
def near(n): a, b = seg(n); return np.linalg.norm(V-(a+np.clip(along(n), 0, 1)[:, None]*(b-a)), axis=1)
def add(m, d):
    for b, w in d.items():
        w = np.broadcast_to(w, len(V))
        for i in np.nonzero(m & (w > 1e-4))[0]: W[i][b] = W[i].get(b, 0)+float(w[i])
mul = lambda d, k: {b: w*k for b, w in d.items()}
def mix(*ds):
    o = {}
    for d in ds:
        for b, w in d.items(): o[b] = o.get(b, 0)+w
    return o
h, k, l = ss(.469, .572, Z), ss(.248, .332, Z), ss(-.070, .070, X); c, t = ss(.695, .750, Z), ss(.580, .630, Z)
TORSO = {"chest": c, "spine": (1-c)*t, "hips": (1-c)*(1-t)*h, **{f"{b}.{s}": (1-c)*(1-t)*(1-h)*(k if b == "thigh" else 1-k)*(l if s == "L" else 1-l) for b in ("thigh", "shin") for s in "LR"}}
# 肩: 袖に入る割合を面ごとに決め、つながった所をならしてから、胴と腕へ分ける
slv = np.isin(VP, (SL, SR)); robe = VP == ROBE; cloth = slv | robe; raw = np.where(slv, 1., np.where(robe, ss(.066, .100, np.abs(X))*ss(.690, .722, Z)*ss(.812, .770, Z), 0)); low = slv & (Z < .69)
E = np.unique(np.sort(np.concatenate([F[:, [0, 1]], F[:, [1, 2]], F[:, [2, 0]]]), 1), axis=0); E = E[cloth[E[:, 0]] & cloth[E[:, 1]]]; free = cloth & (Z > .665) & ~low; cnt = np.maximum(1, np.bincount(E.ravel(), minlength=len(V)))
for _ in range(16): raw = np.where(free, .5*raw+.5*(np.bincount(E[:, 0], raw[E[:, 1]], len(V))+np.bincount(E[:, 1], raw[E[:, 0]], len(V)))/cnt, raw)
for s, x in SIDE.items():
    m = cloth & (X*x >= 0); a, e = seg("upper_arm."+s); w = seg("forearm."+s)[1]; f = ss(-.036, .036, (V-e)@unit(unit(e-a)+unit(w-e))); s0, s1 = np.array(B["sode_1."+s][0]), np.array(B["sode_2."+s][1]); t = (V-s0)@(s1-s0)/((s1-s0)@(s1-s0)); b1, b2 = ss(.10, .50, t)*slv, ss(.45, .90, t)
    sh = ss(.022, .070, X*x)*ss(.71, .775, Z)*.45; add(m, mix(mul(mix(mul(TORSO, 1-sh), {"shoulder."+s: sh}), 1-raw), mul({"upper_arm."+s: (1-f)*(1-b1), "forearm."+s: f*(1-b1), "sode_1."+s: b1*(1-b2), "sode_2."+s: b1*b2}, raw)))
    # 手: 手首の先で手へ、付け根を越えたら、いちばん近い指へ
    m = (VP == HAND) & (X*x > 0); u_ = along("hand."+s); h = ss(-.25, .20, u_); fig = list(FINGERS); own = np.argmin([np.min([near(f"{n}_{i}.{s}") for i in (1, 2, 3)], 0) for n in fig], 0); d = {"forearm."+s: 1-h}; rest = h
    for j, n in enumerate(fig):
        r = [along(f"{n}_{i}.{s}") for i in (1, 2, 3)]; g = (own == j)*ss(*((-.10, .45) if n != "thumb" else (.0, .7)), r[0])*h; a2, a3 = ss(-.2, .2, r[1]), ss(-.2, .2, r[2]); d.update({f"{n}_1.{s}": g*(1-a2), f"{n}_2.{s}": g*a2*(1-a3), f"{n}_3.{s}": g*a2*a3}); rest = rest-g
    d["hand."+s] = rest; add(m, d)
    k = ss(.105, .060, Z); m = (VP == FOOT) & (X*x > 0); add(m, {"shin."+s: 1-k, "foot."+s: k})
    k, t = ss(.905, .880, Z), ss(.875, .845, Z); add((VP == LOCK) & (X*x > 0), {"head": 1-k, "lock_1."+s: k*(1-t), "lock_2."+s: k*t})
h = np.maximum(ss(.848, .872, Z), ss(-.046, -.060, Y)*(Z > .842)); n = ss(.800, .840, Z); add(np.isin(VP, (HEAD_, SKIN)), {"head": h, "neck": (1-h)*n, "chest": (1-h)*(1-n)}); add(VP == HAIR, {"head": one}); add(VP == PIN, {"head": ss(.900, .922, Z), "pin_1": ss(.922, .900, Z)}); add(VP == BOW, {"spine": one})
assert all(W), sum(not w for w in W)

# ---------- 3) 絵 ----------
def store(a, name, small, size=2048):
    """隣に置く大きい絵と、.vrm に入れる小さい絵。a は下の行から"""
    def write(a, path): i = D.images.new(name, a.shape[1], a.shape[0], alpha=False); o = np.ones((*a.shape[:2], 4), np.float32); o[..., :3] = np.clip(a, 0, 1); i.pixels.foreach_set(o.ravel()); i.file_format = "PNG"; i.filepath_raw = str(path); i.save(); return i
    def half(a, w):
        while a.shape[1] > w: a = (a[::2, ::2]+a[1::2, ::2]+a[::2, 1::2]+a[1::2, 1::2])/4
        return a
    write(half(a, size), OUT.parent/(name+".png")); i = write(half(a, small), TMP/(name+".png")); return i
def cover(uv, w, tri=None, ok=None):
    """面が使っている画素。tri と ok を渡すと、形の上の位置が ok に当てはまる所だけ"""
    m = np.zeros((w, w), bool)
    for n, t in enumerate(uv*w-.5):
        lo, hi = np.floor(t.min(0)).astype(int), np.ceil(t.max(0)).astype(int); xx, yy = np.meshgrid(np.arange(lo[0], hi[0]+1), np.arange(lo[1], hi[1]+1)); a, b, c = t; dd = (b[0]-a[0])*(c[1]-a[1])-(c[0]-a[0])*(b[1]-a[1])
        if abs(dd) < 1e-9: continue
        w1 = ((xx-a[0])*(c[1]-a[1])-(c[0]-a[0])*(yy-a[1]))/dd; w2 = ((b[0]-a[0])*(yy-a[1])-(xx-a[0])*(b[1]-a[1]))/dd; k = (w1 >= -.02) & (w2 >= -.02) & (w1+w2 <= 1.02)
        if ok: k &= ok(tri[n][0]+w1[..., None]*(tri[n][1]-tri[n][0])+w2[..., None]*(tri[n][2]-tri[n][0]))
        m[np.clip(yy[k], 0, w-1), np.clip(xx[k], 0, w-1)] = True
    return m
P1, F1, U1, p1, _ = RAW; c1 = P1[F1].mean(1); body_tex = pull(TEX, ~cover(U1, TW))      # 使っていない黒いすき間を、隣の色で埋める(遠くで黒い筋が出ないように)
m = np.isin(p1, (HEAD_, SKIN)) & (c1[:, 2] < .91) & (c1[:, 2] > .78) & (c1[:, 1] < .0); cheek = cover(U1[m], TW, P1[F1[m]], lambda p: (p[..., 2] < .905) & ((p[..., 2] < .8945) | (np.abs(p[..., 0]) > .0395))); blue = cheek & (body_tex[..., 2] > body_tex[..., 0]-.10); blue = soft(blue, 16) > .012; f = pull(body_tex, blue | ~cheek); k = (soft(blue, 3)*cheek)[..., None]; body_tex = body_tex*(1-k)+f*k      # 頬に描き込まれた髪の筋
lock = cover(U1[p1 == LOCK], TW); pale = soft(lock & (body_tex[..., 0] > .46), 5) > .02; f = pull(body_tex, pale | ~lock); k = (soft(pale, 2)*lock)[..., None]; body_tex = body_tex*(1-k)+f*k      # おくれ毛に写り込んだ肌の色
# 顔: 正面から見た絵に描き直す。画素の位置は、下調べの 800px の絵で書く(上の行から)
FS, FX, FZ = 1024, .058, .898; sel = np.isin(p1, (HEAD_, SKIN)); us, vs = U1[sel], P1[F1[sel]]; tree = BVHTree.FromPolygons([tuple(v) for v in P1], [tuple(map(int, f)) for f in F1[sel]]); face = np.zeros((FS, FS, 3), np.float32); hit = np.zeros((FS, FS), bool)
for j in range(FS):
    for i in range(FS):
        h = tree.ray_cast(Vector((((i+.5)/FS-.5)*2*FX, -1, FZ+(.5-(j+.5)/FS)*2*FX)), Vector((0, 1, 0)))
        if h[0] is None: continue
        t = vs[h[2]]; e0, e1, e2 = t[1]-t[0], t[2]-t[0], np.array(h[0])-t[0]; d00, d01, d11, d20, d21 = e0@e0, e0@e1, e1@e1, e2@e0, e2@e1; dn = d00*d11-d01*d01
        if dn < 1e-16: continue
        b1, b2 = (d11*d20-d01*d21)/dn, (d00*d21-d01*d20)/dn; a = (us[h[2]][0]*(1-b1-b2)+us[h[2]][1]*b1+us[h[2]][2]*b2)*TW-.5; x0, y0 = np.floor(a).astype(int); fx, fy = a-[x0, y0]; g_ = lambda yy, xx: body_tex[min(max(yy, 0), TW-1), min(max(xx, 0), TW-1)]
        face[j, i] = (g_(y0, x0)*(1-fx)+g_(y0, x0+1)*fx)*(1-fy)+(g_(y0+1, x0)*(1-fx)+g_(y0+1, x0+1)*fx)*fy; hit[j, i] = True
YY, XX = np.meshgrid(np.arange(FS)*800/FS, np.arange(FS)*800/FS, indexing="ij"); CX = 400.
def poly(pts):
    m = np.zeros((FS, FS), bool); n = len(pts)
    for i in range(n): (x1, y1), (x2, y2) = pts[i], pts[(i+1) % n]; m ^= ((y1 > YY) != (y2 > YY)) & (XX < (x2-x1)*(YY-y1)/((y2-y1) or 1e-9)+x1)
    return m
def heal(a, m, n=4, more=False): f = pull(a, m | ~hit | more); k = np.maximum(soft(m, n), m)[..., None]; return a*(1-k)+f*k
flip = lambda a: a[:, ::-1]
k = soft(poly([(140, 222), (352, 222), (352, 300), (338, 415), (150, 415), (118, 330)]), 12)[..., None]; face = face*(1-k)+flip(face)*k      # 崩れた右目と眉を、左から写す
m = poly([(586, 584), (586, 546), (628, 500), (662, 420), (700, 420), (682, 500), (642, 592), (610, 604)]); face = heal(face, m | flip(m), 8)      # 頬の筋の残り
EYE = poly([(466, 392), (472, 360), (520, 316), (600, 304), (668, 330), (668, 366), (620, 410), (500, 412)]); MOUTH = poly([(292, 606), (400, 622), (516, 596), (516, 630), (400, 668), (292, 640)])
bare = heal(face, EYE | flip(EYE)); shown = heal(face, MOUTH); face_, bare = pull(shown, ~hit), pull(bare, ~hit)      # 顔に貼る絵(口なし)と、まぶた・唇に使う絵(目なし・口あり)
INK = {"lash": (.20, .12, .10), "in": (.46, .15, .17), "tongue": (.80, .42, .40)}; ink = np.repeat(np.repeat(np.array([list(INK.values())], np.float32), FS, 0), FS//3, 1); ink = np.concatenate([ink, ink[:, -1:]], 1); ink = np.concatenate([ink, np.tile(np.array(INK["lash"], np.float32), (FS, FS, 1))], 1)
SW = 2*FS; spot = lambda n: ((list(INK).index(n)+.5)*(FS//3)/SW, .25); IM = {"haha_kao": store(np.concatenate([np.concatenate([face_, bare], 1), ink])[::-1], "haha_kao", FS), "haha_kimono": store(body_tex, "haha_kimono", TW//4)}      # 上の段に顔2枚、下の段に色見本

# ---------- 4) まぶたと口。顔の面に沿わせた薄い板で、ふだんは目に付かない ----------
ftree = BVHTree.FromPolygons([tuple(v) for v in V], [tuple(map(int, f)) for f in F[np.isin(part, (HEAD_, SKIN))]]); MOODS = ["blink", "smile_eyes", "mouth_a", "mouth_i", "mouth_u", "mouth_e", "mouth_o"]
def on(px, py, lift):
    x, z = (px/800-.5)*2*FX, FZ+(.5-py/800)*2*FX; h = ftree.ray_cast(Vector((x, -1, z)), Vector((0, 1, 0))); return np.array([x, h[0][1]-lift, z])
at_face = lambda px, py: (px/800/2, 1-py/800/2); at_bare = lambda px, py: (.5+px/800/2, 1-py/800/2)
class Bits: v, t, f, tar = [], [], {}, []
def grid(mat, rows, cols, at, uv, lift):
    """at(形の名前, 列 0–1, 行 0–1) → 画素。形ごとの位置の差を、表情の動きにする"""
    base = len(Bits.v)
    for r in range(rows+1):
        for c in range(cols+1):
            a = at(None, c/cols, r/rows); p = on(*a, lift); Bits.v.append(p); Bits.t.append(uv(c/cols, r/rows)); Bits.tar.append({m: on(*b, lift)-p for m in MOODS for b in [at(m, c/cols, r/rows)] if b != a})
    L = Bits.f.setdefault(mat, [])
    for r in range(rows):
        for c in range(cols): a = base+r*(cols+1)+c; b, d, e = a+1, a+cols+1, a+cols+2; L += [(a, d, b), (b, d, e)]
bow = lambda c: 4*c*(1-c); EYES = ("blink", "smile_eyes")
for sg in (1, -1):         # 目頭から目じりへ
    ex = lambda c: CX+sg*(67+c*195); top = lambda c: np.interp(c, [0, .15, .3, .5, .75, 1], [383, 344, 327, 317, 314, 333]); floor = lambda c: np.interp(c, [0, .15, .35, .6, .8, 1], [390, 401, 406, 405, 394, 352])
    line = lambda m, c: 384+15*bow(c)-14*c if m == "blink" else 384-15*bow(c)-10*c      # 閉じた目 / 笑った目
    grid("lid", 8, 16, lambda m, c, r: (ex(c), top(c)+((line(m, c)-top(c))*r if m in EYES else 0)), lambda c, r: at_bare(ex(c), top(c)+(line("blink", c)-top(c))*r), .0007)
    grid("lid", 5, 16, lambda m, c, r: (ex(c), floor(c)+((line(m, c)-floor(c))*r if m in EYES else 0)), lambda c, r: at_bare(ex(c), floor(c)-25*r*bow(c)), .0007)
    fat = lambda c: 1.5+7*min(1, c*4)*min(1, (1-c)*6+.12); grid("feature", 2, 16, lambda m, c, r: (ex(c), line(m, c)+fat(c)*(r-.55) if m in EYES else top(c)), lambda c, r: spot("lash"), .0011)
# 口: 描いてある口の線を上下の唇に分け、線ごと動かす。開くと、あいだに口の中が見える
seam = lambda c: np.interp(c, [0, .1, .3, .5, .7, .9, 1], [622, 630, 638, 640, 636, 623, 611]); OPEN = {"mouth_a": (.66, 5, 27), "mouth_i": (.98, 3, 9), "mouth_u": (.46, 3, 13), "mouth_e": (.92, 4, 18), "mouth_o": (.56, 7, 25)}
def lip(m, c, up):
    w, a, b = OPEN.get(m, (1, 0, 0)); k = math.sqrt(max(0, bow(c))); x = 308+c*192; return 404+(x-404)*w, seam(c)+(1-w)*(626-seam(c))*.6+(-a if up else b)*k
grid("feature", 5, 18, lambda m, c, r: (lip(m, c, 1)[0], lip(m, c, 1)[1]*(1-r)+lip(m, c, 0)[1]*r), lambda c, r: spot("tongue" if r > .65 else "in"), .0006)
for up, e in ((1, -14), (0, 20)): grid("lid", 2, 18, lambda m, c, r: (lambda q: (q[0], q[1]+e*r))(lip(m, c, up)), lambda c, r: at_bare(308+c*192, seam(c)+e*r), .0010)

# ---------- 5) Blender の形にする ----------
LOOKS = dict(face=((.93, .74, .70), (.30, .12, .10), "haha_kao"), skin=((.90, .69, .66), (.30, .12, .10), "haha_kimono"), hair=((.60, .56, .80), (.10, .07, .16), "haha_kimono"), cloth=((.66, .60, .76), (.13, .08, .16), "haha_kimono"), lid=((.93, .74, .70), None, "haha_kao"), feature=((1, 1, 1), None, "haha_kao")); MAT = {}
for k, (_, _, t) in LOOKS.items(): m = D.materials.new("vrm_"+k); m.use_nodes = True; m.use_backface_culling = False; i = m.node_tree.nodes.new("ShaderNodeTexImage"); i.image = IM[t]; b = m.node_tree.nodes["Principled BSDF"]; m.node_tree.links.new(i.outputs[0], b.inputs["Base Color"]); b.inputs["Roughness"].default_value = 1; m.node_tree.nodes.active = i; MAT[k] = m
cen, fn = V[F].mean(1), N.mean(1); head = np.isin(part, (HEAD_, SKIN)) & (comp == main); is_face = head & (cen[:, 2] > .846) & (cen[:, 2] < .953) & (np.abs(cen[:, 0]) < .041) & (fn[:, 1] < -.22) & (cen[:, 1] < np.where(cen[:, 2] < .862, -.056, -.035))
q = (np.einsum("kc,fcd->fkd", np.random.default_rng(1).dirichlet((1, 1, 1), 12), UV)*TW).astype(int) % TW; col = np.median(TEX[q[..., 1], q[..., 0]], 1); dark = col[:, 0] < .70
kind = np.where(is_face, 0, np.where((part == HAND) | (part == SKIN) | head & ~dark, 1, np.where(np.isin(part, (HAIR, LOCK)) | head, 2, 3))); names = ["face", "skin", "hair", "cloth"]
q = V[F[is_face]]; UV = UV.copy(); UV[is_face] = np.stack([(q[..., 0]/(2*FX)+.5)/2, 1-(.5-(q[..., 2]-FZ)/(2*FX))/2], -1)
def make(name, v, f, uv, kinds, ks, normals=None):
    me = D.meshes.new(name); me.from_pydata([tuple(p) for p in v], [], [tuple(map(int, t)) for t in f]); me.uv_layers.new(name="UV0").data.foreach_set("uv", np.asarray(uv, np.float32).ravel())
    for k in kinds: me.materials.append(MAT[k])
    me.polygons.foreach_set("material_index", ks); me.shade_smooth(); assert len(me.polygons) == len(f)
    if normals is not None: me.normals_split_custom_set([tuple(n) for n in normals.reshape(-1, 3)])
    o = D.objects.new(name, me); C.scene.collection.objects.link(o); return o
body = make("Haha_body", V, F, UV, names, kind, N); fs = [t for k in ("lid", "feature") for t in Bits.f[k]]; face = make("Haha_face", Bits.v, fs, [Bits.t[i] for t in fs for i in t], ["lid", "feature"], [0]*len(Bits.f["lid"])+[1]*len(Bits.f["feature"]))
face.shape_key_add(name="Basis")
for m in MOODS: face.shape_key_add(name=m).data.foreach_set("co", np.array([p+t.get(m, 0) for p, t in zip(Bits.v, Bits.tar)], np.float32).ravel())
def active(*obs):
    bpy.ops.object.select_all(action="DESELECT")
    for o in obs: o.select_set(True)
    vl.objects.active = obs[0]
R = D.objects.new("haha_rig", D.armatures.new("rig")); C.scene.collection.objects.link(R); active(R); bpy.ops.object.mode_set(mode="EDIT")
for n, (a, b, p) in B.items():
    e = R.data.edit_bones.new(n); e.head, e.tail = a, b
    if p: e.parent = R.data.edit_bones[p]
bpy.ops.object.mode_set(mode="OBJECT")
for o, w in ((body, W), (face, [{"head": 1.}]*len(Bits.v))):
    G = {n: o.vertex_groups.new(name=n) for n in B if o is body or n == "head"}
    for i, d in enumerate(w):
        d = sorted(d.items(), key=lambda a: -a[1])[:4]; t = sum(a[1] for a in d)
        for n, a in d: G[n].add([i], a/t, "REPLACE")
    o.parent = R; o.modifiers.new("Armature", "ARMATURE").object = R; print("BUILD", o.name, len(o.data.polygons), "tri")

# ---------- 確かめる絵 ----------
def aim(n, to): p = R.pose.bones[n]; vl.update(); d = (p.tail-p.head).normalized(); q = d.rotation_difference(Vector(to).normalized()).to_matrix().to_4x4(); h = Matrix.Translation(p.head); p.matrix = h@q@h.inverted()@p.matrix; vl.update()
def reset():
    for p in R.pose.bones: p.matrix_basis = Matrix()
    vl.update()
def look(name, views):
    sc = C.scene; sc.render.engine = "BLENDER_WORKBENCH"; sh = sc.display.shading; sh.light = "FLAT"; sh.color_type = "TEXTURE"; sh.show_object_outline = False; sc.view_settings.view_transform = "Standard"; sc.render.resolution_x, sc.render.resolution_y = 560, 800
    cam = D.objects.get("eye") or D.objects.new("eye", D.cameras.new("eye"))
    if not cam.users_collection: sc.collection.objects.link(cam)
    sc.camera = cam; cam.data.type = "ORTHO"
    for v, (a, z, h) in views.items(): cam.data.ortho_scale = h; a = math.radians(a); cam.location = (math.sin(a)*5, -math.cos(a)*5, z); cam.rotation_euler = (math.pi/2, 0, a); sc.render.filepath = str(LOOK/f"{name}_{v}.png"); bpy.ops.render.render(write_still=True)
if LOOK:
    LOOK.mkdir(parents=True, exist_ok=True); V3 = {"front": (0, .5, 1.06), "side": (90, .5, 1.06), "diag": (40, .5, 1.06)}; look("stand", {**V3, "back": (180, .5, 1.06)})
    for s, x in SIDE.items(): [aim(f"{n}.{s}", (x, 0, 0)) for n in ("upper_arm", "forearm", "hand")]
    look("tpose", {"front": V3["front"], "back": (180, .5, 1.06)}); reset()
    for s, x in SIDE.items(): aim("thigh."+s, (0, -1, -.1)); aim("shin."+s, (0, 1, -.12)); aim("upper_arm."+s, (.15*x, -.35, -.9)); aim("forearm."+s, (-.35*x, -.9, -.25)); aim("hand."+s, (-.4*x, -.9, -.2))
    look("sit", V3); reset(); aim("thigh.L", (.02, -.4, -.9)); aim("shin.L", (0, -.05, -1)); aim("thigh.R", (0, .3, -.95)); aim("shin.R", (0, .6, -.8)); look("walk", V3); reset()
    for k in ("", "blink", "smile_eyes", "mouth_a", "mouth_i", "mouth_o"):
        if k: face.data.shape_keys.key_blocks[k].value = 1
        look("face_"+(k or "plain"), {"head": (0, .905, .15), "diag": (35, .905, .15)})
        if k: face.data.shape_keys.key_blocks[k].value = 0

# ---------- 6) 腕を横へ開いて書き出す。形は元のままで、骨だけを基本姿勢にする ----------
for s, x in SIDE.items():
    for n in ["upper_arm", "forearm", "hand"]+[f"{f}_{i}" for f in ("index", "middle", "ring", "little") for i in (1, 2, 3)]: aim(f"{n}.{s}", (x, 0, 0))
    for i, k in ((1, .5), (2, .7), (3, .8)): p = R.pose.bones[f"thumb_{i}.{s}"]; d = (p.tail-p.head).normalized(); aim(p.name, d.lerp(Vector((x*.77, -.64, -.12)).normalized(), k))
    for n in ("thigh", "shin"): aim(f"{n}.{s}", (0, 0, -1))
R.scale = (SCALE,)*3; vl.update(); active(R, body, face); glb = TMP/"t.glb"
bpy.ops.export_scene.gltf(filepath=str(glb), export_format="GLB", use_selection=True, export_yup=True, export_apply=False, export_vertex_color="NONE", export_morph=True, export_morph_normal=False, export_try_sparse_sk=False, export_skins=True, export_influence_nb=4, export_def_bones=False, export_rest_position_armature=False, export_animations=False, export_extras=False, export_image_format="AUTO")
raw = glb.read_bytes(); n = struct.unpack("<I", raw[12:16])[0]; g = json.loads(raw[20:20+n]); BIN = bytearray(raw[28+n:]); ND = g["nodes"]; idx = {x["name"]: i for i, x in enumerate(ND)}; par = {c: i for i, x in enumerate(ND) for c in x.get("children", [])}
# 全体の倍率を、骨の長さと形そのものへ移す(VRM では、倍率の付いた節を残さない)
def acc(i, comp): a = g["accessors"][i]; v = g["bufferViews"][a["bufferView"]]; return np.frombuffer(memoryview(BIN), np.float32, a["count"]*comp, v.get("byteOffset", 0)+a.get("byteOffset", 0)).reshape(-1, comp), a
rig = ND[idx["haha_rig"]]; assert abs(rig.pop("scale")[0]-SCALE) < 1e-5
for i, x in enumerate(ND):
    if "translation" in x and i != idx["haha_rig"]: x["translation"] = [v*SCALE for v in x["translation"]]
seen = set()
for m in g["meshes"]:
    for p in m["primitives"]:
        for i in [p["attributes"]["POSITION"]]+[t["POSITION"] for t in p.get("targets", [])]:
            if i in seen: continue
            seen.add(i); v, a = acc(i, 3); v *= SCALE; a["min"], a["max"] = v.min(0).tolist(), v.max(0).tolist()
for s in g["skins"]: v, _ = acc(s["inverseBindMatrices"], 16); v[:, 12:15] *= SCALE

# ---------- 5) VRM の情報 ----------
for m in g["materials"]:
    k = m["name"][4:]; t = {"index": m["pbrMetallicRoughness"]["baseColorTexture"]["index"]}; shade, line, _ = LOOKS[k]; flat = k == "feature"
    x = dict(specVersion="1.0", transparentWithZWrite=False, renderQueueOffsetNumber=0, shadeColorFactor=[round(v, 4) for v in shade], shadeMultiplyTexture=dict(t), shadingToonyFactor=.88 if k in ("face", "lid") else .94, shadingShiftFactor=.28 if k in ("face", "lid") else 0., giEqualizationFactor=.9,
             matcapFactor=[0, 0, 0], parametricRimColorFactor=[0, 0, 0] if flat else [.08, .085, .1], parametricRimFresnelPowerFactor=3., parametricRimLiftFactor=0., rimLightingMixFactor=1., outlineWidthMode="none")
    if line: x.update(outlineWidthMode="worldCoordinates", outlineWidthFactor=.0011, outlineColorFactor=[round(v, 4) for v in line], outlineLightingMixFactor=0.)
    m.update(pbrMetallicRoughness=dict(baseColorTexture=dict(t), baseColorFactor=[1, 1, 1, 1], metallicFactor=0, roughnessFactor=1), doubleSided=True, extensions={"KHR_materials_unlit": {}, "VRMC_materials_mtoon": x})
J = {n: n for n in ("hips", "spine", "chest", "neck", "head")}
for s, L in (("L", "left"), ("R", "right")):
    J.update({L+a: f"{b}.{s}" for a, b in (("Shoulder", "shoulder"), ("UpperArm", "upper_arm"), ("LowerArm", "forearm"), ("Hand", "hand"), ("UpperLeg", "thigh"), ("LowerLeg", "shin"), ("Foot", "foot"), ("Toes", "toe"))})
    J.update({L+"Thumb"+q: f"thumb_{i}.{s}" for i, q in ((1, "Metacarpal"), (2, "Proximal"), (3, "Distal"))}); J.update({L+F.capitalize()+q: f"{F}_{i}.{s}" for F in ("index", "middle", "ring", "little") for i, q in ((1, "Proximal"), (2, "Intermediate"), (3, "Distal"))})
fn = idx["Haha_face"]; KEY = [k.name for k in face.data.shape_keys.key_blocks[1:]]; g["meshes"][ND[fn]["mesh"]].setdefault("extras", {})["targetNames"] = KEY
def expr(b, mouth="none", blink="none"): return dict(morphTargetBinds=[dict(node=fn, index=KEY.index(k), weight=w) for k, w in b.items()], isBinary=False, overrideBlink=blink, overrideLookAt="none", overrideMouth=mouth)
EX = dict(happy=expr({"smile_eyes": 1}, blink="block"), blink=expr({"blink": 1}), **{a: expr({"mouth_"+b: 1}) for a, b in (("aa", "a"), ("ih", "i"), ("ou", "u"), ("ee", "e"), ("oh", "o"))})
def world(i):
    M = Matrix()
    while i is not None: x = ND[i]; q = x.get("rotation", [0, 0, 0, 1]); M = Matrix.LocRotScale(Vector(x.get("translation", (0, 0, 0))), Quaternion((q[3], *q[:3])), None)@M; i = par.get(i)
    return M
W0 = {b: world(i) for b, i in idx.items() if b in B}; at = lambda b, p: [round(v, 4) for v in W0[b].inverted()@p]
hd = W0["head"].translation
g["extensions"] = {"VRMC_vrm": dict(specVersion="1.0", meta=META, humanoid=dict(humanBones={k: dict(node=idx[v]) for k, v in J.items()}), firstPerson=dict(meshAnnotations=[dict(node=idx[n], type="auto") for n in ("Haha_body", "Haha_face")]),
    expressions=dict(preset=EX, custom={}))}
def ball(b, p, r, q=None): return dict(node=idx[b], shape={"capsule": dict(offset=at(b, p), radius=r, tail=at(b, q))} if q else {"sphere": dict(offset=at(b, p), radius=r)})
T = lambda n: W0[n].translation; up = Vector((0, 1, 0)); CL = [ball("head", T("head")+up*.075, .072), ball("neck", T("neck"), .040, T("head")), ball("chest", T("chest"), .115, T("neck")-up*.09)]+[ball("spine", T("spine"), .130, T("chest"))]+[ball(f"thigh.{s}", T(f"thigh.{s}"), .100, T(f"shin.{s}")) for s in "LR"]; springs = []
def sway(names, st, dr, gr, hit, grp):
    ch = [idx[n] for n in names]; a, b, _ = B[names[-1]]; ND.append(dict(name=names[-1]+"_end", translation=[0, round((b-a).length*SCALE, 5), 0])); ND[ch[-1]].setdefault("children", []).append(len(ND)-1); ch.append(len(ND)-1); springs.append(dict(name=names[0], joints=[dict(node=i, hitRadius=hit, stiffness=st, gravityPower=gr, gravityDir=[0, -1, 0], dragForce=dr) for i in ch], colliderGroups=grp))
for s in "LR": sway([f"lock_{i}.{s}" for i in (1, 2)], 1.6, .35, .15, .006, [0]); sway([f"sode_{i}.{s}" for i in (1, 2)], .7, .45, .7, .012, [1])
sway(["pin_1"], .5, .25, .5, .005, [0])
g["extensions"]["VRMC_springBone"] = dict(specVersion="1.0", colliders=CL, colliderGroups=[dict(name="head", colliders=[0, 1, 2]), dict(name="body", colliders=[3, 4, 5])], springs=springs)
g["extensionsUsed"] = ["KHR_materials_unlit", "VRMC_vrm", "VRMC_springBone", "VRMC_materials_mtoon"]; g["asset"]["generator"] = "Tools/blender/haha.py"
while len(BIN) % 4: BIN.append(0)
g["buffers"][0]["byteLength"] = len(BIN); js = json.dumps(g, ensure_ascii=False, separators=(",", ":")).encode(); js += b" "*(-len(js) % 4); OUT.parent.mkdir(parents=True, exist_ok=True)
OUT.write_bytes(struct.pack("<4sII", b"glTF", 2, 28+len(js)+len(BIN))+struct.pack("<I4s", len(js), b"JSON")+js+struct.pack("<I4s", len(BIN), b"BIN\0")+bytes(BIN)); print("MODEL haha.vrm", OUT.stat().st_size//1024, "KB  頭の骨", round(hd.y, 3), "m")
