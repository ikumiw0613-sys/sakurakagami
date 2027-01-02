# 画面に出す文字を画像にする: python Tools/make_words.py  → Assets/Game/Textures/ui_*.png  (フォントは Noto Serif JP。SIL OFL で、画像にして配れる)
from PIL import Image, ImageDraw, ImageFont, ImageFilter
import os, sys
ONLY = sys.argv[2].split(',') if sys.argv[1:2] == ['--only'] else None   # --only hyakki,chapter3 … 名前にこの語を含む画像だけを作り直す
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'Assets', 'Game', 'Textures'); FONT = os.environ.get('SAKURA_FONT', 'C:/Windows/Fonts/NotoSerifJP-VF.ttf')
def make(name, text, size, gap=.12, weight=700):
    if ONLY and not any(o in name for o in ONLY): return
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
# 第三章。名前は、シーンを組み立てる SceneBuilder.HyakkiCast.cs と、進行の HyakkiStory が使うものと合わせる
make('chapter3', '第三章　百鬼夜行', 130, .22, 700)
for n, t in (('pass', '峠道'), ('tea', '峠の茶屋'), ('village', '天狗の里'), ('plain', '黄金平原'), ('bamboo', '緋竹林'), ('mine', '黒鉄山'), ('gorge', '天風峡'), ('castle', '紅葉城'), ('shrine', '上の宮')): make('place_hyakki_' + n, t, 72, .24, 600)
for n, t in (('climb', '石段を上る'), ('anchor', '石段の上に鏡影を残す'), ('towel', '下の松から手拭いを取ってくる'), ('return', '鏡転で、澪のところへ戻る'), ('koi', '鯉の鈴を追って、茶屋へ'), ('branch', '枝にかかった鯉を調べる'), ('rokuro', '六郎に鯉を渡す'), ('skewer', '六郎に、替えの串を渡す'), ('chase', '澪に追いつく'), ('guard', '父の刀を守る'), ('beast', '伝令を、茶屋へ運ぶ'), ('atori', 'アトリを追って、崩れ道へ'), ('cliff', '崖の上に鏡影を残す'), ('ledge', '千鳥のところへ下りる'), ('flip', '枝が折れる前に、鏡転'), ('board', '橇の板を調べる'), ('sled', '左端の、太鼓の橇に寄って、台を斬る'), ('brawl', '残った百鬼衆を退ける'), ('broker', '崖下で、烏丸と話す'), ('parcels', '散った荷物を拾う'), ('hand', '千鳥の手を、握っている'), ('gate', '天狗の里の門へ'), ('wedge', '門の穴に、楔を入れる'), ('drum', '広場で、桶を叩く子に話しかける'), ('beat', '見本どおりに、桶を叩く'), ('free', '里と、周りの道を歩く')): make('goal_hyakki_' + n, t, 52, .10)
for n, t in (('hold', 'E  手をつかむ'), ('board', 'E  板に乗る'), ('cut', 'E  台を斬る'), ('wedge', 'E  楔を入れる'), ('carry', 'E  抱き上げる'), ('squeeze', 'E 長押し  手を握る'), ('drum', 'E  桶の前に座る')): make('key_hyakki_' + n, t, 52, .10)
for n, t in (('anchor', 'G で、石段の上に鏡影を残す'), ('return', 'F で、鏡影と入れ替わる'), ('cliff', '先に G で、崖の上に鏡影を残しておく'), ('sled', '左右で橇を寄せ、太鼓の台が届いたら E'), ('duel', '無理に攻めず、受けるか、かわす'), ('drum', '左手は左クリックか J、右手は右クリックか K'), ('right', '左手は小太郎が打つ。右手だけを合わせる')): make('tip_hyakki_' + n, t, 52, .10, 600)
# 第三章の第三幕から第八幕まで
for n, t in (
    ('supper', '夕餉に、屋敷の戸をあける'), ('bunk', '上の段の寝床に上がる'), ('plank', '下の板を外す'), ('pinky', '小指を絡める'), ('sentry', '火矢が届く前に、見張りを引く'), ('roof', '紅葉と、低い屋根へ'), ('catch', '下りてくる子を受ける'), ('sortie', '門から、外へ押し返す'), ('elder', '玄風と話す'),
    ('map', '広場で、烏丸のござを調べる'), ('fans', '四本の扇子を、順に開く'), ('chores', '湯を運び、井戸の滑車を直す'), ('bath', '障子のある角の家へ、湯を届ける'), ('rope', '滑車に縄を通す'), ('tiles', '落ちた瓦を拾う'), ('stack', '瓦を、家へ返す'), ('flower', '花の印の瓦を、紅葉へ'), ('report', '地図の前へ戻る'),
    ('bridge', '千鳥と、西の橋へ'), ('soak', '手紙を、川の水に浸す'), ('anchorFlask', '番所のそばに、鏡影を残す'), ('hide', '橋の陰に隠れる'), ('signal', '千鳥の合図を待つ'), ('flipFlask', '番所へ、鏡転'), ('flasks', '三つの瓢箪を断つ'), ('rapids', '川筋を駆ける'), ('banner', '戦旗を斬る'), ('anchorStone', '石の上に、鏡影を残す'), ('maiden', '髪を梳く女に近づく'), ('surface', '水面を斬る'), ('hakuja', '白蛇を退ける'),
    ('bamboo', '紅葉と、先陣を捜す'), ('thumb', '右の親指の糸を斬る'), ('pit', '二つ目の窪みへ先回りする'), ('heave', '竹を倒して、車を止める'), ('threads', '五人の糸を切る'), ('keeper', '残った百鬼衆を退ける'), ('wagon', '車の戸を開ける'), ('stage', '幕の奥へ進む'), ('swing', '振れきった所で、糸巻きを断つ'), ('wheel', '鉦に合わせて、大糸車を斬る'), ('sleeve', '落ちた袖に近づく'), ('spider', '絡繰蜘蛛を退ける'), ('watch', '門の櫓に上がる'),
    ('mine', '山獄のところへ'), ('peep', '鉄扉の小穴を覗く'), ('lift', '隙間に楔を差す'), ('cart', '鉱車を押す'), ('smith', '追手を退けて、坂を上る'), ('beam', '梁の下へ'), ('bridge3', '橋の綱を斬る'), ('overseer', '監督を倒す'), ('shackle', '足枷を外す'), ('ox', '山獄と、獄門を崩す'), ('lock', '突進を山獄へ誘い、腹の錠前を斬る'), ('outside', 'みなと、外へ出る'), ('isuke', '大工の伊助に、手形を渡す'),
    ('anchorGarden', '庭の端に、鏡影を残す'), ('porch', '縁側の前へ戻る'), ('catchKarasu', '逃げた烏丸に追いつく'), ('gorge', '南の峡へ'), ('kid', '子供の手を取る'), ('shelter', '岩陰まで走る'), ('archers', '弓の一隊を退ける'), ('crow', '夜叉鴉に、稽古をつけてもらう'), ('lastTile', '竹の皮を押さえている瓦を調べる')): make('goal_hyakki_' + n, t, 52, .10)
for n, t in (('home', 'E  戸をあける'), ('climb', 'E  上がる'), ('plank', 'E  板を外す'), ('pinky', 'E 長押し  指を絡める'), ('pull', 'E  引く'), ('fan', 'E  扇子を開く'), ('bath', 'E  湯桶を抱える'), ('pulley', 'E  滑車を直す'), ('rope', 'E  縄を通す'), ('tile', 'E  瓦を返す'), ('soak', 'E  水に浸す'), ('hide', 'E  窪みに入る'), ('heave', 'E 長押し  せえの'), ('unlock', 'E  鍵をあける'), ('reel', 'E  斬る'), ('peep', 'E  覗く'), ('wedge3', 'E  楔を差す'), ('push', 'E  押す'), ('lead', 'E  手を取る')): make('key_hyakki_' + n, t, 52, .10)
for n, t in (('sentry', '赤い光が届く前に、E で引く'), ('roof', '坂と渡し板をたどって、屋根へ'), ('catch', '光る輪の上で待つ'), ('fans', 'E で、扇子を一本ずつ開く'), ('chores', 'どちらからでもよい'), ('bath', '湯をこぼさないように'), ('rope', '揺れる縄が、まん中に来たら E'), ('flask', 'G で鏡影を残し、橋の陰で待つ'), ('flasks', 'もたつくと、煙が吹く。風の線から離れる'), ('rapids', '槍の後ろへ回るなら、先に G、抜けたら F'), ('stone', '平たい白い石の上で G'), ('surface', '偽の声に惑わされず、光る水面を斬る'), ('hakuja', '水しぶきと影の出た側の、反対へかわす'), ('thumb', '手から上へ伸びる、赤い糸を斬る'), ('pit', '平吉の描いた道なら、曲がり角で追いつく'), ('heave', '紅葉と息を合わせる'), ('threads', '隊士の頭の上の、赤い糸を斬る'), ('swing', '揺れが大きくなるのを待ち、端で E'), ('wheel', '笛、鼓、笛、鉦。四つ目で斬る'), ('spider', '二つかわすと、三つ目で手を打ち合わせる'), ('lift', '山獄が持ち上げているあいだに E'), ('bridge3', '光る綱を斬る'), ('ox', '山獄が殴って崩したところを斬る'), ('lock', '山獄の前に立って、突進を誘う'), ('garden', 'G で庭の端に鏡影を残しておく'), ('kid', '羽の影が落ちたら、輪から離れる'), ('crow', '風が吹いたら、岩に刺さった短刀を斬って飛ばす')): make('tip_hyakki_' + n, t, 52, .10, 600)
for n, t in (('hakuja', '白蛇'), ('spider', '絡繰蜘蛛'), ('ox', '獄門'), ('crow', '夜叉鴉'), ('rasetsu', '羅刹')): make('foe_hyakki_' + n, t, 64, .30)
# 第三章の第九幕から第十一幕まで
for n, t in (
    ('rematch', '白衣の女と、もう一度立ち合う'), ('cover', '山獄への追撃を遮る'), ('anchorSleeve', '白衣の女の後ろに、鏡影を残す'), ('ready', '澪の前へ戻る'), ('flipSleeve', '三本の指が閉じたら、鏡転'), ('pretend', '澪と、門をくぐる'), ('fish', '囲炉裏の魚を返す'), ('wake', '紅葉を起こす'), ('peel', '栗を剥く'), ('eve', '里を歩く。休むなら、屋敷の戸へ'),
    ('corner', '城下の、蕎麦屋の角へ'), ('shields', '盾の一隊を崩す'), ('roofbows', '屋根の弓兵を退ける'), ('twin', '紅葉の手を取る'), ('anchorLunch', '右の張り出しに、鏡影を残す'), ('send', '梁の前で、アトリを送る'), ('grab', '落ちてくる橋番をつかむ'), ('pullup', '襟巻きを引く'), ('cross', '大橋を渡る'), ('pincer', '前と後ろの百鬼衆を退ける'), ('ride', '龍の背に乗る'),
    ('keepbows', '弓隊を退ける'), ('tatami', '畳の砦を越える'), ('armor', '鎧武者を退ける'), ('stairs3', '階段を上がる'), ('table', '膳の前へ'), ('cup', '湯呑みを、戦いから離して置く'), ('club', '羅刹と戦う'), ('runup', '刺さった金棒を駆け上がる'), ('fists', '四つの拳をしのぐ'), ('flipFist', '鏡転で戻って、拳を斬る'), ('onebeat', '一拍、待つ')): make('goal_hyakki_' + n, t, 52, .10)
for n, t in (('fish1', 'E  魚を返す'), ('fish2', 'E  串を斜めに刺す'), ('flake', 'E  身をほぐす'), ('birdpinky', 'E 長押し  小指を出す'), ('wake', 'E  起こす'), ('peel', 'E 長押し  栗を剥く'), ('dawn', 'E 長押し  夜明けを待つ'), ('twin', 'E 長押し  手を取る'), ('send', 'E  アトリを送る'), ('grab', 'E  つかむ'), ('pullup', 'E 長押し  引く'), ('ride', 'E  背に乗る'), ('cup', 'E  湯呑みを置く'), ('runup', 'E  駆け上がる')): make('key_hyakki_' + n, t, 52, .10)
for n, t in (('cover', '二人の間へ入り、刃を斬り返す'), ('sleeve', 'G で鏡影を残し、指が三本とも閉じたら F'), ('castle', '夜が明けると、城へ向かう。里の寄り道には、しばらく戻れない'), ('shields', '盾は正面の刃を弾く。横へ回るか、三度続けて斬る'), ('roofbows', '坂から、屋根へ上がる'), ('lunch', '影は右に、自分は正面に'), ('lunch2', '羽の舞う所が、千鳥の落ちる所'), ('inside', 'G で影を残し、振りに合わせて F。両腕の内側へ'), ('other', '同じ戻り方は読まれる。床に刺さった金棒へ'), ('third', '三打目までに G。入れ替わらずに、四打目を見送る'), ('shoulder', '四打目に合わせて F。空いた肩を斬る'), ('place', '決着の前に、G で影を残しておく'), ('first', '三つかわし、四つ目の振り抜きに F'), ('second', '桶の拍の、鳴らない最後を待ってから F'), ('strike', '自分の刀で斬る')): make('tip_hyakki_' + n, t, 52, .10, 600)
# 第三章の第十二幕と第十三幕
for n, t in (
    ('home', '里の門へ帰る'), ('yukata', '浴衣を選ぶ'), ('cord', 'アトリの首に、赤い紐を結ぶ'), ('street', '屋台を回る。一休みするなら、広場裏の石垣へ'), ('pin', '髪飾りの店をのぞく'), ('clasp', '小さいほうの留め金を確かめる'), ('tryon', '鏡の前で、つけてみる'), ('wrap', '包みを、お守りと一緒にしまう'),
    ('seat', '櫓の前で、見物席を探す'), ('dance', '太鼓に合わせて、右足を踏む'), ('anchorPond', '池の縁に、鏡影を残す'), ('apart', '池から、少し離れる'), ('flipPond', '池の縁へ、鏡転'), ('mochi', '味噌餅を、アトリと分ける'),
    ('peek', '下の段をのぞく'), ('write', '三十五の横に、名前を書き添える'), ('mio', '広場の澪のところへ'), ('palms', '澪と、手を合わせる'), ('pole', '屋敷の裏の物干し竿へ'), ('turnmap', '地図を裏返す'), ('tile3', '門の前の、花の瓦へ'), ('crane', '千鳥のところへ'),
    ('steps', '城の裏から、百段を上る'), ('moon', '上の宮の鏡の前へ'), ('wipe', '鏡の縁を拭く'), ('quell3', '三つ目の鏡を鎮める'), ('torii', '池の縁から、鳥居へ'), ('tie', '松に、手拭いを結ぶ'), ('anchorTop', '松のそばに、鏡影を残す'), ('down', '百段を下りて、澪のところへ'), ('flipTop', '鏡転で、松へ戻る'), ('untie', '手拭いを解く'), ('slope', '右の坂へ、踏み出す')): make('goal_hyakki_' + n, t, 52, .10)
for n, t in (('yukata', 'E  山吹の浴衣を当てる'), ('cord', 'E 長押し  紐を結ぶ'), ('dango', 'E  団子を食べる'), ('soba', 'E  蕎麦を食べる'), ('goldfish', 'E  金魚をすくう'), ('wall', 'E  石垣で休む'), ('look', 'E  手に取る'), ('clasp', 'E 長押し  留め金を確かめる'), ('tryon', 'E  つけてみる'), ('wrap', 'E  しまう'), ('sit', 'E  座る'), ('stomp', 'E  右足を踏む'), ('mochi', 'E  大きいほうをやる'), ('peek', 'E  のぞく'), ('write', 'E 長押し  書き添える'), ('palms', 'E 長押し  手を合わせる'), ('towel', 'E  手拭いを取る'), ('turnmap', 'E  裏返す'), ('wipe', 'E 長押し  縁を拭く'), ('quell3', 'E 長押し  鏡を鎮める'), ('readmap', 'E  地図を見る'), ('tie', 'E  手拭いを結ぶ'), ('untie', 'E  手拭いを解く')): make('key_hyakki_' + n, t, 52, .10)
for n, t in (('street', 'どこから回っても、寄らなくてもよい'), ('dance', '足もとに影が出る、静かな間に E。ずれても、輪はつづく'), ('pond', 'G で影を残し、少し離れて F。うまくいかなければ、縁へ戻って置き直せる'), ('apart2', '離れたら、F で縁へ戻る'), ('down', '影は、松のそばで待っている'), ('flipTop', 'F で、松のそばの鏡影と入れ替わる')): make('tip_hyakki_' + n, t, 52, .10, 600)
make('fin3', '第三章「百鬼夜行」　了', 120, .18, 700)
# 紅葉の帳面の、三十五の行。墨で書いた紙
if not ONLY or any(o in 'hyakki_note' for o in ONLY):
    f = ImageFont.truetype(FONT, 60); f.set_variation_by_axes([600]); im = Image.new('RGB', (640, 512), (236, 226, 200)); d = ImageDraw.Draw(im)
    for i in range(6): d.line([(64 + i * 100, 24), (64 + i * 100, 488)], fill=(196, 150, 130), width=2)
    [d.text((530, 60 + k * 50), c, font=f, fill=(40, 30, 32), anchor='mm') for k, c in enumerate('三十五　ほしがき')]
    [d.text((430, 250 + k * 66), c, font=f, fill=(52, 36, 44), anchor='mm') for k, c in enumerate('ひわ')]
    im.save(os.path.join(OUT, 'ui_hyakki_note.png')); print('hyakki_note', im.size)
    im = Image.new('RGB', (288, 640), (226, 206, 168)); d = ImageDraw.Draw(im)   # 金魚屋の札
    [d.text((190 - i * 96, 76 + i * 60 + k * 88), c, font=f.font_variant(size=72), fill=(40, 24, 24), anchor='mm') for i, t in enumerate(('龍のお方は', 'お断り')) for k, c in enumerate(t)]
    im.save(os.path.join(OUT, 'ui_hyakki_nodragon.png')); print('hyakki_nodragon', im.size)
