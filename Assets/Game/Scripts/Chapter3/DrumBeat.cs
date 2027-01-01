using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// 桶の太鼓の手遊び。左大・右小・右小・左小・右大と打ち、最後の一拍は打たずに待つ。
/// 見本を見せてから打たせ、早打ちなら次は右手だけを合わせ、それでもだめなら見本どおりに自動で合奏する。
/// </summary>
public class DrumBeat : MonoBehaviour
{
    public PlayerController player;
    public Transform tubLeft, tubRight;
    public Texture2D petal;
    [Header("拍 (秒)")] public float beat = .52f;
    [Tooltip("早すぎ・遅すぎを許す幅 (秒)")] public float slack = .24f;
    [Tooltip("最後に、打たずに待つ拍の長さ")] public float rest = 1.1f;

    public enum Step { Off, Show, Play, Good, Bad }
    public Step Now { get; private set; }
    /// <summary>左が false、右が true。大きく打つのは、初めの左と終わりの右</summary>
    public static readonly bool[] Right = { false, true, true, false, true };
    static readonly bool[] Loud = { true, false, false, false, true };
    // 左大のあと右の二打は詰めて、左小、右大
    static readonly float[] At = { 0, 1, 1.5f, 2, 3 };

    public int Next { get; private set; }
    /// <summary>右手だけを合わせる番か</summary>
    public bool RightOnly { get; private set; }
    /// <summary>自動テスト用: 次のフレームに打つ。-1 左、1 右</summary>
    public int Press { get; set; }
    /// <summary>次に打つ時刻までの秒(始めの一打は 0)</summary>
    public float Left => Now == Step.Play && Next < Right.Length ? Next == 0 && !begun ? 0 : At[Next] * beat - time : 99;

    float time;
    bool begun, auto;
    Vector3 leftSize, rightSize;
    float thumpLeft, thumpRight;
    CanvasGroup group;
    readonly RawImage[] dots = new RawImage[6];

    void Awake()
    {
        leftSize = tubLeft.localScale;
        rightSize = tubRight.localScale;
        var canvas = new GameObject("拍", typeof(RectTransform)).AddComponent<Canvas>();
        canvas.transform.SetParent(transform, false);
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1;
        var s = canvas.gameObject.AddComponent<CanvasScaler>();
        s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        s.referenceResolution = new Vector2(1600, 900);
        s.matchWidthOrHeight = .5f;
        group = canvas.gameObject.AddComponent<CanvasGroup>();
        group.alpha = 0;
        for (int i = 0; i < dots.Length; i++)
        {
            var d = dots[i] = new GameObject("拍" + i).AddComponent<RawImage>();
            d.transform.SetParent(canvas.transform, false);
            d.raycastTarget = false;
            d.texture = petal;
            bool right = i < Right.Length && Right[i];
            float size = i == 5 ? 30 : Loud[i] ? 62 : 40;
            d.rectTransform.anchorMin = d.rectTransform.anchorMax = new Vector2(.5f, 0);
            d.rectTransform.sizeDelta = Vector2.one * size;
            // 左手は下、右手は上の段。横の位置が、打つ時
            d.rectTransform.anchoredPosition = new Vector2(-210 + 105 * (i == 5 ? 4 : At[i]), i == 5 ? 262 : right ? 292 : 232);
        }
    }

    public void Hide() { Now = Step.Off; enabled = false; if (group) group.alpha = 0; if (leftSize != Vector3.zero) { tubLeft.localScale = leftSize; tubRight.localScale = rightSize; } }

    /// <summary>見本。光と音で、拍の並びを見せる</summary>
    public void Demo() { Begin(Step.Show); auto = true; begun = true; }
    /// <summary>打たせる。rightOnly なら左手は小太郎が打つ</summary>
    public void Play(bool rightOnly) { Begin(Step.Play); auto = false; RightOnly = rightOnly; begun = rightOnly; time = rightOnly ? -.6f : 0; }
    void Begin(Step s) { enabled = true; Now = s; Next = 0; time = -.5f; Press = 0; RightOnly = false; }

    void Hit(bool right, bool loud)
    {
        if (right) thumpRight = 1; else thumpLeft = 1;
        CombatSound.Play(loud ? "garden_wood" : "step_wood", loud ? 1 : .8f);
        SakuraWorld.Ripple((right ? tubRight : tubLeft).position, loud ? .8f : .4f);
    }

    int Input_()
    {
        if (Press != 0) { int p = Press; Press = 0; return p; }
        if (player.Controls.scripted) return 0;
        var k = Keyboard.current;
        var m = Mouse.current;
        var g = Gamepad.current;
        bool l = k != null && (k.jKey.wasPressedThisFrame || k.aKey.wasPressedThisFrame) || m != null && m.leftButton.wasPressedThisFrame || g != null && g.leftShoulder.wasPressedThisFrame;
        bool r = k != null && (k.kKey.wasPressedThisFrame || k.dKey.wasPressedThisFrame) || m != null && m.rightButton.wasPressedThisFrame || g != null && g.rightShoulder.wasPressedThisFrame;
        return l ? -1 : r ? 1 : 0;
    }

    void Update()
    {
        float dt = Time.deltaTime;
        if (dt <= 0) return;
        thumpLeft = Mathf.MoveTowards(thumpLeft, 0, dt * 5);
        thumpRight = Mathf.MoveTowards(thumpRight, 0, dt * 5);
        tubLeft.localScale = Vector3.Scale(leftSize, new Vector3(1 + .08f * thumpLeft, 1 - .14f * thumpLeft, 1 + .08f * thumpLeft));
        tubRight.localScale = Vector3.Scale(rightSize, new Vector3(1 + .08f * thumpRight, 1 - .14f * thumpRight, 1 + .08f * thumpRight));
        bool run = Now is Step.Show or Step.Play;
        group.alpha = Mathf.MoveTowards(group.alpha, run ? 1 : 0, dt * 4);
        Paint();
        if (!run) return;
        player.Controls.Mute(1);
        if (begun) time += dt;
        int hit = Now == Step.Play ? Input_() : 0;

        if (Next >= Right.Length)   // 最後の一拍。打たずに待てたか
        {
            if (hit != 0) { Hit(hit > 0, false); Now = Step.Bad; return; }
            if (time > At[^1] * beat + rest) Now = Step.Good;
            return;
        }
        bool right = Right[Next];
        float due = At[Next] * beat;
        if (auto || RightOnly && !right)
        {
            if (time >= due) { Hit(right, Loud[Next]); Next++; }
            return;
        }
        if (hit != 0)
        {
            if (!begun) { begun = true; time = 0; }
            Hit(hit > 0, Loud[Next]);
            if (hit > 0 != right || Mathf.Abs(time - due) > slack) { Now = Step.Bad; return; }
            Next++;
        }
        else if (begun && time > due + slack) Now = Step.Bad;
    }

    void Paint()
    {
        for (int i = 0; i < dots.Length; i++)
        {
            bool done = i < Next, now = i == Next;
            var c = i == 5 ? new Color(.9f, .9f, .9f) : Right[i] ? new Color(.45f, .85f, 1) : new Color(1, .56f, .72f);
            c.a = done ? .25f : now ? 1 : .6f;
            dots[i].color = c;
            dots[i].rectTransform.localScale = Vector3.one * (now ? 1.15f + .1f * Mathf.Sin(Time.time * 9) : 1);
        }
    }
}
