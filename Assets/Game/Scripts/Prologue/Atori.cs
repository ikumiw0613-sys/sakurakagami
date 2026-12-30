using UnityEngine;

/// <summary>アトリ。つぐみのそばを飛ぶ小鳥。止まる・飛んで向かう・ついていく、の3つの動きと、羽ばたきをここで作る。当たりはない</summary>
[DefaultExecutionOrder(120)]   // つぐみが動き終わったあとに追う
public class Atori : MonoBehaviour
{
    public enum Mode { Perch, Fly, Follow }

    public PlayerController player;
    public Story story;
    public Transform[] bones;   // 体 頭 左翼 左翼先 右翼 右翼先 尾 脚 鈴

    const float Size = .30f, FlySpeed = 5.2f;

    public Mode Now { get; private set; } = Mode.Follow;
    /// <summary>飛んで向かった先に着いたか</summary>
    public bool Arrived => Now == Mode.Perch && landed > .98f;
    public Vector3 Eye => transform.position + Vector3.up * .22f;
    /// <summary>紐が絡んでいる: 羽を小さくばたつかせる</summary>
    public bool Tangled { get; set; }
    /// <summary>ついていくあいだ、この場所へ向かって先を飛ぶ</summary>
    public Vector3? Ahead { get; set; }

    /// <summary>話しているあいだ、つぐみのどちら側にいるか(-1 左、1 右)</summary>
    public int Side { get; set; } = -1;

    Vector3 goal, velocity;
    Vector3? look;
    float landed, beat, folded, glance, glanceTime, bank, bellTime;
    Quaternion[] rest;

    void Awake()
    {
        rest = new Quaternion[bones.Length];
        for (int i = 0; i < bones.Length; i++) rest[i] = bones[i].localRotation;
        transform.localScale = Vector3.one * Size;
    }

    /// <summary>その場に止まらせる</summary>
    public void Perch(Vector3 at, Vector3 toward)
    {
        Now = Mode.Perch;
        goal = transform.position = at;
        look = toward;
        velocity = Vector3.zero;
        landed = folded = 1;
        Turn(toward - at, 999);
    }

    /// <summary>飛んで行って止まる</summary>
    public void FlyTo(Vector3 at, Vector3 toward)
    {
        Now = Mode.Fly;
        goal = at;
        look = toward;
        Ring(.7f);
    }

    /// <summary>つぐみについていく。now ならすぐそばに現れる</summary>
    public void Follow(bool now = false)
    {
        Now = Mode.Follow;
        look = null;
        if (now) { transform.position = Beside(); velocity = Vector3.zero; }
    }

    /// <summary>鈴を鳴らす</summary>
    public void Ring(float volume)
    {
        CombatSound.Play("bell", volume);
        bellTime = 1;
    }

    // いつもは左肩の先。戦いのあいだは、じゃまにならない高さへ離れる
    Vector3 Beside()
    {
        var t = player.transform;
        if (Foe.AnyFighting && !story.Talking && !Ahead.HasValue) return t.position + new Vector3(Mathf.Sin(Time.time * .4f) * 2.5f, 3.6f, Mathf.Cos(Time.time * .4f) * 2.5f);
        if (story.Talking) return t.position + t.right * (.60f * Side) - t.forward * .30f + Vector3.up * (1.10f + .04f * Mathf.Sin(Time.time * 1.9f));   // 顔の横に収まる高さ
        if (Ahead.HasValue)
        {
            var to = Ahead.Value - t.position;
            to.y = 0;
            return t.position + Vector3.ClampMagnitude(to, 4.2f) + Vector3.up * (1.55f + .1f * Mathf.Sin(Time.time * 2.6f));
        }
        float dash = Mathf.Clamp01(player.Speed / 6);
        return t.position - t.right * .62f + t.forward * (.15f + .35f * dash) + Vector3.up * (1.46f + .07f * Mathf.Sin(Time.time * 1.9f));
    }

    void Turn(Vector3 to, float degrees)
    {
        to.y = 0;
        if (to.sqrMagnitude < .001f) return;
        var want = Quaternion.LookRotation(to);
        float side = Mathf.DeltaAngle(transform.eulerAngles.y, want.eulerAngles.y);
        bank = Mathf.Lerp(bank, Mathf.Clamp(-side * .4f, -28, 28) * (1 - landed), 1 - Mathf.Exp(-6 * Time.deltaTime));
        transform.rotation = Quaternion.RotateTowards(transform.rotation, want, degrees);
    }

    void LateUpdate()
    {
        float dt = Mathf.Min(Time.deltaTime, .05f);
        if (dt <= 0) return;
        if (Now == Mode.Follow) goal = Beside();
        var off = goal - transform.position;
        if (Now == Mode.Follow)
        {
            if (off.magnitude > 14) { transform.position = goal; velocity = Vector3.zero; }   // 鏡転や、やり直しで離れすぎたとき
            velocity = Vector3.Lerp(velocity, Vector3.ClampMagnitude(off * 4.2f, 11), 1 - Mathf.Exp(-7 * dt));
            transform.position += velocity * dt;
            landed = Mathf.MoveTowards(landed, 0, dt * 4);
            Turn(velocity.magnitude > 1.2f ? velocity : player.transform.forward, 420 * dt);
        }
        else if (Now == Mode.Fly)
        {
            var flat = new Vector3(off.x, 0, off.z);
            float arc = Mathf.Min(1.3f, flat.magnitude * .35f);   // 少し高く上がってから降りる
            var to = off + Vector3.up * arc;
            velocity = Vector3.Lerp(velocity, to.normalized * Mathf.Min(FlySpeed, .4f + off.magnitude * 2.4f), 1 - Mathf.Exp(-5 * dt));
            transform.position += velocity * dt;
            Turn(flat.magnitude > .5f || !look.HasValue ? velocity : look.Value - goal, 360 * dt);
            landed = Mathf.MoveTowards(landed, off.magnitude < .35f ? 1 : 0, dt * 4);
            if (off.magnitude < .06f) { Now = Mode.Perch; transform.position = goal; velocity = Vector3.zero; }
        }
        else
        {
            landed = Mathf.MoveTowards(landed, 1, dt * 4);
            if (look.HasValue) Turn(look.Value - transform.position, 240 * dt);
        }
        Pose(dt);
    }

    void Pose(float dt)
    {
        float t = Time.time;
        folded = Mathf.MoveTowards(folded, landed > .6f ? 1 : 0, dt * 5);
        float flutter = Tangled ? Mathf.Clamp01(Mathf.Sin(t * 1.7f) * 3 - 1.6f) : 0, open = Mathf.Max(1 - folded, flutter * .55f);
        beat += dt * Mathf.Lerp(20, 30, Mathf.Clamp01(velocity.y * .4f + .4f));
        float up = 12 + 46 * Mathf.Sin(beat), tip = 26 * Mathf.Sin(beat - 1.1f);
        for (int s = -1, i = 2; s < 2; s += 2, i += 2)
        {
            // 畳んだ翼は、体の脇で後ろ下がりに寝かせる
            var along = new Vector3(.12f * s, -.50f, -.84f).normalized;
            var face = new Vector3(s, .30f, .05f);
            var fold = Quaternion.LookRotation(Vector3.Cross(along * s, face), face);
            bones[i].localRotation = rest[i] * Quaternion.Slerp(fold, Quaternion.Euler(0, 0, up * s), open);
            bones[i + 1].localRotation = rest[i + 1] * Quaternion.Euler(0, 0, tip * s * open);
        }
        glanceTime -= dt;
        if (glanceTime < 0) { glanceTime = Random.Range(.7f, 2.2f); glance = Random.Range(-1f, 1f); }
        float hop = Mathf.Sin(beat) * .02f * open;
        bones[0].localRotation = rest[0] * Quaternion.Euler(Mathf.Lerp(18, 0, landed), 0, bank);
        bones[0].localPosition = new Vector3(0, .34f - hop - .01f * landed * Mathf.Sin(t * 3), 0);
        var head = Quaternion.Euler(Mathf.Lerp(-14, 6 * glance, landed), glance * 34 * landed, glance * 14 * landed);
        bones[1].localRotation = Quaternion.Slerp(bones[1].localRotation, rest[1] * head, 1 - Mathf.Exp(-16 * dt));
        bones[6].localRotation = rest[6] * Quaternion.Euler(Mathf.Lerp(-12, 4 + 5 * Mathf.Max(0, Mathf.Sin(t * 5)) * Mathf.Abs(glance), landed), 0, 0);
        bones[7].localRotation = rest[7] * Quaternion.Euler(Mathf.Lerp(62, 0, landed), 0, 0);
        bellTime = Mathf.MoveTowards(bellTime, 0, dt * .8f);
        bones[8].localRotation = rest[8] * Quaternion.Euler(Mathf.Sin(t * 6) * 5 * open, 0, Mathf.Sin(t * 26) * 26 * bellTime);
    }
}
