using UnityEngine;

/// <summary>人物が身につけている物のうち、途中で外れる物。つけているあいだは骨についていき、enabled を切ると、その場に残る</summary>
[DefaultExecutionOrder(140)]   // 人物が動いたあとに合わせる
public class Worn : MonoBehaviour
{
    public PuppetActor actor;
    public HumanBodyBones bone = HumanBodyBones.Head;
    [Tooltip("骨から見た位置と向き")] public Vector3 at;
    public Quaternion turn = Quaternion.identity;

    void LateUpdate()
    {
        var b = actor.body.GetBoneTransform(bone);
        if (b) transform.SetPositionAndRotation(b.TransformPoint(at), b.rotation * turn);
    }
}
