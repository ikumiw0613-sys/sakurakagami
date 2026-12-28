using UnityEngine;

/// <summary>
/// 第一章の、桜に住む妖怪たち(ミノ・ウロ・マメと、眠っている仲間)。立つ場所と、つぐみとの出会い・立ち話を受け持つ。
/// いつ出会うかは Chapter が決める。
/// </summary>
public class Folk : MonoBehaviour
{
    public PlayerController player;
    public Story story;
    public CombatHud hud;
    public Atori atori;
    public Seal seal;
    public Kodama mino, uro, mame;
    public Kodama[] others;      // 名のない、眠っている仲間
    [Header("いちばん大きな桜の根もと")] public Vector3 tree;
    [Header("つぐみが立つ所")] public Vector3 stand;
    [Header("花がひらいたあと、みんなで並ぶ水辺。カメラは水の側から見る")] public Vector3 shore;
    public Vector3 shoreCamera;
    [Header("戦いを物陰から見る所と、その灯籠")] public Vector3 hide;
    public Vector3 lantern;

    const float Greet = 3.6f, Reach = 1.9f, Remind = 40, Early = 7;

    float idle, warned;
    bool awake, ashore, row;   // 起きているか / 水辺に並んだか / 並んだまま話しているか

    public Vector3 Middle => (mino.transform.position + uro.transform.position + mame.transform.position) / 3;

    static float Flat(Vector3 a, Vector3 b) => new Vector2(a.x - b.x, a.z - b.z).magnitude;

    void Start()
    {
        mino.Gaze = uro.Gaze = mame.Gaze = player.transform;
        foreach (var k in others) k.Gaze = player.transform;
        Sleep();
    }

    /// <summary>封のあいだの姿: ミノは揺り起こし、ウロはうとうとし、あとは眠っている</summary>
    public void Sleep()
    {
        awake = ashore = false;
        mame.Home();
        mame.Be(Kodama.Mode.Sleep);
        foreach (var k in others) { k.Home(); k.Be(Kodama.Mode.Sleep); }
        Settle();
    }

    // ミノとウロを、いつもの所へ
    void Settle()
    {
        if (!ashore) { mino.Home(); uro.Home(); }
        mino.Be(awake ? Kodama.Mode.Cheer : story.Pending("meet") ? Kodama.Mode.Shake : Kodama.Mode.Idle);
        uro.Be(awake ? Kodama.Mode.Idle : Kodama.Mode.Drowsy);
    }

    /// <summary>花がひらいて、みんなが目を覚ます</summary>
    public void Wake()
    {
        awake = true;
        Settle();
        mame.Be(Kodama.Mode.Idle);
        foreach (var k in others) k.Be(Kodama.Mode.Cheer);
    }

    /// <summary>つぐみを、みんなの前に立たせる</summary>
    public void Gather()
    {
        player.CancelAction();
        player.Motor.Warp(stand + Vector3.up * .03f);
        var d = Middle - stand;
        d.y = 0;
        player.transform.rotation = Quaternion.LookRotation(d);
        player.View.Behind();
        atori.Follow(true);
    }

    /// <summary>みんなで水辺へ。つぐみは、水と仲間のあいだの方を向く</summary>
    public void Bank()
    {
        if (!ashore)
        {
            ashore = true;
            var look = new Vector3(.3f, 0, 1);
            mino.Stand(shore + new Vector3(-1.0f, 0, .15f), shore + new Vector3(-1.0f, 0, .15f) + look);
            mame.Stand(shore + new Vector3(-1.65f, 0, .10f), shore + new Vector3(-1.65f, 0, .10f) + look);
            uro.Stand(shore + new Vector3(-2.35f, 0, -.25f), shore + new Vector3(-2.35f, 0, -.25f) + look);
            mino.Be(Kodama.Mode.Cheer);
        }
        player.Motor.Warp(shore + Vector3.up * .03f);
        player.transform.rotation = Quaternion.LookRotation(new Vector3(-.9f, 0, .8f));
    }

    /// <summary>出会うまで。Chapter が毎フレーム呼ぶ</summary>
    /// <param name="trespass">見張りや妖狐のそばまで来ているか</param>
    /// <param name="met">出会いの会話が終わったとき</param>
    public void Seek(bool trespass, System.Action met)
    {
        hud.PromptAt = null;
        idle += Time.deltaTime;
        warned -= Time.deltaTime;
        if (Flat(player.transform.position, mino.transform.position) < Greet)
        {
            Gather();
            if (!story.Tell("meet", () => { idle = 0; Settle(); met(); })) return;
            mino.Be(Kodama.Mode.Shake);
            return;
        }
        if (trespass && warned < 0) { warned = Early; idle = 0; story.Note("note_first"); atori.Ring(.6f); return; }
        if (idle > Remind) { idle = 0; story.Note("note_voice"); }
    }

    /// <summary>出会ったあと。近づくと E で、話す・調べる。どれも1度ずつ</summary>
    public void Tick()
    {
        hud.PromptAt = null;
        hud.PromptKey = null;
        var p = player.transform.position;
        if (awake) { if (Offer("after_mame", mame, p) || Offer("after_mino", mino, p) || Offer("after_uro", uro, p)) return; }
        else
        {
            if (Offer("see_mame", mame, p) || Offer("talk_mino", mino, p) || Offer("talk_uro", uro, p)) return;
            if (story.Pending("see_rope") && Flat(p, tree) < 2.9f) Touch("see_rope", tree + (p - tree).normalized * 1.0f + Vector3.up * 1.45f, null);
        }
    }

    bool Offer(string scene, Kodama who, Vector3 p)
    {
        if (!story.Pending(scene) || Flat(p, who.transform.position) > Reach) return false;
        Touch(scene, who.transform.TransformPoint(0, 1.5f, 0), who);
        return true;
    }

    void Touch(string scene, Vector3 at, Kodama who)
    {
        hud.PromptAt = at;
        if (!player.Controls.Touched) return;
        hud.PromptAt = null;
        if (who)
        {
            var d = who.transform.position - player.transform.position;
            d.y = 0;
            if (d.sqrMagnitude > .01f) player.transform.rotation = Quaternion.LookRotation(d);
            if (who.Now != Kodama.Mode.Sleep) who.Stand(who.transform.position, player.transform.position);
        }
        story.Tell(scene, Settle);
    }

    /// <summary>会話の1行ごとに Story が呼ぶ: 話している者を動かし、物陰の場面ならミノを灯籠のかげへ</summary>
    public void Act(string scene, Story.Shot shot, int who, bool speaking)
    {
        row = ashore && scene == "thanks";
        if (scene == "fox" || scene == "fall")
        {
            if (Flat(mino.transform.position, hide) > .1f) { mino.Stand(hide, lantern + (player.transform.position - lantern) * .6f); mino.Be(Kodama.Mode.Peek); }
        }
        if (scene == "thanks" && who == Story.Mame && mame.Now != Kodama.Mode.Idle) mame.Be(Kodama.Mode.Idle);
        if (!row && !speaking && shot is (Story.Shot.Mino or Story.Shot.Uro or Story.Shot.Mame))   // 話すときは、つぐみの方へ向き直る
        {
            var turn = shot == Story.Shot.Mino ? mino : shot == Story.Shot.Uro ? uro : mame;
            if (turn.Now != Kodama.Mode.Sleep && !(turn == mino && scene == "thanks")) turn.Stand(turn.transform.position, player.transform.position);
        }
        var k = who == Story.Mino ? mino : who == Story.Uro ? uro : who == Story.Mame ? mame : null;
        if (k && speaking) k.Speak();
    }

    /// <summary>会話が終わったら、ミノを元の所へ</summary>
    public void Leave() => Settle();

    /// <summary>第一章だけの構図: カメラの位置、見る所、画角</summary>
    public (Vector3 at, Vector3 look, float fov) Frame(Story.Shot shot, float t)
    {
        var p = player.transform.position;
        switch (shot)
        {
            case Story.Shot.Mino: return Close(mino, t, 16);
            case Story.Shot.Uro: return Close(uro, t, -20);
            case Story.Shot.Mame: return Close(mame, t, 14);
            case Story.Shot.Tree:
            {
                var d = p - tree;
                d.y = 0;
                d = d.normalized;
                return (tree + d * (10.5f - t * .1f) + Vector3.Cross(Vector3.up, d) * 2 + Vector3.up * 1.5f, tree + Vector3.up * (4.0f + t * .08f), 52);
            }
            case Story.Shot.Rope:
            {
                var d = Quaternion.Euler(0, (story.Scene == "fall" ? 34 : 24) + t * 1.5f, 0) * (new Vector3(stand.x, 0, stand.z) - new Vector3(tree.x, 0, tree.z)).normalized;
                return (tree + d * 3.6f + Vector3.up * 1.35f, tree + Vector3.up * 1.55f, 42);
            }
            case Story.Shot.Hide:
            {
                var d = player.transform.position - lantern;
                d.y = 0;
                d = Quaternion.Euler(0, 30, 0) * d.normalized;
                return (mino.Eye + d * (2.5f - t * .03f) + Vector3.up * .15f, mino.Eye + Vector3.up * .12f, 36);
            }
            default:
            {
                // 水辺: みんなとつぐみ、その足もとの水まで入れる
                var m = shore + new Vector3(-1.75f, -.24f, 0);
                return (shoreCamera + (m - shoreCamera) * Mathf.Min(t * .006f, .1f), m, 55);
            }
        }
    }

    // 小さな妖怪の顔。眠っている者には、少し上から寄る
    (Vector3, Vector3, float) Close(Kodama k, float t, float side)
    {
        bool lying = k.Now == Kodama.Mode.Sleep;
        var e = k.Eye;
        var d = (ashore ? player.transform.position : stand) - k.transform.position;
        d.y = 0;
        d = row ? new Vector3(.15f, 0, 1) : Quaternion.Euler(0, side, 0) * d.normalized;   // 並んでいるときは、水の側から
        return (e + d * ((lying ? 1.7f : 1.35f) - t * .012f) + Vector3.up * (lying ? .30f : .10f), e - Vector3.up * .05f, 36);
    }
}
