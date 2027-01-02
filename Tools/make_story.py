# 台本 Assets/Game/Story/story.txt・story2.txt・story3.txt を、字幕の画像 ui_*.png と .json に直す: python Tools/make_story.py  (フォントは make_words.py と同じ Noto Serif JP)
from PIL import Image, ImageDraw, ImageFont
import json, os, sys
ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'Assets', 'Game'); FONT = os.environ.get('SAKURA_FONT', 'C:/Windows/Fonts/NotoSerifJP-VF.ttf')
SIZE, ROW, PAD = 38, 54, 6
WHO = ['つぐみ', '小妖', '白面の妖狐', 'ひわ', 'アトリ', 'ミノ', 'ウロ', 'マメ', '母', '父', '？？？', '語り', '案内']; FACE = ['喜', '安', '哀', '怒', '驚']; SHOT = ['-', '顔', '横顔', '水', '鳥居', '相手', '肩越し', '映る', '鳥', '妹', '二人', '景', '川', '刻印', '桜', '弁当', '枝', '守', '荷', '別れ', '家', '手水', '大桜', 'ミノ', 'ウロ', 'マメ', '縄', '物陰', '伏す', '水辺', '仰ぐ', '部屋', '囲炉裏', '母', '寝間', '寝顔', '夜里', '石段', '鈴', '花見上げ', '水鏡', '母子', '鏡', '鏡前', '咲かぬ', '重なり', '添う', '玩具', '刀', '受け', '震え', '落刀', '鏡影', '手', '浮鏡']
f = ImageFont.truetype(FONT, SIZE); f.set_variation_by_axes([600])
# この書体に無い字(「岸」など)は、近い明朝で補う。どちらにも無ければ止める
spare = ImageFont.truetype(os.environ.get('SAKURA_FONT2', 'C:/Windows/Fonts/yumindb.ttf'), SIZE); NONE, NONE2 = (bytes(x.getmask('\U000F0000')) for x in (f, spare)); lack = lambda c: not c.isspace() and bytes(f.getmask(c)) == NONE
def put(d, x, y, t):
    while t:
        n = next((i for i, c in enumerate(t) if lack(c)), len(t))
        if n: d.text((x, y), t[:n], font=f, fill=255, anchor='lm'); x += f.getlength(t[:n])
        if n < len(t):
            if bytes(spare.getmask(t[n])) == NONE2: sys.exit('書体に無い字です: ' + t[n])
            d.text((x, y), t[n], font=spare, fill=255, anchor='lm'); x += f.getlength(t[n])
        t = t[n + 1:]
def make(file, WHO, views=None, page=0):
    if sys.argv[1:] and file not in sys.argv[1:]: return   # python Tools/make_story.py story3b … その台本だけを作り直す
    rows, lines, scene = [], [], None
    def row(t): rows.append(t); return len(rows) - 1, int(f.getlength(t)) + PAD * 2   # 置き場所は、あとで詰める
    names = [dict(zip(('row', 'width'), row(n))) for n in (WHO[:-2] if WHO[-1] == '案内' else WHO)]; hint = dict(zip(('row', 'width'), row('クリックで次へ　　Enter でとばす')))
    for no, s in enumerate(open(os.path.join(ROOT, 'Story', file + '.txt'), encoding='utf8'), 1):
        s = s.strip()
        if not s or s[0] == '#': continue
        if s[0] == '[': scene = s[1:-1]; continue
        p = [x.strip() for x in s.split('|')]
        if len(p) != 4 or p[0] not in WHO or p[1] not in FACE + ['-'] or views is None and p[2] not in SHOT or len(p[3]) > 40: sys.exit(f'{file}.txt の {no} 行目が読めません: {s}')
        r, w = row(p[3]); lines.append(dict(scene=scene, who=WHO.index(p[0]), face=FACE.index(p[1]) if p[1] != '-' else -1, shot=SHOT.index(p[2]) if views is None else 0, row=r, width=w, letters=len(p[3])))
        if views is not None: lines[-1]['view'] = p[2]
    wide = [int(f.getlength(t)) + PAD * 2 for t in rows]; W = 4096; spot, free = {}, []   # 長い行から置き、空いた右側に短い行を入れる
    for i in sorted(range(len(rows)), key=lambda i: -wide[i]):
        j = next((j for j, x in enumerate(free) if x + wide[i] <= W), None)
        if j is None: free.append(0); j = len(free) - 1
        spot[i] = (free[j], j * ROW); free[j] += wide[i] + 8
    H = (len(free) * ROW + 7) // 8 * 8
    if max(wide) > W or H > 4096 and not page:   # WebGL で使える大きさは 4096 まで
        sys.exit(f'字幕の画像が大きすぎます: {W}x{H}')
    full = 4096 // ROW * ROW if page else H   # 1枚に入る高さ。page を渡した台本は、あふれた分を次の画像(_2、_3)へ送る
    for q in names + [hint] + lines:
        x, y = spot[q.pop('row')]; q['x'], q['y'] = x, y % full
        if page: q['page'] = page + y // full
    for n in range((len(free) * ROW - 1) // full + 1):
        h = min(H - n * full, full) if page else H; a = Image.new('L', (W, (h + 7) // 8 * 8)); d = ImageDraw.Draw(a)
        for i, t in enumerate(rows):
            if spot[i][1] // full == n: put(d, spot[i][0] + PAD, spot[i][1] % full + ROW // 2, t)
        im = Image.new('RGBA', a.size, (255, 255, 255, 0)); im.putalpha(a); im.save(os.path.join(ROOT, 'Textures', 'ui_' + file + (f'_{n + 1}' if n else '') + '.png'), optimize=True)
    json.dump(dict(rowHeight=ROW, names=names, hint=hint, lines=lines), open(os.path.join(ROOT, 'Story', file + '.json'), 'w', encoding='utf8'), ensure_ascii=False, indent=1)
    print(file, '字幕', len(lines), '行', im.size)
make('story', WHO)
# 第二章。語り手の番号は、第一章までと同じ所に置く(Story.cs の Guide と Voice)。構図は番号ではなく、名前で書く
make('story2', ['つぐみ', '澪', '大蛇', 'ナギ', 'アトリ', 'シズク', '河童', '鏡獺', '傘海月', '水門蟹', '？？？', '語り', '案内'], True)
# 第三章。話す人が多いので、語り(11)と案内(12)のあとにも名前が続く
THIRD = ['つぐみ', '澪', '白衣の女', '六郎', 'アトリ', '千鳥', '烏丸', '紅葉', '山獄', '小太郎', '百鬼衆', '語り', '案内', '里の天狗', '紅葉たち']
make('story3', THIRD, True)
# 第三章の続き。1枚の画像に入りきらないので、台本ごと2枚目に分ける。話す人の番号は1枚目と同じで、うしろに足すだけ
LATER = ['玄風', '子供', '若い天狗', '羅刹', '猪助', '獄門', '白蛇', '夜叉鴉', '絡繰蜘蛛', '小太郎の母', '弥助', '弥一', '農夫', '平吉', '鍵番', '隊士', '笛の老人', '蜘蛛の母', '髷の男', '伊助', '職人の婆さん', 'つぐみと紅葉']
make('story3b', THIRD + LATER, True, 1)
# 第九幕から。画像の番号は 3b の2枚のあとから続ける
make('story3c', THIRD + LATER + ['女の子', 'つぐみ・心', '澪の記憶'], True, 3)
# 第十二幕・第十三幕
make('story3d', THIRD + LATER + ['女の子', 'つぐみ・心', '澪の記憶', 'おかみさん', '店主', 'つぐみとアトリ'], True, 4)
