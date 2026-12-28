using UnityEngine;

/// <summary>
/// 桜の封。かかっているあいだ、社の桜は蕾のまま閉じ、幹に縄がめぐる。解くと、いちばん大きな桜から輪のように花がひらく。
/// 花の形と光はシェーダー(SakuraFoliage の Open)が作るので、どの画質でも同じに見える。起動画面では、かかっていない。
/// </summary>
public class Seal : MonoBehaviour
{
    public Transform[] ropes;   // 先頭が、いちばん大きな桜の縄
    public Transform view;      // カメラ

    const float Speed = 13, First = 1.5f, Untie = .9f, Far = 85, See = 40;

    /// <summary>花が閉じているか</summary>
    public bool Closed { get; private set; }
    /// <summary>花がひらいていく途中か</summary>
    public bool Opening { get; private set; }
    /// <summary>花がひらいた輪の半径 (m)</summary>
    public float Radius => Opening ? Mathf.Max(0, (time - First) * Speed) : 0;

    float time, chime;
    float[] untied;
    Vector3[] sizes;
    static readonly int SealId = Shader.PropertyToID("_SkSeal"), BloomId = Shader.PropertyToID("_SkBloom");

    void Awake()
    {
        untied = new float[ropes.Length];
        sizes = System.Array.ConvertAll(ropes, r => r.localScale);
        foreach (var r in ropes) r.gameObject.SetActive(false);
        Push();
    }

    /// <summary>花を閉じ、縄をかける</summary>
    public void Close()
    {
        Closed = true;
        Opening = loose = false;
        System.Array.Clear(untied, 0, untied.Length);
        for (int i = 0; i < ropes.Length; i++) ropes[i].localScale = sizes[i];
        SakuraWorld.I.Blossom = 0;
        Push();
    }

    /// <summary>封を解く: 縄がほどけ、花がひらいていく</summary>
    public void Open()
    {
        if (!Closed || Opening) return;
        Opening = true;
        time = chime = 0;
    }

    /// <summary>いちばん大きな桜の縄だけ、先にほどく。花はまだ閉じている</summary>
    public void Loosen()
    {
        if (!Closed || Opening || loose) return;
        loose = true;
        CombatSound.Play("mirror", .7f);
    }
    bool loose;

    /// <summary>ひらき終わったことにする</summary>
    public void Finish()
    {
        if (!Closed) return;
        Closed = Opening = false;
        foreach (var r in ropes) r.gameObject.SetActive(false);
        Push();
    }

    void Update()
    {
        if (!Closed) return;
        float dt = Time.deltaTime;
        if (Opening)
        {
            time += dt;
            chime -= dt;
            if (Radius > 0 && chime < 0) { chime = 1.1f; CombatSound.Play("garden_bloom", Mathf.Lerp(.75f, .3f, Radius / Far)); }
        }
        for (int i = 0; i < ropes.Length; i++)
        {
            float reach = i == 0 ? time - .4f : (Radius - (ropes[i].position - ropes[0].position).magnitude) / Speed + .5f;
            if ((Opening && reach > 0 || loose && i == 0) && untied[i] < 1)
            {
                if (untied[i] == 0 && i == 0 && !loose) CombatSound.Play("mirror", .7f);
                untied[i] = Mathf.Min(1, untied[i] + dt / (Opening ? Untie : 2.6f));
                float u = untied[i];
                ropes[i].localScale = Vector3.Scale(sizes[i], new Vector3(1 + u * .55f, 1 - u * u, 1 + u * .55f));
                if (u >= 1) for (int k = 0; k < 8; k++) CombatFx.Petals(ropes[i].position + Quaternion.Euler(0, k * 45, 0) * Vector3.forward * (sizes[i].x * 1.4f), Vector3.up, 7, 3.4f);
            }
            bool on = untied[i] < 1 && (ropes[i].position - view.position).sqrMagnitude < See * See;
            if (ropes[i].gameObject.activeSelf != on) ropes[i].gameObject.SetActive(on);
        }
        Push();
        if (Radius > Far) Finish();
    }

    void Push()
    {
        var o = ropes.Length > 0 ? ropes[0].position + Vector3.up * 4 : Vector3.zero;
        Shader.SetGlobalFloat(SealId, Closed ? 1 : 0);
        Shader.SetGlobalVector(BloomId, new Vector4(o.x, o.y, o.z, Radius));
    }

    void OnDestroy() { Shader.SetGlobalFloat(SealId, 0); Shader.SetGlobalVector(BloomId, Vector4.zero); }
}
