using System.Collections;
using System.Linq;
using UnityEngine;

// 第九幕〜第十二幕: 大蛇との再戦、水郷の復活、宴、鏡鎮め、旅立ち
public partial class SuikyoStory
{
    static readonly Vector3 Shore = new Vector3(66, 8, 90), Pond = new Vector3(96, 7.2f, 91), FallFoot = new Vector3(95, 7.5f, 99);
    static readonly Vector3 RopeFar = new Vector3(77.5f, 7.9f, 74.5f), RopeNear = new Vector3(69.5f, 7.95f, 81.5f);
    static readonly Vector3 Quay = new Vector3(4.0f, 3.2f, 13.9f), GreatAt = new Vector3(4.0f, 4.75f, 17.0f);

    // ---- 第九幕 一段目: 堰を外す ----
    IEnumerator Weir()
    {
        Goal = "rope";
        T("留め綱1").gameObject.SetActive(true); T("留め綱2").gameObject.SetActive(true); T("桶の山").gameObject.SetActive(true);
        orochi.Hunts = false;
        orochi.Neck = new Vector3(83.5f, 7.0f, 85.5f);
        orochi.Trail = new Vector3[0]; orochi.Keep = null; orochi.Roam = 3;
        yield return null;
        orochi.Appear(true);
        orochi.Hold(orochi.Neck + new Vector3(-1.5f, 3.6f, 0), Shore - orochi.Neck, true);
        orochi.Emerge();
        mio.Place(new Vector3(71.8f, 7.9f, 86.6f), orochi.Neck);
        yield return Film(3.2f, t => { Face(orochi.Neck); if (t > .2f && t - Time.deltaTime <= .2f) CombatSound.Play("growl", 1); Shoot(new Vector3(61.5f + t * .3f, 10.4f, 83.0f), new Vector3(84, 9, 90), 54); }, 4);
        yield return Talk("lair");
        // 澪が水の壁で牙を受けているあいだに、両端の綱を斬る
        mio.Rest = false; mio.Play("Guard", .2f);
        var wall = rain[0]; wall.SetActive(true);
        wall.transform.position = (mio.transform.position + orochi.Neck) / 2 + Vector3.up * .4f;
        wall.transform.rotation = Quaternion.LookRotation(Flat(orochi.Neck - mio.transform.position));
        story.Note("note_rope", 10);
        Side(Batter());
        bool one = false, two = false;
        var r1 = Bind("綱1", T("留め綱1"), Vector3.up * .5f, 1.0f); var r2 = Bind("綱2", T("留め綱2"), Vector3.up * .5f, 1.0f);
        r1.Cut = d => { if (one) return false; one = true; return true; };
        r2.Cut = d => { if (two) return false; if (!one) { CombatSound.Play("guard", .5f); story.Note("note_rope", 7); return true; } two = true; return true; };   // 手前は、向こうの綱が張っているあいだは固い
        var planks = T("足場"); var level = planks.localRotation;
        for (float t = 0; !one; t += Time.deltaTime) { if (t > 26) { t = 0; story.Note("note_rope", 8); } yield return null; }
        Snap("留め綱1");
        Goal = "rope2";
        // 足場が傾く。岸の鏡影へ戻れば、手前の綱にすぐ届く
        float tilt = 0;
        int before = chapter.Rescues;
        while (!two)
        {
            tilt += Time.deltaTime;
            planks.localRotation = level * Quaternion.Euler(0, 0, 15 * Mathf.SmoothStep(0, 1, tilt / 2.2f) + .8f * Mathf.Sin(tilt * 9) * Mathf.Clamp01(3 - tilt));
            bool on = OnWeir(P);
            if (on && tilt > 1.0f && tilt < 9) player.Motor.Nudge(new Vector3(-.62f, 0, -.78f) * (.35f * Time.deltaTime * tilt));
            if (on && tilt > 4.2f && !chapter.Rescuing) chapter.Fall(new Vector3(68.2f, 8.0f, 84.2f), 140);   // 戻りそこねたら水に落ち、岸へ引き上げられる
            yield return null;
        }
        Snap("留め綱2");
        wall.SetActive(false);
        Water.Limit = Halted;
        yield return Film(4.6f, t =>
        {
            if (t > .3f && !Water.Flooded && Water.Clock <= 0) { Water.Begin(0); CombatSound.Play("break", 1); player.View.Shake(.3f); }
            planks.localRotation = level * Quaternion.Euler(0, 0, 15 + 50 * Mathf.Clamp01(t - .3f)); planks.localPosition = Vector3.down * (3.2f * Mathf.Clamp01((t - .5f) / 1.6f));
            if (t < 2.4f) Shoot(chapter.shotAt[0], chapter.shotLook[0], 50); else Shoot(chapter.shotAt[1], chapter.shotLook[1], 50);
        });
        planks.gameObject.SetActive(false); planks.localPosition = Vector3.zero; planks.localRotation = level;
        Water.Begin(Halted);
        Mirror.Clear(false);
        chapter.Move(Actor.Snap(new Vector3(67.6f, 8, 87.4f)), 90);
        mio.Place(new Vector3(70.4f, 8, 88.4f), P);
        yield return Talk("freed");
        yield return Dragon();
    }
    static bool OnWeir(Vector3 p) { Vector3 a = Flat(RopeNear), d = Flat(RopeFar) - a; float u = Vector3.Dot(Flat(p) - a, d.normalized); return u > 2.0f && Vector3.Distance(Flat(p), a + d.normalized * u) < 3; }
    void Snap(string rope) { T(rope).gameObject.SetActive(false); var c = T("ころがる綱"); CombatSound.Play("garden_wood", 1); CombatSound.Play("whine", .5f); CombatFx.Sparks(T(rope).position + Vector3.up * .6f, Vector3.up, 30, 1); player.View.Shake(.14f); c.gameObject.SetActive(true); c.position = T(rope).position; }

    // 大蛇の牙を、水の壁が受け続ける
    IEnumerator Batter()
    {
        var wall = rain[0].transform;
        while (Now == Maku.Weir && rain[0].activeSelf)
        {
            var hit = wall.position + Vector3.up * 1.5f; var rest = orochi.Neck + new Vector3(.5f, 3.8f, 0);
            var way = (hit - rest).normalized;
            orochi.Hold(rest, way); orochi.Jaw(.2f);
            yield return Pause(1.7f);
            orochi.Jaw(1);
            orochi.Hold(hit - way * 1.4f, way);
            yield return Pause(.45f);
            if (!rain[0].activeSelf) yield break;
            CombatFx.Flash(hit, 2); SakuraWorld.Ripple(wall.position, 2.5f); CombatSound.Play("splash", .6f);
            yield return Pause(.7f);
        }
    }

    DragonRig Swimmer => (DragonRig)ryu.rig;

    // 澪が龍になり、滝を駆け上がって、大蛇を淵の中央へ引きずり出す
    IEnumerator Dragon()
    {
        var from = mio.transform.position + Vector3.up;
        bool up = false;
        float len = 20;
        // 岸 → 水面 → 滝を上る → 反り返って、大蛇の首へ
        Vector3[] k = { from, new Vector3(80, 8.0f, 92), new Vector3(90, 8.2f, 97), new Vector3(95, 12, 100.5f), new Vector3(95.5f, 22, 101), new Vector3(94, 25, 95), new Vector3(90, 16, 90), new Vector3(86, 9.4f, 88) };
        var line = new Vector3[8];
        Vector3 Path(float s)
        {
            s = Mathf.Clamp(s, 0, k.Length - 1.001f); int i = (int)s; float t = s - i;
            Vector3 a = k[Mathf.Max(0, i - 1)], b = k[i], c = k[i + 1], d = k[Mathf.Min(k.Length - 1, i + 2)];
            return .5f * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t * t * t);
        }
        yield return Film(6.6f, t =>
        {
            Face(Pond);
            if (t < .8f) { if (Time.frameCount % 4 == 0) SakuraWorld.Ripple(from - Vector3.up, 1.5f + t); Shoot(from + new Vector3(-3.0f, .8f, -2.6f), from + Vector3.up * .3f, 42); return; }
            if (!up) { up = true; mio.Show(false); ryu.Shown = true; CombatFx.Flash(from, 4); CombatFx.Petals(from, Vector3.up, 60, 6); CombatSound.Play("mirror", 1); CombatSound.Play("burst", .8f); player.View.Shake(.2f); player.View.Cut(); }
            float s = Mathf.Lerp(0, 7, Mathf.Pow((t - .8f) / 5.0f, 1.15f));
            for (int i = 0; i < 8; i++) line[i] = s * 9 - i * 2.9f > 0 ? Path(s - i * 2.9f / 9) : from + new Vector3(-.65f, -.75f, 0) * (.4f + i * 2.9f - s * 9);   // まだ出ていない所は、地面の下から斜めに続く
            if (t > .8f && t - Time.deltaTime <= .8f || t > 4.9f && t - Time.deltaTime <= 4.9f) Swimmer.Dash();   // 飛び出す所と、組みつく所
            ryu.Lay(line, Path(s + .12f) - Path(Mathf.Max(0, s - .02f)) + Vector3.forward * .001f);
            if (t < 2.2f) Shoot(new Vector3(62.5f, 10.8f, 80.5f), Vector3.Lerp(new Vector3(80, 9, 91), new Vector3(92, 11, 98), (t - .8f) / 1.4f), 58);
            else Shoot(new Vector3(68.5f, 10.6f, 91.5f), Vector3.Lerp(new Vector3(88, 10, 92), ryu.Head.position, .62f), 64);
            if (t > 5.6f) { orochi.Hold(orochi.Neck + new Vector3(3, 1.4f, 2), new Vector3(1, .4f, .6f)); orochi.Jaw(1); if (t - Time.deltaTime <= 5.6f) { CombatSound.Play("growl", 1); player.View.Shake(.3f); CombatFx.Slam(orochi.Neck, Vector3.right); } }
        }, 4);
        mio.Show(false);
        ryu.Shown = true;
    }

    // 水の中で、龍の爪が石を押さえている姿。離したときは、体ごと下がる
    IEnumerator Pin()
    {
        float grip = 0;
        var held = Vector3.zero;
        var way = new Vector3[7];
        while (Now == Maku.Heart && ryu.Shown)
        {
            grip = Mathf.MoveTowards(grip, pressed ? 1 : 0, Time.deltaTime);
            float t = Time.time;
            // とぐろの淵の側へ、爪をかけて組みついている。とぐろが滑れば、いっしょに引かれる
            held = held == Vector3.zero ? orochi.Seat : Vector3.Lerp(held, orochi.Seat, 1 - Mathf.Exp(-7 * Time.deltaTime));
            var n = held;
            var head = n + Vector3.Lerp(new Vector3(6.2f, -.5f, 3.4f), new Vector3(2.45f, 1.15f, 1.35f), Mathf.SmoothStep(0, 1, grip)) + Vector3.up * (.10f * Mathf.Sin(t * 1.3f));
            way[0] = head; way[1] = head + new Vector3(2.4f, .6f, 1.6f); way[2] = head + new Vector3(5, -1.2f, 2.0f); way[3] = head + new Vector3(8, .4f + .5f * Mathf.Sin(t), .4f);
            way[4] = head + new Vector3(11, -1.4f, -2.6f); way[5] = head + new Vector3(13, .2f + .5f * Mathf.Sin(t + 1), -6); way[6] = head + new Vector3(15, -2.6f, -9);
            ryu.Lay(way, n + Vector3.up * .7f - head);
            // 両の前足で、とぐろの縁をつかむ
            var to = Flat(head - n).normalized; var edge = n + to * 2.45f + Vector3.up * .5f; var wide = Vector3.Cross(Vector3.up, to) * .75f;
            Swimmer.Grip(edge + wide, edge - wide, Mathf.SmoothStep(0, 1, grip));
            yield return null;
        }
    }

    // ---- 二段目: 二つの心臓 ----
    bool pressed;
    public int Chances { get; private set; }
    IEnumerator Heart()
    {
        Goal = "heart";
        mio.Show(false);
        orochi.Hunts = true;
        orochi.Neck = new Vector3(80.0f, 7.0f, 90.0f);
        ryu.Shown = true;
        pressed = true;
        orochi.Trail = new Vector3[0]; orochi.Keep = null; orochi.Roam = 3.5f;
        Side(Pin());
        yield return null;
        orochi.Appear(true);
        orochi.Heal();
        yield return Talk("heart");
        bool cut = false, read = false;
        float slip = 0;
        // 押さえられた石は、もう塞がらない。一太刀目でひびが残り、二太刀目で割れる
        int cuts = 0;
        IEnumerator Mend() { yield return Pause(.7f); orochi.Heal(); orochi.Scarred = true; }
        void Cut_() { if (!pressed) { orochi.Heal(); return; } if (++cuts >= 2) cut = true; else { CombatSound.Play("crack", .9f); Side(Mend()); } }
        void Aim() { Chances++; if (!read) { read = true; story.Forget("note_read"); story.Note("note_read", 3); } }
        void Swept() { }
        void Miss() { pressed = false; slip = 4.5f; story.Note("note_hold", 6); CombatSound.Play("growl", .8f); }
        orochi.GemCut += Cut_; orochi.Aimed += Aim; orochi.Swept += Swept; orochi.Missed += Miss;
        unhook = () => { orochi.GemCut -= Cut_; orochi.Aimed -= Aim; orochi.Swept -= Swept; orochi.Missed -= Miss; };
        player.Combat.Foe = orochi;
        player.Combat.PrepareFight();
        player.Combat.Draw();
        orochi.Begin();
        player.Combat.LockOn();
        story.Note("note_last", 9);
        float quiet = 0;
        while (!cut)
        {
            quiet += Time.deltaTime;
            if (slip > 0 && (slip -= Time.deltaTime) <= 0) { pressed = true; CombatSound.Play("mirror", .7f); SakuraWorld.Ripple(orochi.waterGem.position, 3); }
            if (quiet > 22 && slip <= 0 && orochi.Now == Orochi.Act.Watch) { quiet = 0; story.Note("note_last", 8); }
            yield return null;
        }
        Unhook();
        Beat = "決着";
        orochi.Halt();
        CombatTime.Slow(.8f, .2f);
        // 水上と水中、二つの赤い光が同時に消える
        var gem = orochi.gem.position;
        var head = orochi.body.Head.position; var dir = orochi.body.Head.forward;
        bool gone = false;
        var surface = orochi.Neck;
        surface.y = Water.pond.position.y;
        var last = surface + new Vector3(-2.7f, 1.65f, -1.8f);
        var facing = new Vector3(-.78f, .04f, -.62f).normalized;
        bool sank = false;
        yield return Film(6.4f, t =>
        {
            orochi.Jaw(t < 1.4f ? 1 : .08f);
            float dive = Mathf.SmoothStep(0, 1, (t - 4.35f) / 1.75f);
            var peak = head + Vector3.up * Mathf.Min(t, 1.2f) * 2.2f;
            var rest = Vector3.Lerp(peak, last, Mathf.SmoothStep(0, 1, (t - 1.55f) / 1.35f));
            orochi.Hold(rest - Vector3.up * (6.8f * dive),
                Vector3.Slerp(dir + Vector3.up * .8f, facing, Mathf.SmoothStep(0, 1, (t - 1.55f) / 1.35f)) + Vector3.down * dive);
            if (t > .9f && !gone) { gone = true; CombatFx.Flash(gem, 5); CombatFx.Petals(gem, Vector3.up, 120, 7); CombatSound.Play("crack", 1); CombatSound.Play("break", 1); orochi.Shatter(); player.View.Shake(.3f); }
            if (t >= 2.95f && t < 4.85f)
            {
                if (!glimpse) { player.View.Cut(); BeginGlimpse(); }
                float light = Mathf.SmoothStep(0, 1, (t - 3.26f) / .32f) * Mathf.SmoothStep(1, 0, (t - 4.12f) / .38f);
                glimpse.transform.localScale = Vector3.one * light;
                var image = last - Vector3.up * 3.7f;
                Shoot(surface + new Vector3(-3.4f, 3.65f, -8.1f), image, 36);
            }
            else
            {
                if (glimpse) { player.View.Cut(); EndGlimpse(); }
                if (t < 1.6f) Shoot(P + new Vector3(-2.2f, 1.7f, -2.6f), Vector3.Lerp(P + Vector3.up * 1.2f, orochi.body.Head.position, .7f), 50);
                else Shoot(new Vector3(66, 10, 84), new Vector3(80, 7.8f, 90), 52);
            }
            if (t >= 4.12f && !sank) { sank = true; CombatSound.Play("sink", 1); SakuraWorld.Ripple(surface + new Vector3(-3, 0, -3.9f), 5); }
        }, 4);
        orochi.Appear(false);
        Mirror.Clear(false);
        player.Combat.Sheathe(true);
        CombatHud.Say(CombatHud.Word.Win);
        player.Combat.Health.Restore();
    }

    // 淵と湖の水位は違う。短い寄りの間だけ、淵を反射面にする。
    GameObject glimpse;
    Mesh twigs;
    Material amber;
    Renderer pool;
    MaterialPropertyBlock former;
    int cadence;
    float formerHeight;
    void BeginGlimpse()
    {
        var mirror = Water.reflection;
        formerHeight = mirror.height;
        cadence = mirror.every;
        mirror.every = 1;
        Water.ReflectPond = true;
        mirror.height = Water.pond.position.y;
        pool = Water.pond.GetComponent<Renderer>();
        former = new MaterialPropertyBlock();
        pool.GetPropertyBlock(former);
        var block = new MaterialPropertyBlock();
        pool.GetPropertyBlock(block);
        block.SetFloat("_Own", 0);
        block.SetFloat("_Wave", .045f);
        block.SetFloat("_Refl", 7);
        pool.SetPropertyBlock(block);

        // 本体と影には出さず、頭の動きに沿って映す。
        glimpse = new GameObject("水面の一瞬") { layer = Layers.MirrorOnly };
        glimpse.transform.SetParent(orochi.body.Head, false);
        glimpse.transform.localPosition = new Vector3(0, .36f, -.34f);
        twigs = Branches();
        glimpse.AddComponent<MeshFilter>().sharedMesh = twigs;
        var r = glimpse.AddComponent<MeshRenderer>();
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        amber = new Material(orochi.body.rig.skin.sharedMaterial);
        amber.SetTexture("_MainTex", Texture2D.whiteTexture);
        amber.SetColor("_Tint", new Color(1.55f, .94f, .38f));
        amber.SetFloat("_Emit", .52f);
        r.sharedMaterial = amber;
    }

    static Mesh Branches()
    {
        var v = new System.Collections.Generic.List<Vector3>();
        var tris = new System.Collections.Generic.List<int>();
        void Stem(Vector3 a, Vector3 b, float r, float end)
        {
            var axis = (b-a).normalized;
            var side = Vector3.Cross(axis, Vector3.right).normalized;
            var up = Vector3.Cross(axis, side);
            int start = v.Count;
            for (int i = 0; i < 8; i++)
            {
                float t = i * Mathf.PI / 4;
                var d = side * Mathf.Cos(t) + up * Mathf.Sin(t);
                v.Add(a + d * r); v.Add(b + d * end);
                int j = start + i*2, k = start + (i+1)%8*2;
                tris.AddRange(new[] { j, k, j+1, j+1, k, k+1 });
            }
        }
        for (int sign = -1; sign <= 1; sign += 2)
        {
            Vector3 Point(float x, float y, float z) => new Vector3(sign*x, y, z);
            var a = Point(.29f,-.15f,0); var b = Point(.56f,.46f,-.24f); var c = Point(.85f,.84f,-.65f);
            Stem(a,b,.126f,.082f); Stem(b,c,.082f,.054f);
            Stem(c,Point(.95f,1.36f,-.87f),.054f,.003f);
            Stem(b,Point(.64f,.91f,.01f),.068f,.002f);
            Stem(c,Point(1.17f,1.03f,-1.08f),.043f,.002f);
        }
        var mesh = new Mesh();
        mesh.SetVertices(v); mesh.SetTriangles(tris,0); mesh.RecalculateNormals();
        return mesh;
    }

    void OnDisable() { Unhook(); EndGlimpse(); }
    void EndGlimpse()
    {
        if (!glimpse) return;
        glimpse.SetActive(false);
        if (pool) pool.SetPropertyBlock(former.isEmpty ? null : former);
        if (chapter && chapter.water)
        {
            Water.ReflectPond = false;
            if (Water.reflection) { Water.reflection.height = formerHeight; Water.reflection.every = cadence; }
        }
        Destroy(glimpse); Destroy(twigs); Destroy(amber);
        glimpse = null;
    }

    // ---- 第十幕 水の都 ----
    IEnumerator Flood()
    {
        Goal = null;
        orochi.Appear(false);
        var at = P;
        if (ryu.Shown)
            yield return Film(1.6f, t => { var h = ryu.Head.position; ryu.Shown = t < .7f; if (t >= .7f && t - Time.deltaTime < .7f) { CombatFx.Flash(h, 4); CombatFx.Petals(h, Vector3.left, 80, 6); CombatSound.Play("mirror", .8f); } Shoot(at + new Vector3(-3, 1.8f, -2), new Vector3(82, 8.5f, 91), 48); }, 4);
        ryu.Shown = false;
        mio.Place(P + new Vector3(1.25f, 0, .35f), P);
        mio.Idle(0); mio.Rest = true;
        yield return Talk("won");
        // 頭をくしゃくしゃと撫でる
        yield return Film(1.8f, t => { if (t < .1f) mio.Play(PlayerAnimation.Reach, .2f); mio.Walk(P + Flat(mio.transform.position - P).normalized * .72f, P, 1); var m = P + Vector3.up * 1.3f; Shoot(m + player.transform.right * 2.0f + player.transform.forward * .4f, m, 38); }, 1);
        mio.Idle();
        // 残りの水が、淵から里まで巡る
        Water.Limit = 99;
        yield return Until(() => Water.Flooded);
        People(Now);
        Goal = "home2";
        mio.gap = 1.8f;
        mio.Follow();
        Siblings(Mill, MillFront);
        T("椀1").gameObject.SetActive(true); T("椀2").gameObject.SetActive(true);
        Bowls(0, 0);
        nagi.Mood = 1; shizuku.Mood = .4f;
        yield return Reach(Mill, 5.2f);
        mio.Place(P + Flat(P - Mill).normalized * .4f + new Vector3(-1.2f, 0, -.9f), Wheel);
        yield return Film(3.4f, t => { Face(Wheel); if (t < 1.8f) Shoot(new Vector3(-104.5f, 7.6f, 12.4f), Wheel + Vector3.up * .5f, 50); else { nagi.Wave = false; Shoot(Mill + new Vector3(-3.6f, 1.5f, 1.4f), Mill + Vector3.up * .6f, 40); } });
        yield return Talk("cups");
        // 二人の椀が一緒に傾く
        yield return Film(3.6f, t =>
        {
            float k = Mathf.SmoothStep(0, 1, (t - .4f) / .9f) * Mathf.SmoothStep(1, 0, (t - 2.8f) / .6f);
            nagi.Drink = shizuku.Drink = k; Bowls(k, k); shizuku.Mood = 1;
            nagi.Gaze = shizuku.Gaze = null;
            Shoot(Mill + new Vector3(-3.0f, 1.0f, 1.2f), Mill + Vector3.up * .74f, 38);
        }, 1);
        nagi.Drink = shizuku.Drink = 0; Bowls(0, 0);
        // 澪は水車の方を向いたまま、目元を袖で拭う
        yield return Film(2.8f, t =>
        {
            if (t < .1f) { mio.Place(P + new Vector3(-1.4f, 0, .5f), Wheel); mio.Play(PlayerAnimation.Reach, .3f, .6f); }
            Face(t < 1 ? Mill : mio.transform.position);
            var s = Vector3.Cross(Vector3.up, mio.Forward);
            Shoot(mio.Eye - mio.Forward * 1.5f + s * 1.1f, mio.Eye + mio.Forward * 1.2f - Vector3.up * .05f, 40);
        });
        mio.Idle();
        yield return Turn(Maku.Feast);
    }
    void Bowls(float a, float b)
    {
        void Hold(Transform bowl, RigActor who, float k) => bowl.SetPositionAndRotation(who.transform.position + who.Forward * Mathf.Lerp(.36f, .27f, k) + Vector3.up * (who.eye * Mathf.Lerp(.68f, .84f, k)), who.transform.rotation * Quaternion.Euler(-46 * k, 0, 0));
        Hold(T("椀1"), nagi, a); Hold(T("椀2"), shizuku, b);
    }

    // ---- 宴の夜 ----
    IEnumerator Feast()
    {
        Goal = "party";
        T("椀1").gameObject.SetActive(false); T("椀2").gameObject.SetActive(false);
        T("炉").gameObject.SetActive(true); T("炉").position = Actor.Snap(Mill + new Vector3(-.7f, 0, .9f));
        var f = T("炉").position;
        shizuku.Place(f + new Vector3(.95f, 0, -.2f), f + new Vector3(.2f, 0, -1.8f)); nagi.Place(f + new Vector3(1.1f, 0, .7f), f);
        mio.Place(f + new Vector3(-.2f, 0, 1.45f), f);
        nagi.Mood = shizuku.Mood = 1;
        atori.Perch(Actor.Snap(f + new Vector3(.25f, 0, -.75f)) + Vector3.up * .02f, shizuku.transform.position);
        yield return Until(() => Far(P, f) > 5);
        yield return Reach(f, 3.6f);
        yield return Talk("skewer");
        // 水車の音の中、シズクはナギの膝で眠っている
        yield return Film(4.4f, t =>
        {
            if (t < .1f) { nagi.Place(f + new Vector3(1.15f, 0, .50f), f + new Vector3(0, 0, -.4f)); shizuku.Place(f + new Vector3(1.18f, 0, -.05f), f + new Vector3(0, 0, -1)); atori.Perch(Actor.Snap(f + new Vector3(.8f, 0, -1.2f)) + Vector3.up * .02f, shizuku.transform.position); }
            shizuku.Asleep = true;
            shizuku.transform.rotation = Quaternion.LookRotation(Flat(f + new Vector3(0, 0, -1) - shizuku.transform.position)) * Quaternion.Euler(0, 0, 16);
            nagi.Gaze = shizuku.Eye;
            Shoot(f + new Vector3(-.9f - t * .06f, 1.1f, -1.95f), f + new Vector3(1.0f, .50f, .2f), 40);
        }, 1);
        atori.Follow();
        yield return Turn(Maku.Calm);
    }

    // ---- 第十一幕 鏡鎮め ----
    public float Calmed { get; private set; }
    IEnumerator Calm()
    {
        Goal = "boat";
        nagi.Place(new Vector3(-79.0f, 3.1f, 29.9f), new Vector3(-72, 3, 29)); shizuku.Place(new Vector3(-79.6f, 3.1f, 28.2f), new Vector3(-72, 3, 29));
        nagi.Mood = shizuku.Mood = 1; nagi.Wave = shizuku.Wave = true;
        mio.Place(new Vector3(-82.4f, 3.5f, 28.2f), new Vector3(-72, 3, 29));
        var great = T("大鏡"); great.gameObject.SetActive(true); great.position = GreatAt; great.rotation = Quaternion.identity;
        T("逆さの社").gameObject.SetActive(true);
        yield return Reach(Quay, 2.6f);
        yield return Talk("wish");
        var stand = Actor.Snap(Quay);
        chapter.Move(stand, 0);
        // 稲穂の縫い目を、指でなぞる
        var charm = T("お守り"); charm.gameObject.SetActive(true);
        yield return Film(3.0f, t =>
        {
            Face(GreatAt);
            if (t < .1f) player.Anim.Play(PlayerAnimation.Reach, .3f);
            var f = player.transform.forward;
            var palm = player.Anim.animator.GetBoneTransform(HumanBodyBones.RightHand).position;
            var c = Vector3.Lerp(P + Vector3.up * 1.0f + f * .3f, palm + f * .10f - Vector3.up * .02f, Mathf.Clamp01(t * 4));   // 差し出した手に提げる
            charm.SetPositionAndRotation(c, Quaternion.LookRotation(player.transform.forward) * Quaternion.Euler(-14, 6 * Mathf.Sin(t * 2), 0));
            var look = P + Vector3.up * 1.22f + f * .3f; Shoot(look + f * .95f + Vector3.Cross(Vector3.up, f) * .42f + Vector3.up * .12f, look, 36);   // 前から。袖に隠れない
        }, 1);
        player.Anim.Play(PlayerAnimation.Locomotion, .2f);
        charm.gameObject.SetActive(false);
        Goal = "quell";
        Calmed = 0;
        while (Calmed < 1)
        {
            // 第一章と同じ: E を押し続けているあいだだけ進む。離すと、少しずつ戻る
            bool hold = player.Controls.Holding && Far(P, Quay) < 2.6f;
            player.Controls.Rooted = hold;
            if (hold && player.State != PlayerAnimation.Reach) { player.CancelAction(); Face(GreatAt); player.Anim.Play(PlayerAnimation.Reach, .25f); CombatSound.Play("gather", .6f); }
            if (!hold && player.State == PlayerAnimation.Reach) player.Anim.Play(PlayerAnimation.Locomotion, .25f);
            Calmed = Mathf.MoveTowards(Calmed, hold ? 1 : 0, Time.deltaTime / (hold ? 3.2f : 1.2f));
            Asking = Far(P, Quay) < 6;
            hud.PromptFill = Calmed;
            if (hold) player.View.Stage(P + new Vector3(1.5f - Calmed * .3f, 1.45f, -2.7f + Calmed * .5f), GreatAt - Vector3.up * .3f, 50, 3);
            yield return null;
        }
        Asking = false;
        player.Controls.Rooted = false;
        hud.PromptFill = 0;
        player.Anim.Play(PlayerAnimation.Locomotion, .5f);
        great.gameObject.SetActive(false);
        CombatSound.Play("crack", .9f); CombatSound.Play("mirror", .8f);
        CombatFx.Flash(GreatAt, 5);
        var start = shards.Select((_, i) => { float a = i * 2.4f, r = 1.6f * Mathf.Sqrt((i + .5f) / shards.Length); return GreatAt + new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0); }).ToArray();
        var image = Mirror.images[0]; Mirror.Clear(true);
        // 破片は、つぐみの胸へ。湖面から社だけが消え、対岸の水車は回り続ける
        yield return Film(7.6f, t =>
        {
            var heart = P + Vector3.up * 1.15f;
            for (int i = 0; i < shards.Length; i++)
            {
                float u = Mathf.Clamp01((t - .35f - i * .022f) / 1.1f), k = u * u * (3 - 2 * u);
                shards[i].gameObject.SetActive(u < 1);
                shards[i].position = Vector3.Lerp(start[i] + ((start[i] - GreatAt) * .5f + Vector3.back * .4f) * Mathf.Min(1, t * 3), heart, k) + Vector3.up * (Mathf.Sin(k * Mathf.PI) * .5f);
                shards[i].Rotate(new Vector3(130, 210, 90) * Time.deltaTime);
                shards[i].localScale = Vector3.one * Mathf.Clamp01((1 - u) * 6);
                if (u >= 1 && t < 3 && t - Time.deltaTime < .35f + i * .022f + 1.1f) CombatFx.Mote(heart);
            }
            if (t < 2.4f) Shoot(P + new Vector3(1.9f, 1.5f, -2.3f), P + new Vector3(-.1f, 1.15f, .8f), 50);
            else if (t < 5.4f) { var from = new Vector3(34, 9, 16); Shoot(from, new Vector3(-22, -1, 26), 34); T("逆さの社").gameObject.SetActive(t < 3.9f); if (t >= 3.9f && t - Time.deltaTime < 3.9f) { SakuraWorld.Ripple(new Vector3(-10, 0, 24), 5); CombatSound.Play("petal_drop", .8f); } }
            else Shoot(new Vector3(-84, 7.6f, 14), Wheel + Vector3.up * .4f, 46);
        }, 1);
        foreach (var s in shards) s.gameObject.SetActive(false);
        T("逆さの社").gameObject.SetActive(false);
        // お守りをしまう。足もとの鏡影は、ほんの一拍だけ長い
        yield return Film(3.4f, t =>
        {
            if (!image.Alive) { image.Appear(stand + new Vector3(0, .02f, 1.0f), Quaternion.Euler(0, 180, 0), null, null, Mirror, Mirror.Solid); image.animator.Play(PlayerAnimation.Reach, 0, 0); player.Anim.Play(PlayerAnimation.Reach, .05f); }
            if (t > 1.1f && t - Time.deltaTime <= 1.1f) player.Anim.Play(PlayerAnimation.Locomotion, .3f);
            if (t > 2.0f && t - Time.deltaTime <= 2.0f) image.animator.CrossFadeInFixedTime(PlayerAnimation.Locomotion, .25f, 0, 0);
            Face(stand + Vector3.forward * 5);
            Shoot(stand + new Vector3(2.7f, 1.25f, .4f), stand + new Vector3(0, .95f, .5f), 40);
        }, 0);
        Mirror.Clear(true);
        if (player.Anim.Posed) player.Anim.Play(PlayerAnimation.Locomotion, .1f);
        yield return Turn(Maku.Depart);
    }
    /// <summary>鏡を鎮める案内を出すか</summary>
    public bool Asking { get; private set; }
    public Vector3 AskAt => GreatAt - Vector3.up * .25f;

    // ---- 第十二幕 旅立ち ----
    IEnumerator Depart()
    {
        Goal = null;
        T("逆さの社").gameObject.SetActive(false); T("大鏡").gameObject.SetActive(false);
        var hill = Actor.Snap(chapter.Find("hill").at);
        var pack = T("旅の荷"); pack.gameObject.SetActive(true);
        nagi.Place(new Vector3(-73.4f, 3.1f, 29.6f), new Vector3(-40, 3, 0)); shizuku.Place(new Vector3(-73.6f, 3.1f, 28.5f), new Vector3(-40, 3, 0));
        nagi.Wave = shizuku.Wave = true; nagi.Mood = shizuku.Mood = 1;
        chapter.Move(hill, 0);
        mio.Place(hill + new Vector3(1.6f, 0, .5f), new Vector3(0, 0, 14)); mio.Rest = true;
        var boat = T("行く舟"); boat.gameObject.SetActive(true);
        void Load() => pack.SetPositionAndRotation(mio.transform.position - mio.Forward * .30f + Vector3.up * 1.0f, mio.transform.rotation);
        // 到着したときと同じ構図で、水の戻った水郷を見る
        yield return Film(8.6f, t =>
        {
            Load();
            boat.position = new Vector3(Mathf.Lerp(-52, -14, t / 8.6f), Water.Lake, Mathf.Lerp(24, 10, t / 8.6f)); boat.rotation = Quaternion.LookRotation(new Vector3(38, 0, -14));
            if (t < 2.4f) Shoot(new Vector3(-68.6f, 4.4f, 27.2f), new Vector3(-73.6f, 3.7f, 29.1f), 40);
            else
            {
                Face(new Vector3(0, 0, 14)); float u = t - 2.4f;
                if (u < 2.2f) Shoot(hill + new Vector3(-1.4f, 1.9f + u * .1f, -4.2f), new Vector3(-60, -2, 14), 50);
                else if (u < 4.0f) Shoot(hill + new Vector3(-1.4f + (u - 2.2f), 2.4f, -3.2f), new Vector3(-16, -6, 24), 34);
                else Shoot(hill + new Vector3(0, 2.6f + (u - 4.0f) * .12f, -3.6f), new Vector3(30, -3, 60), 56);
            }
        }, 4);
        Side(Carry());
        IEnumerator Carry() { while (mio.Shown) { yield return new WaitForEndOfFrame(); Load(); } }
        yield return Talk("depart");
        // 澪が先に坂を下り、つぐみが歩幅を広げてついていく。二人分の足音と、小さな鈴の音
        Vector3 go = Actor.Snap(new Vector3(-4.6f, 15.6f, -88)), me = P;
        mio.Walk(go + new Vector3(.8f, 0, 0), null, 1.7f);
        float beat = 0;
        Filming = true;
        yield return Film(6.4f, t =>
        {
            float u = Mathf.Max(0, t - .8f);
            var way = Flat(go - me).normalized;
            if (u > 0) player.Controls.March(way);
            beat += Time.deltaTime;
            if (beat > .46f) { beat = 0; CombatSound.Play("step_soil", .5f); }
            if (t > 3 && t - Time.deltaTime <= 3 || t > 5 && t - Time.deltaTime <= 5) atori.Ring(.5f);
            Shoot(me - way * 3.2f + new Vector3(-1.2f, 1.7f, 0), me + way * (3 + u) + Vector3.up * 1.0f, 46);
            hud.Fade = Mathf.Clamp01((t - 4.4f) / 1.8f);
        }, 1);
        Filming = true; hud.Fade = 1;
        nagi.Wave = shizuku.Wave = false;
        CombatHud.Say(CombatHud.Word.SuikyoFin);
        CombatSound.Play("bell", .5f);
        yield return Pause(4.5f);
        chapter.Move(hill, 0);
        mio.Place(hill + new Vector3(1.6f, 0, .5f), new Vector3(0, 0, 14)); boat.gameObject.SetActive(false);
        mio.Follow();
        for (float t = 1; t > 0; t -= Time.deltaTime) { player.Controls.Mute(-1); hud.Fade = t; yield return null; }
        hud.Fade = 0;
        Filming = false;
    }
}
