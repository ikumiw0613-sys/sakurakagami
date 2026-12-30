# 画面に出す文字を画像にする: python Tools/make_words.py  → Assets/Game/Textures/ui_*.png  (フォントは Noto Serif JP。SIL OFL で、画像にして配れる)
from PIL import Image, ImageDraw, ImageFont, ImageFilter
import os
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'Assets', 'Game', 'Textures'); FONT = os.environ.get('SAKURA_FONT', 'C:/Windows/Fonts/NotoSerifJP-VF.ttf')
def make(name, text, size, gap=.12, weight=700):
    f = ImageFont.truetype(FONT, size); f.set_variation_by_axes([weight]); g = int(size * gap); pad = size // 3; w = sum(int(f.getlength(c)) for c in text) + g * (len(text) - 1) + pad * 2; h = int(size * 1.25) + pad; im = Image.new('L', (w, h)); d = ImageDraw.Draw(im); x = pad
    spare = ImageFont.truetype(os.environ.get('SAKURA_FONT2', 'C:/Windows/Fonts/yumindb.ttf'), size); none = bytes(f.getmask('\U000F0000'))   # この書体に無い字(「岸」など)は、近い明朝で補う
    for c in text: d.text((x, h // 2), c, font=spare if not c.isspace() and bytes(f.getmask(c)) == none else f, fill=255, anchor='lm'); x += int(f.getlength(c)) + g
    glow = im.filter(ImageFilter.GaussianBlur(size * .11)).point(lambda v: min(255, int(v * 1.7))); shade = im.point(lambda v: 16 + v * 239 // 255); out = Image.merge('RGBA', [shade] * 3 + [im])
    a = Image.new('L', im.size); a.paste(glow.point(lambda v: int(v * .62))); a.paste(255, mask=im); out.putalpha(a); out.save(os.path.join(OUT, f'ui_{name}.png')); print(name, out.size)
make('fox', '白面の妖狐', 64, .30); make('danger', '危', 160, 0, 900); make('perfect', '花散らし', 96, .25); make('evade', '見切り', 96, .25); make('break', '霊障崩し', 120, .2); make('win', '調伏', 260, .3); make('lose', '散', 300, 0, 900)
make('retry', 'クリックで、もう一度', 52, .12, 600); make('rematch', 'Enter で、もう一戦', 52, .10, 600)
make('execute', '断妖', 120, .25, 900); make('ougi', '千本夜桜', 170, .28, 800); make('unmask', '白面解放', 170, .28, 900)
make('key_execute', 'E  断妖', 72, .10); make('key_ougi', 'Q  奥義', 52, .10); make('key_flip', 'F  鏡転', 52, .10)
make('key_touch', 'E  しらべる', 52, .10); make('key_wave', 'R  手を振る', 52, .10); make('key_mirror', 'E  鏡に触れる', 52, .10); make('key_bell', 'E  鈴を見上げる', 52, .10); make('prologue', '序章　桜の下の約束', 130, .22, 700)
make('chapter', '第一章　桜の社', 130, .22, 700); make('fin', '第一章　完', 130, .26, 700)
make('key_herb', 'E  薬草を摘む', 52, .10); make('key_light', 'E  火を灯す', 52, .10); make('key_pick', 'E  拾う', 52, .10); make('key_give', 'E  渡す', 52, .10); make('key_quell', 'E 長押し  鏡を鎮める', 52, .10); make('gift', '新能力獲得　鏡影の任意設置', 110, .16, 700)
make('chapter2', '第二章　水鏡の迷宮', 130, .22, 700)
for n, t in (('pull', 'E  縄を引く'), ('lever', 'E  橋を下ろす'), ('unbar', 'E  戸を開ける'), ('pier', 'E  桟橋を下ろす'), ('sluice', 'E  堰を開く(仮)'), ('boat', 'E  舟に乗る'), ('calm', 'E  鏡鎮め(仮)'), ('feast', 'E  宴に加わる(仮)'), ('ladder', 'E  梯子段を下ろす')): make('key_' + n, t, 52, .10)
for n, t in (('sando', '忘れられた参道'), ('hill', '見晴らしの丘'), ('village', '河童の集落'), ('bed', '干上がった川'), ('intake', '取水口'), ('marsh', '蓮華の湿地'), ('cloister', '水没回廊'), ('shrine', '逆さの社'), ('under', '地下水路'), ('gate', '大水門前'), ('pool', '大蛇の淵'), ('terrace', '棚田'), ('grove', '竹林の獣道'), ('ruin', '廃村')): make('place_' + n, t, 72, .24, 600)
# 第二章の案内(仮の文)。goal は左上の目的、tip は仕掛けの前のひとこと
for n, t in (('sando', '参道を進む'), ('shutter', '板戸を抜ける'), ('hill', '見晴らしの丘へ登る'), ('village', '河童の集落をたずねる'), ('bed', '干上がった川へ下りる'), ('intake', '取水口を調べる'), ('marsh', '蓮華の湿地へ向かう'), ('cloister', '湿地を渡り、水没回廊へ'), ('bridge', '回廊の跳ね橋を下ろす'), ('shrine', '湖の中の社へ渡る'), ('gate', '社の下の水路をくぐる'), ('sluice', '滝のそばの堰を開く'), ('feast', '水の戻った集落へ帰る'), ('calm', '舟で社へ渡り、鏡を鎮める'), ('back', '見晴らしの丘へ戻る'), ('end', '第二章「水鏡の迷宮」　完')): make('goal_' + n, t, 52, .10)
for n, t in (('door', '戸は坂の下の縄で上がるが、すぐに下りてしまう'), ('door_keys', 'G で戸の前に鏡影を残し、縄を引いたら、すぐ F で戻る'), ('stones', '沈む石がある。立ち止まらずに渡る'), ('deck', '下りると、ここへは戻れない。先に G で鏡影を残しておく'), ('deck_keys', 'G で鏡影を残し、中庭へ下りて、てこを引き、F で戻る'), ('court', 'てこを引いたら、F で上段の鏡影と入れ替わる'), ('court_lost', '鏡影がなければ、中庭の戸を開けて、石段へ回る'), ('back', 'F で上段へ戻り、橋を渡る')): make('tip_' + n, t, 52, .10, 600)
# 第二章の物語が使う目的
for n, t in (('mill', '水車の陰の、河童の姉弟をたずねる'), ('thieves', '里の荷を取り返す'), ('river', '古い分水路へ'), ('intake2', '取水口の浅い池へ'), ('tail', '柱に巻きついた尾を斬る'), ('gem', '首の赤い石を割る'), ('lesson', '澪に剣を習う'), ('slope', '丸太をかわして、斜面を登る'), ('stake', '杭に鏡影を残し、印まで離れる'), ('bamboo', '竹竿の先の布を、三枚とも落とす'), ('bout', '澪の袖に、一度だけ木刀を当てる'), ('view', '東岸の見通し台へ'), ('align', '鳥居を、水面の社に重ねる'), ('pier', '里へ続く桟橋を下ろす'), ('side', '脇の水路を開ける'), ('pool', '澪と、大蛇の淵へ'), ('rope', '堰の向こう端の留め綱を斬る'), ('rope2', '岸に戻り、手前の留め綱を斬る'), ('heart', '首もとの赤い石を斬る'), ('home2', '水の流れに沿って、集落へ帰る'), ('party', '水車小屋の前の宴へ'), ('boat', '舟で、湖心の社へ'), ('quell', '鏡を鎮める')): make('goal_' + n, t, 52, .10)
make('key_side', 'E  戸を上げる', 52, .10); make('key_talk', 'E  話す', 52, .10); make('fin2', '第二章「水鏡の迷宮」　完', 112, .16, 700)
