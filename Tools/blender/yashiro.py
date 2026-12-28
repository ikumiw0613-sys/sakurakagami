# 第一章の小物: 薬草、木彫りのきつね、朽ちた祠の石段、椀、水底の大鏡。床の上面が z=0
import sys, os; sys.path.insert(0, os.path.dirname(__file__)); from common import *
LEAF = hexc('#6FB38A'); WOOD = hexc('#B98A56'); STONE = hexc('#7F8892'); GOLD = hexc('#B08A3E')

def herb():
    k = Kit(); random.seed(4)
    for i in range(11):
        a = i * 2.4; h = .16 + .16 * random.random(); r = .10 + .10 * random.random(); c, s = math.cos(a), math.sin(a)
        k.tube([(c * .01, s * .01, 0), (c * r * .4, s * r * .4, h * .7), (c * r, s * r, h)], [.008, .007, .004], 'plain', LEAF * .7, seg=5)
        for t in (.55, .8, 1): k.tube([(c * r * t, s * r * t, h * t), (c * r * t - s * .05 + c * .03, s * r * t + c * .05 + s * .03, h * t + .03), (c * r * t - s * .09 + c * .05, s * r * t + c * .09 + s * .05, h * t + .015)], [.004, .026, .002], 'plain', LEAF * random.uniform(.9, 1.2), seg=6, flat=.25)
        if i % 3 == 0: k.lathe([(.002, 0), (.022, .012), (.026, .03), (.002, .05)], 'paper', hexc('#F4E9B0'), (c * r, s * r, h), 8)
    k.ao(.3, 10); k.save('herb')
def toy():
    """木彫りのきつね。手のひらにのる大きさ"""
    k = Kit(); e = lambda c, r, col=WOOD: k.lathe([(max(.002, r[0] * math.sin(i / 10 * math.pi)), -r[2] * math.cos(i / 10 * math.pi)) for i in range(11)], 'plain', col, c, 14, noise=.0025, nscale=60)
    e((0, 0, .045), (.036, 0, .046)); e((0, .012, .108), (.032, 0, .030)); k.tube([(0, .035, .104), (0, .062, .098), (0, .072, .096)], [.017, .009, .004], 'plain', WOOD * 1.1, seg=9)
    for s in (-1, 1): k.tube([(s * .018, .004, .126), (s * .025, .0, .150), (s * .027, -.002, .166)], [.013, .009, .001], 'plain', WOOD * .92, seg=7, flat=.5); k.tube([(s * .017, .028, .0), (s * .016, .030, .05)], [.011, .012], 'plain', WOOD, seg=8); k.tube([(s * .010, .041, .114), (s * .017, .038, .117)], .0022, 'dark', hexc('#33241C'), seg=5)
    k.tube([(0, -.030, .02), (0, -.070, .040), (.004, -.082, .085), (.006, -.066, .118)], [.012, .024, .022, .003], 'plain', WOOD * 1.06, seg=10); k.tube([(math.cos(a) * .024, .010 + math.sin(a) * .024, .080) for a in np.linspace(0, tau, 14)], .005, 'cloth2', hexc('#B5443E'), seg=6)
    k.ao(.1, 12); k.save('toy_fox')
def steps():
    """崩れかけた二段の石段。奥(+y)に祠が載る"""
    k = Kit(); random.seed(9)
    for j, (y, z, d, n) in enumerate(((-1.05, .10, .62, 4), (-.50, .22, .60, 4), (.70, .34, 1.85, 3))):
        w = 2.7 / n
        for i in range(n): k.box(((i + .5) * w - 1.35 + random.uniform(-.03, .03), y + random.uniform(-.04, .04), z - .22), (w - .04, d, .42), 'stone', STONE * random.uniform(.86, 1.08), .035, rot=random.uniform(-.05, .05), tilt=random.uniform(-.03, .03), noise=.018, nscale=3)
    for x, y in ((-1.7, -1.3), (1.62, -1.15), (1.8, -.2)): k.box((x, y, .06), (.42, .34, .22), 'stone', STONE * .9, .05, rot=x, tilt=.2, noise=.03, nscale=4)
    k.ao(1, 14); k.save('old_steps')
def cup():
    k = Kit(); k.lathe([(.028, 0), (.030, .008), (.052, .022), (.062, .050), (.058, .050), (.046, .026), (.002, .020)], 'lacquer', hexc('#8E2F27'), seg=22); k.lathe([(.055, .041), (.002, .042)], 'paper', hexc('#CFE6F2'), seg=22); k.save('cup')
def great():
    """水底の大鏡。面の中心が原点、半径 1.75。面は Unity で足す"""
    k = Kit(); ring = lambda r, w, d, m, c, y=0: k.tube([(math.cos(a) * r, y, math.sin(a) * r) for a in np.linspace(0, tau, 73)], w, m, c, seg=12, flat=d, cap=False, up=(0, 1, 0))
    ring(1.86, .13, 1.0, 'steel', GOLD); ring(1.70, .035, 1, 'steel', GOLD * 1.25, -.09); ring(2.02, .040, 1, 'steel', GOLD * .8, .02)
    for i in range(5):   # 桜の五弁を縁に
        a = tau * i / 5 + tau / 4; c, s = math.cos(a), math.sin(a)
        for q in (-1, 0, 1): b = a + q * .13; k.tube([(math.cos(b) * 1.95, -.06, math.sin(b) * 1.95), (math.cos(b) * 2.14, -.08, math.sin(b) * 2.14), (math.cos(b) * (2.30 - abs(q) * .09), -.03, math.sin(b) * (2.30 - abs(q) * .09))], [.05, .11, .01], 'steel', GOLD * 1.12, seg=10, flat=.45, up=(0, 1, 0))
        k.lathe([(.002, 0), (.07, .02), (.08, .05), (.002, .09)], 'steel', GOLD * 1.3, (c * 1.86, -.17, s * 1.86), 12)
    for i in range(40):   # 縁に残る水草と苔
        a = random.uniform(math.pi * 1.1, math.pi * 1.9); L = random.uniform(.15, .5); x, z = math.cos(a) * 1.98, math.sin(a) * 1.98; k.tube([(x, -.02, z), (x + .02, -.05, z - L * .5), (x - .01, -.03, z - L)], [.012, .014, .002], 'plain', hexc('#3E6B55') * random.uniform(.8, 1.2), seg=5, flat=.4)
    k.ao(1, 12); k.save('great_mirror')
for n in sys.argv[sys.argv.index('--') + 1:] or ['herb', 'toy', 'steps', 'cup', 'great']: globals()[n]()
