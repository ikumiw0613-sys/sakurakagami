using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 西の水庭「忘れられた参道」の進行。橋を渡る → 三つの鳥居を解く → 祠を灯して近道を開く、の順に1つずつ進み、戻ることはない。
/// 見た目はすべて段階から決まるので、途中で話や戦いが入っても、あとから正しい姿に追いつく。シーンを読み直すと初めに戻る。
/// </summary>
[DefaultExecutionOrder(110)]   // つぐみが動き終わったあとに見る
public class Garden : MonoBehaviour
{
    public enum Stage { Unmet, Crossed, Solved, Lit }

    [Serializable] public class Gate { public Vector3 at; public float turn; [Tooltip("水に映る紋に残っている花弁(5ビット)。31 で五弁")] public int petals = 31; public Renderer crest; [NonSerialized] public float broken = 9; [NonSerialized] public bool shut; }
    [Serializable] public class Lamp { public Transform at; public Renderer look; [Tooltip("灯りの分布の何組めか")] public int group; [Tooltip("段階が進んでから灯るまでの秒数")] public float delay; [NonSerialized] public float lit, wait; [NonSerialized] public bool called; }

    [Header("つながり")] public PlayerController player;
    public Duel duel;
    public Story story;
    public SakuraWorld world;
    public GardenFx fx;
    [Header("橋 (Tools/blender/garden_plan.py から)")] public BoxCollider floor;
    public Vector3 bridgeA, bridgeB;
    public float bridgeWidth = 2.8f;
    [Header("三つの鳥居")] public Gate[] gates;
    public int answer;
    public float gateHalf = 1.38f, crestHigh = 1.6f;
    [Header("祠と石戸")] public Vector3 shrineFront;
    public Renderer shrineCrest;
    public Transform door, cord;
    public Vector3 doorSlide;
    [Header("灯籠")] public Lamp[] far;
    public Lamp branch;
    [Header("入口へ誘う花びらの道")] public Vector3[] trail;

    const float ShrineReach = 1.9f, DoorTime = 3.4f, BrokenTime = 2.6f, FarFromGate = 1.6f;
    static readonly Color CrestTone = new Color(1.16f, .86f, .84f), AnswerTone = new Color(1.42f, 1.08f, .92f);

    public Stage Now { get; private set; }
    public event Action<Stage> StageChanged;
    public Crossing Bridge { get; private set; }
    /// <summary>石戸が開いた割合</summary>
    public float DoorOpen { get; private set; }
    public bool BranchLit => branch.called;
    /// <summary>自動テスト用: 起きた回数</summary>
    public int Finishes { get; private set; }
    public int Wrongs { get; private set; }
    public int Steps { get; private set; }
    public int Hints { get; private set; }

    float length, stageTime, lost, hintWait, beckon, streamClock, cordFall, crestFlow, hintCalm;
    int warps, hintsHere;
    bool had, firstStep;
    Vector3 last, doorAt, cordAt;
    Quaternion along;
    readonly float[] group = new float[4];
    float[] calm;
    MaterialPropertyBlock glass;
    List<Transform> followLamps;

    void Awake()
    {
        length = Flat(bridgeB - bridgeA).magnitude;
        along = Quaternion.LookRotation(Flat(bridgeB - bridgeA));
        Bridge = new Crossing(length);
        doorAt = door.localPosition;
        cordAt = cord.localPosition;
        glass = new MaterialPropertyBlock();
        calm = new[] { world.calmPower[0].z, world.calmPower[1].z };
        foreach (var l in far) Show(l);
        Show(branch);
        firstStep = true;
    }

    void Start()
    {
        player.Effects.Stepped = Stepped;
        player.Motor.Landed += OnLanded;
        followLamps = new List<Transform>(player.Effects.lamps);
        fx.Look(shrineCrest, 0, 0, 31);
    }

    void OnDestroy()
    {
        if (world) world.GardenLight = Vector4.zero;
    }

    static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0, v.z);
    static float Away(Vector3 a, Vector3 b) => Flat(a - b).magnitude;

    /// <summary>つぐみを自由に動かせているか。起動画面、ポーズ、会話、戦い、敗北、やり直しのあいだは進めない</summary>
    bool Free => (player.Session.Playing || player.Controls.scripted) && Time.timeScale > 0 && !(story && story.Talking)
        && (!duel || duel.Now == Duel.Phase.Quiet || duel.Now == Duel.Phase.Won) && !player.Motor.Path.HasValue && !(player.Combat && player.Combat.Health.Dead);

    // 橋に沿った距離 s と、横へのずれ x。床に立っていれば true
    bool OnBridge(Vector3 p, out float s, out float x)
    {
        var q = Quaternion.Inverse(along) * (p - bridgeA);
        s = q.z;
        x = q.x;
        return player.Motor.Grounded && s > -.25f && s < length + .1f && Mathf.Abs(x) < bridgeWidth / 2 + .26f && Mathf.Abs(p.y - bridgeA.y) < .10f && (floor.ClosestPoint(p) - p).sqrMagnitude < .09f;
    }

    void LateUpdate()
    {
        float dt = Time.deltaTime;
        var p = player.transform.position;
        bool free = Free, broke = player.Motor.Jumps != warps;
        warps = player.Motor.Jumps;
        if (!free || broke) { Bridge.Drop(); had = false; }
        if (free)
        {
            Walk(p);
            if (had) Gates(last, p);
            Shrine(p);
            Lead(p, dt);
            last = p;
            had = true;
        }
        stageTime += dt;
        Restore(dt, p);
    }

    void Go(Stage s)
    {
        Now = s;
        stageTime = lost = 0;
        hintWait = 0;
        hintsHere = 0;
        StageChanged?.Invoke(s);
    }

    /// <summary>セーブデータなどから、演出なしで指定段階の姿へ復元する</summary>
    public void RestoreStage(Stage target)
    {
        if (target <= Now) return;
        Now = target;
        stageTime = 10;
        lost = hintWait = 0;
        hintsHere = 0;
        if (target >= Stage.Crossed)
        {
            Bridge?.ForceDone();
            foreach (var l in far)
            {
                l.wait = l.delay;
                l.lit = 1;
                Show(l);
                if (followLamps != null && !followLamps.Contains(l.at)) followLamps.Add(l.at);
            }
            if (followLamps != null) player.Effects.lamps = followLamps.ToArray();
        }
        if (target >= Stage.Solved)
        {
            cordFall = 1;
            if (cord) cord.gameObject.SetActive(false);
        }
        if (target == Stage.Lit)
        {
            crestFlow = 1;
            DoorOpen = 1;
            if (door) door.localPosition = doorAt + doorSlide;
        }
    }

    // ---- 橋

    void Walk(Vector3 p)
    {
        bool on = OnBridge(p, out float s, out _);
        switch (Bridge.Step(s, on, player.Motor.Grounded))
        {
            case Crossing.Event.Start:
                firstStep = true;
                fx.Pair(false);
                break;
            case Crossing.Event.Fell:
                fx.Pair(true, bridgeA + along * Vector3.forward * Bridge.Last + Vector3.up * .012f);
                break;
            case Crossing.Event.Resume:
                fx.Pair(false);
                CombatSound.Play("garden_wood", .5f);
                break;
            case Crossing.Event.Finish:
                fx.Pair(false);
                Finishes++;
                if (Now == Stage.Unmet) Go(Stage.Crossed);
                break;
        }
    }

    bool Stepped(Vector3 foot, float speed)
    {
        if (!OnBridge(player.transform.position, out float s, out float x)) return false;
        Steps++;
        bool first = firstStep && s < length * .4f;
        firstStep = false;
        foot.y = bridgeA.y + .008f;
        var board = bridgeA + along * new Vector3(0, .004f, Mathf.Round(s / .36f) * .36f);
        float edge = Mathf.Abs(x) > bridgeWidth / 2 - .55f ? x : 0;
        fx.Step(foot, along, board, bridgeWidth, first, edge, speed);
        SakuraWorld.Ripple(foot, first ? .95f : .32f);
        CombatSound.Play("garden_wood", first ? .75f : Mathf.Lerp(.22f, .42f, speed / 6));
        if (first) CombatSound.Play("garden_bloom", .55f);
        return true;
    }

    void OnLanded()
    {
        Stepped(player.transform.position, 6);   // 橋の外なら何もしない
    }

    // ---- 鳥居

    Vector3 InGate(Gate g, Vector3 p) => Quaternion.Inverse(Quaternion.Euler(0, g.turn, 0)) * (p - g.at);

    void Gates(Vector3 a, Vector3 b)
    {
        for (int i = 0; i < gates.Length; i++)
        {
            var g = gates[i];
            Vector3 q = InGate(g, a), r = InGate(g, b);
            if (g.shut) { g.shut = Mathf.Abs(r.z) < FarFromGate && Mathf.Abs(r.x) < 2.6f; continue; }
            if (!(q.z < 0 && r.z >= 0)) continue;   // 手前から奥へ抜けたときだけ
            float x = Mathf.Lerp(q.x, r.x, q.z / (q.z - r.z));
            if (Mathf.Abs(x) > gateHalf - .1f) continue;
            g.shut = true;
            Pass(i, g);
        }
    }

    void Pass(int i, Gate g)
    {
        if (Now == Stage.Unmet) { Beckon(bridgeA); return; }
        if (Now != Stage.Crossed) return;
        if (i == answer)
        {
            Go(Stage.Solved);
            CombatSound.Play("garden_bloom", .9f);
            for (int k = 0; k < 3; k++) SakuraWorld.Ripple(g.at, 1.5f);
            fx.Scatter(g.at + Vector3.up * crestHigh, 26, 1.2f);
            fx.Send(g.at + Vector3.up * crestHigh, shrineFront + new Vector3(-1, .9f, 0), 2.6f, 1.2f, .3f);
            return;
        }
        Wrongs++;
        g.broken = 0;
        CombatSound.Play("garden_drop", .8f);
        fx.Scatter(g.at + Vector3.up * crestHigh, 10, .7f);
        int next = i == 0 ? 1 : i - 1;
        SakuraWorld.Ripple(g.at, 1.4f);
        SakuraWorld.Ripple(Vector3.Lerp(g.at, gates[next].at, .6f), 1.1f);
    }

    // ---- 祠

    void Shrine(Vector3 p)
    {
        if (Now == Stage.Lit || Away(p, shrineFront) > ShrineReach || Mathf.Abs(p.y - shrineFront.y) > .5f) return;
        if (Now != Stage.Solved) { Beckon(Now == Stage.Unmet ? bridgeA : Lookout); return; }
        if (stageTime < 1.2f) return;
        Go(Stage.Lit);
        CombatSound.Play("garden_lamp", .9f);
        fx.Send(shrineFront + new Vector3(-.9f, .9f, 0), doorAt + door.parent.position + Vector3.up * 1.3f, 1.5f, .4f, .9f);
    }

    // ---- 迷ったときの案内

    void Beckon(Vector3 to)
    {
        if (beckon > 0) return;
        beckon = 5;
        Hints++;
        var p = player.transform.position;
        fx.Flow(p, to, 34);
        SakuraWorld.Ripple(p, .8f);
    }

    // 三つの紋を見比べられる、鳥居の手前
    Vector3 Lookout => gates[1].at + Vector3.back * 5;
    // はじめは見比べる場所へ、それでも迷っていれば答えの門へ誘う
    Vector3 Next => Now == Stage.Unmet ? bridgeA : Now == Stage.Crossed ? hintsHere < 3 ? Lookout : gates[answer].at : shrineFront;

    void Lead(Vector3 p, float dt)
    {
        beckon -= dt;
        // 境内から水庭への白い花びらの流れ。祠を灯すまで
        streamClock += dt;
        if (Now != Stage.Lit && streamClock > .15f && Away(p, trail[0]) < 26)
        {
            streamClock = 0;
            int i = UnityEngine.Random.Range(0, trail.Length - 1);
            var d = (trail[i + 1] - trail[i]).normalized;
            var side = new Vector3(d.z, 0, -d.x);
            fx.Petal(Vector3.Lerp(trail[i], trail[i + 1], UnityEngine.Random.value) + side * (UnityEngine.Random.Range(-.3f, .3f)) + Vector3.up * UnityEngine.Random.Range(.25f, 1.0f), d * UnityEngine.Random.Range(.9f, 1.4f) + Vector3.up * .10f, UnityEngine.Random.Range(3f, 4.6f), UnityEngine.Random.Range(.06f, .10f));
        }
        // 水庭の近くで、しばらく先へ進めていないときだけ
        bool near = p.x < -11 && p.z > -4;
        if (!near || Now == Stage.Lit) { hintCalm = Mathf.MoveTowards(hintCalm, 0, dt * .3f); return; }
        lost += dt;
        hintCalm = Mathf.MoveTowards(hintCalm, lost > 40 ? 1 : 0, dt * .12f);   // はじめは、水が岸から静まっていく
        if (lost < 65) return;
        hintWait -= dt;
        if (hintWait > 0) return;
        hintWait = 16;
        Hints++;
        fx.Flow(p, Next, 22);
        hintsHere++;
        if (Now == Stage.Unmet) for (int i = 0; i < 12; i++) fx.Petal(far[1].at.position + UnityEngine.Random.insideUnitSphere * .8f + Vector3.up * 1.5f, UnityEngine.Random.insideUnitSphere * .15f, 4, .08f);
    }

    // ---- 段階から見た目を決める

    void Restore(float dt, Vector3 p)
    {
        for (int i = 0; i < 4; i++) group[i] = 0;
        foreach (var l in far) Burn(l, Now >= Stage.Crossed, dt);
        // 分かれ道の灯籠は、帰ってくるつぐみを迎えて灯る
        if (Now == Stage.Lit && !branch.called && Away(p, branch.at.position) < 15 && p.x < branch.at.position.x + 2) branch.called = true;
        Burn(branch, branch.called, dt);
        world.GardenLight = new Vector4(group[0], group[1], group[2], group[3]);
        if (Now == Stage.Crossed && stageTime >= 2.4f && stageTime - dt < 2.4f) fx.Send(far[0].at.position + Vector3.up * 1.6f, gates[1].at + new Vector3(0, .5f, -1.2f), 2.2f, .8f);

        // 水に映る紋
        for (int i = 0; i < gates.Length; i++)
        {
            var g = gates[i];
            g.broken += dt;
            bool right = i == answer;
            float loose = g.broken < BrokenTime ? Mathf.Clamp01(g.broken / .9f) : 0, back = Mathf.Clamp01((g.broken - BrokenTime) / 1.2f);
            float show = right ? .80f + .20f * Mathf.Sin(Time.time * 1.7f) : .74f;
            if (loose > 0) show *= 1 - loose; else show *= back;
            if (right && Now == Stage.Solved) show = 1;
            if (right && Now == Stage.Lit) show *= 1 - Mathf.Clamp01(stageTime / 1.4f);   // 紋は祠へ移る
            fx.Look(g.crest, show, loose, g.petals, right ? AnswerTone : CrestTone);
        }

        crestFlow = Mathf.MoveTowards(crestFlow, Now == Stage.Lit ? 1 : 0, dt / 1.6f);
        fx.Look(shrineCrest, crestFlow * (.86f + .14f * Mathf.Sin(Time.time * 1.7f)), 0, 31, AnswerTone * 1.35f);
        group[2] = Mathf.Max(group[2], crestFlow * .8f);
        world.GardenLight = new Vector4(group[0], group[1], group[2], group[3]);

        // 結び紐がほどけて落ち、祠が灯ると石戸が引き込まれる
        if (Now >= Stage.Solved && cordFall < 1)
        {
            if (cordFall == 0 && stageTime > 2.2f) CombatSound.Play("garden_wood", .7f);
            if (stageTime > 2.2f || Now == Stage.Lit) cordFall = Mathf.Min(1, cordFall + dt / .9f);
            cord.localPosition = cordAt + Vector3.down * (cordFall * cordFall * 1.35f);
            cord.localScale = new Vector3(1 - .25f * cordFall, Mathf.Lerp(1, .12f, cordFall * cordFall), 1);
            if (cordFall >= 1) cord.gameObject.SetActive(false);
        }
        if (Now == Stage.Lit && DoorOpen < 1 && stageTime > 2.0f)
        {
            if (DoorOpen == 0) CombatSound.Play("garden_door", .9f);
            DoorOpen = Mathf.Min(1, DoorOpen + dt / DoorTime);
            float e = DoorOpen * DoorOpen * (3 - 2 * DoorOpen);
            door.localPosition = doorAt + doorSlide * e;   // 当たりも同じ物に付いているので、見た目とずれない
            if (UnityEngine.Random.value < .3f) fx.Petal(door.position + new Vector3(UnityEngine.Random.Range(-.8f, .8f), .1f, 0), Vector3.up * .4f + UnityEngine.Random.insideUnitSphere * .5f, 1, .05f);
        }
        for (int i = 0; i < 2; i++) world.calmPower[i].z = Mathf.Lerp(calm[i], 1, hintCalm);
    }

    void Burn(Lamp l, bool on, float dt)
    {
        if (on)
        {
            l.wait += dt;
            if (l.wait >= l.delay && l.lit == 0)
            {
                CombatSound.Play("garden_lamp", .5f);
                fx.Scatter(l.at.position + Vector3.up * 1.6f, 8, .6f);
                followLamps.Add(l.at);
                player.Effects.lamps = followLamps.ToArray();
            }
            if (l.wait >= l.delay && l.lit < 1) { l.lit = Mathf.Min(1, l.lit + dt / 1.1f); Show(l); }
        }
        group[l.group] = Mathf.Max(group[l.group], l.lit);
    }

    void Show(Lamp l)
    {
        int glow = l.look.sharedMaterials.Length - 1;
        for (int i = 0; i < l.look.sharedMaterials.Length; i++) if (l.look.sharedMaterials[i].name == "glow") glow = i;
        glass.Clear();
        glass.SetFloat("_Emit", 2.3f * l.lit);
        glass.SetColor("_Tint", Color.Lerp(new Color(.10f, .11f, .19f), new Color(1, .66f, .34f), l.lit));
        l.look.SetPropertyBlock(glass, glow);
    }

    void OnDrawGizmosSelected()
    {
        var q = Quaternion.LookRotation(Flat(bridgeB - bridgeA));
        float n = Flat(bridgeB - bridgeA).magnitude;
        Gizmos.matrix = Matrix4x4.TRS(bridgeA, q, Vector3.one);
        Gizmos.color = Color.red;
        Gizmos.DrawWireCube(new Vector3(0, 0, n / 2), new Vector3(bridgeWidth, .02f, n));
        Gizmos.color = Color.yellow;
        foreach (float s in new[] { .9f, n / 3, n * 2 / 3, n - .7f }) Gizmos.DrawLine(new Vector3(-bridgeWidth / 2, 0, s), new Vector3(bridgeWidth / 2, 0, s));
        for (int i = 0; i < gates.Length; i++)
        {
            Gizmos.matrix = Matrix4x4.TRS(gates[i].at, Quaternion.Euler(0, gates[i].turn, 0), Vector3.one);
            Gizmos.color = i == answer ? Color.green : Color.gray;
            Gizmos.DrawLine(new Vector3(-gateHalf, .1f, 0), new Vector3(gateHalf, .1f, 0));
            Gizmos.DrawWireSphere(new Vector3(0, crestHigh, 0), .5f);
        }
        Gizmos.matrix = Matrix4x4.identity;
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(shrineFront, ShrineReach);
        if (door) { Gizmos.matrix = door.localToWorldMatrix; var b = door.GetComponent<BoxCollider>(); if (b) Gizmos.DrawWireCube(b.center, b.size); }
    }
}
