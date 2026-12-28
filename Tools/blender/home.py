# 灯野の家の中(囲炉裏の間・寝間)と、社の鈴・鏡。床の上面が z=0。会話の場面でだけ使い、中は歩かない
import sys, os; sys.path.insert(0, os.path.dirname(__file__)); from common import *
import importlib.util
_a = sys.argv; sys.argv = ['x', '--']; _s = importlib.util.spec_from_file_location('village', os.path.join(os.path.dirname(__file__), 'village.py')); v = importlib.util.module_from_spec(_s); _s.loader.exec_module(v); sys.argv = _a   # 家の部品(板・丸太・障子・壁)を借りる
plank, log, shoji, wall, rope, WOOD, OLD, POST, LOG, STRAW = v.plank, v.log, v.shoji, v.wall, v.rope, v.WOOD, v.OLD, v.POST, v.LOG, v.STRAW
CLAY = hexc('#CDB794'); BRASS = hexc('#B08A3E'); BRONZE = hexc('#6E6A4A')

def boards(k, x0, x1, y0, y1, hole=None):
    n = int((y1 - y0) / .24)
    for i in range(n):
        y = y0 + (i + .5) * (y1 - y0) / n; w = (y1 - y0) / n - .008; cuts = [(x0, x1)]
        if hole and abs(y) < hole: cuts = [(x0, -hole), (hole, x1)]
        for a, b in cuts: plank(k, ((a + b) / 2, y, -.03), (b - a, w, .06), WOOD * .84, 0, .004, seed=i * 7 + int(a * 3), dens=.9)
def shell(k, x, y0, y1, h, back, sides):
    """四方の壁と天井の梁。wall は左手側が外なので、内側から見える向きに回す"""
    for a, b, kind, n in (((-x, y1), (x, y1), back, 4), ((x, y1), (x, y0), sides, 3), ((x, y0), (-x, y0), 'b', 4), ((-x, y0), (-x, y1), sides, 3)): wall(k, a, b, 0, h, kind, n)
    for a, b in (((-x, y1 + .12), (x, y1 + .12)), ((-x, y0 - .12), (x, y0 - .12))): k.box((0, a[1], h / 2), (2 * x, .04, h + .4), 'plain', CLAY * .5, 0)
    for s in (-1, 1): k.box((s * (x + .12), (y0 + y1) / 2, h / 2), (.04, y1 - y0, h + .4), 'plain', CLAY * .5, 0)
    k.box((0, (y0 + y1) / 2, h + .75), (2 * x + .4, y1 - y0 + .4, .05), 'plain', hexc('#2A201B'), 0, dens=1.2)
    for y in np.linspace(y0 + .5, y1 - .5, 3): log(k, (-x, y, h + .10), (x, y, h + .10), .12, POST * .9, 10, n=5)
    for q in np.linspace(-x + .5, x - .5, 5): log(k, (q, y0, h + .30), (q, y1, h + .30), .055, LOG * .55, 7, n=4)
def bowl(k, c, r, col, mat='lacquer', fill=None):
    k.lathe([(r * .45, 0), (r * .48, .012), (r * .82, .03), (r, .062), (r * .93, .062), (r * .75, .034), (.002, .024)], mat, col, c, 20)
    if fill is not None:
        for i in range(4): a = i * 1.7; k.lathe([(.004, 0), (.024, .008), (.027, .024), (.016, .040), (.004, .043)], 'plain', fill * random.uniform(.9, 1.08), (c[0] + math.cos(a) * r * .38, c[1] + math.sin(a) * r * .38, c[2] + .030), 9, noise=.004, nscale=30)
def room():
    k = Kit(); random.seed(3); X, Y0, Y1, H = 3.6, -3.6, 2.7, 2.35; boards(k, -X, X, Y0, Y1, .50); shell(k, X, Y0, Y1, H, 'wbbw', 'bsb')
    # 囲炉裏: 木の枠、灰、炭、五徳の代わりの自在鉤と鉄瓶
    for s in (-1, 1): plank(k, (0, s * .54, .015), (1.20, .12, .10), POST * 1.1, 0, .012); plank(k, (s * .54, 0, .015), (.96, .12, .10), POST * 1.1, 0, .012)
    g = 17; V = [((i / (g - 1) - .5) * .98, (j / (g - 1) - .5) * .98, -.10 + .05 * math.exp(-((i / (g - 1) - .5) ** 2 + (j / (g - 1) - .5) ** 2) * 22) + .012 * n3((i, j, 0), .9)) for j in range(g) for i in range(g)]
    k.mesh(V, [(j * g + i, j * g + i + 1, (j + 1) * g + i + 1, (j + 1) * g + i) for j in range(g - 1) for i in range(g - 1)], 'plain', hexc('#9A948C'), smooth=True, var=.25)
    for i in range(5): a = i / 5 * tau; log(k, (math.cos(a) * .05, math.sin(a) * .05, .0), (math.cos(a) * .26, math.sin(a) * .26, -.06), .028, hexc('#3A2C26'), 7, .05, 4)
    log(k, (0, 0, .62), (0, 0, H + .7), .022, LOG * .5, 8, n=5); log(k, (-.22, 0, 1.36), (.22, .02, 1.40), .035, LOG * .7, 8, n=4); k.tube([(0, 0, .64), (0, .035, .60), (0, .02, .56), (0, 0, .55)], .010, 'dark', hexc('#2C2A2C'), seg=6)
    k.lathe([(.004, .28), (.10, .285), (.145, .32), (.15, .38), (.12, .435), (.06, .45), (.055, .462), (.012, .478), (.018, .492), (.003, .50)], 'dark', hexc('#3A383C'), (0, 0, 0), 22); k.tube([(math.cos(a) * .13, 0, .43 + math.sin(a) * .125) for a in np.linspace(.15, math.pi - .15, 14)], .008, 'dark', hexc('#3A383C'), seg=6)
    # 箱膳と三人分の椀
    for x, y, r in ((0, .86, 0), (-.86, 0, math.pi / 2), (.86, 0, math.pi / 2)):
        k.box((x, y, .085), (.36, .28, .17), 'wood', OLD * .9, .008, rot=r); k.box((x, y, .176), (.39, .31, .014), 'lacquer', hexc('#7A2A22'), .006, rot=r); cr, sr = math.cos(r), math.sin(r); at = lambda a, b: (x + a * cr - b * sr, y + a * sr + b * cr, .184)
        bowl(k, at(-.09, .02), .062, hexc('#8E2F27'), fill=hexc('#E0C79A')); bowl(k, at(.08, .03), .052, hexc('#E9E4D8'), 'paper'); 
        for o in (-.012, .012): k.tube([at(-.13, -.10 + o), at(.13, -.105 + o)], .0045, 'wood', WOOD * .8, seg=5)
    # 奥の棚、桶、籠、壁の蓑
    plank(k, (0, Y1 - .26, 1.05), (3.0, .34, .05), OLD, 0); [k.lathe([(.05, 0), (.10, .05), (.11, .14), (.06, .20), (.065, .23)], 'paper', hexc(c), (x, Y1 - .26, 1.075), 16) for x, c in ((-1.1, '#8A7A66'), (-.75, '#C9BFA8'), (-.35, '#5E6E74'), (.65, '#A7694A'), (1.05, '#D8D0BC'))]
    k.lathe([(.01, 0), (.26, 0), (.29, .36), (.27, .36), (.25, .05), (.01, .05)], 'wood', WOOD, (-2.7, 2.0, 0), 20); k.lathe([(.01, 0), (.20, 0), (.25, .22), (.23, .22), (.01, .06)], 'plain', STRAW * .8, (2.65, 1.9, 0), 20)
    for i in range(9): k.lathe([(.004, 0), (.036, .012), (.042, .036), (.02, .062), (.004, .066)], 'plain', hexc('#8D6E4E') * random.uniform(.85, 1.1), (2.65 + random.uniform(-.12, .12), 1.9 + random.uniform(-.12, .12), .12 + random.random() * .05), 9)
    k.ao(1.2, 16); k.save('sato_room')
def tatami(k, x, y, w, d, seed):
    k.box((x, y, -.025), (w - .012, d - .012, .05), 'plain', hexc('#B9B577') * random.Random(seed).uniform(.94, 1.04), .004, dens=.4, var=.10)
    for s in (-1, 1): k.box((x + s * (w / 2 - .022), y, .002), (.036, d - .014, .004), 'plain', hexc('#2F4438'), 0)
def bedroom():
    k = Kit(); random.seed(5); X, Y0, Y1, H = 2.4, -2.6, 2.1, 2.3
    for i, x in enumerate((-1.92, -.96, 0, .96, 1.92)):
        for j, y in enumerate((-1.62, .28, 1.62)): tatami(k, x, y if j < 2 else 1.70, .96, 1.90 if j < 2 else .90, i * 3 + j)
    shell(k, X, Y0, Y1, H, 'bssb', 'bsb')
    # 布団: 敷き、枕、ふくらんだ掛け布団。頭は奥(+y)
    for x, c, c2, L, seed in ((-.62, '#4A5E8E', '#D9DDE6', 1.0, 1), (.62, '#D9A24A', '#F2E6CC', .86, 2)):
        k.box((x, .10, .045), (1.02, 1.96, .09), 'paper', hexc(c2) * .96, .035, dens=.3, noise=.012, nscale=3); k.tube([(x - .20, .80, .135), (x, .80, .140), (x + .20, .80, .135)], [.060, .066, .060], 'paper', hexc('#E9E2D2'), seg=14, flat=.8)
        nx, ny = 30, 40; V = []
        for j in range(ny + 1):
            for i in range(nx + 1):
                a, b = i / nx * 2 - 1, j / ny; y = lerp(-1.02, .52, b); body = math.exp(-(a / .52) ** 4) * (.20 + .17 * math.exp(-((b - .50) / .24) ** 2) + .05 * sstep(.75, .95, b)) * (sstep(1 - L - .06, 1 - L + .10, b)) ; edge = sstep(1.0, .82, abs(a)) * sstep(0, .06, b); V.append((x + a * .60, y, .10 + .055 * edge + body + .012 * n3((a * 2, b * 5, seed), 1.4)))
        def col(p, n, c=hexc(c), y0=.36): t = ((np.floor((p[:, 0] - x) * 9) + np.floor(p[:, 1] * 9)) % 2)[:, None]; return np.where(p[:, 1:2] > y0, np.array([.93, .92, .90]), c * (1 + .09 * t))
        F = [(j * (nx + 1) + i, j * (nx + 1) + i + 1, (j + 1) * (nx + 1) + i + 1, (j + 1) * (nx + 1) + i) for j in range(ny) for i in range(nx)]; k.mesh(V, F, 'paper', col, smooth=True, solid=.03)
    k.box((-1.95, 1.72, .22), (.62, .42, .44), 'wood', OLD * .8, .01); k.ao(1.2, 16); k.save('sato_bedroom')
def bell():
    """社の軒に吊るす、守りの鈴。原点は綱の上端"""
    k = Kit(); random.seed(4); k.tube([(0, 0, 0), (.004, 0, -.20), (0, 0, -.42)], .020, 'cloth2', hexc('#A8433A'), seg=8)
    for i in range(7): a = i / 7 * tau; k.lathe([(.024, -.004), (.026, .010)], 'plain', hexc('#E8D9B0'), (0, 0, -.06 * i - .02), 8)
    R = [(.002, 0), (.055, .004), (.098, .030), (.118, .075), (.120, .092), (.128, .098), (.128, .112), (.120, .118), (.112, .160), (.078, .198), (.030, .212), (.022, .235), (.002, .238)]
    k.lathe(R, 'steel', lambda p, n: BRASS * (.80 + .35 * np.clip(np.array([n3(q, 6, 3, 2) for q in p]) + .5, 0, 1))[:, None], (0, 0, -.65), 30); k.box((0, 0, -.632), (.19, .018, .026), 'dark', (.05, .04, .04), 0)
    for s in (-1, 1): k.tube([(s * .03, 0, -.44), (s * .05, .01, -.62), (s * .045, .015, -.86), (s * .055, .01, -1.02)], [.012, .012, .014, .020], 'cloth2', hexc('#C9B27A') if s > 0 else hexc('#A8433A'), seg=7)
    k.ao(.3, 14); k.save('sato_bell')
def bento():
    """弁当の風呂敷包み。原点は手で持つ結び目"""
    k = Kit(); R = []
    for i in range(13): t = i / 12; q = math.sin(math.pi * min(1, .18 + t * .78)) ** .5; R.append([(math.cos(a) * .125 * q * (1 + .03 * math.sin(a * 5 + t * 6)), math.sin(a) * .085 * q, -.22 + .15 * t) for a in np.linspace(0, tau, 26, endpoint=False)])
    dot = lambda p, n: np.where((np.hypot((p[:, 0] * 26) % 1 - .5, (p[:, 2] * 26) % 1 - .5) < .2)[:, None], hexc('#F3E6D8'), hexc('#B8485A')); k.loft(R, 'cloth2', dot, smooth=True)
    for s in (-1, 1): k.tube([(s * .012, 0, -.075), (s * .03, 0, -.03), (s * .012, 0, .004)], [.020, .015, .013], 'cloth2', hexc('#B8485A'), seg=8); k.tube([(0, 0, -.004), (s * .035, s * .01, .012), (s * .06, s * .02, -.018)], [.014, .017, .004], 'cloth2', hexc('#C65A6A'), seg=7, flat=.6)
    k.ao(.2, 12); k.save('sato_bento')
def mirror():
    """社に祀られた鏡。白木の台、雲形の受け、青銅の縁。鏡の面(半径 .30、中心の高さ 1.42、手前 -.052)は Unity 側で貼る"""
    k = Kit(); random.seed(6); k.box((0, 0, .06), (.92, .62, .12), 'rock2', v.stone_col, .03, noise=.01, nscale=4, dens=.25)
    for a in (-1, 1):
        for b in (-1, 1): plank(k, (a * .30, b * .17, .48), (.07, .07, .74), WOOD * 1.05, 0, .008)
    plank(k, (0, 0, .87), (.84, .52, .06), WOOD * 1.12, 0, .01); plank(k, (0, 0, .34), (.62, .34, .035), WOOD, 0, .006)
    for s in (-1, 1): k.tube([(s * .02, 0, .93), (s * .20, 0, .95), (s * .31, 0, 1.03), (s * .33, 0, 1.14), (s * .27, 0, 1.18), (s * .24, 0, 1.12)], [.045, .040, .034, .028, .020, .012], 'wood', OLD * .8, seg=9)
    T = [(math.cos(i / 48 * tau) * .325, 0, 1.42 + math.sin(i / 48 * tau) * .325) for i in range(49)]; k.tube(T, .030, 'steel', BRONZE * 1.25, seg=10, cap=False, up=(0, 1, 0))
    D = [(math.cos(i / 40 * tau) * .33, .012, 1.42 + math.sin(i / 40 * tau) * .33) for i in range(40)]; k.mesh(D + [(0, .035, 1.42)], [((i + 1) % 40, i, 40) for i in range(40)], 'steel', BRONZE, smooth=True)
    for i in range(16): a = i / 16 * tau; k.lathe([(.002, 0), (.011, .004), (.002, .012)], 'steel', BRASS, (math.cos(a) * .325, -.030, 1.42 + math.sin(a) * .325 - .005), 7)
    for s in (-1, 1): k.lathe([(.035, 0), (.045, .05), (.022, .10), (.026, .13)], 'paper', hexc('#EFEDE4'), (s * .33, -.12, .90), 14); [k.tube([(s * .33, -.12, 1.02), (s * .33 + q * .05, -.12 + w * .03, 1.16 + abs(q) * .02), (s * .33 + q * .10, -.12 + w * .05, 1.24)], [.006, .012, .003], 'plain', hexc('#5E8A4A'), seg=5) for q, w in ((-1, .4), (1, -.4), (.2, 1), (-.4, -1))]
    k.ao(.6, 16, ground=0); k.save('sato_mirror')
reset(); [globals()[a]() for a in sys.argv[sys.argv.index('--') + 1:]]
