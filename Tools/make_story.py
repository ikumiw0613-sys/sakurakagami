# 台本 Assets/Game/Story/story.txt を、字幕の画像 ui_story.png と story.json に直す: python Tools/make_story.py  (フォントは make_words.py と同じ Noto Serif JP)
from PIL import Image, ImageDraw, ImageFont
import json, os, sys
ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'Assets', 'Game'); FONT = os.environ.get('SAKURA_FONT', 'C:/Windows/Fonts/NotoSerifJP-VF.ttf')
SIZE, ROW, PAD = 38, 54, 6
WHO = ['つぐみ', '小妖', '白面の妖狐', 'ひわ', 'アトリ', 'ミノ', 'ウロ', 'マメ', '母', '父', '？？？', '語り', '案内']; FACE = ['喜', '安', '哀', '怒', '驚']; SHOT = ['-', '顔', '横顔', '水', '鳥居', '相手', '肩越し', '映る', '鳥', '妹', '二人', '景', '川', '刻印', '桜', '弁当', '枝', '守', '荷', '別れ', '家', '手水', '大桜', 'ミノ', 'ウロ', 'マメ', '縄', '物陰', '伏す', '水辺', '仰ぐ', '部屋', '囲炉裏', '母', '寝間', '寝顔', '夜里', '石段', '鈴', '花見上げ', '水鏡', '母子', '鏡', '鏡前', '咲かぬ', '重なり', '添う', '玩具', '刀', '受け', '震え', '落刀', '鏡影', '手', '浮鏡']
f = ImageFont.truetype(FONT, SIZE); f.set_variation_by_axes([600]); rows, lines, scene = [], [], None
def row(t): rows.append(t); return len(rows) - 1, int(f.getlength(t)) + PAD * 2   # 置き場所は、あとで詰める
names = [dict(zip(('row', 'width'), row(n))) for n in WHO[:-2]]; hint = dict(zip(('row', 'width'), row('クリックで次へ　　Enter でとばす')))
for no, s in enumerate(open(os.path.join(ROOT, 'Story', 'story.txt'), encoding='utf8'), 1):
    s = s.strip()
    if not s or s[0] == '#': continue
    if s[0] == '[': scene = s[1:-1]; continue
    p = [x.strip() for x in s.split('|')]
    if len(p) != 4 or p[0] not in WHO or p[1] not in FACE + ['-'] or p[2] not in SHOT or len(p[3]) > 40: sys.exit(f'story.txt の {no} 行目が読めません: {s}')
    r, w = row(p[3]); lines.append(dict(scene=scene, who=WHO.index(p[0]), face=FACE.index(p[1]) if p[1] != '-' else -1, shot=SHOT.index(p[2]), row=r, width=w, letters=len(p[3])))
wide = [int(f.getlength(t)) + PAD * 2 for t in rows]; W = 4096; spot, free = {}, []   # 長い行から置き、空いた右側に短い行を入れる
for i in sorted(range(len(rows)), key=lambda i: -wide[i]):
    j = next((j for j, x in enumerate(free) if x + wide[i] <= W), None)
    if j is None: free.append(0); j = len(free) - 1
    spot[i] = (free[j], j * ROW); free[j] += wide[i] + 8
H = (len(free) * ROW + 7) // 8 * 8
for q in names + [hint] + lines: q['x'], q['y'] = spot[q.pop('row')]
if max(wide) > W or H > 4096:   # WebGL で使える大きさは 4096 まで
    sys.exit(f'字幕の画像が大きすぎます: {W}x{H}')
a = Image.new('L', (W, H)); d = ImageDraw.Draw(a)
for i, t in enumerate(rows): d.text((spot[i][0] + PAD, spot[i][1] + ROW // 2), t, font=f, fill=255, anchor='lm')
im = Image.new('RGBA', a.size, (255, 255, 255, 0)); im.putalpha(a); im.save(os.path.join(ROOT, 'Textures', 'ui_story.png'), optimize=True)
json.dump(dict(rowHeight=ROW, names=names, hint=hint, lines=lines), open(os.path.join(ROOT, 'Story', 'story.json'), 'w', encoding='utf8'), ensure_ascii=False, indent=1)
print('字幕', len(lines), '行', im.size)
