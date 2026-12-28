// 進行・報酬・セーブの土台をシーンへ組み込む
using System;
using UnityEngine;

public static partial class SceneBuilder
{
    static void Progress(PlayerController pc)
    {
        var gp = new GameObject("Progress").AddComponent<GameProgress>();
        gp.player = pc;
        gp.duel = UnityEngine.Object.FindFirstObjectByType<Duel>();
        gp.garden = UnityEngine.Object.FindFirstObjectByType<Garden>();
        gp.story = UnityEngine.Object.FindFirstObjectByType<Story>();
        gp.wardrobe = pc.GetComponent<Wardrobe>();
        if (!gp.duel || !gp.garden || !gp.story || !gp.wardrobe)
            throw new Exception("進行の土台は、剣戟・物語・着せ替え・水庭を作ったあとに組み立てる");
    }
}
