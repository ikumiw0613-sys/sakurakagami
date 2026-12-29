"""ひわのモデルを、ゲームで動く VRM 1.0 にする。
blender -b inaho.blend --python-exit-code 1 -P Tools/blender/hiwa.py -- Assets/Hiwa/hiwa.vrm [確認用の画像を置くフォルダ]

元の .blend は形だけで、骨がない。ここで 1) 面を減らす 2) 骨と重みを付ける 3) 色を画像へまとめる 4) 腕を横へ開いた姿勢で書き出し、VRM の情報を足す。
同じ画像を hiwa_*.png としても置く(ゲームでは、圧縮したこちらを使う)。元の .blend は書き換えない。長さは元の座標(m)で書き、最後に SCALE 倍する"""
import bpy, sys, json, math, struct, pathlib, tempfile, shutil
import numpy as np
from mathutils import Vector, Matrix, Quaternion
argv = sys.argv[sys.argv.index("--")+1:]; OUT = pathlib.Path(argv[0]).resolve(); LOOK = pathlib.Path(argv[1]).resolve() if len(argv) > 1 else None
D, C = bpy.data, bpy.context; vl = C.view_layer; TMP = pathlib.Path(tempfile.mkdtemp(prefix="hiwa_"))
S = .0015                  # 原画 1px の長さ
SCALE = .895               # つぐみの隣で、8歳らしい背になる倍率
SIZE = 2048
META = dict(name="灯野ひわ", version="0.1", authors=["未設定"], licenseUrl="https://vrm.dev/licenses/1.0/", avatarPermission="onlyAuthor", allowExcessivelyViolentUsage=False, allowExcessivelySexualUsage=False,
            commercialUsage="personalNonProfit", allowPoliticalOrReligiousUsage=False, allowAntisocialOrHateUsage=False, creditNotation="required", allowRedistribution=False, modification="prohibited")   # つぐみと同じ、いちばん厳しい条件
lin = lambda h: tuple((c/12.92 if c <= .04045 else ((c+.055)/1.055)**2.4) for c in (int(h[i:i+2], 16)/255 for i in (1, 3, 5)))
ss = lambda a, b, x: (lambda t: t*t*(3-2*t))(np.clip((np.asarray(x, float)-a)/(b-a), 0, 1))

# ---------- 1) 形: 輪郭線の殻と布の裏を外し、なめらかにした位置へ頂点を置き直す ----------
for n in ("Body_torso", "Tabi_split_L", "Tabi_split_R", "Kimono_eri_line", "Face_profile_line"): D.objects.remove(D.objects[n])
for o in list(D.objects):
    if o.type != "MESH": D.objects.remove(o)
def active(*obs):
    bpy.ops.object.select_all(action="DESELECT")
    for o in obs: o.hide_set(False); o.select_set(True)
    vl.objects.active = obs[0]
def coords(o):
    m = o.evaluated_get(C.evaluated_depsgraph_get()).data; a = np.zeros(len(m.vertices)*3, np.float32); m.vertices.foreach_get("co", a); return a.reshape(-1, 3)[:len(o.data.vertices)]
FINE = ("Body_arm",)       # 面を増やしたまま使うもの
THIN = {"Hair_stray": .5, "Hair_under": .25, "Hair_": .34, "Ribbon": .3, "Obijime": .35, "Zori": .4, "Han_eri": .7, "Body_arm": .5, "Ear": .5}
for o in D.objects:
    vis = o.modifiers
    if vis and vis[-1].type == "SOLIDIFY" and o.material_slots[-1].name.startswith("line"): vis.remove(vis[-1])      # 輪郭線は MToon で描く
    active(o)
    if o.name.startswith(FINE):
        for m in vis: m.levels = 1
        for m in list(vis): bpy.ops.object.modifier_apply(modifier=m.name)
        m = vis.new("d", "DECIMATE"); m.ratio = THIN["Body_arm"]; bpy.ops.object.modifier_apply(modifier="d")
    else:
        for m in vis:
            if m.type == "SUBSURF": m.levels = max(1, m.levels)
        keys = o.data.shape_keys
        if keys:
            got = []; kb = keys.key_blocks; o.show_only_shape_key = False
            for k in kb: k.value = 0
            for k in kb: k.value = 1; vl.update(); got.append(coords(o)); k.value = 0
            for k, a in zip(kb, got): k.data.foreach_set("co", a.ravel())
            o.data.vertices.foreach_set("co", got[0].ravel())
        else: a = coords(o); o.data.vertices.foreach_set("co", a.ravel())
        vis.clear()
        r = next((v for k, v in THIN.items() if o.name.startswith(k)), None)
        if r and o.name not in ("Hair_base", "Hair_inner_volume"): m = vis.new("d", "DECIMATE"); m.ratio = r; bpy.ops.object.modifier_apply(modifier="d")
    o.data.update(); print("PART", o.name, sum(len(p.vertices)-2 for p in o.data.polygons))
for s in "LR":             # 着物に隠れたままの腿を外す
    o = D.objects["Body_leg_tabi_"+s]; import bmesh; b = bmesh.new(); b.from_mesh(o.data); bmesh.ops.delete(b, geom=[v for v in b.verts if v.co.z > .46], context="VERTS"); b.to_mesh(o.data); b.free()

# ---------- 2) 骨 ----------
B = {}                     # 名前: (根もと, 先, 親)
def bone(n, a, b, p=None): B[n] = (Vector(a), Vector(b), p)
bone("hips", (0, .0, .72), (0, .0, .79)); bone("spine", (0, .0, .79), (0, .005, .92), "hips"); bone("chest", (0, .005, .92), (0, .028, 1.095), "spine")
bone("neck", (.001, .028, 1.095), (.002, .03, 1.165), "chest"); bone("head", (.002, .03, 1.165), (.002, .03, 1.40), "neck")
def rot(ax, d): return np.array(Matrix.Rotation(math.radians(d), 3, Vector(ax)))
def hand(sg):
    """指の節の位置。元のモデルの scripts/body.py と同じ数値"""
    P = [np.array([x*sg, y, 1003-Y], float) for x, y, Y in ((60, 27, 292), (106, 27, 398), (157, 13, 519))]
    X = np.array([.47*sg, -.03, -.88]); X /= np.linalg.norm(X); Y = np.array([sg*1., .18, .1]); Y -= X*(Y@X); Y /= np.linalg.norm(Y); Z = np.cross(X, Y); Z = Z if Z[1] < 0 else -Z
    M = np.stack([X, Y, Z], 1); at = lambda p: (P[2]+M@(np.asarray(p, float)*1.42))*S; out = {}
    def digit(c, d, up, L, bends):
        d = np.asarray(d, float)/np.linalg.norm(d); up = np.asarray(up, float); up = up-d*(up@d); up /= np.linalg.norm(up); lat = np.cross(d, up); c = np.array(c, float); J = [c.copy()]
        for l, b in zip(L, bends): R = rot(lat, -b); d, up = R@d, R@up; c = c+d*l; J.append(c.copy())
        return [at(p) for p in J]
    LEN = [(10.5, 7.5, 6), (11.5, 8.5, 6.5), (10.5, 7.5, 6), (8.5, 6, 5.5)]; BEND = [(13, 15, 9), (14, 16, 10), (15.5, 17, 10), (17, 18, 11)]; SPREAD = [-.3, 0, .4, .9]
    for q, n in enumerate(("index", "middle", "ring", "little")): sp = math.radians(SPREAD[q]); out[n] = digit((47, .3, np.linspace(-12, 12, 9)[7-2*q]), (math.cos(sp), 0, math.sin(sp)), (0, 1, 0), LEN[q], BEND[q])
    out["thumb"] = digit((18.5, -1.5, 12), (.93, -.26, .27), (.1, .55, .85), (12.5, 9.5, 7.5), (0, 9, 8))
    return [p*S for p in P], at((46, 0, 0)), out
for s, sg in (("L", 1), ("R", -1)):
    (a, e, w), k, F = hand(sg)
    bone("shoulder."+s, (.018*sg, .03, 1.075), a, "chest"); bone("upper_arm."+s, a, e, "shoulder."+s); bone("forearm."+s, e, w, "upper_arm."+s); bone("hand."+s, w, k, "forearm."+s)
    for n, J in F.items():
        for i in range(3): bone(f"{n}_{i+1}.{s}", J[i], J[i+1], f"{n}_{i}.{s}" if i else "hand."+s)
    x = .0458*sg; bone("thigh."+s, (x, .006, .70), (x, .012, .385), "hips"); bone("shin."+s, (x, .012, .385), (x, .032, .098), "thigh."+s); bone("foot."+s, (x, .032, .098), (x, -.052, .036), "shin."+s); bone("toe."+s, (x, -.052, .036), (x, -.10, .034), "foot."+s)
    # 揺れるもの: おさげとリボン、袖のたもと
    bone("tail_1."+s, (.098*sg, .080, 1.200), (.103*sg, .092, 1.155), "head"); bone("tail_2."+s, (.103*sg, .092, 1.155), (.106*sg, .100, 1.108), "tail_1."+s)
    q = Vector(e).lerp(Vector(w), .45); bone("sode_1."+s, q, q+Vector((-.012*sg, .02, -.11)), "forearm."+s); bone("sode_2."+s, q+Vector((-.012*sg, .02, -.11)), q+Vector((-.03*sg, .03, -.25)), "sode_1."+s)
ad = D.armatures.new("rig"); R = D.objects.new("hiwa_rig", ad); C.scene.collection.objects.link(R); active(R); bpy.ops.object.mode_set(mode="EDIT")
for n, (a, b, p) in B.items():
    e = ad.edit_bones.new(n); e.head, e.tail = a, b
    if p: e.parent = ad.edit_bones[p]
bpy.ops.object.mode_set(mode="OBJECT")

# ---------- 重み ----------
seg = lambda n: (np.array(B[n][0]), np.array(B[n][1]))
def along(P, n): a, b = seg(n); d = b-a; t = (P-a)@d/(d@d); return t, np.linalg.norm(P-(a+np.clip(t, 0, 1)[:, None]*d), axis=1)
def trunk(P): z = P[:, 2]; c, h = ss(.84, .98, z), ss(.80, .72, z); return {"chest": c, "hips": (1-c)*h, "spine": (1-c)*(1-h)}
def limb(P, s):
    """肩から手首まで。肘と手首の前後でなめらかに渡す"""
    t, _ = along(P, "upper_arm."+s); u, _ = along(P, "forearm."+s); f = ss(-.16, .16, u); f = np.where(t < .5, 0, f); return f, u
def weights(o):
    n, P = o.name, np.array([v.co for v in o.data.vertices]); one = np.ones(len(P)); s = "L" if n.endswith("_L") else "R"
    if n == "Head": z = P[:, 2]; h, c = ss(1.125, 1.172, z), ss(1.112, 1.082, z); return {"head": h, "neck": (1-h)*(1-c), "chest": (1-h)*c}
    if n.startswith(("Hair_tail", "Ribbon")):
        z = P[:, 2]; k = ss(1.215, 1.185, z) if n.startswith("Hair") else one; t = ss(1.175, 1.135, z); return {"tail_1."+s: k*(1-t), "tail_2."+s: k*t, "head": 1-k}
    if n.startswith(("Hair", "Ear", "Eye", "Face", "Teeth", "Tongue")): return {"head": one}
    if n.startswith("Zori"): return {"foot."+s: one}
    if n.startswith("Body_leg"): z = P[:, 2]; k, f = ss(.34, .43, z), ss(.12, .075, z); return {"thigh."+s: k, "shin."+s: (1-k)*(1-f), "foot."+s: (1-k)*f}
    if n.startswith("Body_arm"):
        f, u = limb(P, s); h = ss(.90, 1.06, u); w = {"upper_arm."+s: 1-f, "forearm."+s: f*(1-h), "hand."+s: f*h}
        a, _ = seg("hand."+s); names = [f"{q}_{i}.{s}" for q in ("index", "middle", "ring", "little", "thumb") for i in (1, 2, 3)]; TD = [along(P, b) for b in names]; dist = np.stack([d for _, d in TD], 1)
        t, _ = along(P, "hand."+s); near = dist.argmin(1); thumb = near >= 12; r1 = np.array([along(P, f"{q}_1.{s}")[0] for q in ("index", "middle", "ring", "little", "thumb")]).T[np.arange(len(P)), near//3]
        g = np.where(thumb, ss(.0, .5, r1)*ss(.022, .012, dist.min(1)), ss(-.25, .25, r1))*(h > .9)
        k = 1/np.maximum(dist, 1e-4)**6; mask = (np.arange(15)[None]//3) == (near//3)[:, None]; k = k*mask; k /= k.sum(1, keepdims=True)
        for q in list(w): w[q] = w[q]*(1-g)
        for i, b in enumerate(names): w[b] = g*k[:, i]
        return w
    if n.startswith("Kimono_sleeve"):
        f, u = limb(P, s); t, _ = along(P, "upper_arm."+s); a, e = seg("upper_arm."+s); w_ = seg("forearm."+s)[1]
        body = ss(.22, -.10, t)*.85                       # 肩の付け根は胴についていく
        line = np.interp(P[:, 0]*(1 if s == "L" else -1), [abs(a[0]), abs(e[0]), abs(w_[0])], [a[2], e[2], w_[2]]); drop = line-P[:, 2]; bag = ss(.055, .16, drop)*ss(.0, .5, u+ss(.05, .2, drop)*.5); low = ss(.10, .22, drop)
        arm = 1-body; return {"chest": body*.6, "shoulder."+s: body*.4, "upper_arm."+s: arm*(1-f)*(1-bag), "forearm."+s: arm*f*(1-bag), "sode_1."+s: arm*bag*(1-low), "sode_2."+s: arm*bag*low}
    if n == "Kimono_skirt":
        x, z = P[:, 0], P[:, 2]; h, k, l = ss(.62, .755, z), ss(.33, .44, z), ss(-.085, .085, x)
        return {"hips": h, **{b+"."+q: (1-h)*(k if b == "thigh" else 1-k)*(l if q == "L" else 1-l) for b in ("thigh", "shin") for q in "LR"}}
    w = trunk(P)
    if n in ("Kimono_bodice",): k = ss(.055, .105, np.abs(P[:, 0]))*ss(1.0, 1.06, P[:, 2])*.4; w["chest"] = w["chest"]*(1-k); w["shoulder.L"] = k*(P[:, 0] > 0); w["shoulder.R"] = k*(P[:, 0] <= 0)
    return w
for o in D.objects:
    if o.type != "MESH": continue
    W = weights(o); N = list(W); A = np.stack([np.broadcast_to(W[n], len(o.data.vertices)) for n in N], 1).copy()
    if A.shape[1] > 4: A[A < np.sort(A, 1)[:, -4][:, None]] = 0
    A /= A.sum(1, keepdims=True)
    for j, n in enumerate(N):
        g = o.vertex_groups.new(name=n)
        for i in np.nonzero(A[:, j] > .004)[0]: g.add([int(i)], float(A[i, j]), "REPLACE")

# ---------- 3) 色を画像へまとめる ----------
MAT = {}                   # 新しい材質: 影の掛け色, 輪郭線の色
LOOKS = dict(face=("#F2CDBB", "#7D4C38"), skin=("#EFC4AE", "#7D4C38"), feature=("#FFFFFF", None), hair=("#BCC8E0", "#6E789A"), cloth=("#DDBE9C", "#6B4630"), obi=("#ABAED0", "#23284A"))
for k in LOOKS: m = D.materials.new("vrm_"+k); m.use_nodes = True; m.use_backface_culling = False; MAT[k] = m
def lit(m):
    """日向の色を作っている所(つなぎ口か、決まった色)"""
    e = next(n for n in m.node_tree.nodes if n.type == "EMISSION").inputs[0]
    if not e.links: return tuple(e.default_value)[:3]
    f = e.links[0].from_node
    if f.type == "MIX" and f.inputs[0].links and f.inputs[0].links[0].from_node.type == "VALTORGB":
        q = f.inputs[7]; return q.links[0].from_socket if q.links else tuple(q.default_value)[:3]
    return e.links[0].from_socket
def uv0(o, name="UV0"):
    u = o.data.uv_layers
    if not u: u.new(name=name)
    else: u[0].name = name
# 顔: 描いてある絵をそのまま並べる。単色の部品は、色見本の一点を指す
class Sheet:
    def __init__(s): s.a = np.ones((SIZE, SIZE, 4), np.float32); s.n = 0; s.seen = {}
    def put(s, im, x, y, w):
        W, H = im.size; a = np.array(im.pixels[:], np.float32).reshape(H, W, 4)[::-1]; i = ((np.arange(w)+.5)*W/w).astype(int); j = ((np.arange(w*H//W)+.5)*H/(w*H//W)).astype(int); s.a[y:y+len(j), x:x+w] = a[j][:, i]; s.a[y:y+len(j), x:x+w, 3] = 1; return x/SIZE, y/SIZE, w/SIZE, len(j)/SIZE
    def spot(s, c):
        k = tuple(round(v, 4) for v in c)
        if k not in s.seen: x, y = 1600+(s.n % 13)*32, 1000+(s.n//13)*32; s.n += 1; q = np.array(c); s.a[y:y+32, x:x+32, :3] = np.where(q <= .0031308, q*12.92, 1.055*np.maximum(q, 1e-9)**(1/2.4)-.055); s.seen[k] = ((x+16)/SIZE, 1-(y+16)/SIZE)
        return s.seen[k]
sheet = Sheet(); PLACE = {"face.png": sheet.put(D.images["face.png"], 0, 0, 1536), "iris_L.png": sheet.put(D.images["iris_L.png"], 1552, 0, 480), "iris_R.png": sheet.put(D.images["iris_R.png"], 1552, 490, 480)}
def recolor(o, kind):
    uv0(o); me = o.data; u = me.uv_layers[0].data; src = [lit(s.material) for s in o.material_slots]
    for p in me.polygons:
        c = src[p.material_index]
        for l in p.loop_indices:
            if isinstance(c, tuple): u[l].uv = sheet.spot(c); continue
            x, y, w, h = PLACE[c.node.image.name]; a = u[l].uv; u[l].uv = (x+min(1, max(0, a.x))*w, 1-(y+(1-min(1, max(0, a.y)))*h))
    names = [s.material.name for s in o.material_slots]; idx = [p.material_index for p in me.polygons]; me.materials.clear(); ks = [kind(n) for n in names]; order = list(dict.fromkeys(ks))
    for k in order: me.materials.append(MAT[k])
    for p, i in zip(me.polygons, idx): p.material_index = order.index(ks[i])
faces, arms, hair, cloth, obi = [], [], [], [], []
for o in list(D.objects):
    if o.type != "MESH": continue
    n = o.name
    if n == "Head": recolor(o, lambda m: "face" if m == "skin" else "feature"); faces.insert(0, o)
    elif n.startswith(("Eye", "Face", "Teeth", "Tongue")): recolor(o, lambda m: "feature"); faces.append(o)
    elif n.startswith("Ear"): recolor(o, lambda m: "face"); arms.append(o)
    elif n.startswith("Body_arm"): recolor(o, lambda m: "skin"); arms.append(o)
    elif n.startswith("Hair"): hair.append(o)
    elif n == "Obi" or n.startswith("Bow"): obi.append(o)
    else: cloth.append(o)
def save(im_or_a, name):
    if isinstance(im_or_a, np.ndarray): i = D.images.new(name, SIZE, SIZE, alpha=False); i.pixels = np.ascontiguousarray(im_or_a[::-1]).ravel()
    else: i = im_or_a
    i.filepath_raw = str(TMP/(name+".png")); i.file_format = "PNG"; i.save(); return i
def join(L, name): active(*L); bpy.ops.object.join() if len(L) > 1 else None; L[0].name = name; return L[0]
TEX = {k: None for k in LOOKS}; TEX["face"] = TEX["skin"] = TEX["feature"] = save(sheet.a, "hiwa_face")
def bake(L, name, which):
    """髪と着物: 絵・頂点の色・布目を重ねた日向の色を、新しく開いた面へ焼き込む"""
    for o in L:
        uv0(o); me = o.data
        if "Col" not in me.color_attributes: a = me.color_attributes.new("Col", "FLOAT_COLOR", "CORNER"); a.data.foreach_set("color", np.ones(len(a.data)*4, np.float32))
        else:
            a = me.color_attributes["Col"]
            if a.domain != "CORNER" or a.data_type != "FLOAT_COLOR": active(o); me.color_attributes.active_color = a; bpy.ops.geometry.color_attribute_convert(domain="CORNER", data_type="FLOAT_COLOR")
        me["part"] = 0; q = me.attributes.new("kind", "INT", "FACE"); q.data.foreach_set("value", np.full(len(me.polygons), list(LOOKS).index(which(o.name)), np.int32))
    o = join(L, name); me = o.data; n = me.uv_layers.new(name="bake"); me.uv_layers.active = n; me.uv_layers["UV0"].active_render = True
    active(o); bpy.ops.object.mode_set(mode="EDIT"); bpy.ops.mesh.reveal(); bpy.ops.mesh.select_all(action="SELECT"); bpy.ops.uv.smart_project(angle_limit=math.radians(72), island_margin=.0012, margin_method="FRACTION", area_weight=0); bpy.ops.uv.select_all(action="SELECT"); bpy.ops.uv.average_islands_scale(); bpy.ops.uv.pack_islands(margin=.0015, margin_method="FRACTION", rotate=True); bpy.ops.object.mode_set(mode="OBJECT")
    im = D.images.new(name, SIZE, SIZE, alpha=False)
    for sl in o.material_slots:
        t = sl.material.node_tree
        if "bake" in t.nodes: t.nodes["bake"].image = im; t.nodes.active = t.nodes["bake"]; continue
        e = next(x for x in t.nodes if x.type == "EMISSION"); c = lit(sl.material)
        if isinstance(c, tuple):
            for k in list(e.inputs[0].links): t.links.remove(k)
            e.inputs[0].default_value = (*c, 1)
        else: t.links.new(c, e.inputs[0])
        b = t.nodes.new("ShaderNodeTexImage"); b.name = "bake"; b.image = im; t.nodes.active = b; b.select = True
    sc = C.scene; sc.render.engine = "CYCLES"; sc.cycles.samples = 1; sc.cycles.device = "CPU"; sc.render.bake.margin = 6; active(o); bpy.ops.object.bake(type="EMIT", margin=6, use_clear=True)
    a = np.array(im.pixels[:], np.float32).reshape(-1, 4); no = a[:, :3].max(1) < .02; a[no, :3] = a[~no, :3].mean(0); im.pixels = a.ravel()      # 塗り残しは平均の色に(縮小表示で黒い筋が出ないように)
    save(im, name); kinds = np.zeros(len(me.polygons), np.int32); me.attributes["kind"].data.foreach_get("value", kinds); use = [k for i, k in enumerate(LOOKS) if i in kinds]; me.materials.clear()
    for k in use: me.materials.append(MAT[k]); TEX[k] = im
    for p, k in zip(me.polygons, kinds): p.material_index = use.index(list(LOOKS)[k])
    me.uv_layers.active = me.uv_layers["bake"]
    for u in [u.name for u in me.uv_layers if u.name != "bake"]: me.uv_layers.remove(me.uv_layers[u])
    me.uv_layers[0].name = "UV0"; me.uv_layers["UV0"].active_render = True; me.attributes.remove(me.attributes["kind"]); return o
H = bake(hair, "hiwa_hair", lambda n: "hair"); K = bake(cloth+obi, "hiwa_cloth", lambda n: "obi" if n == "Obi" or n.startswith("Bow") else "cloth"); A = join(arms, "arms")
body = join([K, H, A], "Hiwa_body"); face = join(faces, "Hiwa_face")
for o in (body, face):
    for a in [a.name for a in o.data.color_attributes]: o.data.color_attributes.remove(o.data.color_attributes[a])
    o.data.shade_smooth(); o.parent = R; m = o.modifiers.new("Armature", "ARMATURE"); m.object = R
    print("BUILD", o.name, "tri", sum(len(p.vertices)-2 for p in o.data.polygons), [m.name for m in o.data.materials], "keys", [k.name for k in o.data.shape_keys.key_blocks] if o.data.shape_keys else 0)
for k, m in MAT.items(): t = m.node_tree; i = t.nodes.new("ShaderNodeTexImage"); i.image = TEX[k]; b = t.nodes["Principled BSDF"]; t.links.new(i.outputs[0], b.inputs["Base Color"]); b.inputs["Roughness"].default_value = 1; t.nodes.active = i

# ---------- 確かめる絵 ----------
def aim(n, to): p = R.pose.bones[n]; vl.update(); d = (p.tail-p.head).normalized(); q = d.rotation_difference(Vector(to).normalized()).to_matrix().to_4x4(); h = Matrix.Translation(p.head); p.matrix = h@q@h.inverted()@p.matrix; vl.update()
def reset():
    for p in R.pose.bones: p.matrix_basis = Matrix()
    vl.update()
def look(name, views):
    sc = C.scene; sc.render.engine = "BLENDER_WORKBENCH"; sh = sc.display.shading; sh.light = "FLAT"; sh.color_type = "TEXTURE"; sh.show_object_outline = True; sc.view_settings.view_transform = "Standard"; sc.render.resolution_x, sc.render.resolution_y = 560, 800
    cam = D.objects.get("eye") or D.objects.new("eye", D.cameras.new("eye"))
    if not cam.users_collection: C.scene.collection.objects.link(cam)
    sc.camera = cam; cam.data.type = "ORTHO"
    for v, (a, z, h) in views.items():
        cam.data.ortho_scale = h; a = math.radians(a); cam.location = (math.sin(a)*5, -math.cos(a)*5, z); cam.rotation_euler = (math.pi/2, 0, a); sc.render.filepath = str(LOOK/f"{name}_{v}.png"); bpy.ops.render.render(write_still=True)
if LOOK:
    LOOK.mkdir(parents=True, exist_ok=True); V = {"front": (0, .74, 1.55), "side": (90, .74, 1.55), "back": (180, .74, 1.55), "head": (0, 1.28, .5)}; look("stand", V)
    for s, sg in (("L", 1), ("R", -1)): aim("upper_arm."+s, (sg, 0, 0)); aim("forearm."+s, (sg, 0, 0)); aim("hand."+s, (sg, 0, 0)); aim("sode_1."+s, (0, 0, -1)); aim("sode_2."+s, (0, 0, -1))
    look("tpose", {"front": V["front"], "back": V["back"]}); reset()
    aim("thigh.L", (.05, -.55, -.85)); aim("shin.L", (.0, -.2, -1)); aim("thigh.R", (0, .35, -.9)); aim("shin.R", (0, .9, -.5)); aim("upper_arm.L", (.3, .4, -.8)); aim("upper_arm.R", (-.3, -.4, -.8)); aim("forearm.R", (-.1, -.9, -.2)); look("run", {"front": V["front"], "side": V["side"], "diag": (40, .74, 1.55)}); reset()
    for s in "LR": aim("thigh."+s, (0, -1, -.1)); aim("shin."+s, (0, 1, -.12))
    look("sit", {"front": V["front"], "side": V["side"], "diag": (40, .74, 1.55)}); reset()
    aim("upper_arm.R", (-.8, -.2, .3)); aim("forearm.R", (-.3, -.2, .9)); aim("hand.R", (-.2, -.1, .9)); aim("sode_1.R", (0, 0, -1)); aim("sode_2.R", (0, 0, -1)); look("wave", {"front": V["front"], "back": V["back"]}); reset()
    for k in ("blink", "smile_eyes", "mouth_a"): kb = face.data.shape_keys.key_blocks[k]; kb.value = 1; look("face_"+k, {"head": (0, 1.25, .3)}); kb.value = 0

# ---------- 4) 腕を横へ開いて書き出す。形は元のままで、骨だけを基本姿勢にする ----------
for s, x in (("L", 1), ("R", -1)):
    for n in ["upper_arm", "forearm", "hand"]+[f"{f}_{i}" for f in ("index", "middle", "ring", "little") for i in (1, 2, 3)]: aim(f"{n}.{s}", (x, 0, 0))
    for i, k in ((1, .5), (2, .7), (3, .8)): p = R.pose.bones[f"thumb_{i}.{s}"]; d = (p.tail-p.head).normalized(); aim(p.name, d.lerp(Vector((x*.77, -.64, -.12)).normalized(), k))
    aim("sode_1."+s, (0, .1, -1)); aim("sode_2."+s, (0, .1, -1))
    for n in ("thigh", "shin"): aim(f"{n}.{s}", (0, 0, -1))
R.scale = (SCALE,)*3; vl.update()
active(R, body, face); glb = TMP/"t.glb"
bpy.ops.export_scene.gltf(filepath=str(glb), export_format="GLB", use_selection=True, export_yup=True, export_apply=False, export_vertex_color="NONE", export_morph=True, export_morph_normal=False, export_try_sparse_sk=False, export_skins=True, export_influence_nb=4, export_def_bones=False, export_rest_position_armature=False, export_animations=False, export_extras=False, export_image_format="AUTO")
raw = glb.read_bytes(); n = struct.unpack("<I", raw[12:16])[0]; g = json.loads(raw[20:20+n]); BIN = bytearray(raw[28+n:]); ND = g["nodes"]; idx = {x["name"]: i for i, x in enumerate(ND)}; par = {c: i for i, x in enumerate(ND) for c in x.get("children", [])}
# 全体の倍率を、骨の長さと形そのものへ移す(VRM では、倍率の付いた節を残さない)
def acc(i, comp): a = g["accessors"][i]; v = g["bufferViews"][a["bufferView"]]; return np.frombuffer(memoryview(BIN), np.float32, a["count"]*comp, v.get("byteOffset", 0)+a.get("byteOffset", 0)).reshape(-1, comp), a
rig = ND[idx["hiwa_rig"]]; assert abs(rig.pop("scale")[0]-SCALE) < 1e-5
for i, x in enumerate(ND):
    if "translation" in x and i != idx["hiwa_rig"]: x["translation"] = [v*SCALE for v in x["translation"]]
seen = set()
for m in g["meshes"]:
    for p in m["primitives"]:
        for i in [p["attributes"]["POSITION"]]+[t["POSITION"] for t in p.get("targets", [])]:
            if i in seen: continue
            seen.add(i); v, a = acc(i, 3); v *= SCALE; a["min"], a["max"] = v.min(0).tolist(), v.max(0).tolist()
for s in g["skins"]: v, _ = acc(s["inverseBindMatrices"], 16); v[:, 12:15] *= SCALE

# ---------- 5) VRM の情報 ----------
for m in g["materials"]:
    k = m["name"][4:]; t = {"index": m["pbrMetallicRoughness"]["baseColorTexture"]["index"]}; shade, line = LOOKS[k]; flat = k == "feature"
    x = dict(specVersion="1.0", transparentWithZWrite=False, renderQueueOffsetNumber=0, shadeColorFactor=[round(v, 4) for v in lin(shade)], shadeMultiplyTexture=dict(t), shadingToonyFactor=.88 if k == "face" else .94, shadingShiftFactor=.28 if k == "face" else 0., giEqualizationFactor=.9,
             matcapFactor=[0, 0, 0], parametricRimColorFactor=[0, 0, 0] if flat else [.08, .085, .1], parametricRimFresnelPowerFactor=3., parametricRimLiftFactor=0., rimLightingMixFactor=1., outlineWidthMode="none")
    if line: x.update(outlineWidthMode="worldCoordinates", outlineWidthFactor=.0006 if k == "hair" else .0012, outlineColorFactor=[round(v, 4) for v in lin(line)], outlineLightingMixFactor=0.)
    m.update(pbrMetallicRoughness=dict(baseColorTexture=dict(t), baseColorFactor=[1, 1, 1, 1], metallicFactor=0, roughnessFactor=1), doubleSided=True, extensions={"KHR_materials_unlit": {}, "VRMC_materials_mtoon": x})
J = {n: n for n in ("hips", "spine", "chest", "neck", "head")}
for s, L in (("L", "left"), ("R", "right")):
    J.update({L+a: f"{b}.{s}" for a, b in (("Shoulder", "shoulder"), ("UpperArm", "upper_arm"), ("LowerArm", "forearm"), ("Hand", "hand"), ("UpperLeg", "thigh"), ("LowerLeg", "shin"), ("Foot", "foot"), ("Toes", "toe"))})
    J.update({L+"Thumb"+q: f"thumb_{i}.{s}" for i, q in ((1, "Metacarpal"), (2, "Proximal"), (3, "Distal"))}); J.update({L+F.capitalize()+q: f"{F}_{i}.{s}" for F in ("index", "middle", "ring", "little") for i, q in ((1, "Proximal"), (2, "Intermediate"), (3, "Distal"))})
fn = idx["Hiwa_face"]; KEY = [k.name for k in face.data.shape_keys.key_blocks[1:]]; g["meshes"][ND[fn]["mesh"]].setdefault("extras", {})["targetNames"] = KEY
def expr(b, mouth="none", blink="none"): return dict(morphTargetBinds=[dict(node=fn, index=KEY.index(k), weight=w) for k, w in b.items()], isBinary=False, overrideBlink=blink, overrideLookAt="none", overrideMouth=mouth)
EX = dict(happy=expr({"smile_eyes": 1}, blink="block"), blink=expr({"blink": 1}), **{a: expr({"mouth_"+b: 1}) for a, b in (("aa", "a"), ("ih", "i"), ("ou", "u"), ("ee", "e"), ("oh", "o"))}, **{"look"+a: expr({"look_"+a.lower(): 1}) for a in ("Up", "Down", "Left", "Right")})
def world(i):
    M = Matrix()
    while i is not None: x = ND[i]; q = x.get("rotation", [0, 0, 0, 1]); M = Matrix.LocRotScale(Vector(x.get("translation", (0, 0, 0))), Quaternion((q[3], *q[:3])), None)@M; i = par.get(i)
    return M
W0 = {b: world(i) for b, i in idx.items() if b in B}; at = lambda b, p: [round(v, 4) for v in W0[b].inverted()@p]
rm = dict(inputMaxValue=60, outputScale=1.); hd = W0["head"].translation
g["extensions"] = {"VRMC_vrm": dict(specVersion="1.0", meta=META, humanoid=dict(humanBones={k: dict(node=idx[v]) for k, v in J.items()}), firstPerson=dict(meshAnnotations=[dict(node=idx[n], type="auto") for n in ("Hiwa_body", "Hiwa_face")]),
    lookAt=dict(offsetFromHeadBone=at("head", hd+Vector((0, .088, .075))), type="expression", rangeMapHorizontalInner=rm, rangeMapHorizontalOuter=rm, rangeMapVerticalDown=rm, rangeMapVerticalUp=rm), expressions=dict(preset=EX, custom={}))}
def ball(b, p, r, q=None): return dict(node=idx[b], shape={"capsule": dict(offset=at(b, p), radius=r, tail=at(b, q))} if q else {"sphere": dict(offset=at(b, p), radius=r)})
T = lambda n: W0[n].translation; CL = [ball("neck", T("neck"), .045, T("head")), ball("chest", T("chest"), .080, T("neck")-Vector((0, .05, 0)))]+[ball(f"thigh.{s}", T(f"thigh.{s}"), .075, T(f"shin.{s}")) for s in "LR"]
springs = []
for s in "LR":
    for pre, st, dr, gr, hit, grp in (("tail", 1.1, .35, .25, .02, [0]), ("sode", .5, .4, .9, .02, [0])):
        ch = [idx[f"{pre}_{i}.{s}"] for i in (1, 2)]; ND.append(dict(name=f"{pre}_end.{s}", translation=[0, round((B[f"{pre}_2.{s}"][1]-B[f"{pre}_2.{s}"][0]).length*SCALE, 5), 0])); ND[ch[-1]].setdefault("children", []).append(len(ND)-1); ch.append(len(ND)-1)
        springs.append(dict(name=f"{pre}.{s}", joints=[dict(node=i, hitRadius=hit, stiffness=st, gravityPower=gr, gravityDir=[0, -1, 0], dragForce=dr) for i in ch], colliderGroups=grp))
g["extensions"]["VRMC_springBone"] = dict(specVersion="1.0", colliders=CL, colliderGroups=[dict(name="body", colliders=list(range(len(CL))))], springs=springs)
g["extensionsUsed"] = ["KHR_materials_unlit", "VRMC_vrm", "VRMC_springBone", "VRMC_materials_mtoon"]; g["asset"]["generator"] = "Tools/blender/hiwa.py"
while len(BIN) % 4: BIN.append(0)
g["buffers"][0]["byteLength"] = len(BIN); js = json.dumps(g, ensure_ascii=False, separators=(",", ":")).encode(); js += b" "*(-len(js) % 4); OUT.parent.mkdir(parents=True, exist_ok=True)
OUT.write_bytes(struct.pack("<4sII", b"glTF", 2, 28+len(js)+len(BIN))+struct.pack("<I4s", len(js), b"JSON")+js+struct.pack("<I4s", len(BIN), b"BIN\0")+bytes(BIN)); [shutil.copy(TMP/f"hiwa_{k}.png", OUT.parent) for k in ("face", "hair", "cloth")]; print("MODEL hiwa.vrm", OUT.stat().st_size//1024, "KB  頭の骨", round(hd.y, 3), "m")
