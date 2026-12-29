// 剣戟モーションを作る: 刃の通り道・体・足の要所を決め、腕と脚を逆算して人型用の AnimationClip に焼く。
// 実行: メニュー「桜鏡 → 剣戟モーションを作り直す」 / bash Tools/unity.sh MotionForge.Build -quit
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

public static partial class MotionForge
{
    public const string Dir = "Assets/Tsugumi/Motion/", Vrm = "Assets/Tsugumi/tsugumi.vrm";
    const int Fps = 60;

    /// <summary>ある瞬間の姿勢。座標は足もとを原点とし、x=右 y=上 z=前 (m)、角度は度</summary>
    public class Key
    {
        public float t;
        public Vector3 hip, hipR, spine, head;         // 腰のずれ・傾き、背骨のひねり(x=前屈 y=右ひねり z=左傾き)、顔の向き
        public float turn;                             // 体全体の回転
        public Vector3 r = new Vector3(.03f, 1.03f, .30f);          // 右手が柄を握る位置
        public float plane, angle; public bool arc;    // 刃の通る面(0=真下 90=右から左 -90=左から右 180=上)と面の中の角度(0=正面)。arc は前の姿勢から面に沿って動かす
        public Quaternion? blade;                      // 面で表せない向き
        public bool pass;                              // 刃の返しの途中。ここで刃を止めない
        public float sheath, pull;                     // 鞘に沿わせる重み、抜けた長さ
        public float hilt = 1, onSaya;                 // 左手: 柄を握る / 鞘を押さえる 重み
        public Vector3 l = new Vector3(-.22f, .95f, .05f);          // 左手の自由な位置
        public Vector4 fl = new Vector4(-.10f, -.20f, -28, 0), fr = new Vector4(.09f, .16f, 8, 0);   // 足首 (x, z, 向き, 高さ)
        public Vector2 toe;                            // かかとの上がり(左, 右)
        public Vector3 elbowR = new Vector3(.7f, -.6f, -.4f), elbowL = new Vector3(-.7f, -.6f, -.4f);
        public Key At(float time) { var k = (Key)MemberwiseClone(); k.t = time; k.arc = false; return k; }
        public Key With(Action<Key> f) { f(this); return this; }
    }
    public class Motion
    {
        public string name; public bool loop, bare /* 何も持たない手 */; public List<Key> keys; public string over; public float Length => keys[keys.Count - 1].t;
        public float lead;                             // 体の先行(秒): 顔 → 腰 → 胸 の順に、手より先に動き出す
        public Plant[] left, right;                    // 足の置き場所。あれば、Key の足の代わりに使う
        public float next;                             // 次の段へ移れる時間。次の段の値を、この瞬間とひと続きにする
        public float from, to, far;                    // 踏み込む時間と距離 (m)。SlashAction の表と同じ。接地した足は、そのぶん体から遅れる
    }
    /// <summary>足を置く場所。a から b 秒まで地面に留まり、次の Plant へは lift だけ浮かせて運ぶ。位置と向きは、踏み込み終えた体から見たもの。air があれば地面ではなく、その高さで体について動く</summary>
    public class Plant { public float a, b, x, z, yaw, yaw2, toe, toe2, lift, air; }

    // ---- 刀の取り付け(シーンの組み立てからも使う) ----
    public static readonly Vector3 SayaAt = new Vector3(-.128f, .905f, .120f), SayaDir = new Vector3(-.30f, -.30f, -.90f).normalized;
    static readonly Vector3 GripR = new Vector3(.066f, -.022f, .006f), GripL = new Vector3(-.066f, -.022f, .006f);
    static readonly Quaternion RestR = Quaternion.LookRotation(Vector3.forward, Vector3.right), RestL = Quaternion.LookRotation(Vector3.forward, Vector3.left);
    static Quaternion SayaRot => Quaternion.LookRotation(SayaDir, Vector3.up);
    /// <summary>つぐみ(原点に立つ T ポーズ)へ、刀が付く場所を作る。返すのは (右手の刀, 腰の鞘)</summary>
    public static (Transform hand, Transform saya) Sockets(Animator a)
    {
        Transform Make(string n, HumanBodyBones b, Vector3 p, Quaternion q) { var t = new GameObject(n).transform; t.SetParent(a.GetBoneTransform(b), false); t.SetPositionAndRotation(a.transform.TransformPoint(p), a.transform.rotation * q); return t; }
        var hr = a.transform.InverseTransformPoint(a.GetBoneTransform(HumanBodyBones.RightHand).position);
        return (Make("SwordHand", HumanBodyBones.RightHand, hr + GripR, RestR), Make("SwordSaya", HumanBodyBones.Hips, SayaAt, SayaRot));
    }

    // ---- 姿勢を骨へ ----
    class Body
    {
        public GameObject go; public Animator an; readonly Dictionary<HumanBodyBones, (Transform t, Vector3 p, Quaternion q, Vector3 lp, Quaternion lq)> rest = new Dictionary<HumanBodyBones, (Transform, Vector3, Quaternion, Vector3, Quaternion)>();
        /// <summary>手首が折れるところでは、柄を軸に握りを回して逃がす。grip は、逃がしたあとの刃の向き(右手と左手)。1周目で測り、急に回らないようにした値を2周目で使う</summary>
        public bool ease, set; public Vector3[] grip = new Vector3[2]; public float bent;           // bent: 前腕と手のなす角のいちばん大きいところ
        Quaternion Ease(Vector3 fore, Quaternion hand, bool right)
        {
            var rq = right ? RestR : RestL; var sword = hand * rq; Vector3 b = sword * Vector3.forward, e = sword * Vector3.up, flat = Vector3.ProjectOnPlane(fore, b); int i = right ? 0 : 1; if (set) return Quaternion.LookRotation(b, grip[i]) * Quaternion.Inverse(rq);
            if (flat.sqrMagnitude > .01f) { float now = Vector3.SignedAngle(flat, e, b), most = right ? 82 : 58; e = Quaternion.AngleAxis(Mathf.Clamp(now, -most, most) - now, b) * e; }
            grip[i] = e; return Quaternion.LookRotation(b, e) * Quaternion.Inverse(rq);
        }
        public Body()
        {
            go = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Vrm)); go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity); an = go.GetComponent<Animator>();
            for (int i = 0; i < (int)HumanBodyBones.LastBone; i++) { var t = an.GetBoneTransform((HumanBodyBones)i); if (t) rest[(HumanBodyBones)i] = (t, t.position, t.rotation, t.localPosition, t.localRotation); }
        }
        Transform T(HumanBodyBones b) => rest[b].t; Vector3 P(HumanBodyBones b) => rest[b].p;
        void Set(HumanBodyBones b, Quaternion delta) => rest[b].t.rotation = delta * rest[b].q;
        public void Reset() { foreach (var r in rest.Values) { r.t.localPosition = r.lp; r.t.localRotation = r.lq; } }

        static Vector3 PlaneDir(float plane) => Quaternion.Euler(0, 0, -plane) * Vector3.down;   // 0=下 90=左 -90=右 180=上
        public static Quaternion Blade(float plane, float angle) { var v = PlaneDir(plane); float a = angle * Mathf.Deg2Rad; return Quaternion.LookRotation(Vector3.forward * Mathf.Cos(a) + v * Mathf.Sin(a), Vector3.forward * -Mathf.Sin(a) + v * Mathf.Cos(a)); }

        // 要所の数値は、腰の高さ 1.049 m・腕 .335 m の体で決めてある。いまの体格の脚と腕の長さに合わせて読み替える
        static readonly Vector3 Hip0 = new Vector3(0, 1.049f, -.014f), Spine0 = new Vector3(0, 1.111f, -.014f), Chest0 = new Vector3(0, 1.201f, -.013f), Arms0 = new Vector3(0, 1.291f, -.016f);
        const float Leg0 = .943f, Arm0 = .335f;
        float LegK => (P(HumanBodyBones.LeftUpperLeg).y - P(HumanBodyBones.LeftFoot).y) / Leg0;
        float ArmK => ((P(HumanBodyBones.LeftLowerArm) - P(HumanBodyBones.LeftUpperArm)).magnitude + (P(HumanBodyBones.LeftHand) - P(HumanBodyBones.LeftLowerArm)).magnitude) / Arm0;
        Key Fit(Key k)
        {
            var o = k.At(k.t); o.hip = k.hip * LegK; o.fl = new Vector4(k.fl.x * 1.12f, k.fl.y * .90f, k.fl.z, k.fl.w * LegK); o.fr = new Vector4(k.fr.x * 1.12f, k.fr.y * .90f, k.fr.z, k.fr.w * LegK);
            Quaternion h = Quaternion.Euler(k.hipR), s = h * Quaternion.Euler(k.spine * .5f), c = h * Quaternion.Euler(k.spine); Vector3 Arms(Vector3 a, Vector3 b, Vector3 d, Vector3 e, Vector3 hip) => a + hip + h * (b - a) + s * (d - b) + c * (e - d);
            var was = Arms(Hip0, Spine0, Chest0, Arms0, k.hip); var now = Arms(P(HumanBodyBones.Hips), P(HumanBodyBones.Spine), P(HumanBodyBones.Chest), (P(HumanBodyBones.LeftUpperArm) + P(HumanBodyBones.RightUpperArm)) / 2, o.hip); o.r = now + (k.r - was) * ArmK; o.l = now + (k.l - was) * ArmK; return o;   // 手は、肩のまん中からの隔たりで決める
        }

        public void Pose(Key k, Quaternion blade)
        {
            k = Fit(k); Reset(); var turn = Quaternion.Euler(0, k.turn, 0); var hipQ = turn * Quaternion.Euler(k.hipR); var hipP = P(HumanBodyBones.Hips) + turn * k.hip;
            T(HumanBodyBones.Hips).position = hipP; Set(HumanBodyBones.Hips, hipQ); var chest = hipQ * Quaternion.Euler(k.spine); Set(HumanBodyBones.Spine, hipQ * Quaternion.Euler(k.spine * .5f)); Set(HumanBodyBones.Chest, chest);
            var head = turn * Quaternion.Euler(k.head); Set(HumanBodyBones.Neck, Quaternion.Slerp(chest, head, .5f)); Set(HumanBodyBones.Head, head);
            Leg(HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot, k.fl, k.toe.x, turn); Leg(HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot, k.fr, k.toe.y, turn);
            Arms(k, blade, turn, hipQ, hipP, chest, true);
        }
        /// <summary>刀の握りの位置と向き(鞘に沿わせる分も含む)</summary>
        static (Vector3 p, Quaternion q) Sword(Key k, Quaternion blade, Quaternion turn, Quaternion hipQ, Vector3 hipP, Vector3 hipRest)
        {
            var sq = hipQ * SayaRot; var sp = hipP + hipQ * (SayaAt - hipRest) - sq * Vector3.forward * k.pull; return (Vector3.Lerp(turn * k.r, sp, k.sheath), Quaternion.Slerp(turn * blade, sq, k.sheath));
        }
        public void Arms(Key k, Quaternion blade, Quaternion turn, Quaternion hipQ, Vector3 hipP, Quaternion chest, bool left)
        {
            var (sp, sq) = Sword(k, blade, turn, hipQ, hipP, P(HumanBodyBones.Hips)); Arm(true, sp, sq * Quaternion.Inverse(RestR), 1, turn * k.elbowR, chest, GripR); if (!left) return;
            var bdir = sq * Vector3.forward; var hp = sp - bdir * .125f; var hq = sq * Quaternion.Inverse(RestL); var saya = hipQ * SayaRot; var yp = hipP + hipQ * (SayaAt - P(HumanBodyBones.Hips)) + saya * Vector3.forward * .095f; var yq = Quaternion.LookRotation(saya * Vector3.back, saya * Vector3.down) * Quaternion.Inverse(RestL);
            float free = Mathf.Clamp01(1 - k.hilt - k.onSaya); var p = turn * k.l * free + hp * k.hilt + yp * k.onSaya; var q = Quaternion.Slerp(hq, yq, k.onSaya / Mathf.Max(.001f, k.onSaya + k.hilt)); Arm(false, p, q, 1 - free, turn * k.elbowL, chest, GripL);
        }
        void Arm(bool right, Vector3 grip, Quaternion hand, float hold, Vector3 pole, Quaternion chest, Vector3 gripOff)
        {
            HumanBodyBones sh = right ? HumanBodyBones.RightShoulder : HumanBodyBones.LeftShoulder, up = right ? HumanBodyBones.RightUpperArm : HumanBodyBones.LeftUpperArm, lo = right ? HumanBodyBones.RightLowerArm : HumanBodyBones.LeftLowerArm, ha = right ? HumanBodyBones.RightHand : HumanBodyBones.LeftHand; var side = right ? Vector3.right : Vector3.left;
            Set(sh, chest); var toGrip = grip - T(up).position; var want = Quaternion.FromToRotation(chest * side, toGrip); want.ToAngleAxis(out var ang, out var ax); if (ang > 180) ang -= 360; Set(sh, Quaternion.AngleAxis(Mathf.Clamp(ang * .28f, -24, 24), ax) * chest);   // 肩も手の方へ動かして届く範囲を広げる
            float a = (P(lo) - P(up)).magnitude, b = (P(ha) - P(lo)).magnitude; var s = T(up).position; if (ease) for (int i = 0; i < 4; i++) { var t = grip - hand * gripOff; Solve(s, ref t, a, b, pole, out var j); hand = Ease((t - j).normalized, hand, right); }
            var w = grip - hand * gripOff; if (hold < 1) w = Vector3.Lerp(grip, w, hold); Solve(s, ref w, a, b, chest * Vector3.zero + pole, out var e); if (hold > .5f) bent = Mathf.Max(bent, Vector3.Angle(w - e, hand * side));
            Vector3 du = (e - s).normalized, dl = (w - e).normalized; var n = right ? Vector3.Cross(dl, du) : Vector3.Cross(du, dl); var restN = Vector3.up; if (n.sqrMagnitude < 1e-5f) n = Vector3.Cross(right ? dl : du, pole); n.Normalize();
            Set(up, Quaternion.LookRotation(du, n) * Quaternion.Inverse(Quaternion.LookRotation(side, restN))); var fore = Quaternion.LookRotation(dl, n) * Quaternion.Inverse(Quaternion.LookRotation(side, restN)); Set(lo, fore); Set(ha, Quaternion.Slerp(fore, hand, hold));
        }
        void Leg(HumanBodyBones up, HumanBodyBones lo, HumanBodyBones ft, Vector4 f, float toe, Quaternion turn)
        {
            var foot = turn * Quaternion.Euler(toe, f.z, 0); var ankle = turn * new Vector3(f.x, 0, f.y) + Vector3.up * (P(ft).y + f.w); if (toe > 0) ankle += Vector3.up * (.13f * Mathf.Sin(toe * Mathf.Deg2Rad)) + turn * Quaternion.Euler(0, f.z, 0) * Vector3.forward * (.13f * (1 - Mathf.Cos(toe * Mathf.Deg2Rad)));
            float a = (P(lo) - P(up)).magnitude, b = (P(ft) - P(lo)).magnitude; var s = T(up).position; Solve(s, ref ankle, a, b, turn * Quaternion.Euler(0, f.z * .7f, 0) * Vector3.forward, out var e); Vector3 du = (e - s).normalized, dl = (ankle - e).normalized; var n = Vector3.Cross(du, dl); if (n.sqrMagnitude < 1e-6f) n = foot * Vector3.right; n.Normalize();
            var r = Quaternion.Inverse(Quaternion.LookRotation(Vector3.down, Vector3.right)); Set(up, Quaternion.LookRotation(du, n) * r); Set(lo, Quaternion.LookRotation(dl, n) * r); Set(ft, foot);
        }
        static void Solve(Vector3 s, ref Vector3 w, float a, float b, Vector3 pole, out Vector3 e)
        {
            var d = w - s; float L = Mathf.Clamp(d.magnitude, Mathf.Abs(a - b) + .01f, (a + b) * .9985f); d.Normalize(); w = s + d * L; var u = Vector3.ProjectOnPlane(pole, d).normalized; float x = (a * a - b * b + L * L) / (2 * L), y = Mathf.Sqrt(Mathf.Max(0, a * a - x * x)); e = s + d * x + u * y;
        }
        /// <summary>元の歩き・走りなどに、刀を持つ右腕だけを重ねる</summary>
        public void Overlay(AnimationClip clip, float t, Key k)
        {
            k = Fit(k); Reset(); clip.SampleAnimation(go, t); Quaternion D(HumanBodyBones b) => rest[b].t.rotation * Quaternion.Inverse(rest[b].q); var chest = D(HumanBodyBones.Chest); var flat = Quaternion.Slerp(Quaternion.identity, chest, .75f); var shift = T(HumanBodyBones.Chest).position - P(HumanBodyBones.Chest); var c = P(HumanBodyBones.Chest);
            var q = k.At(k.t); q.r = c + flat * (k.r - c) + shift; Arms(q, flat * k.blade.Value, Quaternion.identity, D(HumanBodyBones.Hips), T(HumanBodyBones.Hips).position, chest, false);
        }
    }

    // ---- 要所のあいだを補う ----
    static float Hermite(List<Key> K, int i, float t, Func<Key, float> f)     // 行き過ぎない3次補間
    {
        float D(int j) { if (j <= 0 || j >= K.Count - 1) return 0; float a = (f(K[j]) - f(K[j - 1])) / (K[j].t - K[j - 1].t), b = (f(K[j + 1]) - f(K[j])) / (K[j + 1].t - K[j].t); return a * b <= 0 ? 0 : 2 * a * b / (a + b); }
        float h = K[i + 1].t - K[i].t, u = Mathf.Clamp01((t - K[i].t) / h), u2 = u * u, u3 = u2 * u; return (2 * u3 - 3 * u2 + 1) * f(K[i]) + (u3 - 2 * u2 + u) * h * D(i) + (-2 * u3 + 3 * u2) * f(K[i + 1]) + (u3 - u2) * h * D(i + 1);
    }
    static Quaternion BladeOf(Key k) => k.blade ?? Body.Blade(k.plane, k.angle);
    static (Key, Quaternion) Eval(List<Key> K, float t)
    {
        int i = 0; while (i < K.Count - 2 && t >= K[i + 1].t) i++; float H(Func<Key, float> f) => Hermite(K, i, t, f); Vector3 V(Func<Key, Vector3> f) => new Vector3(H(k => f(k).x), H(k => f(k).y), H(k => f(k).z)); Vector4 W(Func<Key, Vector4> f) => new Vector4(H(k => f(k).x), H(k => f(k).y), H(k => f(k).z), H(k => f(k).w));
        var o = new Key { t = t, hip = V(k => k.hip), hipR = V(k => k.hipR), spine = V(k => k.spine), head = V(k => k.head), turn = H(k => k.turn), r = V(k => k.r), sheath = H(k => k.sheath), pull = H(k => k.pull), hilt = H(k => k.hilt), onSaya = H(k => k.onSaya), l = V(k => k.l), fl = W(k => k.fl), fr = W(k => k.fr), toe = new Vector2(H(k => k.toe.x), H(k => k.toe.y)), elbowR = V(k => k.elbowR), elbowL = V(k => k.elbowL) };
        if (K[i + 1].arc) return (o, Body.Blade(H(k => k.plane), H(k => k.angle))); float u = Mathf.Clamp01((t - K[i].t) / (K[i + 1].t - K[i].t)); return (o, Quaternion.Slerp(BladeOf(K[i]), BladeOf(K[i + 1]), K[i].pass ? K[i + 1].pass ? u : u * (2 - u) : K[i + 1].pass ? u * u : u * u * (3 - 2 * u)));
    }

    /// <summary>その瞬間の姿。体の先行と、足の接地を加えたもの。whole は踏み込みの量(0=その場で振る 1=いっぱいに踏み込む)</summary>
    static (Key, Quaternion) At(Motion m, float t, float whole)
    {
        var (o, q) = Eval(m.keys, t);
        if (m.lead > 0)
        {
            float w = Mathf.SmoothStep(0, 1, t / .05f) * Mathf.SmoothStep(0, 1, (m.Length - t) / .10f) * m.lead; Key Ahead(float k) => Eval(m.keys, Mathf.Min(m.Length, t + w * k)).Item1;
            o.hipR = Ahead(1).hipR; o.spine = Ahead(.55f).spine; o.head = Ahead(1.5f).head;
        }
        if (m.left != null) { Foot(m, m.left, t, whole, out o.fl, out o.toe.x); Foot(m, m.right, t, whole, out o.fr, out o.toe.y); }
        return (o, q);
    }
    static void Foot(Motion m, Plant[] P, float t, float whole, out Vector4 f, out float toe)
    {
        float Gone(float s) => m.far * whole * Mathf.Clamp01((s - m.from) / Mathf.Max(.001f, m.to - m.from)) / .90f;   // その時までに体が進んだ距離(要所の単位)
        Vector3 On(int i, float s)      // 接地した足を、進んで回る体から見た (x, z, 向き)
        {
            var p = P[i]; float turn = Eval(m.keys, s).Item1.turn; var v = Quaternion.Euler(0, -turn, 0) * new Vector3(p.x, 0, p.z + (p.air > 0 ? 0 : Gone(i == 0 ? 0 : 9) - Gone(s)));
            return new Vector3(v.x, v.z, Mathf.Lerp(p.yaw, p.yaw2, Mathf.InverseLerp(p.a, p.b, s)) - turn);
        }
        int n = 0; while (n < P.Length - 1 && t > P[n].b) n++; var c = P[n];
        if (t >= c.a || n == 0) { var g = On(n, t); f = new Vector4(g.x, g.y, g.z, c.air); toe = Mathf.Lerp(c.toe, c.toe2, Mathf.InverseLerp(c.a, c.b, t)); return; }
        float u = Mathf.InverseLerp(P[n - 1].b, c.a, t); var h = Vector3.Lerp(On(n - 1, P[n - 1].b), On(n, c.a), u * u * (3 - 2 * u)); f = new Vector4(h.x, h.y, h.z, Mathf.Lerp(P[n - 1].air, c.air, u * u * (3 - 2 * u)) + c.lift * Mathf.Sin(Mathf.PI * Mathf.Pow(u, .85f))); toe = Mathf.Lerp(P[n - 1].toe2, c.toe, u) + 14 * Mathf.Sin(Mathf.PI * u);
    }
    /// <summary>前の段の、次へ移る瞬間の姿。次の段はここから始める</summary>
    static Key Take(Motion m, float t)
    {
        var (k, q) = At(m, t, 1); k.blade = q; k.arc = k.pass = false; k.turn = 0; k.t = 0; return k;
    }

    // ---- 焼き付け ----
    static string Curve(string m) { foreach (var s in new[] { "Left", "Right" }) foreach (var f in new[] { "Thumb", "Index", "Middle", "Ring", "Little" }) if (m.StartsWith(s + " " + f + " ")) return s + "Hand." + f + "." + m.Substring((s + " " + f + " ").Length); return m; }
    static readonly string[] RootNames = { "RootT.x", "RootT.y", "RootT.z", "RootQ.x", "RootQ.y", "RootQ.z", "RootQ.w" };
    static Keyframe[] Thin(float[] v, float tol)     // 直線で足りるところの点を間引く
    {
        var keep = new SortedSet<int> { 0, v.Length - 1 }; void Go(int a, int b) { int w = -1; float m = tol; for (int i = a + 1; i < b; i++) { float d = Mathf.Abs(v[i] - Mathf.Lerp(v[a], v[b], (float)(i - a) / (b - a))); if (d > m) { m = d; w = i; } } if (w < 0) return; keep.Add(w); Go(a, w); Go(w, b); }
        Go(0, v.Length - 1); return keep.Select(i => new Keyframe(i / (float)Fps, v[i])).ToArray();
    }
    static float[] link, upcoming;
    static AnimationClip Bake(Body b, HumanPoseHandler h, Motion m, float whole = 1, string tail = "")
    {
        b.ease = m.left != null; b.set = false; b.bent = 0; Vector3[][] grips = null;
        if (b.ease)     // 握りの逃がし方を先に測り、刃を返すところで急に持ち替わらないようにならす
        {
            int c = Mathf.RoundToInt(m.Length * Fps) + 1; grips = new Vector3[c][]; for (int f = 0; f < c; f++) { var (k, q) = At(m, Mathf.Min(f / (float)Fps, m.Length), whole); b.Pose(k, q); grips[f] = (Vector3[])b.grip.Clone(); }
            for (int s = 0; s < 2; s++) for (int f = 1; f < c; f++) grips[f][s] = Vector3.RotateTowards(grips[f - 1][s], grips[f][s], 38 * Mathf.Deg2Rad, 0);     // 1コマに 38 度まで
            b.set = true; b.bent = 0;
        }
        var over = m.over == null ? null : AssetDatabase.LoadAssetAtPath<AnimationClip>(Dir + m.over + ".anim"); float len = over ? over.length : m.Length; int n = HumanTrait.MuscleCount, F = Mathf.RoundToInt(len * Fps) + 1; var K = Enumerable.Range(0, n + 7).Select(_ => new float[F]).ToArray(); var hp = new HumanPose(); var last = Quaternion.identity;
        for (int f = 0; f < F; f++)
        {
            float t = Mathf.Min(f / (float)Fps, len), hold = 0; if (over) b.Overlay(over, t, m.keys[0]); else { var (k, q) = At(m, t, whole); if (grips != null) b.grip = grips[f]; b.Pose(k, q); hold = Mathf.Clamp01(k.hilt + k.onSaya); }
            h.GetHumanPose(ref hp); for (int i = 0; i < n; i++) K[i][f] = hp.muscles[i];
            for (int i = 0; i < n; i++) { var s = HumanTrait.MuscleName[i]; bool right = s.StartsWith("Right "), left = !over && s.StartsWith("Left "); if (!right && !left) continue; float g = right && !m.bare ? 1 : Mathf.Max(hold, .25f); if (s.Contains("Thumb")) { if (s.Contains("Stretched")) K[i][f] = Mathf.Lerp(0, -.75f, g); } else if (s.Contains("Stretched") && !s.Contains("Forearm") && !s.Contains("Leg")) K[i][f] = Mathf.Lerp(.55f, s.Contains(" 1 ") ? -.55f : -.85f, g); }
            var r = hp.bodyRotation; if (f > 0 && Quaternion.Dot(last, r) < 0) r = new Quaternion(-r.x, -r.y, -r.z, -r.w); last = r; var p = hp.bodyPosition; var v = new[] { p.x, p.y, p.z, r.x, r.y, r.z, r.w }; for (int i = 0; i < 7; i++) K[n + i][f] = v[i];
        }
        // ひねりが ±180 度をまたぐところは、逆回りに補間されないように、次の点まで値を留める(step)。前の段から移る間だけは、前の段とひと続きの値にする
        var step = new HashSet<(int, int)>();
        if (m.left != null)
        {
            for (int i = 0; i < n; i++)
            {
                if (!HumanTrait.MuscleName[i].Contains("Twist")) continue; float full = 360 / HumanTrait.GetMuscleDefaultMax(i), was = m.name == "slash1" ? K[i][0] : link[i];
                for (int f = 0; f < F; f++) { if (f <= 7) K[i][f] += Mathf.Round((was - K[i][f]) / full) * full; else if (Mathf.Abs(K[i][f] - was) > full * .5f) step.Add((i, f - 1)); was = K[i][f]; }
            }
            float jump = 0; string where = "", many = ""; for (int i = 0; i < n; i++) for (int f = 1; f < F; f++) if (Mathf.Abs(K[i][f] - K[i][f - 1]) * HumanTrait.GetMuscleDefaultMax(i) > jump) { jump = Mathf.Abs(K[i][f] - K[i][f - 1]) * HumanTrait.GetMuscleDefaultMax(i); where = HumanTrait.MuscleName[i] + " " + (f / (float)Fps).ToString("F3"); }
            for (int i = 0; i < n; i++) for (int f = 1; f < F; f++) { if (step.Contains((i, f - 1))) { many += $" 留め:{HumanTrait.MuscleName[i]}@{(f - 1) / (float)Fps:F3}"; continue; } float d = Mathf.Abs(K[i][f] - K[i][f - 1]) * HumanTrait.GetMuscleDefaultMax(i); if (d > 75 && !HumanTrait.MuscleName[i].Contains("Stretched")) many += $" {HumanTrait.MuscleName[i]}@{f / (float)Fps:F3}:{d:F0}"; }
            string wide = string.Join(" ", Enumerable.Range(0, n).Where(i => HumanTrait.MuscleName[i].Contains("Twist") && Mathf.Abs(K[i][F - 1]) * HumanTrait.GetMuscleDefaultMax(i) > 185).Select(i => HumanTrait.MuscleName[i] + K[i][F - 1].ToString("F1")));
            Debug.Log($"SAKURA {m.name}{tail} 手首 {b.bent:F0}度 1コマの最大 {jump:F0}度 {where} 終わりのひねり残り [{wide}] {many}");
            if (whole > 0) { upcoming = new float[n]; for (int i = 0; i < n; i++) upcoming[i] = K[i][Mathf.Min(F - 1, Mathf.RoundToInt(m.next * Fps))]; } else link = upcoming;
        }
        var path = Dir + m.name + tail + ".anim"; var a = AssetDatabase.LoadAssetAtPath<AnimationClip>(path); bool fresh = !a; if (fresh) a = new AnimationClip(); a.ClearCurves(); a.frameRate = Fps; a.name = m.name + tail;
        for (int i = 0; i < n + 7; i++) { var c = new AnimationCurve(Thin(K[i], i < n ? .004f : .0006f)); for (int j = 0; j < c.length; j++) { AnimationUtility.SetKeyLeftTangentMode(c, j, AnimationUtility.TangentMode.Linear); AnimationUtility.SetKeyRightTangentMode(c, j, step.Contains((i, Mathf.RoundToInt(c[j].time * Fps))) ? AnimationUtility.TangentMode.Constant : AnimationUtility.TangentMode.Linear); } AnimationUtility.SetEditorCurve(a, EditorCurveBinding.FloatCurve("", typeof(Animator), i < n ? Curve(HumanTrait.MuscleName[i]) : RootNames[i - n]), c); }
        var st = AnimationUtility.GetAnimationClipSettings(a); st.loopTime = m.loop; st.loopBlend = false; st.loopBlendOrientation = st.loopBlendPositionY = st.loopBlendPositionXZ = true; st.keepOriginalOrientation = st.keepOriginalPositionY = st.keepOriginalPositionXZ = true; AnimationUtility.SetAnimationClipSettings(a, st);
        if (fresh) AssetDatabase.CreateAsset(a, path); EditorUtility.SetDirty(a); return a;
    }

    const string Near = "_near";   // 踏み込まず、その場で振る版

    [MenuItem("桜鏡/剣戟モーションを作り直す")]
    public static void Build()
    {
        var b = new Body(); var h = new HumanPoseHandler(b.an.avatar, b.go.transform); var clips = new Dictionary<string, AnimationClip>(); foreach (var m in Motions()) { b.Reset(); clips[m.name] = Bake(b, h, m); if (m.left != null) clips[m.name + Near] = Bake(b, h, m, 0, Near); }
        UnityEngine.Object.DestroyImmediate(b.go); AssetDatabase.SaveAssets(); Register(clips); AssetDatabase.SaveAssets(); Debug.Log($"SAKURA motions {clips.Count}");
    }
    /// <summary>Animator に状態を足す。元からある状態には触れない</summary>
    static void Register(Dictionary<string, AnimationClip> C)
    {
        var ac = AssetDatabase.LoadAssetAtPath<AnimatorController>(Dir + "Tsugumi.controller"); var sm = ac.layers[0].stateMachine; AnimatorState Find(string n) => sm.states.Select(s => s.state).FirstOrDefault(s => s.name == n);
        var mv = Find("ArmedMove"); if (!mv) { mv = ac.CreateBlendTreeInController("ArmedMove", out var bt); bt.blendParameter = "Move"; bt.useAutomaticThresholds = false; bt.AddChild(C["armed_idle"], 0); bt.AddChild(C["armed_walk"], PlayerAnimation.WalkClip); bt.AddChild(C["armed_run"], PlayerAnimation.RunClip); mv.speedParameterActive = true; mv.speedParameter = "Rate"; }
        if (ac.parameters.All(p => p.name != "Lunge")) ac.AddParameter("Lunge", AnimatorControllerParameterType.Float);
        foreach (var (state, clip) in States)
        {
            var s = Find(state) ?? sm.AddState(state); if (!C.TryGetValue(clip + Near, out var near)) { s.motion = C[clip]; continue; }
            // 踏み込んだ距離に合わせて、足の運びを混ぜる
            var tree = s.motion as BlendTree; if (!tree) { tree = new BlendTree { name = state, hideFlags = HideFlags.HideInHierarchy }; AssetDatabase.AddObjectToAsset(tree, ac); s.motion = tree; }
            tree.blendType = BlendTreeType.Simple1D; tree.blendParameter = "Lunge"; tree.useAutomaticThresholds = false; tree.children = new[] { new ChildMotion { motion = near, threshold = 0, timeScale = 1 }, new ChildMotion { motion = C[clip], threshold = 1, timeScale = 1 } }; EditorUtility.SetDirty(tree);
        } EditorUtility.SetDirty(ac);
    }
}
