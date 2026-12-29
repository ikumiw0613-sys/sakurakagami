// モーションの確認用: 1つの動きを等間隔で並べて Shots/motion_名前.jpg に書き出す (-clips slash1,slash2 -n 8)
using System; using System.IO; using System.Linq; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine; using UnityEngine.Rendering;
public static class MotionSheet
{
    static string Arg(string n, string d) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, n); return i >= 0 && i + 1 < a.Length ? a[i + 1] : d; }
    public static void BuildAndRun() { MotionForge.Build(); Run(); }
    public static void Run()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); RenderSettings.ambientMode = AmbientMode.Flat; RenderSettings.ambientLight = new Color(.4f, .4f, .5f); var sun = new GameObject("l").AddComponent<Light>(); sun.type = LightType.Directional; sun.transform.rotation = Quaternion.Euler(40, 160, 0); sun.intensity = 1;
        var g = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(MotionForge.Vrm)); SceneBuilder.Wear(g); g.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity); foreach (var r in g.GetComponentsInChildren<SkinnedMeshRenderer>()) { r.forceMatrixRecalculationPerRender = true; r.updateWhenOffscreen = true; } var an = g.GetComponent<Animator>(); var (hand, saya) = MotionForge.Sockets(an); var katana = SceneBuilder.SwordPart("katana", hand); SceneBuilder.SwordPart("saya", saya);
        var fl = GameObject.CreatePrimitive(PrimitiveType.Plane); fl.transform.localScale = Vector3.one * .3f; var cam = new GameObject("c").AddComponent<Camera>(); cam.fieldOfView = 26; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(.62f, .68f, .80f); cam.nearClipPlane = .05f; int w = 300, h = 400, n = int.Parse(Arg("-n", "8")); var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); cam.targetTexture = rt; Directory.CreateDirectory("Shots");
        foreach (var name in Arg("-clips", "slash1").Split(','))
        {
            var c = AssetDatabase.LoadAssetAtPath<AnimationClip>(MotionForge.Dir + name + ".anim"); var sheet = new Texture2D(w * n, h * 2, TextureFormat.RGB24, false); float end = float.Parse(Arg("-end", c.length.ToString()));
            for (int i = 0; i < n; i++)
            {
                float t = Mathf.Min(end, c.length) * i / (n - 1); c.SampleAnimation(g, t); bool sheathed = name == "iai_stance" || name == "iai" && t < .03f || name == "draw" && t < .1f || name == "sheathe" && t > 1.3f; katana.SetParent(sheathed ? saya : hand, false);
                for (int v = 0; v < 2; v++) { cam.transform.position = v == 0 ? new Vector3(-2.2f, 1.5f, 3.6f) : new Vector3(4.2f, 1.2f, .2f); cam.transform.LookAt(new Vector3(0, 1.0f, .1f)); cam.Render(); RenderTexture.active = rt; sheet.ReadPixels(new Rect(0, 0, w, h), i * w, v == 0 ? h : 0); }
            }
            sheet.Apply(); File.WriteAllBytes("Shots/motion_" + name + ".jpg", sheet.EncodeToJPG(88)); Debug.Log("SHOT motion " + name + $" {c.length:F2}s");
        }
        EditorApplication.Exit(0);
    }
}
