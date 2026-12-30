using UnityEngine;

/// <summary>会話の舞台。章ごとに、誰がどこで話し、カメラがどこから見るかを決める。Story は字幕と送り方だけを受け持つ</summary>
public abstract class StoryStage : MonoBehaviour
{
    public abstract void Begin(string scene);
    /// <summary>毎フレーム呼ばれる。speaking は、その行の字がまだ出ている途中か</summary>
    public abstract void Act(Story.Line line, bool speaking);
    /// <summary>構図の名前から、カメラの位置と、見る先と、画角を決める</summary>
    public abstract (Vector3 at, Vector3 look, float fov) Frame(string view, float slow);
    public abstract void Leave(string scene);
}
