using UnityEngine;

/// <summary>水庭の足もとの紋、敷板、流れる花びら、灯りの運び。部品は使い回し、遊んでいる間に作ったり消したりしない</summary>
public class GardenFx : MonoBehaviour
{
    public Mesh quad;
    public Material crest, plank;
    public ParticleSystem petals, glow;

    class Mark { public Transform at; public Renderer look; public float age = 9, life = 1, show; public bool board; }
    struct Wisp { public Vector3 a, b; public float age, life, rise; public bool on; }

    static readonly int Show = Shader.PropertyToID("_Show"), Loose = Shader.PropertyToID("_Loose"), Petals = Shader.PropertyToID("_Petals"), Tone = Shader.PropertyToID("_Color");
    readonly Mark[] feet = new Mark[4], boards = new Mark[3];
    readonly Wisp[] wisps = new Wisp[6];
    Mark pair;
    MaterialPropertyBlock block;
    int nextFoot, nextBoard;
    float pairShow, wispClock;
    bool pairOn;

    void Awake()
    {
        block = new MaterialPropertyBlock();
        for (int i = 0; i < feet.Length; i++) feet[i] = Make("足もとの紋", crest, false);
        for (int i = 0; i < boards.Length; i++) boards[i] = Make("敷板", plank, true);
        pair = Make("一対の花びら", crest, false);
    }

    Mark Make(string name, Material m, bool board)
    {
        var g = new GameObject(name) { layer = 8 };   // 水には映さない
        g.transform.SetParent(transform, false);
        g.AddComponent<MeshFilter>().sharedMesh = quad;
        var r = g.AddComponent<MeshRenderer>();
        r.sharedMaterial = m;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.enabled = false;
        return new Mark { at = g.transform, look = r, board = board };
    }

    /// <summary>一歩ぶんの紋と敷板。first は渡りはじめの一歩</summary>
    public void Step(Vector3 foot, Quaternion along, Vector3 board, float width, bool first, float edge, float speed)
    {
        var f = feet[nextFoot];
        nextFoot = (nextFoot + 1) % 2;   // 残すのは直前の二歩まで
        f.at.SetPositionAndRotation(foot, Quaternion.Euler(0, Random.value * 360, 0) * Quaternion.Euler(90, 0, 0));
        f.at.localScale = Vector3.one * (first ? .62f : .40f);
        f.age = 0;
        f.life = first ? 1.0f : .62f;
        f.show = first ? 1 : .72f;
        var b = boards[nextBoard];
        nextBoard = (nextBoard + 1) % (speed > 5 ? 2 : boards.Length);
        b.at.SetPositionAndRotation(board, along * Quaternion.Euler(90, 0, 0));
        b.at.localScale = new Vector3(width, .40f, 1);
        b.age = 0;
        b.life = first ? .75f : .42f;
        b.show = first ? 1 : .40f;
        Scatter(foot, first ? 7 : 2, .5f);
        if (edge != 0) Scatter(foot + along * Vector3.right * (Mathf.Sign(edge) * .35f), 5, .9f, along * Vector3.right * Mathf.Sign(edge));   // 縁では、外側へほどけていく
    }

    public void Scatter(Vector3 at, int n, float power, Vector3 toward = default)
    {
        for (int i = 0; i < n; i++) Petal(at + Random.insideUnitSphere * .12f, toward * power + Random.insideUnitSphere * (power * .7f) + Vector3.up * (power * .8f), Random.Range(.7f, 1.4f), Random.Range(.045f, .08f));
    }

    public void Petal(Vector3 at, Vector3 v, float life, float size)
    {
        petals.Emit(new ParticleSystem.EmitParams { position = at, velocity = v, startSize = size, startLifetime = life, rotation3D = Random.insideUnitSphere * 180, angularVelocity3D = Random.insideUnitSphere * 260 }, 1);
    }

    public void Spark(Vector3 at, Vector3 v, float life, float size, Color c)
    {
        glow.Emit(new ParticleSystem.EmitParams { position = at, velocity = v, startSize = size, startLifetime = life, startColor = c }, 1);
    }

    /// <summary>花びらを from から to の方へ流す。行き先を言葉なしで知らせる</summary>
    public void Flow(Vector3 from, Vector3 to, int n)
    {
        var d = to - from;
        d.y = 0;
        float far = Mathf.Min(d.magnitude, 9);
        d.Normalize();
        var side = new Vector3(d.z, 0, -d.x);
        for (int i = 0; i < n; i++) Petal(from + d * Random.Range(.4f, 2.6f) + side * Random.Range(-.5f, .5f) + Vector3.up * Random.Range(.25f, 1.2f), d * (far / 3.2f) * Random.Range(.8f, 1.2f) + Vector3.up * .12f, Random.Range(2.6f, 3.6f), Random.Range(.06f, .10f));
    }

    /// <summary>光を a から b へ一度だけ渡す</summary>
    public void Send(Vector3 a, Vector3 b, float seconds, float rise = .5f, float wait = 0)
    {
        for (int i = 0; i < wisps.Length; i++) if (!wisps[i].on) { wisps[i] = new Wisp { a = a, b = b, life = seconds, rise = rise, age = -wait, on = true }; return; }
    }

    /// <summary>落ちた所に残す、淡い一対の花びら</summary>
    public void Pair(bool on, Vector3 at = default)
    {
        pairOn = on;
        if (!on) return;
        pair.at.SetPositionAndRotation(at, Quaternion.Euler(90, 0, 0));
        pair.at.localScale = Vector3.one * .85f;
    }

    void Update()
    {
        float dt = Time.deltaTime;
        foreach (var m in feet) Fade(m, dt);
        foreach (var m in boards) Fade(m, dt);
        pairShow = Mathf.MoveTowards(pairShow, pairOn ? 1 : 0, dt * 1.6f);
        pair.look.enabled = pairShow > 0;
        if (pairShow > 0) Look(pair.look, pairShow * (.62f + .28f * Mathf.Sin(Time.time * 2.4f)), 0, 9);
        wispClock += dt;
        bool drop = wispClock > .022f;
        if (drop) wispClock = 0;
        for (int i = 0; i < wisps.Length; i++)
        {
            if (!wisps[i].on) continue;
            wisps[i].age += dt;
            var w = wisps[i];
            if (w.age < 0) continue;
            float t = Mathf.Clamp01(w.age / w.life), e = t * t * (3 - 2 * t);
            var p = Vector3.Lerp(w.a, w.b, e) + Vector3.up * (Mathf.Sin(t * Mathf.PI) * w.rise) + new Vector3(Mathf.Sin(w.age * 5) * .18f, 0, Mathf.Cos(w.age * 4) * .18f);
            if (drop)
            {
                Spark(p, Vector3.zero, .30f, .34f, new Color(1, .80f, .62f));
                Spark(p + Random.insideUnitSphere * .12f, Random.insideUnitSphere * .25f, Random.Range(.5f, 1.1f), Random.Range(.04f, .09f), new Color(1, .74f, .72f));
                if (Random.value < .18f) Petal(p, Random.insideUnitSphere * .4f, 1.2f, .06f);
            }
            if (t >= 1) wisps[i].on = false;
        }
    }

    void Fade(Mark m, float dt)
    {
        if (m.age >= m.life) { if (m.look.enabled) m.look.enabled = false; return; }
        m.age += dt;
        float t = Mathf.Clamp01(m.age / m.life);
        m.look.enabled = t < 1;
        if (m.board) Look(m.look, m.show, t, 31);
        else Look(m.look, m.show * (1 - t) * Mathf.Clamp01(t * 9), t * t * .55f, 31);
    }

    /// <summary>紋の見た目を1つずつ変える。材質は複製しない</summary>
    public void Look(Renderer r, float show, float loose, int left, Color? tone = null)
    {
        block.Clear();
        block.SetFloat(Show, show);
        block.SetFloat(Loose, loose);
        block.SetFloat(Petals, left);
        if (tone.HasValue) block.SetColor(Tone, tone.Value);
        r.SetPropertyBlock(block);
    }
}
