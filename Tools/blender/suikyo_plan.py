# 第二章「水鏡の迷宮」の見取り図: 盆地の高さ・水際・道と、歩ける範囲。地形・建物・水面・進行が、すべてこの寸法を使う
# 座標は x=東, y=北, z=上(m)。渇水のとき湖心に残る水面が z=0、通水後の湖面が z=FLOOD。
import sys, os; sys.path.insert(0, os.path.dirname(__file__)); from village_plan import *
DRY, FLOOD, MARSH, POND = 0.0, 2.2, 1.2, 7.2                # 水面: 湖の渇水時 / 通水後 / 渇水時の湿地 / 淵
def U(X, Y): return ((X - 470) / 3, (400 - Y) / 3)          # 探索図の座標(北が上)から。1 目盛りが 1/3 m
def bez(*seg, n=10):
    """始点と (制御点, 終点) の並びから、なめらかな線"""
    out = [seg[0]]
    for c, e in seg[1:]:
        a = out[-1]
        for i in range(1, n + 1): t = i / n; out.append(tuple((1 - t) ** 2 * a[k] + 2 * t * (1 - t) * c[k] + t * t * e[k] for k in (0, 1)))
    return out
LAKE = bez(U(230, 338), (U(240, 225), U(348, 227)), (U(409, 210), U(478, 232)), (U(622, 190), U(714, 294)), (U(757, 390), U(696, 447)), (U(681, 545), U(550, 530)), (U(488, 566), U(408, 526)), (U(306, 539), U(266, 447)), (U(207, 427), U(230, 338)))
POOL = bez(U(360, 366), (U(344, 280), U(454, 274)), (U(568, 241), U(617, 328)), (U(659, 407), U(571, 450)), (U(500, 499), U(420, 457)), (U(342, 443), U(360, 366)))
def inside(x, y, P):
    """多角形の縁までの距離。中は正、外は負"""
    x, y = np.asarray(x, float), np.asarray(y, float); d = np.full(x.shape, 1e9); s = np.zeros(x.shape, bool); n = len(P)
    for i in range(n):
        (ax, ay), (bx, by) = P[i], P[(i + 1) % n]; dx, dy = bx - ax, by - ay; l = dx * dx + dy * dy
        if l < 1e-9: continue
        t = np.clip(((x - ax) * dx + (y - ay) * dy) / l, 0, 1); d = np.minimum(d, np.hypot(x - ax - dx * t, y - ay - dy * t))
        if ay != by: s ^= ((ay > y) != (by > y)) & (x < (bx - ax) * (y - ay) / (by - ay) + ax)
    return np.where(s, d, -d)
# 場所の中心 (x, y, 足場の高さ)
P01, P02, P03, P04, P05 = (-6, -104, 11.2), (-3.3, -73, 17), (-107, 23, 5.6), (-66, -14, .9), (30, -33, 1.6)
P06, P07, P08, P09, P10 = (83, 1, 2.75), (8, 13, 3.0), (24, 53, -6.6), (-25, 74, 3.6), (71, 88, 8)
A, B, C = (-114, 64, 12.5), (101, -47, 6), (107, 40, 14)
TORII, SHRINE, VIEW = (-1.3, 22.7), (-22, 26), (79, 12, 6.2)  # 水上の鳥居、水面にだけ映る社、東岸の見通し台
WHEEL = (-93.5, 7.0, 5.0)                                   # 水車の軸
FALL = (96, 104); BASIN_C, BASIN_R = (96, 91), (23, 14)     # 滝と淵
WEIR = ((69.5, 81.5), (77.5, 74.5))                          # 堰の両端
RAVINE = [(72, 77), (68, 68), (62, 57), (53, 46), (43, 36)]   # 堰から湖へ下る川
WEST = [(-58, 8), (-72, 5.5), (-93, 2.0), (-109, 5.5), (-128, 4), (-150, -6), (-185, -16)]   # 湖から西へ出る川
INTAKE = (-50, 9, .95)                                       # 取水口の浅い池
LOTUS = [(23, -20), (36, -17), (52, -13), (66, -10), (73, -14), (70, -24), (62, -33), (48, -41), (32, -42), (23, -37)]   # 蓮華の湿地
CREEK = [(-56, 50), (-66, 66), (-76, 86)]                    # 里と大水門前を隔てる入り江。桟橋を下ろすまで渡れない
CLOISTER = (91.0, 114.0, -4.0, 18.5)                         # 水没回廊が建つ、低い入り江 (x0, x1, y0, y1)
# 道: 点は (x, y, 高さ)。高さが None の所は地面なり。w は半幅
def path(P, n=8): return smooth([tuple(p) for p in P], n)
PATHS = {k: (path(p), w) for k, (p, w) in {
    'sando': ([(-6, -121, 9.0), (-6.5, -112, 9.6), (-6, -104, 11.0), (-5.2, -96, 13.0), (-3.6, -87, 15.6), (-3.3, -79, 17)], 2.6),
    'under': ([(-7.5, -109, 10.0), (-15, -111.5, 8.8), (-24, -112.5, 6.8), (-33, -110, 5.0), (-39, -105, 4.4)], 2.2),          # 坂下の縄へ
    'west': ([(-5, -74, 17), (-18, -75, 16.6), (-34, -73.5, 15.2), (-52, -69, 13), (-70, -60, 10.8), (-86, -50, 9.0), (-98, -38, 7.6), (-106, -22, 6.4), (-108, -6, 5.7)], 2.4),
    'bank': ([(-34, -73.5, 15.2), (-48, -82, 13.5), (-66, -78, 11.0), (-84, -66, 9.2), (-97, -52, 8.0), (-102, -34, 7.2)], 1.9),                     # 高い土手
    'village': ([(-108, 15.5, 5.6), (-107, 24, 5.6), (-101, 31, 5.8), (-99, 40, 6.8)], 2.6),
    'terrace': ([(-99, 40, 6.8), (-103, 50, 9.2), (-109, 59, 11.6), (-114, 66, 12.6)], 1.6),
    'down': ([(-101, 20, 5.5), (-93, 19, 5.0), (-84, 17, 3.4), (-77, 12, 1.9), (-72, 3, 1.1), (-67, -12, .95)], 2.3),               # 水車の脇から川底へ
    'bed': ([(-67, -12, .95), (-60, -22, .9), (-44, -30, .85), (-20, -33, .8), (2, -34, .9), (17, -33, 1.5)], 3.0),
    'intake': ([(-66, -8, .95), (-60, 0, .95), (-55, 5, .95)], 2.4),
    'east': ([(73, -9, 1.9), (79, -5, 2.75), (83, 0, 2.75)], 2.4),
    'reed': ([(16, -36, 1.6), (24, -45, 2.9), (40, -49.5, 3.0), (58, -49.5, 3.2), (76, -46, 4.2), (92, -46, 5.8), (100, -47, 6.2)], 1.8),   # 湿地の手前から竹林へ
    'grove': ([(84, -3, 2.75), (93, -12, 4.2), (101, -24, 5.4), (104, -38, 6.0), (102, -52, 6.6), (97, -64, 7.4)], 1.8),
    'look': ([(84.5, 14, 6.2), (79, 12, 6.2)], 3.2),
    'shore': ([(77, 17, 6.2), (72, 21, 4.0), (66.5, 21.5, 1.6), (59, 18, .55)], 1.9),                                             # 東岸から湖へ下る石段
    'causeway': ([(59, 18, .5), (50, 9, .40), (36, 4.5, .40), (22, 5.5, .40), (15.5, 9, .6), (11.8, 11, 3.0)], 1.1),                              # 湖心へ続く石の道
    'dock': ([(-91, 27, 5.5), (-86, 28, 4.4), (-81, 28.6, 3.1), (-78, 29, 3.0)], 1.7),                                            # 里の舟着き
    'ruin': ([(85, 14, 6.2), (92, 24, 8.4), (99, 31, 11.2), (106, 38, 13.8), (111, 49, 14.8), (111, 60, 15.6)], 2.2),
    'gate': ([(-40, 73, 3.6), (-25, 74, 3.6), (-8, 76, 3.9), (8, 78, 4.8), (24, 79, 5.8), (40, 82, 6.8), (55, 87, 7.7), (68, 88, 8)], 2.8),
    'home': ([(-101, 31, 5.8), (-94, 38, 5.4), (-86, 47, 4.8), (-78, 56, 4.4), (-72, 63, 4.2)], 2.0),                              # 里側の桟橋へ
    'pier': ([(-60, 70, 3.9), (-50, 72.5, 3.7), (-40, 73, 3.6)], 2.0) }.items()}
FLATS2 = [((-3.3, -73), 9.5, 17.0), ((-6, -118), 6, 9.0), ((-39, -105), 4.5, 4.4), ((-116, 27), 21, 5.6), ((-100, 25), 11, 5.6), ((-114, 65), 5, 12.6), ((8, 12), 7.0, 3.0), ((8, 19), 6.4, 3.0),
          ((-26, 75), 13, 3.6), ((79, 12), 5.5, 6.2), ((84.5, 14), 3.6, 6.2), ((101, -47), 7.5, 6.2), ((106, 41), 11, 14.0), ((111, 60), 4.5, 15.6), ((66, 91), 10.5, 8.0), ((92, 70), 9.5, 8.0), ((82, 71), 7, 8.0), ((72, 95), 7, 8.0), ((83, 0), 3.4, 2.75), ((87, 2.5), 5.2, 2.75), ((-88, 36), 4.2, 5.3)]
HOUSES2 = [('sato_house2', -121.5, 15, 60, 1.0), ('sato_house0', -118, 33, 140, 1.0), ('sato_house2', -88, 36, 205, .95), ('sato_house0', -107.5, 40, 190, .92), ('sato_house2', -128, 26, 100, 1.05), ('sato_house1', -134.5, 38, 130, .9)]
RUINS = [('sato_house2', 101, 47, 150, .95), ('sato_house0', 115, 41, 250, .9), ('sato_house2', 109.5, 32.5, 320, .9)]
# 地面に開ける穴 (x0, x1, y0, y1): 地下水路の階段が下りる所
HOLES = [(8 - 1.6, 8 + 1.6, 12.5, 17.25), (-25 - 1.6, -25 + 1.6, 66.75, 71.0)]
# 地下水路の床の道のり。両端は階段
TUNNEL = [(8, 12.5, 3.0), (8, 25.0, -6.6), (8, 31, -6.6), (16, 41.5, -6.6), (25, 48, -6.6), (27.5, 53.5, -6.6), (23, 58.5, -6.6), (14, 60, -6.7), (-6, 59, -6.8), (-25, 55, -6.8), (-25, 58, -6.8), (-25, 71.0, 3.6)]

def height(x, y):
    x, y = np.asarray(x, float), np.asarray(y, float); n, n2 = noise2(x, y, .022, 4, 5), noise2(x, y, .13, 3, 9)
    lk = inside(x, y, LAKE); pl = inside(x, y, POOL)
    # 盆地の外へ向かって上がる森の山
    r = np.hypot((x + 5) / 1.16, (y + 6)); out = np.maximum(r - 96, 0)
    shore = 4.0 + 1.8 * sstep(2, 16, -lk) + n * 1.1 + n2 * .12 + 3.0 * sstep(40, 62, y) * sstep(26, 44, x)
    land = shore + np.minimum(out * .55 * (1 + .5 * n) + n2 * .8 * sstep(0, 10, out), 44 + n * 16)
    # 南の台地: 丘から湖へは、崖で切れている
    cape = sstep(-52, -30, x) * sstep(40, 18, x); south = sstep(-46, -56, y + 3.0 * n * (1 - cape) + 11.5 * cape) * sstep(-80, -58, x) * sstep(66, 44, x); land = lerp(land, np.maximum(land, 14.5 + 1.8 * n + n2 * .5), south)
    # 北の岩壁: 大水門を抱く
    nx = sstep(-74, -58, x) * sstep(46, 24, x); wall = sstep(80.5, 85.5, y + 1.6 * n2 + 2.6 * sstep(-6, 22, x)); land = lerp(land, 27 + 5 * n + n2 * 1.6, nx * wall)
    # 滝の落ちる岩壁と、東の高台(廃村)
    fx = sstep(66, 80, x) * sstep(136, 116, x); land = lerp(land, 31 + 4 * n + n2 * 1.8, fx * sstep(99, 104.5, y + 1.5 * n2 - 4 * np.exp(-((x - FALL[0]) / 9) ** 2)))
    land = lerp(land, np.maximum(land, 13.6 + 1.4 * n), sstep(94, 101, x + 1.5 * n2 + .10 * np.abs(y - 40)) * sstep(21, 28, y) * sstep(64.5, 61.5, y))
    land = lerp(land, np.maximum(land, 26 + 6 * n + n2 * 1.5), sstep(118, 126, x + 2 * n) * sstep(-30, -10, y))
    # 棚田: ゆるい谷を段に刻む
    tr = inside(x, y, [(-134, 46), (-112, 44), (-88, 53), (-78, 66), (-84, 80), (-134, 84)]); e = 7.0 + np.maximum(y - 46 + .16 * (x + 106), 0) * .33; q = e / 1.25; f = q - np.floor(q); land = lerp(land, (np.floor(q) + sstep(.80, .97, f)) * 1.25, sstep(-1, 5, tr))
    # 湖の底: 岸で 1.7、湖心へ向かって下がる
    t = np.clip(lk / np.maximum(lk + np.maximum(-pl, 0), .01), 0, 1); bed = 1.7 * (1 - t) ** .75 + .12 + n2 * .16; bed = np.where(pl > 0, .12 - np.minimum(pl * .22, 1.9) + n2 * .10, bed)
    bed = lerp(bed, 1.45 + n2 * .1, sstep(6, 1, np.hypot(x - 20, y + 33)) * .0)
    edge = sstep(-1.7 - .8 * n2, .7, lk); h = lerp(land, bed, edge)
    # 湿地: 泥の底
    lo = inside(x, y, LOTUS); h = lerp(h, -.45 + n2 * .12, sstep(-1.6, 2.6, lo))
    # 川と淵
    h = np.where(lk > -1, np.maximum(h, 1.62 - .9 * ((lo + 1.3) / 1.0) ** 2), h)                         # 湿地の水を留める畦
    d, at = poly(x, y, WEST); h = lerp(h, .75 + n2 * .16 - .0022 * at, sstep(8.6 + n2, 5.0, d) * (lk < 6))
    d, at = poly(x, y, RAVINE); L = 53.0; cut = 6.9 - 6.0 * np.clip(at / L, 0, 1) ** .55; h = lerp(h, cut + n2 * .22 - .5, sstep(8.0 + n2, 4.2, d) * (y < 81))
    d, _ = poly(x, y, CREEK); h = lerp(h, 1.1 + n2 * .15, sstep(5.6 + n2 * .6, 3.6, d) * sstep(-2, 2, -lk + 3))
    q = np.hypot((x - BASIN_C[0]) / BASIN_R[0], (y - BASIN_C[1]) / BASIN_R[1])
    for (cx, cy), R, z in FLATS2: h = lerp(h, z + n2 * .05, sstep(R + 3.4, R - .4, np.hypot(x - cx, y - cy)))
    h = np.minimum(h, 7.9 + 3 * np.maximum(np.hypot(x - 77, y - 81) - 7.5, 0))                                # 堰の北に、岩を立てない
    h = lerp(h, 7.75 - 4.6 * sstep(1.0, .62, q), sstep(1.10, .99, q))
    for k, (P, w) in PATHS.items():
        d, z = along(x, y, P); h = lerp(h, z + n2 * .05, sstep(w + (4.2 if k in ('sando', 'west', 'bank') else 1.7 if k == 'causeway' else 2.6), w + .1, d))
    x0, x1, y0, y1 = CLOISTER; k = np.minimum(np.minimum(x - x0, x1 - x), np.minimum(y - y0, y1 - y)); h = lerp(h, .10 + n2 * .08, sstep(-.5, .9, k))     # 回廊の入り江
    # 取水口の浅い池
    h = lerp(h, .55, sstep(7.5, 4.6, np.hypot(x - INTAKE[0], y - INTAKE[1])))
    return h
def along(x, y, P):
    """折れ線までの距離と、そこの道の高さ"""
    x, y = np.asarray(x, float), np.asarray(y, float); best, z = np.full(x.shape, 1e9), np.zeros(x.shape)
    for (ax, ay, az), (bx, by, bz) in zip(P[:-1], P[1:]):
        dx, dy = bx - ax, by - ay; l = dx * dx + dy * dy; t = np.clip(((x - ax) * dx + (y - ay) * dy) / l, 0, 1); d = np.hypot(x - ax - dx * t, y - ay - dy * t); m = d < best; best = np.where(m, d, best); z = np.where(m, az + (bz - az) * t, z)
    return best, z
def worn(x, y):
    """道の土の濃さ 0〜1。干上がった底は、ひび割れた泥"""
    n = noise2(x, y, .5, 3, 2) * .55; m = np.zeros(np.shape(x))
    for k, (P, w) in PATHS.items(): d, _ = along(x, y, P); m = np.maximum(m, sstep(w + .5, w - .8, d + n * 1.2))
    for (cx, cy), R, z in FLATS2: m = np.maximum(m, .52 * sstep(R, R * .4, np.hypot(x - cx, y - cy) + n * 3))
    return m
def dried(x, y):
    """通水後に水へ沈む底 0〜1"""
    d1, _ = poly(x, y, WEST); d2, at = poly(x, y, RAVINE); return np.maximum.reduce([sstep(-1.5, 2.0, inside(x, y, LAKE)), sstep(7.6, 5.2, d1) * (x < -56), sstep(7.0, 4.6, d2)])

# ---- 歩ける範囲 -------------------------------------------------------------
# 低い所(湖の底・川底・湿地)と高い所(道・里・丘)に分け、つなぎの道の上だけで行き来できるようにする
LINKS = ('down', 'intake', 'bed', 'reed', 'east', 'shore', 'causeway')
BLOCKS = [[(-66, 58), (-52, 47), (-40, 38), (-24, 30)], [(39, -23), (34, -14), (27, -5)]]          # 岩の筋。湖の底を北や東へ回り込めないようにする
TERRACES = [((79, 12), 5.5), ((84.5, 14), 3.6), ((83, 0), 3.4), ((87, 2.5), 5.2)]
BRIDGE = [(-108, -7), (-108, 17)]; DOCK = [(-74, 60.5), (-58, 70.8)]; DAM = [WEIR[0], WEIR[1]]
def low(x, y):
    d1, _ = poly(x, y, WEST); d2, _ = poly(x, y, RAVINE)
    out = np.minimum.reduce([np.hypot(x - a, y - b) - R - 1.2 for (a, b), R in TERRACES])
    return np.maximum.reduce([np.minimum(inside(x, y, LAKE) - .2, out), np.minimum(inside(x, y, LOTUS) - .2, out), np.minimum(5.6 - d1, np.minimum(x + 99.5, -50 - x)), np.minimum(4.6 - d2, 73 - y)])
def high(x, y):
    f = [R + (.1 if z == 17 else .5 if z == 3.0 else 1.6) - np.hypot(x - cx, y - cy) for (cx, cy), R, z in FLATS2 if z > 2.9]
    f += [w + 1.7 - along(x, y, P)[0] for k, (P, w) in PATHS.items() if k not in ('down', 'intake', 'bed', 'east', 'causeway')]
    f += [1.75 - poly(x, y, BRIDGE)[0], 2.0 - poly(x, y, DOCK)[0], 3.2 - poly(x, y, DAM)[0]]
    f += [inside(x, y, [(-131, 47), (-112, 46), (-91, 54), (-82, 66), (-88, 78), (-131, 80)])]
    x0, x1, y0, y1 = CLOISTER; f += [np.minimum(np.minimum(x - x0 + 9, x1 - x), np.minimum(y - y0, y1 - y)) + .3]
    q = np.hypot((x - BASIN_C[0]) / BASIN_R[0], (y - BASIN_C[1]) / BASIN_R[1]); f += [(1.12 - q) * 14]
    return np.maximum.reduce(f)
WHARF = [(-84, 28.4), (-70.8, 29)]                          # 里の舟着き
def link(x, y): return np.maximum.reduce([1.6 - poly(x, y, WHARF)[0]] + [PATHS[k][1] + .5 - along(x, y, PATHS[k][0])[0] for k in LINKS])

STONES, STEADY = [], [(31, -32), (42, -28), (53, -24), (64, -19)]      # 沈む飛び石と、沈まない足場
_c = [(21.4, -32.9)] + STEADY + [(73.0, -10.5)]
for _i, (_a, _b) in enumerate(zip(_c[:-1], _c[1:])):
    _l = math.dist(_a, _b); _s, _e = (.8 if _i == 0 else 3.0), (_l - 3.0 if _i < 4 else _l - 1.6); _n = max(2, round((_e - _s) / 2.75) + 1)
    for _k in range(_n): _t = (_s + (_e - _s) * _k / (_n - 1)) / _l; STONES.append((_a[0] + (_b[0] - _a[0]) * _t, _a[1] + (_b[1] - _a[1]) * _t))
