using UnityEngine;

/// <summary>剣戟のエフェクト: 火花、花びら、水しぶき、光、狐火の火の粉。部品は SceneBuilder が作って渡す</summary>
public class CombatFx : MonoBehaviour
{
    public ParticleSystem spark, petal, drop, glow, ember;
    static CombatFx I;
    float wake;

    void Awake() => I = this;
    void OnDestroy() { if (I == this) I = null; }

    // 時間を止めている間は、粒も止める。見切りのあいだは花びらを漂わせる
    void Update()
    {
        Speed(spark, CombatTime.Player);
        Speed(petal, CombatTime.World);
        Speed(drop, CombatTime.World);
        Speed(ember, CombatTime.World);
    }
    static void Speed(ParticleSystem p, float s)
    {
        var m = p.main;
        if (m.simulationSpeed != s) m.simulationSpeed = s;
    }

    static void Emit(ParticleSystem p, Vector3 at, Vector3 v, float size, float life, Color c)
    {
        p.Emit(new ParticleSystem.EmitParams { position = at, velocity = v, startSize = size, startLifetime = life, startColor = c }, 1);
    }
    static Color Warm => Color.Lerp(new Color(1, .45f, .12f), new Color(1, .95f, .75f), Random.value);

    /// <summary>刃と刃が当たった火花</summary>
    public static void Sparks(Vector3 at, Vector3 dir, int n, float power)
    {
        if (!I) return;
        dir = dir.normalized;
        for (int i = 0; i < n; i++) Emit(I.spark, at, (dir * .7f + Random.insideUnitSphere * 1.1f + Vector3.up * .35f) * Random.Range(2.5f, 9f) * power, Random.Range(.02f, .05f) * (.7f + power * .3f), Random.Range(.16f, .5f), Warm);
        Emit(I.glow, at, Vector3.zero, 1.1f * power, .10f, new Color(1, .8f, .5f));
    }

    /// <summary>斬りつけたところに走る光と、飛び散る粒</summary>
    public static void Hit(Vector3 at, Vector3 dir, bool strong)
    {
        if (!I) return;
        dir = dir.normalized;
        for (int i = 0; i < (strong ? 34 : 16); i++) Emit(I.spark, at, (dir * 1.2f + Random.insideUnitSphere * .9f) * Random.Range(3f, strong ? 13f : 8f), Random.Range(.025f, .06f), Random.Range(.12f, .34f), Color.Lerp(new Color(1, .5f, .7f), Color.white, Random.value));
        Emit(I.glow, at, Vector3.zero, strong ? 2.6f : 1.4f, strong ? .16f : .11f, new Color(1, .7f, .85f));
        Petals(at, dir, strong ? 26 : 8, strong ? 5 : 3.2f);
    }

    /// <summary>鏡影が斬りつけたところ。本体より控えめな、水の色</summary>
    public static void MirrorHit(Vector3 at, Vector3 dir)
    {
        if (!I) return;
        for (int i = 0; i < 14; i++) Emit(I.spark, at, (dir.normalized + Random.insideUnitSphere) * Random.Range(3f, 8f), Random.Range(.02f, .05f), Random.Range(.12f, .32f), Color.Lerp(new Color(.3f, .8f, 1), Color.white, Random.value));
        Emit(I.glow, at, Vector3.zero, 1.2f, .11f, new Color(.5f, .85f, 1));
        Petals(at, dir, 5, 3);
    }

    public static void Petals(Vector3 at, Vector3 dir, int n, float speed)
    {
        if (!I) return;
        for (int i = 0; i < n; i++)
            I.petal.Emit(new ParticleSystem.EmitParams { position = at + Random.insideUnitSphere * .3f, velocity = (dir.normalized * .6f + Random.insideUnitSphere) * (speed * Random.Range(.4f, 1.2f)) + Vector3.up * speed * .2f, startSize = Random.Range(.06f, .12f), startLifetime = Random.Range(.9f, 2.2f), rotation3D = Random.insideUnitSphere * 180, angularVelocity3D = Random.insideUnitSphere * 420 }, 1);
    }

    public static void Flash(Vector3 at, float size)
    {
        if (!I) return;
        Emit(I.glow, at, Vector3.zero, size, .22f, new Color(1, .78f, .92f));
        Emit(I.glow, at, Vector3.zero, size * .4f, .16f, Color.white);
    }

    /// <summary>攻撃の予兆。白は弾ける、赤は防げない</summary>
    public static void Glint(Vector3 at, bool danger)
    {
        if (!I) return;
        Emit(I.glow, at, Vector3.zero, danger ? 3.4f : 1.5f, danger ? .55f : .22f, danger ? new Color(1, .08f, .06f) : new Color(.8f, .9f, 1));
    }

    static void Water(Vector3 at, Vector3 dir, int n, float speed, float spread)
    {
        if (!I || at.y > .4f) return;
        at.y = .04f;
        for (int i = 0; i < n; i++)
        {
            var side = Random.insideUnitCircle * spread;
            Emit(I.drop, at + new Vector3(side.x, 0, side.y) * .5f, dir * (speed * Random.Range(.1f, .9f)) + new Vector3(side.x, 0, side.y) * speed * .5f + Vector3.up * (speed * Random.Range(.3f, 1f)), Random.Range(.015f, .06f), Random.Range(.3f, .7f), new Color(.75f, .88f, 1));
        }
    }

    /// <summary>水面の高さによらず立つ、白い水柱。草より高く上がる。height はおよその高さ (m)</summary>
    public static void Spout(Vector3 at, float height)
    {
        if (!I) return;
        float up = Mathf.Sqrt(2 * 10.8f * height);
        for (int i = 0; i < 7; i++) Emit(I.drop, at + Random.insideUnitSphere * .12f, Vector3.up * (up * Random.Range(.65f, 1f)) + new Vector3(Random.Range(-.5f, .5f), 0, Random.Range(-.5f, .5f)), Random.Range(.05f, .11f), Random.Range(.5f, .8f), Color.Lerp(new Color(.8f, .92f, 1), Color.white, Random.value));
        Emit(I.glow, at + Vector3.up * (height * .45f), Vector3.up * .6f, .5f + height * .4f, .22f, new Color(.55f, .62f, .68f));
    }

    /// <summary>踏み切り、瞬歩</summary>
    public static void Step(Vector3 at, Vector3 dir)
    {
        if (at.y < .1f) SakuraWorld.Ripple(at, 1);
        Water(at, dir, 26, 3.4f, .5f);
        Petals(at + Vector3.up * .8f, -dir, 14, 2.4f);
    }

    /// <summary>叩きつけ、着地</summary>
    public static void Slam(Vector3 at, Vector3 dir)
    {
        if (at.y < .1f) for (int i = 0; i < 3; i++) SakuraWorld.Ripple(at + dir * (.5f * i), 1.5f);
        Water(at, dir * .5f, 80, 5.2f, 1.1f);
        Petals(at + Vector3.up * .3f, Vector3.up, 30, 4);
    }

    /// <summary>突進が立てる水の壁。呼ばれ続けても一定の量にする</summary>
    public static void Wake(Vector3 at, Vector3 dir)
    {
        if (!I || Time.time < I.wake) return;
        I.wake = Time.time + .03f;
        SakuraWorld.Ripple(at, 1.2f);
        var side = Vector3.Cross(Vector3.up, dir) * 1.1f;
        Water(at + side, side + dir * .3f, 9, 5, .5f);
        Water(at - side, -side + dir * .3f, 9, 5, .5f);
    }

    /// <summary>前足の爪の軌跡</summary>
    public static void Claw(Vector3 a, Vector3 b)
    {
        if (!I) return;
        var v = b - a;
        if (v.magnitude < .05f || v.magnitude > 4) return;
        var up = Vector3.up * .26f;
        for (int line = -1; line <= 1; line++)
            for (int i = 0; i < 4; i++) Emit(I.spark, Vector3.Lerp(a, b, i / 4f) + up * line, v.normalized * 9, .075f, .13f, new Color(.55f, .85f, 1));
    }

    public static void Ember(Vector3 at)
    {
        if (I) Emit(I.ember, at + Random.insideUnitSphere * .12f, Random.insideUnitSphere * .5f + Vector3.up * .5f, Random.Range(.25f, .5f), Random.Range(.2f, .45f), new Color(.12f, .75f, 1));
    }

    /// <summary>花あかりの粒。水面からゆっくり昇る</summary>
    public static void Mote(Vector3 at)
    {
        if (I) Emit(I.ember, at, new Vector3(Random.Range(-.2f, .2f), Random.Range(.25f, .6f), Random.Range(-.2f, .2f)), Random.Range(.05f, .13f), Random.Range(1.6f, 3f), Color.Lerp(new Color(1, .55f, .75f), new Color(1, .85f, .55f), Random.value));
    }

    /// <summary>遠くからでも目に留まる、立ちのぼる淡い光。くり返し呼ぶあいだ灯る</summary>
    public static void Beacon(Vector3 at)
    {
        if (!I) return;
        Emit(I.glow, at + Vector3.up * .25f, Vector3.up * .12f, 1.8f, .9f, new Color(.9f, .66f, .32f));
        for (int i = 1; i < 6; i++) Emit(I.glow, at + Vector3.up * (.25f + i * .5f), Vector3.up * .3f, 1.1f - i * .1f, .9f, new Color(.9f, .66f, .32f) * (.75f - i * .1f));   // つぐみの背より高い光の柱
        for (int i = 0; i < 2; i++)
            Emit(I.ember, at + new Vector3(Random.Range(-.16f, .16f), Random.Range(.1f, .5f), Random.Range(-.16f, .16f)), Vector3.up * Random.Range(.7f, 1.2f), Random.Range(.08f, .17f), Random.Range(1.8f, 2.8f), Color.Lerp(new Color(1, .75f, .35f), new Color(1, .95f, .7f), Random.value));
    }

    public static void FireBurst(Vector3 at)
    {
        if (!I) return;
        for (int i = 0; i < 22; i++) Emit(I.ember, at, Random.insideUnitSphere * 4, Random.Range(.25f, .6f), Random.Range(.2f, .5f), new Color(.2f, .8f, 1));
        Emit(I.glow, at, Vector3.zero, 2, .16f, new Color(.4f, .9f, 1));
    }
}
