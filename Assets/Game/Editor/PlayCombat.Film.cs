// 攻撃モーションの撮影: 本編と同じ操作・同じカメラで動かし、1コマずつの絵と位置の記録を残す
//   bash Tools/unity.sh PlayCombat.Run -shots -film back,side,backhit,sidehit [-out 名前] [-play combo|loop|step1..step4|late|again|draw|walk|dodge]
//   絵は Shots/film/名前/場面/0000.jpg、位置は Shots/film/名前/場面.csv。動画には Tools/blender/film.py でまとめる
using System; using System.Collections.Generic; using System.IO; using System.Linq; using UnityEngine;
public static partial class PlayCombat
{
    static int filmRate = 60;
    static string FilmArg(string n, string d) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, n); return i >= 0 && i + 1 < a.Length ? a[i + 1] : d; }

    static IEnumerator<int> Film()
    {
        yield return 60; Find(); if (!p.Session.Playing) p.Session.Begin(); yield return 150;   // 起動画面からの移りを待つ
        foreach (var c in UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None)) c.enabled = false;
        fox.Passive = true;
        string dir = "Shots/film/" + FilmArg("-out", "now") + "/";
        foreach (var play in FilmArg("-play", "combo").Split(','))
            foreach (var scene in FilmArg("-film", "back").Split(','))
            {
                bool hit = scene.EndsWith("hit"), back = scene.StartsWith("back");
                string name = scene + (play == "combo" ? "" : "_" + play), to = dir + name + "/";
                if (Directory.Exists(to)) Directory.Delete(to, true);
                Directory.CreateDirectory(to);
                Time.captureFramerate = filmRate = 60;
                Face(hit ? 1.0f : 16);
                p.View.yaw = 0; p.View.pitch = 9;
                yield return 20;
                if (play == "draw") { if (p.Anim.Armed) { p.Controls.script.sheathe = true; yield return 150; } Debug.Log($"SAKURA film draw: 始めの刀 {(p.Anim.Armed ? "抜き身" : "納刀")}"); }
                else   // 先に刀を抜いて、構えに戻しておく
                {
                    p.Controls.script.attack = true; yield return 100;
                    Face(hit ? 1.0f : 16);
                    if (!hit) fox.transform.position = new Vector3(3, 0, 26);
                    p.View.yaw = 0; p.View.pitch = 9;
                    yield return 70;
                }
                if (!hit && p.Combat.Locked) { p.Controls.script.lockOn = true; yield return 3; }   // 空振りは、固定を外したいつもの視点で
                if (!hit) { p.View.yaw = 0; p.View.pitch = 9; yield return 30; }
                int mul = back ? 1 : 2;   // 横からは、0.25倍で見ても滑らかなように倍の細かさで撮る
                filmRate = 60 * mul;
                var slash = p.GetComponent<SlashAction>();
                var from = P;
                using var log = new StreamWriter(dir + name + ".csv");
                var an = p.Anim.animator;
                var marks = new (string, Func<Vector3>)[] { ("hand", () => an.GetBoneTransform(HumanBodyBones.RightHand).position), ("left", () => an.GetBoneTransform(HumanBodyBones.LeftHand).position), ("tip", () => p.Combat.Sword.TipPoint), ("grip", () => p.Combat.Sword.blade.position), ("hips", () => an.GetBoneTransform(HumanBodyBones.Hips).position), ("chest", () => an.GetBoneTransform(HumanBodyBones.Chest).position), ("head", () => an.GetBoneTransform(HumanBodyBones.Head).position), ("lfoot", () => an.GetBoneTransform(HumanBodyBones.LeftFoot).position), ("rfoot", () => an.GetBoneTransform(HumanBodyBones.RightFoot).position), ("ltoe", () => an.GetBoneTransform(HumanBodyBones.LeftToes).position), ("rtoe", () => an.GetBoneTransform(HumanBodyBones.RightToes).position), ("lelbow", () => an.GetBoneTransform(HumanBodyBones.LeftLowerArm).position), ("relbow", () => an.GetBoneTransform(HumanBodyBones.RightLowerArm).position), ("lknee", () => an.GetBoneTransform(HumanBodyBones.LeftLowerLeg).position), ("rknee", () => an.GetBoneTransform(HumanBodyBones.RightLowerLeg).position), ("shoulder", () => an.GetBoneTransform(HumanBodyBones.RightUpperArm).position) };
                log.WriteLine("frame,sec,state,step,time,fox,px,py,pz,yaw," + string.Join(",", marks.Select(m => $"{m.Item1}x,{m.Item1}y,{m.Item1}z")) + ",headyaw,hipsyaw");
                float sec = 0, stopAt = play.StartsWith("step") ? play[4] - '0' : 99, len = play == "loop" ? 4.2f : play == "again" || play == "late" ? 3.6f : 2.9f, idle = 0;
                int done = 0, was = 0, pressed = 0; float pause = 0; bool dodged = false;
                for (int f = 0; sec < len; f++)
                {
                    bool tick = f % (6 * mul) == 0;
                    if (slash.Step > was) done = slash.Step; if (slash.Step < was && slash.Step > 0) done = 6; was = slash.Step;
                    idle = slash.Step == 0 && done > 0 ? idle + 1f / filmRate : 0;
                    if (sec > .15f)
                        switch (play)
                        {
                            case "loop": if (tick && done < 6) p.Controls.script.attack = true; break;
                            case "late": if (pressed == 0 || slash.Step > 0 && slash.Step == pressed && pressed < 5 && p.Anim.StateTime > .44f && tick) { p.Controls.script.attack = true; pressed = slash.Step + 1; if (pressed == 1) pressed = 1; } else if (idle > 0 && pause == 0) pause = sec; break;
                            case "again": if (pressed == 0) { p.Controls.script.attack = true; pressed = 1; } else if (pressed < 4 && idle > .25f) { p.Controls.script.attack = true; pressed++; } break;   // 終わってから間を置いて押す
                            case "walk": p.Controls.script.move = sec < 1.2f ? Vector2.up : Vector2.zero; p.Controls.script.dash = sec > .7f && sec < 1.2f; if (sec > 1.6f && tick && done < 3) p.Controls.script.attack = true; break;
                            case "dodge": if (done < 2) { if (tick) p.Controls.script.attack = true; } else if (!dodged && slash.Step == 2 && p.Anim.StateTime > .2f) { dodged = true; p.Controls.script.step = true; } else if (dodged && sec > 1.4f && done < 4 && tick) p.Controls.script.attack = true; break;
                            default: if (tick && done < Mathf.Min(5, stopAt)) p.Controls.script.attack = true; break;
                        }
                    if (!hit) fox.transform.position = new Vector3(3, 0, 26);   // 空振りでは、相手を届かない所に留める
                    if (!back) p.View.Stage(P + Quaternion.Euler(0, 62, 0) * Vector3.forward * 3.1f + Vector3.up * 1.25f, P + new Vector3(0, .95f, .25f), 40, 99);
                    yield return 1;
                    sec += 1f / filmRate;
                    // 絵はひとコマ前のものなので、記録と番号をそろえて保存する
                    RenderTexture.active = rt; var t = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); t.Apply(); RenderTexture.active = null;
                    File.WriteAllBytes($"{to}{f:0000}.jpg", t.EncodeToJPG(90)); UnityEngine.Object.DestroyImmediate(t);
                    var hv = an.GetBoneTransform(HumanBodyBones.Hips); float Yaw(Vector3 a, Vector3 b) { var d = b - a; return Mathf.Atan2(-d.z, d.x) * Mathf.Rad2Deg; }
                    log.WriteLine($"{f},{sec:F4},{p.Anim.State},{slash.Step},{p.Anim.StateTime:F4},{fox.Health:F0},{P.x:F4},{P.y:F4},{P.z:F4},{p.transform.eulerAngles.y:F2}," + string.Join(",", marks.Select(m => { var v = m.Item2(); return $"{v.x:F4},{v.y:F4},{v.z:F4}"; })) + $",{Yaw(an.GetBoneTransform(HumanBodyBones.Head).position, an.GetBoneTransform(HumanBodyBones.Head).position + an.GetBoneTransform(HumanBodyBones.Head).rotation * Vector3.right):F1},{Yaw(an.GetBoneTransform(HumanBodyBones.LeftUpperLeg).position, an.GetBoneTransform(HumanBodyBones.RightUpperLeg).position):F1}");
                }
                p.Controls.script.move = Vector2.zero; p.Controls.script.dash = false;
                Debug.Log($"SAKURA film {name}: 最後の段 {done}");
                filmRate = 60; yield return 40;
            }
    }
}
